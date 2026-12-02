using System.Diagnostics;
using Avalonia.Controls;
using GitUI.Avalonia.Dialogs;
using GitUI.Services;

namespace GitUI.Avalonia.Services;

/// <summary>Opens web addresses through the platform launcher of the active window (the default browser).</summary>
public sealed class UrlLauncher : IUrlLauncher
{
    private readonly Func<TopLevel?> _findTopLevel;

    /// <summary>Initializes a new instance of the <see cref="UrlLauncher"/> class.</summary>
    /// <param name="findTopLevel">Returns the window whose launcher is used; <see langword="null"/> for the active window.</param>
    public UrlLauncher(Func<TopLevel?>? findTopLevel = null)
    {
        _findTopLevel = findTopLevel ?? DialogOwner.FindActiveWindow;
    }

    /// <inheritdoc/>
    public async Task OpenUrlAsync(string url)
    {
        try
        {
            if (_findTopLevel() is not { } topLevel || !await topLevel.Launcher.LaunchUriAsync(new Uri(url)))
            {
                Trace.WriteLine($"Could not open {url}.");
            }
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
        }
    }
}
