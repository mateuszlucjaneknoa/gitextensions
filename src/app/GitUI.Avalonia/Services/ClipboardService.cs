using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using GitUI.Avalonia.Dialogs;
using GitUI.Services;

namespace GitUI.Avalonia.Services;

/// <summary>The clipboard of the active window.</summary>
public sealed class ClipboardService : IClipboardService
{
    private readonly Func<TopLevel?> _findTopLevel;

    /// <summary>Initializes a new instance of the <see cref="ClipboardService"/> class.</summary>
    /// <param name="findTopLevel">Returns the window whose clipboard is used; <see langword="null"/> for the active window.</param>
    public ClipboardService(Func<TopLevel?>? findTopLevel = null)
    {
        _findTopLevel = findTopLevel ?? DialogOwner.FindActiveWindow;
    }

    /// <inheritdoc/>
    public async Task SetTextAsync(string text)
    {
        try
        {
            if (_findTopLevel()?.Clipboard is { } clipboard)
            {
                await clipboard.SetTextAsync(text);
            }
            else
            {
                Trace.WriteLine("No clipboard available.");
            }
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
        }
    }
}
