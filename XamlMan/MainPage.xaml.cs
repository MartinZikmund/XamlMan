using Microsoft.UI.Xaml.Input;
using Windows.System;
using XamlMan.Core;
using XamlMan.Gameplay;
using XamlMan.Input;
using XamlMan.Services;
using XamlMan.Views;

namespace XamlMan;

/// <summary>Hosts the game: forwards keyboard, swipe and tap input to the session and pauses when the app is hidden.</summary>
public sealed partial class MainPage : Page
{
    /// <summary>A tap that lands within this long after the window was activated only restores focus.</summary>
    private const long ActivationTapGraceMilliseconds = 300;

    /// <summary>Tile rows 0-2 of the screen: a touch there pauses, which is the only pause gesture on mobile.</summary>
    private const double HudHeight = 24;

    private readonly GameSession _session;
    private readonly RootKeyListener _keyListener;
    private readonly SwipeGestureTracker _swipe = new();
    private readonly HashSet<VirtualKey> _pressedKeys = new();
    private bool _isInitialized;
    private bool _isWindowActive = true;
    private long _activatedMilliseconds;
    private bool _canTapResume;
    private bool _isHudTap;
    private bool _isBackSubscribed;

    public MainPage()
    {
        InitializeComponent();
        _session = new GameSession(Board, new HighScoreStore());
        _keyListener = new RootKeyListener(this, OnRootKeyDown, OnRootKeyUp);

        RootGrid.AddHandler(PointerPressedEvent, new PointerEventHandler(OnPointerPressed), true);
        RootGrid.AddHandler(PointerMovedEvent, new PointerEventHandler(OnPointerMoved), true);
        RootGrid.AddHandler(PointerReleasedEvent, new PointerEventHandler(OnPointerReleased), true);
        RootGrid.AddHandler(PointerCanceledEvent, new PointerEventHandler(OnPointerCanceled), true);
        RootGrid.AddHandler(PointerCaptureLostEvent, new PointerEventHandler(OnPointerCanceled), true);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_isInitialized)
        {
            _isInitialized = true;
            SafeAreaHelper.Apply(RootGrid);
            ObserveAppLifetime();
        }

