namespace XamlMan.Controls;

public readonly record struct MazePoint(double X, double Y);

public readonly record struct MazeTile(int Column, int Row);

public readonly record struct MazeRect(double X, double Y, double Width, double Height);

/// <summary>A polyline vertex; <see cref="CornerRadius"/> rounds the corner formed at this vertex.</summary>
public readonly record struct MazeOutlineVertex(double X, double Y, double CornerRadius);

public sealed class MazeOutline(IReadOnlyList<MazeOutlineVertex> vertices, bool isClosed)
{
    public IReadOnlyList<MazeOutlineVertex> Vertices { get; } = vertices;

    public bool IsClosed { get; } = isClosed;
}

public abstract record MazePathSegment(MazePoint To);

public sealed record MazeLineSegment(MazePoint To) : MazePathSegment(To);

public sealed record MazeArcSegment(MazePoint To, double Radius, bool IsClockwise) : MazePathSegment(To);

public sealed record MazePathFigure(MazePoint Start, IReadOnlyList<MazePathSegment> Segments, bool IsClosed);

public sealed class MazeGeometry(
    int columns,
    int rows,
    IReadOnlyList<MazeOutline> outlines,
    IReadOnlyList<MazeRect> doorBars,
    IReadOnlyList<MazeTile> dots,
    IReadOnlyList<MazeTile> energizers)
{
    public int Columns { get; } = columns;

    public int Rows { get; } = rows;

    /// <summary>Wall outlines as polylines in maze pixels (one tile = 8 units).</summary>
    public IReadOnlyList<MazeOutline> Outlines { get; } = outlines;

    public IReadOnlyList<MazeRect> DoorBars { get; } = doorBars;

    public IReadOnlyList<MazeTile> Dots { get; } = dots;

    public IReadOnlyList<MazeTile> Energizers { get; } = energizers;

    public IReadOnlyList<MazePathFigure> ToFigures() => MazeGeometryBuilder.ToFigures(Outlines);
}

/// <summary>
/// Converts a text maze layout into arcade-style wall outlines.
/// </summary>
/// <remarks>
/// Tiles are classified as corridor (reachable, contains dots), void (unreachable empty space such as the
/// areas beside the tunnel and the ghost house interior), wall or door.
/// Two families of lines are produced:
/// <list type="bullet">
/// <item>Corridor lines run through the centers of the solid tiles that border corridors, i.e. half a tile away
/// from walkable space. They are the boundary of the solid area eroded by half a tile.</item>
/// <item>Void lines run 1 unit inside the walls that border void space. Together with the corridor lines they
/// form the double line of the outer border and the ghost house.</item>
/// </list>
/// The door gap is cut out of both lines, the loose ends are joined, and a door bar is emitted.
/// </remarks>
public static class MazeGeometryBuilder
{
    public const int TileSize = 8;
    public const double WallCornerRadius = 3;
    public const double VoidLineInset = 1;

    private const double Epsilon = 1e-6;
    private const double DoorBarThickness = 2;

    private enum Cell
    {
        Corridor,
        Void,
        Wall,
        Door,
    }

