using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using AvaloniaApplication = Avalonia.Application;

namespace GitUI.Avalonia.Dialogs;

/// <summary>Finds the window that owns a dialog or message box: the one owner lookup of the front end.</summary>
internal static class DialogOwner
{
    /// <summary>
    ///  Returns the window for <paramref name="owner"/>: the window itself, the window of a control, or the open window
    ///  whose view model it is; otherwise <paramref name="fallback"/> (by default the active window, then the main window).
    /// </summary>
    /// <param name="owner">A window, a control, or the view model of an open window.</param>
    /// <param name="fallback">Returns the owner when <paramref name="owner"/> gives none.</param>
    /// <param name="openWindows">The open windows to search for a view model; <see langword="null"/> for the app's windows.</param>
    public static Window? Resolve(object? owner, Func<Window?>? fallback = null, IEnumerable<Window>? openWindows = null)
    {
        Window? window = owner switch
        {
            null => null,
            Window ownerWindow => ownerWindow,
            Control control => TopLevel.GetTopLevel(control) as Window,
            _ => (openWindows ?? OpenWindows()).FirstOrDefault(open => ReferenceEquals(open.DataContext, owner)),
        };

        return window ?? (fallback ?? FindActiveWindow)();
    }

    /// <summary>Returns the active window of the app, else its main window.</summary>
    public static Window? FindActiveWindow()
        => OpenWindows().FirstOrDefault(window => window.IsActive) ?? Desktop()?.MainWindow;

    /// <summary>Returns the open windows of the app.</summary>
    public static IEnumerable<Window> OpenWindows() => Desktop()?.Windows ?? [];

    private static IClassicDesktopStyleApplicationLifetime? Desktop()
        => AvaloniaApplication.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
}
