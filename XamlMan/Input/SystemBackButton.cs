using Windows.UI.Core;

namespace XamlMan.Input;

/// <summary>System back requests (e.g. the Android back button) on Uno targets; WinAppSDK has no such source.</summary>
internal static class SystemBackButton
{
    public static void Subscribe(EventHandler<BackRequestedEventArgs> handler)
    {
#if HAS_UNO
        try
        {
            SystemNavigationManager.GetForCurrentView().BackRequested += handler;
        }
        catch (Exception)
        {
            // Not available on this target.
        }
#endif
    }

    public static void Unsubscribe(EventHandler<BackRequestedEventArgs> handler)
    {
#if HAS_UNO
        try
        {
            SystemNavigationManager.GetForCurrentView().BackRequested -= handler;
        }
        catch (Exception)
        {
            // Not available on this target.
        }
#endif
    }
}