    public static MazeGeometry Build(IReadOnlyList<string> layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        int rows = layout.Count;
        int columns = 0;
        foreach (string line in layout)
        {
            columns = Math.Max(columns, line.Length);
        }

        if (rows == 0 || columns == 0)
        {
            return new MazeGeometry(0, 0, [], [], [], []);
        }

        CellMap map = new(layout, columns, rows);

        List<Polyline> lines = new();
        lines.AddRange(BuildCorridorLines(map));
        lines.AddRange(BuildVoidLines(map));

        List<MazeRect> doorBars = new();
        foreach ((int firstColumn, int lastColumn, int row) in map.DoorRuns())
        {
            lines = CutDoor(lines, firstColumn, lastColumn, row, doorBars);
        }

        double width = columns * TileSize;
        List<MazeOutline> outlines = new();
        foreach (Polyline line in lines)
        {
            foreach (Polyline piece in ClipHorizontally(line, 0, width))
            {
                if (piece.Points.Count >= 2)
                {
                    outlines.Add(piece.ToOutline());
                }
            }
        }

        List<MazeTile> dots = new();
        List<MazeTile> energizers = new();
        for (int row = 0; row < rows; row++)
        {
            string line = layout[row];
            for (int column = 0; column < line.Length; column++)
            {
                if (line[column] == '.')
                {
                    dots.Add(new MazeTile(column, row));
                }
                else if (line[column] == 'o')
                {
                    energizers.Add(new MazeTile(column, row));
                }
            }
        }

        return new MazeGeometry(columns, rows, outlines, doorBars, dots, energizers);
    }

    /// <summary>Turns polylines into line and arc segments, rounding each corner by its vertex radius.</summary>
    public static IReadOnlyList<MazePathFigure> ToFigures(IReadOnlyList<MazeOutline> outlines)
    {
        List<MazePathFigure> figures = new(outlines.Count);
        foreach (MazeOutline outline in outlines)
        {
            IReadOnlyList<MazeOutlineVertex> v = outline.Vertices;
            int count = v.Count;
            if (count < 2)
            {
                continue;
            }

            Corner[] corners = new Corner[count];
            for (int i = 0; i < count; i++)
            {
                bool hasNeighbors = outline.IsClosed || (i > 0 && i < count - 1);
                corners[i] = hasNeighbors
                    ? ComputeCorner(v[(i - 1 + count) % count], v[i], v[(i + 1) % count])
                    : Corner.Sharp(v[i]);
            }

            List<MazePathSegment> segments = new();
            if (outline.IsClosed)
            {
                for (int step = 1; step <= count; step++)
                {
                    AppendCorner(segments, corners[step % count]);
                }

                figures.Add(new MazePathFigure(corners[0].Exit, segments, IsClosed: true));
            }
            else
            {
                for (int i = 1; i < count; i++)
                {
                    AppendCorner(segments, corners[i]);
                }

                figures.Add(new MazePathFigure(corners[0].Exit, segments, IsClosed: false));
            }
        }

        return figures;
    }

    private static void AppendCorner(List<MazePathSegment> segments, Corner corner)
    {
        segments.Add(new MazeLineSegment(corner.Entry));
        if (corner.Radius > 0)
        {
            segments.Add(new MazeArcSegment(corner.Exit, corner.Radius, corner.IsClockwise));
        }
    }

    private static Corner ComputeCorner(MazeOutlineVertex previous, MazeOutlineVertex current, MazeOutlineVertex next)
    {
        double inX = current.X - previous.X;
        double inY = current.Y - previous.Y;
        double outX = next.X - current.X;
        double outY = next.Y - current.Y;
        double inLength = Math.Sqrt((inX * inX) + (inY * inY));
        double outLength = Math.Sqrt((outX * outX) + (outY * outY));
        if (current.CornerRadius <= 0 || inLength < Epsilon || outLength < Epsilon)
        {
            return Corner.Sharp(current);
        }

        inX /= inLength;
        inY /= inLength;
        outX /= outLength;
        outY /= outLength;

        double cross = (inX * outY) - (inY * outX);
        if (Math.Abs(cross) < Epsilon)
        {
            return Corner.Sharp(current);
        }

        // Tangent distance of a fillet: r / tan(theta / 2), where theta is the interior angle.
        double dot = Math.Clamp((-inX * outX) + (-inY * outY), -1, 1);
        double halfAngle = Math.Acos(dot) / 2;
        double maxTangent = Math.Min(inLength, outLength) / 2;
        double radius = Math.Min(current.CornerRadius, maxTangent * Math.Tan(halfAngle));
        double tangent = radius / Math.Tan(halfAngle);

        MazePoint entry = new(current.X - (inX * tangent), current.Y - (inY * tangent));
        MazePoint exit = new(current.X + (outX * tangent), current.Y + (outY * tangent));
        return new Corner(entry, exit, radius, IsClockwise: cross > 0);
    }

