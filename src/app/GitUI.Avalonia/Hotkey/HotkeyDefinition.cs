using Avalonia.Input;
using GitUI.Avalonia.Platform;

namespace GitUI.Avalonia.Hotkey;

/// <summary>
///  The default gesture of one hotkey command per platform (architecture §5, design §7.1). <see cref="Default"/> is
///  the WinForms default, used on Linux and Windows; on macOS, Ctrl becomes ⌘ unless <see cref="MacOS"/> names the
///  platform's own gesture (D46, the ⌃Tab family). Saved custom hotkeys are not read (D29, D68).
/// </summary>
/// <param name="Command">The command: a <c>FormBrowseCommand</c>, <c>RevisionGridCommand</c> or <c>FormBrowseMenuShortcut</c> (WinForms names).</param>
/// <param name="Default">The WinForms default gesture; <see langword="null"/> for none.</param>
/// <param name="MacOS">The macOS gesture when it is not the ⌘ form of <paramref name="Default"/>.</param>
public sealed record HotkeyDefinition(Enum Command, KeyGesture? Default, KeyGesture? MacOS = null)
{
    /// <summary>Returns the gesture on <paramref name="environment"/>, or <see langword="null"/> for none.</summary>
    public KeyGesture? Resolve(DesktopEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        if (!environment.IsMacOS || Default is null)
        {
            return environment.IsMacOS ? MacOS : Default;
        }

        return MacOS ?? (Default.KeyModifiers.HasFlag(KeyModifiers.Control)
            ? new KeyGesture(Default.Key, (Default.KeyModifiers & ~KeyModifiers.Control) | KeyModifiers.Meta)
            : Default);
    }

    /// <summary>Parses a gesture written as Avalonia writes it (<c>Ctrl+Shift+N</c>).</summary>
    public static KeyGesture Gesture(string text) => KeyGesture.Parse(text);
}
