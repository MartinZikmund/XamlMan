namespace XamlMan.Core;

public sealed class Maze
{
    public const int Columns = 28;
    public const int Rows = 31;
    public const int TileSize = 8;
    public const int Width = Columns * TileSize;
    public const int Height = Rows * TileSize;
    public const int TunnelRow = 14;

    private static readonly string[] s_classicLayout =
    [
        "############################",
        "#............##............#",
        "#.####.#####.##.#####.####.#",
        "#o####.#####.##.#####.####o#",
        "#.####.#####.##.#####.####.#",
        "#..........................#",
        "#.####.##.########.##.####.#",
        "#.####.##.########.##.####.#",
        "#......##....##....##......#",
        "######.##### ## #####.######",
        "     #.##### ## #####.#     ",
        "     #.##          ##.#     ",
        "     #.## ###--### ##.#     ",
        "######.## #      # ##.######",
        "      .   #      #   .      ",
        "######.## #      # ##.######",
        "     #.## ######## ##.#     ",
        "     #.##          ##.#     ",
        "     #.## ######## ##.#     ",
        "######.## ######## ##.######",
        "#............##............#",
        "#.####.#####.##.#####.####.#",
        "#.####.#####.##.#####.####.#",
        "#o..##.......  .......##..o#",
        "###.##.##.########.##.##.###",
        "###.##.##.########.##.##.###",
        "#......##....##....##......#",
        "#.##########.##.##########.#",
        "#.##########.##.##########.#",
        "#..........................#",
        "############################",
    ];

    private readonly TileKind[] _initialTiles = new TileKind[Columns * Rows];
    private readonly TileKind[] _tiles = new TileKind[Columns * Rows];

    public Maze()
    {
        for (int row = 0; row < Rows; row++)
        {
            string line = s_classicLayout[row];
            for (int column = 0; column < Columns; column++)
            {
                TileKind kind = line[column] switch
                {
                    '#' => TileKind.Wall,
                    '.' => TileKind.Dot,
                    'o' => TileKind.Energizer,
                    '-' => TileKind.Door,
                    _ => TileKind.Empty,
                };
                _initialTiles[(row * Columns) + column] = kind;
                if (kind is TileKind.Dot or TileKind.Energizer)
                {
                    TotalDots++;
                }
            }
        }

        RestoreDots();
    }

    public static IReadOnlyList<string> ClassicLayout => s_classicLayout;

    /// <summary>Number of dots plus energizers in a fresh maze.</summary>
    public int TotalDots { get; }

    /// <summary>Dots plus energizers still on the board.</summary>
    public int DotsRemaining { get; private set; }

    public int DotsEaten => TotalDots - DotsRemaining;

    /// <summary>Current tile state. Outside the maze is a wall, except on the tunnel row where columns wrap.</summary>
    public TileKind GetTile(int column, int row)
    {
        if (row is < 0 or >= Rows)
        {
            return TileKind.Wall;
        }

        if (column is < 0 or >= Columns)
        {
            if (row != TunnelRow)
            {
                return TileKind.Wall;
            }

            column = WrapColumn(column);
        }

        return _tiles[(row * Columns) + column];
    }

    public bool IsWalkableForPacMan(int column, int row) => GetTile(column, row) is not (TileKind.Wall or TileKind.Door);

    public bool IsWalkableForGhost(int column, int row, bool canUseDoor = false) => GetTile(column, row) switch
    {
        TileKind.Wall => false,
        TileKind.Door => canUseDoor,
        _ => true,
    };

    public static bool IsTunnelSlow(int column, int row)
    {
        if (row != TunnelRow)
        {
            return false;
        }

        column = WrapColumn(column);
        return column <= 5 || column >= 22;
    }

    public static bool IsNoUpTurnTile(int column, int row) =>
        (row == 11 || row == 23) && (column == 12 || column == 15);

    public static int WrapColumn(int column) => ((column % Columns) + Columns) % Columns;

    public static int TileIndex(double coordinate) => (int)Math.Floor(coordinate / TileSize);

    public static double TileCenter(int index) => (index * TileSize) + (TileSize / 2.0);

    /// <summary>Eats the dot or energizer on the tile, returning what was eaten (or <see cref="TileKind.Empty"/>).</summary>
    internal TileKind TryEat(int column, int row)
    {
        TileKind kind = GetTile(column, row);
        if (kind is not (TileKind.Dot or TileKind.Energizer))
        {
            return TileKind.Empty;
        }

        _tiles[(row * Columns) + WrapColumn(column)] = TileKind.Empty;
        DotsRemaining--;
        return kind;
    }

    internal void RestoreDots()
    {
        Array.Copy(_initialTiles, _tiles, _tiles.Length);
        DotsRemaining = TotalDots;
    }

    /// <summary>Test hook: removes dots (in reading order) until only <paramref name="keep"/> remain.</summary>
    internal void ClearDotsExcept(int keep)
    {
        for (int i = 0; i < _tiles.Length && DotsRemaining > keep; i++)
        {
            if (_tiles[i] is TileKind.Dot or TileKind.Energizer)
            {
                _tiles[i] = TileKind.Empty;
                DotsRemaining--;
            }
        }
    }
}
