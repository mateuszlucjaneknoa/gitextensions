using System.Text;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using GitUI.Avalonia.Platform;

namespace GitUI.Avalonia.Hotkey;

/// <summary>
///  Shortcut text in the platform's notation (§7.1): "Ctrl+Shift+P" on Linux, "⇧⌘P" on macOS (modifier order ⌃⌥⇧⌘),
///  and the WinForms tooltip suffix: the text, a no-break space, the shortcut in parentheses.
/// </summary>
public static class GestureText
{
    /// <summary>The separator WinForms puts before a tooltip's shortcut (<c>DisplayWithSuffixUpdater</c>).</summary>
    public const char SuffixSeparator = '\u00A0';

    // The shortcut text of the menu item template (Simple theme).
    private const string InputGesturePart = "PART_InputGestureText";

    private static readonly Dictionary<Key, string> _keyNames = new()
    {
        [Key.OemPeriod] = ".",
        [Key.OemComma] = ",",
        [Key.OemBackslash] = "\\",
        [Key.OemOpenBrackets] = "[",
        [Key.OemCloseBrackets] = "]",
        [Key.OemPlus] = "+",
        [Key.OemMinus] = "-",
    };

    private static readonly Dictionary<Key, string> _macOSKeyNames = new()
    {
        [Key.Up] = "↑",
        [Key.Down] = "↓",
        [Key.Left] = "←",
        [Key.Right] = "→",
        [Key.Enter] = "↩",
        [Key.Tab] = "⇥",
        [Key.Back] = "⌫",
        [Key.Delete] = "⌦",
        [Key.Escape] = "⎋",
    };

    private static bool _menusInstalled;

    /// <summary>
    ///  Makes every in-window menu item (menu bar, drop-downs, context menus) show its shortcut in the platform notation
    ///  ("Ctrl+Down", not Avalonia's "Ctrl+Down Arrow", GE-012-UX10). The template binds the gesture text, so the text is
    ///  set as a local value once the template is applied, and again when the gesture changes.
    /// </summary>
    public static void InstallForMenus(DesktopEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        if (_menusInstalled)
        {
            return;
        }

        _menusInstalled = true;
        TemplatedControl.TemplateAppliedEvent.AddClassHandler<MenuItem>((item, e) =>
        {
            if (e.NameScope.Find<TextBlock>(InputGesturePart) is { } text)
            {
                Apply(item, text);
                item.PropertyChanged += (_, change) =>
                {
                    if (change.Property == MenuItem.InputGestureProperty)
                    {
                        Apply(item, text);
                    }
                };
            }
        });

        void Apply(MenuItem item, TextBlock text) => text.Text = item.InputGesture is { } gesture ? Format(gesture, environment) : null;
    }

    /// <summary>Returns <paramref name="gesture"/> in the notation of <paramref name="environment"/>.</summary>
    public static string Format(KeyGesture gesture, DesktopEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(gesture);
        ArgumentNullException.ThrowIfNull(environment);
        StringBuilder text = new();
        KeyModifiers modifiers = gesture.KeyModifiers;
        if (environment.IsMacOS)
        {
            Append(KeyModifiers.Control, "⌃", string.Empty);
            Append(KeyModifiers.Alt, "⌥", string.Empty);
            Append(KeyModifiers.Shift, "⇧", string.Empty);
            Append(KeyModifiers.Meta, "⌘", string.Empty);
            return text.Append(_macOSKeyNames.TryGetValue(gesture.Key, out string? glyph) ? glyph : KeyName(gesture.Key)).ToString();
        }

        Append(KeyModifiers.Control, "Ctrl", "+");
        Append(KeyModifiers.Shift, "Shift", "+");
        Append(KeyModifiers.Alt, "Alt", "+");
        Append(KeyModifiers.Meta, "Super", "+");
        return text.Append(KeyName(gesture.Key)).ToString();

        void Append(KeyModifiers modifier, string name, string separator)
        {
            if (modifiers.HasFlag(modifier))
            {
                text.Append(name).Append(separator);
            }
        }
    }

    /// <summary>Returns <paramref name="text"/> with the shortcut suffix, or <paramref name="text"/> without a gesture.</summary>
    public static string WithShortcut(string text, KeyGesture? gesture, DesktopEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(text);
        int suffix = text.LastIndexOf(SuffixSeparator);
        string plain = suffix < 0 ? text : text[..suffix];
        return gesture is null ? plain : $"{plain}{SuffixSeparator}({Format(gesture, environment)})";
    }

    private static string KeyName(Key key)
        => key switch
        {
            >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
            _ when _keyNames.TryGetValue(key, out string? name) => name,
            _ => key.ToString(),
        };
}
