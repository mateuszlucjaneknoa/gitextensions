using Avalonia.Controls;
using Avalonia.Input;
using GitUI.Avalonia.Platform;

namespace GitUI.Avalonia.Hotkey;

/// <summary>
///  The text-edit guard (design §7.1, D56, accessibility NR1): while a text editor has focus, the platform's
///  text-editing keys belong to it and never start a hotkey command. It runs before every hotkey.
/// </summary>
public static class TextEditKeys
{
    /// <summary>Returns whether <paramref name="element"/> edits text (a text box, including an editable combo box's).</summary>
    public static bool IsTextEditor(object? element) => element is TextBox;

    /// <summary>Returns whether <paramref name="key"/> with <paramref name="modifiers"/> edits text on <paramref name="environment"/>.</summary>
    public static bool IsTextEditKey(Key key, KeyModifiers modifiers, DesktopEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        KeyModifiers withoutShift = modifiers & ~KeyModifiers.Shift;
        if (withoutShift == KeyModifiers.None)
        {
            // Typing, and moving or deleting without a modifier.
            return IsCharacter(key) || IsNavigationOrDeletion(key) || key is Key.Space or Key.Insert;
        }

        return environment.IsMacOS ? IsMacOSEditKey(key, withoutShift) : IsLinuxEditKey(key, withoutShift);
    }

    // WinForms GitExtensionsControl.IsTextEditKey (Ctrl+A/C/V/X/Y/Z, Ctrl+Backspace/Delete/Home/End/←/→) plus Ctrl+↑/↓ (§7.1).
    private static bool IsLinuxEditKey(Key key, KeyModifiers withoutShift)
        => withoutShift == KeyModifiers.Control
            && (key is Key.A or Key.C or Key.V or Key.X or Key.Y or Key.Z || IsNavigationOrDeletion(key));

    // macOS: ⌘+letter, ⌘ and ⌥ arrows, ⌘⌫ and ⌥⌫ (D56, checklist F3).
    private static bool IsMacOSEditKey(Key key, KeyModifiers withoutShift)
        => (withoutShift == KeyModifiers.Meta && (key is >= Key.A and <= Key.Z || IsNavigationOrDeletion(key)))
            || (withoutShift == KeyModifiers.Alt && IsNavigationOrDeletion(key));

    private static bool IsNavigationOrDeletion(Key key)
        => key is Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End or Key.Back or Key.Delete;

    private static bool IsCharacter(Key key)
        => key is >= Key.A and <= Key.Z
            or >= Key.D0 and <= Key.D9
            or >= Key.NumPad0 and <= Key.NumPad9
            or >= Key.OemSemicolon and <= Key.Oem102;
}