    private static IEnumerable<Polyline> BuildCorridorLines(CellMap map)
    {
        // Lattice vertices are tile centers; an edge joins the centers of two adjacent solid tiles
        // unless solid space continues on both sides of it.
        List<(LatticePoint A, LatticePoint B)> edges = new();
        for (int row = -1; row <= map.Rows; row++)
        {
            for (int column = -1; column <= map.Columns; column++)
            {
                if (!map.IsSolid(column, row))
                {
                    continue;
                }

                if (column < map.Columns && map.IsSolid(column + 1, row)
                    && !(map.IsFullCell(column, row - 1) && map.IsFullCell(column, row)))
                {
                    edges.Add((TileCenter(column, row), TileCenter(column + 1, row)));
                }

                if (row < map.Rows && map.IsSolid(column, row + 1)
                    && !(map.IsFullCell(column - 1, row) && map.IsFullCell(column, row)))
                {
                    edges.Add((TileCenter(column, row), TileCenter(column, row + 1)));
                }
            }
        }

        foreach (Chain chain in TraceChains(edges))
        {
            List<MazePoint> points = new(chain.Points.Count);
            List<double> radii = new(chain.Points.Count);
            foreach (LatticePoint point in chain.Points)
            {
                points.Add(new MazePoint(point.X, point.Y));

                // The ghost house is drawn with square corners.
                int column = (point.X - (TileSize / 2)) / TileSize;
                int row = (point.Y - (TileSize / 2)) / TileSize;
                radii.Add(map.TouchesEnclosedVoid(column, row) ? 0 : WallCornerRadius);
            }

            yield return Polyline.Create(points, radii, chain.IsClosed);
        }
    }

    private static IEnumerable<Polyline> BuildVoidLines(CellMap map)
    {
        // Lattice vertices are tile corners; an edge separates a void tile from a wall tile.
        List<(LatticePoint A, LatticePoint B)> edges = new();
        Dictionary<(LatticePoint, LatticePoint), (int X, int Y)> normals = new();

        void AddEdge(LatticePoint a, LatticePoint b, int normalX, int normalY)
        {
            edges.Add((a, b));
            normals[Key(a, b)] = (normalX, normalY);
        }

        for (int row = -1; row <= map.Rows; row++)
        {
            for (int column = -1; column <= map.Columns; column++)
            {
                bool isVoid = map.IsVoid(column, row);
                bool isWall = map.IsWallOrDoor(column, row);

                if (column < map.Columns)
                {
                    bool rightVoid = map.IsVoid(column + 1, row);
                    bool rightWall = map.IsWallOrDoor(column + 1, row);
                    LatticePoint top = new((column + 1) * TileSize, row * TileSize);
                    LatticePoint bottom = new((column + 1) * TileSize, (row + 1) * TileSize);
                    if (isVoid && rightWall)
                    {
                        AddEdge(top, bottom, 1, 0);
                    }
                    else if (isWall && rightVoid)
                    {
                        AddEdge(top, bottom, -1, 0);
                    }
                }

                if (row < map.Rows)
                {
                    bool belowVoid = map.IsVoid(column, row + 1);
                    bool belowWall = map.IsWallOrDoor(column, row + 1);
                    LatticePoint left = new(column * TileSize, (row + 1) * TileSize);
                    LatticePoint right = new((column + 1) * TileSize, (row + 1) * TileSize);
                    if (isVoid && belowWall)
                    {
                        AddEdge(left, right, 0, 1);
                    }
                    else if (isWall && belowVoid)
                    {
                        AddEdge(left, right, 0, -1);
                    }
                }
            }
        }

        foreach (Chain chain in TraceChains(edges))
        {
            int count = chain.Points.Count;
            List<MazePoint> points = new(count);
            List<double> radii = new(count);
            for (int i = 0; i < count; i++)
            {
                bool hasPrevious = chain.IsClosed || i > 0;
                bool hasNext = chain.IsClosed || i < count - 1;
                LatticePoint point = chain.Points[i];
                (int X, int Y) previousNormal = hasPrevious ? normals[Key(chain.Points[(i - 1 + count) % count], point)] : (0, 0);
                (int X, int Y) nextNormal = hasNext ? normals[Key(point, chain.Points[(i + 1) % count])] : (0, 0);

                int offsetX = previousNormal.X != 0 ? previousNormal.X : nextNormal.X;
                int offsetY = previousNormal.Y != 0 ? previousNormal.Y : nextNormal.Y;
                points.Add(new MazePoint(point.X + (offsetX * VoidLineInset), point.Y + (offsetY * VoidLineInset)));
                radii.Add(VoidCornerRadius(map, point));
            }

            yield return Polyline.Create(points, radii, chain.IsClosed);
        }
    }

