using System.Runtime.InteropServices;
using Windows.Graphics;

namespace XamlMan.Services;

/// <summary>
/// Gives the desktop window a portrait-friendly initial size: 3x the 224x288 arcade screen, shrunk to fit the work
/// area of the monitor the window starts on and centered there. Only Windows (WinAppSDK and Skia desktop) is
/// resized; other targets keep their default size.
/// </summary>
internal static class WindowSizing
{
    private const double ClientWidth = 672;
    private const double ClientHeight = 864;
    private const uint OverlappedWindowStyle = 0x00CF0000;
    private const uint SpiGetWorkArea = 0x0030;
    private const uint MonitorDefaultToNearest = 2;
    private const int MonitorDpiTypeEffective = 0;

    public static void TrySetInitialSize(Window window)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            uint dpi = GetDpiForSystem();
            NativeRect workArea = default;
            bool hasWorkArea = TryGetMonitorLayout(window, ref dpi, ref workArea)
                || SystemParametersInfoW(SpiGetWorkArea, 0, ref workArea, 0);

            double scale = dpi / 96.0;
            NativeRect frame = default;
            AdjustWindowRectExForDpi(ref frame, OverlappedWindowStyle, false, 0, dpi);
            int frameWidth = frame.Right - frame.Left;
            int frameHeight = frame.Bottom - frame.Top;

            double clientWidth = ClientWidth * scale;
            double clientHeight = ClientHeight * scale;
            if (hasWorkArea)
            {
                double fit = Math.Min(
                    1,
                    Math.Min(
                        (workArea.Right - workArea.Left - frameWidth) / clientWidth,
                        (workArea.Bottom - workArea.Top - frameHeight) / clientHeight));
                clientWidth *= fit;
                clientHeight *= fit;
            }

            int width = (int)Math.Round(clientWidth);
            int height = (int)Math.Round(clientHeight);
#if HAS_UNO
            window.AppWindow.Resize(new SizeInt32 { Width = width + frameWidth, Height = height + frameHeight });
#else
            window.AppWindow.ResizeClient(new SizeInt32 { Width = width, Height = height });
#endif

            if (hasWorkArea)
            {
                window.AppWindow.Move(new PointInt32
                {
                    X = workArea.Left + Math.Max(0, (workArea.Right - workArea.Left - width - frameWidth) / 2),
                    Y = workArea.Top + Math.Max(0, (workArea.Bottom - workArea.Top - height - frameHeight) / 2),
                });
            }
        }
        catch (Exception)
        {
            // Sizing is cosmetic; keep the platform default.
        }
    }

    /// <summary>Work area and DPI of the monitor the window starts on, rather than the primary one.</summary>
    private static bool TryGetMonitorLayout(Window window, ref uint dpi, ref NativeRect workArea)
    {
        PointInt32 position = window.AppWindow.Position;
        SizeInt32 size = window.AppWindow.Size;
        NativePoint center = new()
        {
            X = position.X + (size.Width / 2),
            Y = position.Y + (size.Height / 2),
        };

        nint monitor = MonitorFromPoint(center, MonitorDefaultToNearest);
        if (monitor == 0)
        {
            return false;
        }

        MonitorInfo info = new() { Size = (uint)Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfoW(monitor, ref info))
        {
            return false;
        }

        workArea = info.WorkArea;
        if (GetDpiForMonitor(monitor, MonitorDpiTypeEffective, out uint dpiX, out _) == 0 && dpiX > 0)
        {
            dpi = dpiX;
        }

        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public uint Size;
        public NativeRect Monitor;
        public NativeRect WorkArea;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForSystem();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AdjustWindowRectExForDpi(ref NativeRect rect, uint style, [MarshalAs(UnmanagedType.Bool)] bool hasMenu, uint extendedStyle, uint dpi);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfoW(uint action, uint parameter, ref NativeRect value, uint flags);

    [DllImport("user32.dll")]
    private static extern nint MonitorFromPoint(NativePoint point, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfoW(nint monitor, ref MonitorInfo info);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(nint monitor, int dpiType, out uint dpiX, out uint dpiY);
}
