using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using GitUI.Avalonia.Platform;

namespace GitUI.Avalonia.Hotkey;

/// <summary>
///  Runs the hotkeys of one window (architecture §5, D56). On a key nobody handled: the text-edit guard first (a text
///  editor keeps its editing keys), then the hotkeys of the focused control and its ancestors, the window last. Menu
///  items only display gestures, so this is the one path a hotkey runs through, except on macOS for the commands the
///  native menu bar runs itself (sanity S5).
/// </summary>
public sealed class HotkeyDispatcher
{
    /// <summary>Defines the attached hotkeys of a control.</summary>
    public static readonly AttachedProperty<HotkeySet?> HotkeysProperty =
        AvaloniaProperty.RegisterAttached<HotkeyDispatcher, Control, HotkeySet?>("Hotkeys");

    private readonly TopLevel _root;
    private readonly DesktopEnvironment _environment;

    /// <summary>Initializes a new instance of the <see cref="HotkeyDispatcher"/> class and starts listening on <paramref name="root"/>.</summary>
    public HotkeyDispatcher(TopLevel root, DesktopEnvironment environment)
    {
        _root = root;
        _environment = environment;

        // Bubbling and not for handled events: a control that used the key (a text box's Ctrl+A) wins.
        root.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Bubble);

        // The focus navigation takes Tab with any modifier before the bubbling phase reaches the window, so the hotkeys on
        // Tab (Ctrl+Tab / Ctrl+Shift+Tab, next and previous tab) run while tunnelling (GE-012-D17).
        root.AddHandler(InputElement.KeyDownEvent, OnTabKeyDown, RoutingStrategies.Tunnel);
    }

    /// <summary>Gets or sets the commands the macOS native menu runs; the dispatcher leaves them to it on macOS.</summary>
    public IReadOnlySet<Enum> HandledByNativeMenu { get; set; } = new HashSet<Enum>();

    /// <summary>
    ///  Gets or sets which keys on Tab the dispatcher leaves to another handler of the window (the menu/toolbar cycle's
    ///  Ctrl+Tab), whatever order the tunnelling handlers run in.
    /// </summary>
    public Func<KeyEventArgs, bool>? LeavesTabKey { get; set; }

    /// <summary>Raised when a hotkey ran, with its command.</summary>
    public event EventHandler<Enum>? Dispatched;

    /// <summary>Gets the hotkeys of <paramref name="control"/>.</summary>
    public static HotkeySet? GetHotkeys(Control control) => control.GetValue(HotkeysProperty);

    /// <summary>Sets the hotkeys of <paramref name="control"/>.</summary>
    public static void SetHotkeys(Control control, HotkeySet? value) => control.SetValue(HotkeysProperty, value);

    /// <summary>Runs the hotkey of <paramref name="e"/>, if any; returns whether one ran.</summary>
    public bool Dispatch(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        object? focused = _root.FocusManager?.GetFocusedElement();
        if (TextEditKeys.IsTextEditor(focused) && TextEditKeys.IsTextEditKey(e.Key, e.KeyModifiers, _environment))
        {
            return false;
        }

        for (Visual? owner = focused as Visual ?? _root; owner is not null; owner = owner.GetVisualParent())
        {
            if (owner is Control control && GetHotkeys(control)?.Find(e) is { } binding)
            {
                if (_environment.IsMacOS && HandledByNativeMenu.Contains(binding.Command))
                {
                    return false;
                }

                bool handled = binding.Execute();
                if (handled)
                {
                    Dispatched?.Invoke(this, binding.Command);
                }

                return handled;
            }
        }

        return false;
    }

    private void OnTabKeyDown(object? sender, KeyEventArgs e)
    {
        if (!e.Handled && e.Key == Key.Tab && e.KeyModifiers != KeyModifiers.None && LeavesTabKey?.Invoke(e) != true && Dispatch(e))
        {
            e.Handled = true;
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (!e.Handled && Dispatch(e))
        {
            e.Handled = true;
        }
    }
}
