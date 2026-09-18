using Microsoft.UI.Xaml.Input;

namespace XamlMan.Input;

/// <summary>
/// Receives every key press in the window while the owner control is loaded. The handler is attached with
/// handledEventsToo to the topmost element of the visual tree, above the window content, which is also where key
/// events are raised when nothing is focused - so keys keep arriving even if focus is lost. Uno does lose it on
/// click: an unhandled left-button release that did not move focus since the press unfocuses the focused element
/// (InputManager.ProcessPointerUp), so a key handler on the page itself stops firing. The owner still takes focus
/// when loaded, activated or released, so that focus visuals and any focused control behave normally.
/// </summary>
internal sealed class RootKeyListener
{
    private readonly Control _owner;
    private readonly KeyEventHandler _keyDown;
    private readonly KeyEventHandler? _keyUp;
    private UIElement? _root;

    public RootKeyListener(Control owner, KeyEventHandler keyDown, KeyEventHandler? keyUp = null)
    {
        _owner = owner;
        _keyDown = keyDown;
        _keyUp = keyUp;
        owner.Loaded += OnLoaded;
        owner.Unloaded += OnUnloaded;
        owner.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler(OnPointerReleased), true);
    }

    public void EnsureFocus() => EnsureFocus(FocusState.Programmatic);

    private void EnsureFocus(FocusState state)
    {
        if (_owner.IsLoaded)
        {
            _owner.Focus(state);
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UIElement root = FindRoot();
        if (!ReferenceEquals(root, _root))
        {
            Detach();
            _root = root;
            root.AddHandler(UIElement.KeyDownEvent, _keyDown, true);
            if (_keyUp is not null)
            {
                root.AddHandler(UIElement.KeyUpEvent, _keyUp, true);
            }
        }

        EnsureFocus(FocusState.Programmatic);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        // Uno can raise a late Unloaded after the page is already loaded again.
        if (_owner.IsLoaded)
        {
            return;
        }

        Detach();
    }

    private void Detach()
    {
        if (_root is null)
        {
            return;
        }

        _root.RemoveHandler(UIElement.KeyDownEvent, _keyDown);
        if (_keyUp is not null)
        {
            _root.RemoveHandler(UIElement.KeyUpEvent, _keyUp);
        }

        _root = null;
    }

    /// <summary>The element above the window content: key events with no focused element are raised there.</summary>
    private UIElement FindRoot()
    {
        UIElement root = _owner.XamlRoot?.Content ?? _owner;
        while (VisualTreeHelper.GetParent(root) is UIElement parent)
        {
            root = parent;
        }

        return root;
    }

    // Taken on release: Uno resets its unfocus-on-release check after the press has bubbled, so focusing on press
    // cannot prevent it. Refocusing here only helps when focus was already lost; the root handler covers the rest.
    private void OnPointerReleased(object sender, PointerRoutedEventArgs e) => EnsureFocus(FocusState.Programmatic);
}