    private static double VoidCornerRadius(CellMap map, LatticePoint corner)
    {
        int column = corner.X / TileSize;
        int row = corner.Y / TileSize;
        int voidCount = 0;
        bool enclosed = false;
        for (int dy = -1; dy <= 0; dy++)
        {
            for (int dx = -1; dx <= 0; dx++)
            {
                if (map.IsVoid(column + dx, row + dy))
                {
                    voidCount++;
                    enclosed |= map.IsEnclosedVoid(column + dx, row + dy);
                }
            }
        }

        // Concave void corners wrap around the corridor fillet, so they get the concentric larger radius.
        // Convex ones sit at the fillet center and stay sharp.
        return voidCount == 3 && !enclosed ? WallCornerRadius + (TileSize / 2.0) - VoidLineInset : 0;
    }

    private static List<Polyline> CutDoor(List<Polyline> lines, int firstColumn, int lastColumn, int row, List<MazeRect> doorBars)
    {
        double left = firstColumn * TileSize;
        double right = (lastColumn + 1) * TileSize;
        double top = row * TileSize;
        double bottom = top + TileSize;

        List<Polyline> result = new();
        foreach (Polyline line in lines)
        {
            result.AddRange(RemoveSpan(line, left, right, top, bottom));
        }

        List<double> joinYs = new();
        JoinEndsAt(result, left, top, bottom, joinYs);
        JoinEndsAt(result, right, top, bottom, null);

        double barCenter = joinYs.Count == 2 ? (joinYs[0] + joinYs[1]) / 2 : top + (TileSize / 2.0);
        doorBars.Add(new MazeRect(left, barCenter - (DoorBarThickness / 2), right - left, DoorBarThickness));
        return result;
    }

    private static void JoinEndsAt(List<Polyline> lines, double x, double top, double bottom, List<double>? joinYs)
    {
        List<(Polyline Line, bool AtStart)> ends = new();
        foreach (Polyline line in lines)
        {
            if (line.IsClosed)
            {
                continue;
            }

            if (IsDoorEnd(line.Points[0], x, top, bottom))
            {
                ends.Add((line, true));
            }

            if (IsDoorEnd(line.Points[^1], x, top, bottom))
            {
                ends.Add((line, false));
            }
        }

        if (ends.Count != 2)
        {
            return;
        }

        joinYs?.Add(ends[0].AtStart ? ends[0].Line.Points[0].Y : ends[0].Line.Points[^1].Y);
        joinYs?.Add(ends[1].AtStart ? ends[1].Line.Points[0].Y : ends[1].Line.Points[^1].Y);

        (Polyline first, bool firstAtStart) = ends[0];
        (Polyline second, bool secondAtStart) = ends[1];
        lines.Remove(first);

        if (ReferenceEquals(first, second))
        {
            Polyline closed = first.WithRadiusAt(0, 0).WithRadiusAt(first.Points.Count - 1, 0);
            lines.Add(new Polyline(closed.Points, closed.Radii, IsClosed: true));
            return;
        }

        lines.Remove(second);

        // Orient so that "first" ends at the door and "second" starts there.
        Polyline head = firstAtStart ? first.Reversed() : first;
        Polyline tail = secondAtStart ? second : second.Reversed();

        List<MazePoint> points = new(head.Points);
        List<double> radii = new(head.Radii);
        radii[^1] = 0;
        for (int i = 0; i < tail.Points.Count; i++)
        {
            points.Add(tail.Points[i]);
            radii.Add(i == 0 ? 0 : tail.Radii[i]);
        }

        lines.Add(new Polyline(points, radii, IsClosed: false));
    }

