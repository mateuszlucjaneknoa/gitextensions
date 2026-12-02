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
    }

    /// <summary>Gets or sets the commands the macOS native menu runs; the dispatcher leaves them to it on macOS.</summary>
    public IReadOnlySet<string> HandledByNativeMenu { get; set; } = new HashSet<string>(StringComparer.Ordinal);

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

                return binding.Execute();
            }
        }

        return false;
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (!e.Handled && Dispatch(e))
        {
            e.Handled = true;
        }
    }
}