        _pressedKeys.Clear();
        _session.CanPauseChanged += OnCanPauseChanged;
        UpdateBackSubscription();
        _session.Start();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        // Uno can raise a late Unloaded after the page is already loaded again.
        if (!IsLoaded)
        {
            _session.CanPauseChanged -= OnCanPauseChanged;
            UpdateBackSubscription();
            _session.Stop();
        }
    }

    private void OnCanPauseChanged(object? sender, EventArgs e) => UpdateBackSubscription();

    /// <summary>
    /// Back is only subscribed while it pauses a running game: on Android 16+ Uno consumes every Back while anything
    /// is subscribed, which would stop Back from leaving the app on the title screen or from a paused game.
    /// </summary>
    private void UpdateBackSubscription()
    {
        bool subscribe = IsLoaded && _session.CanPause;
        if (subscribe == _isBackSubscribed)
        {
            return;
        }

        _isBackSubscribed = subscribe;
        if (subscribe)
        {
            SystemBackButton.Subscribe(OnBackRequested);
        }
        else
        {
            SystemBackButton.Unsubscribe(OnBackRequested);
        }
    }

    /// <summary>Android back (button or edge swipe) pauses instead of leaving a game in progress.</summary>
    private void OnBackRequested(object? sender, Windows.UI.Core.BackRequestedEventArgs e)
    {
        if (_session.CanPause)
        {
            e.Handled = true;
            _session.Pause();
            UpdateBackSubscription();
        }
    }

    /// <summary>Pauses (and saves the high score) when the window is deactivated, hidden, closed or suspended.</summary>
    private void ObserveAppLifetime()
    {
        // The page is cached for the app's lifetime, so these subscriptions are never removed.
        if (App.MainWindow is { } window)
        {
            window.Activated += (_, args) =>
            {
#if HAS_UNO
                bool deactivated = args.WindowActivationState == Windows.UI.Core.CoreWindowActivationState.Deactivated;
#else
                bool deactivated = args.WindowActivationState == WindowActivationState.Deactivated;
#endif
                _isWindowActive = !deactivated;
                if (deactivated)
                {
                    _pressedKeys.Clear();
                    _session.Pause();
                }
                else
                {
                    _activatedMilliseconds = Environment.TickCount64;
                    _keyListener.EnsureFocus();
                }
            };
            window.VisibilityChanged += (_, args) =>
            {
                if (!args.Visible)
                {
                    _session.Pause();
                }
            };
            window.Closed += (_, _) => _session.SaveHighScore();
        }

#if HAS_UNO
        Application.Current.Suspending += (_, _) => _session.Pause();
        Application.Current.EnteredBackground += (_, _) => _session.Pause();
#endif
    }

    private void OnRootKeyDown(object sender, KeyRoutedEventArgs e)
    {
        // Auto-repeat must not restart the game or flicker the pause (KeyStatus.WasKeyDown is not available everywhere).
        bool isRepeat = !_pressedKeys.Add(e.Key);
        switch (e.Key)
        {
            case VirtualKey.Up or VirtualKey.W or VirtualKey.GamepadDPadUp or VirtualKey.GamepadLeftThumbstickUp:
                _session.Steer(Direction.Up);
                break;
            case VirtualKey.Left or VirtualKey.A or VirtualKey.GamepadDPadLeft or VirtualKey.GamepadLeftThumbstickLeft:
                _session.Steer(Direction.Left);
                break;
            case VirtualKey.Down or VirtualKey.S or VirtualKey.GamepadDPadDown or VirtualKey.GamepadLeftThumbstickDown:
                _session.Steer(Direction.Down);
                break;
            case VirtualKey.Right or VirtualKey.D or VirtualKey.GamepadDPadRight or VirtualKey.GamepadLeftThumbstickRight:
                _session.Steer(Direction.Right);
                break;
            case VirtualKey.Enter or VirtualKey.Space or VirtualKey.GamepadA:
                if (!isRepeat)
                {
                    _session.StartOrResume();
                }

                break;
            case VirtualKey.P or VirtualKey.Escape or VirtualKey.GamepadMenu:
                if (!_session.IsGameInProgress)
                {
                    return;
                }

                if (!isRepeat)
                {
                    _session.TogglePause();
                }

                break;
            case VirtualKey.G when _session.IsTitleVisible:
                Frame?.Navigate(typeof(SpriteGalleryPage));
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void OnRootKeyUp(object sender, KeyRoutedEventArgs e) => _pressedKeys.Remove(e.Key);

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        Microsoft.UI.Input.PointerPoint point = e.GetCurrentPoint(RootGrid);
        if (e.Pointer.PointerDeviceType == Microsoft.UI.Input.PointerDeviceType.Mouse && !point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (!_swipe.Begin(e.Pointer.PointerId, point.Position.X, point.Position.Y))
        {
            return;
        }

        // The click that brings the window back to the front must not resume the game it auto-paused.
        _canTapResume = _isWindowActive && Environment.TickCount64 - _activatedMilliseconds > ActivationTapGraceMilliseconds;
        _isHudTap = e.Pointer.PointerDeviceType == Microsoft.UI.Input.PointerDeviceType.Touch
            && e.GetCurrentPoint(Board.Screen).Position.Y < HudHeight;
        RootGrid.CapturePointer(e.Pointer);
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_swipe.IsTracking)
        {
            return;
        }

        Windows.Foundation.Point position = e.GetCurrentPoint(RootGrid).Position;
        Direction direction = _swipe.Move(e.Pointer.PointerId, position.X, position.Y);
        if (direction != Direction.None)
        {
            _session.Steer(direction);
        }
    }

    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_swipe.End(e.Pointer.PointerId))
        {
            if (_isHudTap)
            {
                _session.TogglePause();
            }
            else if (_canTapResume || _session.CanStart)
            {
                _session.StartOrResume();
            }
        }

        RootGrid.ReleasePointerCapture(e.Pointer);
    }

    private void OnPointerCanceled(object sender, PointerRoutedEventArgs e) => _swipe.Cancel(e.Pointer.PointerId);
}