    private static bool IsDoorEnd(MazePoint point, double x, double top, double bottom) =>
        Math.Abs(point.X - x) < Epsilon && point.Y > top && point.Y < bottom;

    /// <summary>Removes the parts of a polyline that lie within x ∈ [left, right] and y ∈ (top, bottom).</summary>
    private static IEnumerable<Polyline> RemoveSpan(Polyline line, double left, double right, double top, double bottom)
    {
        bool Inside(MazePoint a, MazePoint b) =>
            a.Y > top && a.Y < bottom && b.Y > top && b.Y < bottom && Math.Max(a.X, b.X) > left && Math.Min(a.X, b.X) < right;

        return SplitSegments(line, (a, b) =>
        {
            if (!Inside(a, b) || Math.Abs(a.Y - b.Y) > Epsilon)
            {
                return [(a, b)];
            }

            // Horizontal segment crossing the door span: keep what lies outside [left, right].
            List<(MazePoint, MazePoint)> kept = new();
            double direction = Math.Sign(b.X - a.X);
            double enter = direction > 0 ? left : right;
            double leave = direction > 0 ? right : left;
            if ((enter - a.X) * direction > Epsilon)
            {
                kept.Add((a, new MazePoint(enter, a.Y)));
            }

            if ((b.X - leave) * direction > Epsilon)
            {
                kept.Add((new MazePoint(leave, a.Y), b));
            }

            return kept;
        });
    }

    /// <summary>Keeps the parts of a polyline with x ∈ [minX, maxX].</summary>
    private static IEnumerable<Polyline> ClipHorizontally(Polyline line, double minX, double maxX) =>
        SplitSegments(line, (a, b) =>
        {
            if (Math.Max(a.X, b.X) < minX - Epsilon || Math.Min(a.X, b.X) > maxX + Epsilon)
            {
                return [];
            }

            if (Math.Abs(a.X - b.X) < Epsilon)
            {
                return [(a, b)];
            }

            double ay = a.Y;
            double by = b.Y;
            double ax = Math.Clamp(a.X, minX, maxX);
            double bx = Math.Clamp(b.X, minX, maxX);
            return Math.Abs(ax - bx) < Epsilon ? [] : [(new MazePoint(ax, ay), new MazePoint(bx, by))];
        });

