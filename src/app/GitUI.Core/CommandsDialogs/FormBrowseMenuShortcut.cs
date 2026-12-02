namespace GitUI.CommandsDialogs;

/// <summary>The fixed shortcuts of main-window menu items (WinForms Designer <c>ShortcutKeys</c>), which are not hotkey commands.</summary>
public enum FormBrowseMenuShortcut
{
    /// <summary>Start → Exit (Ctrl+Q; on macOS the app menu's Quit instead).</summary>
    Exit,

    /// <summary>Repository → File Explorer (Ctrl+Shift+O).</summary>
    FileExplorer,

    /// <summary>Tools → Git command log (F12).</summary>
    GitCommandLog,

    /// <summary>The Refresh key (F5), named by the Refresh button's tooltip.</summary>
    Refresh,
}
