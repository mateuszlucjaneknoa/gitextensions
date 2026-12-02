namespace GitUI.CommandsDialogs.BrowseDialog;

/// <summary>The repository the main window opened with: its working folder and the window title for it.</summary>
/// <param name="WorkingDirectory">The repository's working folder.</param>
/// <param name="WindowTitle">The window title (WinForms <c>AppTitleGenerator</c>: folder, branch and app name).</param>
public sealed record BrowseRepository(string WorkingDirectory, string WindowTitle);
