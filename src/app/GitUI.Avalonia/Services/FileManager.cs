using System.Diagnostics;
using GitCommands;
using GitCommands.Settings;
using GitUI.Avalonia.Platform;
using GitUI.Services;

namespace GitUI.Avalonia.Services;

/// <summary>
///  The single entry point for showing and opening files. Linux asks the file manager over D-Bus to select the file
///  and falls back to <c>xdg-open</c> of the folder only when the service is missing; everything else goes through
///  <see cref="OsShellUtil"/> for the platform.
/// </summary>
public sealed class FileManager : IFileManager
{
    /// <summary>How long to wait for the file manager to answer; a cold start can be slow, so a timeout counts as success.</summary>
    public static readonly TimeSpan ShowItemsTimeout = TimeSpan.FromSeconds(30);

    private readonly DesktopPlatform _platform;
    private readonly IFileManagerBus _bus;
    private readonly TimeSpan _timeout;
    private readonly Func<DesktopPlatform, string, Task<bool>> _reveal;
    private readonly Func<DesktopPlatform, string, Task<bool>> _openFolder;
    private readonly Func<DesktopPlatform, string, Task<bool>> _open;

    /// <summary>Initializes a new instance of the <see cref="FileManager"/> class.</summary>
    /// <param name="platform">The OS; <see langword="null"/> for the current one.</param>
    /// <param name="bus">The D-Bus file manager (Linux); <see langword="null"/> for the real one.</param>
    /// <param name="timeout">The wait for the bus reply; <see langword="null"/> for <see cref="ShowItemsTimeout"/>.</param>
    /// <param name="reveal">The process fallback for showing a file; <see langword="null"/> for <see cref="OsShellUtil"/>.</param>
    /// <param name="openFolder">The process call for opening a folder; <see langword="null"/> for <see cref="OsShellUtil"/>.</param>
    /// <param name="open">The process call for opening a file; <see langword="null"/> for <see cref="OsShellUtil"/>.</param>
    public FileManager(
        DesktopPlatform? platform = null,
        IFileManagerBus? bus = null,
        TimeSpan? timeout = null,
        Func<DesktopPlatform, string, Task<bool>>? reveal = null,
        Func<DesktopPlatform, string, Task<bool>>? openFolder = null,
        Func<DesktopPlatform, string, Task<bool>>? open = null)
    {
        _platform = platform ?? DesktopEnvironment.Current.Platform;
        _bus = bus ?? new DBusFileManagerBus();
        _timeout = timeout ?? ShowItemsTimeout;
        _reveal = reveal ?? OsShellUtil.SelectPathInFileExplorerAsync;
        _openFolder = openFolder ?? OsShellUtil.OpenFolderAsync;
        _open = open ?? OsShellUtil.OpenAsync;
    }

    /// <inheritdoc/>
    public async Task<bool> ShowInFolderAsync(string path)
    {
        if (_platform != DesktopPlatform.Linux)
        {
            return await _reveal(_platform, path).ConfigureAwait(false);
        }

        try
        {
            using CancellationTokenSource timeout = new(_timeout);
            await _bus.ShowItemsAsync([new Uri(Path.GetFullPath(path)).AbsoluteUri], timeout.Token).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException)
        {
            // The call was sent; the file manager is probably still starting. A second window would be worse.
            Trace.WriteLine("The file manager did not answer ShowItems in time.");
            return true;
        }
        catch (FileManagerServiceMissingException exception)
        {
            Trace.WriteLine(exception.Message);
            return await _reveal(_platform, path).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            return false;
        }
    }

    /// <inheritdoc/>
    public Task<bool> OpenFolderAsync(string folderPath) => _openFolder(_platform, folderPath);

    /// <inheritdoc/>
    public Task<bool> OpenAsync(string filePath) => _open(_platform, filePath);
}
