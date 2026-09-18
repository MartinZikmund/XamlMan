#if HAS_UNO
using Windows.UI.ViewManagement;
#endif

namespace XamlMan.Views;

/// <summary>Keeps a panel's content inside the visible bounds (clear of status bars, notches and navigation bars) on mobile.</summary>
internal static class SafeAreaHelper
{
    public static void Apply(Grid panel)
    {
#if HAS_UNO
        if (!OperatingSystem.IsAndroid() && !OperatingSystem.IsIOS())
        {
            return;
        }

        try
        {
            ApplicationView view = ApplicationView.GetForCurrentView();
            void Update()
            {
                if (panel.XamlRoot is not { } root)
                {
                    return;
                }

                Windows.Foundation.Rect visible = view.VisibleBounds;
                Windows.Foundation.Size size = root.Size;
                if (visible.Width <= 0 || visible.Height <= 0 || size.Width <= 0 || size.Height <= 0)
                {
                    return;
                }

                panel.Padding = new Thickness(
                    Math.Max(0, visible.Left),
                    Math.Max(0, visible.Top),
                    Math.Max(0, size.Width - visible.Right),
                    Math.Max(0, size.Height - visible.Bottom));
            }

            view.VisibleBoundsChanged += (_, _) => Update();
            if (panel.XamlRoot is { } xamlRoot)
            {
                xamlRoot.Changed += (_, _) => Update();
            }

            Update();
        }
        catch (Exception)
        {
            // Visible bounds are unavailable; keep the full window.
        }
#endif
    }
}