    /// <summary>
    /// Maps every segment through <paramref name="map"/> (which may drop or shorten it) and stitches
    /// consecutive surviving pieces back into polylines.
    /// </summary>
    private static IEnumerable<Polyline> SplitSegments(Polyline line, Func<MazePoint, MazePoint, IReadOnlyList<(MazePoint A, MazePoint B)>> map)
    {
        int count = line.Points.Count;
        int segmentCount = line.IsClosed ? count : count - 1;

        List<Polyline> pieces = new();
        List<MazePoint>? points = null;
        List<double>? radii = null;
        bool changed = false;

        for (int s = 0; s < segmentCount; s++)
        {
            MazePoint a = line.Points[s];
            MazePoint b = line.Points[(s + 1) % count];
            IReadOnlyList<(MazePoint A, MazePoint B)> parts = map(a, b);
            if (parts.Count != 1 || parts[0].A != a || parts[0].B != b)
            {
                changed = true;
            }

            foreach ((MazePoint partA, MazePoint partB) in parts)
            {
                if (points is not null && radii is not null && points[^1] == partA)
                {
                    points.Add(partB);
                    radii.Add(partB == b ? line.Radii[(s + 1) % count] : 0);
                    continue;
                }

                if (points is not null && radii is not null)
                {
                    pieces.Add(new Polyline(points, radii, IsClosed: false));
                }

                points = [partA, partB];
                radii = [partA == a ? line.Radii[s] : 0, partB == b ? line.Radii[(s + 1) % count] : 0];
            }

            if (parts.Count == 0 && points is not null && radii is not null)
            {
                pieces.Add(new Polyline(points, radii, IsClosed: false));
                points = null;
                radii = null;
            }
        }

        if (points is not null && radii is not null)
        {
            pieces.Add(new Polyline(points, radii, IsClosed: false));
        }

        if (!changed)
        {
            return [line];
        }

        // A cut closed loop: the last piece continues into the first one.
        if (line.IsClosed && pieces.Count > 1 && pieces[^1].Points[^1] == pieces[0].Points[0])
        {
            Polyline last = pieces[^1];
            Polyline first = pieces[0];
            List<MazePoint> mergedPoints = new(last.Points);
            List<double> mergedRadii = new(last.Radii);
            mergedPoints.AddRange(first.Points.Skip(1));
            mergedRadii.AddRange(first.Radii.Skip(1));
            pieces[0] = new Polyline(mergedPoints, mergedRadii, IsClosed: false);
            pieces.RemoveAt(pieces.Count - 1);
        }

        return pieces.Select(p => p.WithRadiusAt(0, 0).WithRadiusAt(p.Points.Count - 1, 0));
    }

    private static IEnumerable<Chain> TraceChains(List<(LatticePoint A, LatticePoint B)> edges)
    {
        Dictionary<LatticePoint, List<LatticePoint>> adjacency = new();
        foreach ((LatticePoint a, LatticePoint b) in edges)
        {
            AddNeighbor(adjacency, a, b);
            AddNeighbor(adjacency, b, a);
        }

        HashSet<(LatticePoint, LatticePoint)> visited = new();

        List<LatticePoint> Walk(LatticePoint start, LatticePoint next)
        {
            List<LatticePoint> points = [start, next];
            visited.Add(Key(start, next));
            LatticePoint previous = start;
            LatticePoint current = next;
            while (adjacency[current].Count == 2 && current != start)
            {
                LatticePoint following = adjacency[current][0] == previous ? adjacency[current][1] : adjacency[current][0];
                if (!visited.Add(Key(current, following)))
                {
                    break;
                }

                points.Add(following);
                previous = current;
                current = following;
            }

            return points;
        }

        foreach ((LatticePoint a, LatticePoint b) in edges)
        {
            foreach (LatticePoint endpoint in new[] { a, b })
            {
                if (adjacency[endpoint].Count == 2)
                {
                    continue;
                }

                foreach (LatticePoint neighbor in adjacency[endpoint])
                {
                    if (!visited.Contains(Key(endpoint, neighbor)))
                    {
                        yield return new Chain(Walk(endpoint, neighbor), IsClosed: false);
                    }
                }
            }
        }

        foreach ((LatticePoint a, LatticePoint b) in edges)
        {
            if (visited.Contains(Key(a, b)))
            {
                continue;
            }

            List<LatticePoint> loop = Walk(a, b);
            if (loop.Count > 1 && loop[^1] == loop[0])
            {
                loop.RemoveAt(loop.Count - 1);
            }

            yield return new Chain(loop, IsClosed: true);
        }
    }

    private static void AddNeighbor(Dictionary<LatticePoint, List<LatticePoint>> adjacency, LatticePoint from, LatticePoint to)
    {
        if (!adjacency.TryGetValue(from, out List<LatticePoint>? neighbors))
        {
            neighbors = new List<LatticePoint>(2);
            adjacency[from] = neighbors;
        }

        neighbors.Add(to);
    }

    private static (LatticePoint, LatticePoint) Key(LatticePoint a, LatticePoint b) =>
        (a.X, a.Y).CompareTo((b.X, b.Y)) <= 0 ? (a, b) : (b, a);

    private static LatticePoint TileCenter(int column, int row) =>
        new((column * TileSize) + (TileSize / 2), (row * TileSize) + (TileSize / 2));

    private readonly record struct LatticePoint(int X, int Y);

    private sealed record Chain(List<LatticePoint> Points, bool IsClosed);

    private readonly record struct Corner(MazePoint Entry, MazePoint Exit, double Radius, bool IsClockwise)
    {
        public static Corner Sharp(MazeOutlineVertex vertex)
        {
            MazePoint point = new(vertex.X, vertex.Y);
            return new Corner(point, point, 0, false);
        }
    }

    private sealed record Polyline(List<MazePoint> Points, List<double> Radii, bool IsClosed)
    {
        /// <summary>Creates a polyline without redundant collinear vertices.</summary>
        public static Polyline Create(List<MazePoint> points, List<double> radii, bool isClosed)
        {
            List<MazePoint> keptPoints = new(points.Count);
            List<double> keptRadii = new(points.Count);
            int count = points.Count;
            for (int i = 0; i < count; i++)
            {
                bool isEnd = !isClosed && (i == 0 || i == count - 1);
                if (!isEnd && IsCollinear(points[(i - 1 + count) % count], points[i], points[(i + 1) % count]))
                {
                    continue;
                }

                keptPoints.Add(points[i]);
                keptRadii.Add(radii[i]);
            }

            return new Polyline(keptPoints, keptRadii, isClosed);
        }

        public Polyline Reversed()
        {
            List<MazePoint> points = new(Points);
            List<double> radii = new(Radii);
            points.Reverse();
            radii.Reverse();
            return new Polyline(points, radii, IsClosed);
        }

        public Polyline WithRadiusAt(int index, double radius)
        {
            if (Radii[index] == radius)
            {
                return this;
            }

            List<double> radii = new(Radii);
            radii[index] = radius;
            return this with { Radii = radii };
        }

        public MazeOutline ToOutline()
        {
            MazeOutlineVertex[] vertices = new MazeOutlineVertex[Points.Count];
            for (int i = 0; i < Points.Count; i++)
            {
                vertices[i] = new MazeOutlineVertex(Points[i].X, Points[i].Y, Radii[i]);
            }

            return new MazeOutline(vertices, IsClosed);
        }

        private static bool IsCollinear(MazePoint a, MazePoint b, MazePoint c) =>
            Math.Abs(((b.X - a.X) * (c.Y - b.Y)) - ((b.Y - a.Y) * (c.X - b.X))) < Epsilon;
    }

    private sealed class CellMap
    {
        private readonly Cell[,] _cells;
        private readonly bool[,] _enclosed;

        public CellMap(IReadOnlyList<string> layout, int columns, int rows)
        {
            Columns = columns;
            Rows = rows;
            _cells = new Cell[columns, rows];
            _enclosed = new bool[columns, rows];

            char CharAt(int column, int row) => column < layout[row].Length ? layout[row][column] : ' ';

            bool[,] visited = new bool[columns, rows];
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    char c = CharAt(column, row);
                    if (c == '#')
                    {
                        _cells[column, row] = Cell.Wall;
                    }
                    else if (c == '-')
                    {
                        _cells[column, row] = Cell.Door;
                    }
                    else if (!visited[column, row])
                    {
                        ClassifyOpenArea(column, row, CharAt, visited);
                    }
                }
            }
        }

        public int Columns { get; }

        public int Rows { get; }

        public bool IsSolid(int column, int row) => At(column, row) != Cell.Corridor;

        public bool IsVoid(int column, int row) => At(column, row) == Cell.Void;

        public bool IsWallOrDoor(int column, int row) => At(column, row) is Cell.Wall or Cell.Door;

        public bool IsEnclosedVoid(int column, int row) =>
            column >= 0 && column < Columns && row >= 0 && row < Rows && _enclosed[column, row];

        /// <summary>Whether all four tiles of the 2x2 block with top-left tile (column, row) are solid.</summary>
        public bool IsFullCell(int column, int row) =>
            IsSolid(column, row) && IsSolid(column + 1, row) && IsSolid(column, row + 1) && IsSolid(column + 1, row + 1);

        public bool TouchesEnclosedVoid(int column, int row)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (IsEnclosedVoid(column + dx, row + dy))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public IEnumerable<(int FirstColumn, int LastColumn, int Row)> DoorRuns()
        {
            for (int row = 0; row < Rows; row++)
            {
                int column = 0;
                while (column < Columns)
                {
                    if (_cells[column, row] != Cell.Door)
                    {
                        column++;
                        continue;
                    }

                    int first = column;
                    while (column < Columns && _cells[column, row] == Cell.Door)
                    {
                        column++;
                    }

                    yield return (first, column - 1, row);
                }
            }
        }

        /// <summary>
        /// Out-of-grid rows are void. Out-of-grid columns continue the tunnel: corridor tiles and the walls
        /// directly beside them extend past the edge, everything else is void.
        /// </summary>
        private Cell At(int column, int row)
        {
            if (row < 0 || row >= Rows)
            {
                return Cell.Void;
            }

            if (column >= 0 && column < Columns)
            {
                return _cells[column, row];
            }

            int edge = column < 0 ? 0 : Columns - 1;
            Cell edgeCell = _cells[edge, row];
            if (edgeCell == Cell.Corridor)
            {
                return Cell.Corridor;
            }

            bool besideTunnel = (row > 0 && _cells[edge, row - 1] == Cell.Corridor)
                || (row < Rows - 1 && _cells[edge, row + 1] == Cell.Corridor);
            return edgeCell == Cell.Wall && besideTunnel ? Cell.Wall : Cell.Void;
        }

        private void ClassifyOpenArea(int startColumn, int startRow, Func<int, int, char> charAt, bool[,] visited)
        {
            List<(int Column, int Row)> area = new();
            Stack<(int Column, int Row)> pending = new();
            pending.Push((startColumn, startRow));
            visited[startColumn, startRow] = true;
            bool hasFood = false;
            bool touchesEdge = false;

            while (pending.Count > 0)
            {
                (int column, int row) = pending.Pop();
                area.Add((column, row));
                char c = charAt(column, row);
                hasFood |= c is '.' or 'o';
                touchesEdge |= column == 0 || row == 0 || column == Columns - 1 || row == Rows - 1;

                foreach ((int dx, int dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nextColumn = column + dx;
                    int nextRow = row + dy;
                    if (nextColumn < 0 || nextRow < 0 || nextColumn >= Columns || nextRow >= Rows || visited[nextColumn, nextRow])
                    {
                        continue;
                    }

                    if (charAt(nextColumn, nextRow) is '#' or '-')
                    {
                        continue;
                    }

                    visited[nextColumn, nextRow] = true;
                    pending.Push((nextColumn, nextRow));
                }
            }

            Cell kind = hasFood ? Cell.Corridor : Cell.Void;
            foreach ((int column, int row) in area)
            {
                _cells[column, row] = kind;
                _enclosed[column, row] = !hasFood && !touchesEdge;
            }
        }
    }
}
