using System.Diagnostics;
using GitCommands.Settings;
using GitExtensions.Extensibility;

namespace GitCommands;

/// <summary>
///  Provides helper methods for interacting with the OS shell (opening files, URLs, and File Explorer).
/// </summary>
public static class OsShellUtil
{
    private static IExecutable CreateExecutable(string command)
        => TestAccessor.MockExecutable ?? new Executable(command);

    /// <summary>How long to wait for <c>xdg-open</c>/<c>open</c> to report a failure before assuming it succeeded.</summary>
    internal static readonly TimeSpan OpenerWaitTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    ///  Open a file with its associated default application on this OS.
    /// </summary>
    /// <param name="filePath">Pathname of the file to open.</param>
    /// <returns><see langword="true"/> if the file was handed to the OS; failures are traced, never thrown.</returns>
    public static bool Open(string filePath)
        => Open(SettingsDirectory.Current, filePath);

    /// <inheritdoc cref="Open(string)"/>
    /// <param name="platform">The OS to open the file on.</param>
    /// <param name="filePath">Pathname of the file to open.</param>
    internal static bool Open(DesktopPlatform platform, string filePath)
    {
        if (platform != DesktopPlatform.Windows)
        {
            return RunBlocking(OpenAsync(platform, filePath));
        }

        try
        {
            _ = CreateExecutable(filePath).Start(useShellExecute: true, throwOnErrorExit: false);
            return true;
        }
        catch (Exception)
        {
            return OpenAs(platform, filePath);
        }
    }

    /// <summary>Opens a file with its associated application, without blocking the caller.</summary>
    /// <param name="platform">The OS to open the file on.</param>
    /// <param name="filePath">Pathname of the file to open.</param>
    /// <returns><see langword="true"/> unless the OS reported that it could not open the file.</returns>
    public static Task<bool> OpenAsync(DesktopPlatform platform, string filePath)
        => platform == DesktopPlatform.Windows
            ? Task.Run(() => Open(platform, filePath))
            : RunAsync(OpenCommand(platform, filePath), StartProcess, OpenerWaitTimeout);

    /// <summary>
    ///  Let the user chose an application to open a file. Windows only: elsewhere nothing is started.
    /// </summary>
    /// <param name="filePath">Pathname of the file to open.</param>
    /// <returns><see langword="false"/> if not on Windows or the start failed.</returns>
    public static bool OpenAs(string filePath)
        => OpenAs(SettingsDirectory.Current, filePath);

    /// <inheritdoc cref="OpenAs(string)"/>
    /// <param name="platform">The OS.</param>
    /// <param name="filePath">Pathname of the file to open.</param>
    internal static bool OpenAs(DesktopPlatform platform, string filePath)
    {
        if (platform != DesktopPlatform.Windows)
        {
            return false;
        }

        try
        {
            // filePath must not be quoted
            _ = CreateExecutable("rundll32.exe").Start("shell32.dll,OpenAs_RunDLL " + filePath, redirectOutput: true, outputEncoding: System.Text.Encoding.UTF8);
            return true;
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            return false;
        }
    }

    /// <summary>
    ///  Selects the specified file in the file manager of this OS.
    /// </summary>
    /// <param name="filePath">The full path of the file to select.</param>
    public static void SelectPathInFileExplorer(string filePath)
        => _ = SelectPathInFileExplorer(SettingsDirectory.Current, filePath);

    /// <inheritdoc cref="SelectPathInFileExplorer(string)"/>
    /// <param name="platform">The OS.</param>
    /// <param name="filePath">The full path of the file to select.</param>
    internal static bool SelectPathInFileExplorer(DesktopPlatform platform, string filePath)
        => RunBlocking(SelectPathInFileExplorerAsync(platform, filePath));

    /// <summary>Shows a file in the file manager (Windows <c>explorer /select,</c>, macOS <c>open -R</c>, Linux <c>xdg-open</c> of its folder).</summary>
    /// <param name="platform">The OS.</param>
    /// <param name="filePath">The full path of the file to select.</param>
    public static Task<bool> SelectPathInFileExplorerAsync(DesktopPlatform platform, string filePath)
        => RunCommandAsync(RevealCommand(platform, filePath));

    /// <summary>Opens a folder in the file manager of this OS.</summary>
    /// <param name="platform">The OS.</param>
    /// <param name="folderPath">The folder to open.</param>
    internal static bool OpenFolder(DesktopPlatform platform, string folderPath)
        => RunBlocking(OpenFolderAsync(platform, folderPath));

    /// <inheritdoc cref="OpenFolder"/>
    public static Task<bool> OpenFolderAsync(DesktopPlatform platform, string folderPath)
        => RunCommandAsync(OpenFolderCommand(platform, folderPath));

    /// <summary>
    ///  Opens Windows File Explorer with the specified arguments. Windows only: elsewhere a quoted
    ///  <paramref name="arguments"/> is taken as a folder to open and raw arguments are ignored.
    /// </summary>
    /// <param name="arguments">The arguments to pass to explorer.exe.</param>
    /// <param name="quote">Whether to quote the <paramref name="arguments"/>.</param>
    public static void OpenWithFileExplorer(string arguments, bool quote = true)
        => OpenWithFileExplorer(SettingsDirectory.Current, arguments, quote);

    /// <inheritdoc cref="OpenWithFileExplorer(string, bool)"/>
    /// <param name="platform">The OS.</param>
    /// <param name="arguments">The arguments to pass to explorer.exe.</param>
    /// <param name="quote">Whether to quote the <paramref name="arguments"/>.</param>
    internal static void OpenWithFileExplorer(DesktopPlatform platform, string arguments, bool quote = true)
    {
        if (platform != DesktopPlatform.Windows)
        {
            if (quote)
            {
                _ = OpenFolder(platform, arguments);
            }

            return;
        }

        _ = CreateExecutable("explorer.exe").Start(quote ? arguments.Quote() : arguments);
    }

    /// <summary>The program and arguments that open something on an OS.</summary>
    /// <param name="FileName">The program.</param>
    /// <param name="Arguments">The arguments, one per entry (not used on Windows).</param>
    /// <param name="ChecksExitCode">Whether a non-zero exit code means failure (not for Explorer, which returns 1 on success).</param>
    /// <param name="RawArguments">The Windows command line, when <see cref="FileName"/> is <c>explorer.exe</c>.</param>
    internal sealed record ShellCommand(string FileName, IReadOnlyList<string> Arguments, bool ChecksExitCode, string? RawArguments = null);

    /// <summary>The command that shows <paramref name="path"/> selected in the file manager.</summary>
    internal static ShellCommand RevealCommand(DesktopPlatform platform, string path)
        => platform switch
        {
            DesktopPlatform.Windows => new("explorer.exe", [], ChecksExitCode: false, $"/select, {path.Quote()}"),
            DesktopPlatform.MacOS => new("open", ["-R", Path.GetFullPath(path)], ChecksExitCode: true),
            _ => new("xdg-open", [Path.GetDirectoryName(Path.GetFullPath(path)) ?? Path.GetFullPath(path)], ChecksExitCode: true),
        };

    /// <summary>The command that opens a folder in the file manager.</summary>
    internal static ShellCommand OpenFolderCommand(DesktopPlatform platform, string path)
        => platform switch
        {
            DesktopPlatform.Windows => new("explorer.exe", [], ChecksExitCode: false, path.Quote()),
            DesktopPlatform.MacOS => new("open", [Path.GetFullPath(path)], ChecksExitCode: true),
            _ => new("xdg-open", [Path.GetFullPath(path)], ChecksExitCode: true),
        };

    /// <summary>The command that opens a file with its application; Windows uses shell execute instead, so it has none.</summary>
    internal static ShellCommand OpenCommand(DesktopPlatform platform, string path)
        => platform switch
        {
            DesktopPlatform.MacOS => new("open", [Path.GetFullPath(path)], ChecksExitCode: true),
            DesktopPlatform.Linux => new("xdg-open", [Path.GetFullPath(path)], ChecksExitCode: true),
            _ => throw new ArgumentOutOfRangeException(nameof(platform), platform, "Windows opens files by shell execute."),
        };

    /// <summary>A started opener process.</summary>
    internal interface IShellProcess : IDisposable
    {
        /// <summary>Gets the exit code once the process has exited.</summary>
        int ExitCode { get; }

        /// <summary>Completes when the process exits or <paramref name="cancellationToken"/> is cancelled.</summary>
        Task WaitForExitAsync(CancellationToken cancellationToken);
    }

    /// <summary>Starts <paramref name="command"/> without any cancellation: the opener must outlive the wait.</summary>
    internal delegate IShellProcess StartShellProcess(ShellCommand command);

    /// <summary>
    ///  Runs an <c>xdg-open</c>/<c>open</c>/Explorer command. Waits at most <paramref name="timeout"/>: a non-zero exit
    ///  (when <see cref="ShellCommand.ChecksExitCode"/>) or an exception is a failure; still running counts as success
    ///  (some back ends wait for the application) and the process is left alone, never killed.
    /// </summary>
    internal static async Task<bool> RunAsync(ShellCommand command, StartShellProcess start, TimeSpan timeout)
    {
        try
        {
            using IShellProcess process = start(command);
            if (!command.ChecksExitCode)
            {
                return true;
            }

            using CancellationTokenSource timeoutSource = new(timeout);
            try
            {
                await process.WaitForExitAsync(timeoutSource.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return true;
            }

            if (process.ExitCode != 0)
            {
                Trace.WriteLine($"{command.FileName} failed with exit code {process.ExitCode}.");
                return false;
            }

            return true;
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            return false;
        }
    }

    private static Task<bool> RunCommandAsync(ShellCommand command)
    {
        if (command.FileName != "explorer.exe")
        {
            return RunAsync(command, StartProcess, OpenerWaitTimeout);
        }

        // Explorer goes through the executable seam; it returns exit code 1 on success, so nothing is checked.
        try
        {
            _ = CreateExecutable(command.FileName).Start(command.RawArguments ?? string.Empty);
            return Task.FromResult(true);
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            return Task.FromResult(false);
        }
    }

    private static bool RunBlocking(Task<bool> task)
    {
        // Synchronous API for the WinForms callers; the opener wait is bounded by OpenerWaitTimeout.
#pragma warning disable VSTHRD002, VSTHRD003 // Avoid synchronous waits and foreign tasks
        return task.GetAwaiter().GetResult();
#pragma warning restore VSTHRD002, VSTHRD003
    }

    private static IShellProcess StartProcess(ShellCommand command)
    {
        ProcessStartInfo startInfo = new(command.FileName)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (string argument in command.Arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return new ShellProcess(Process.Start(startInfo) ?? throw new InvalidOperationException($"Could not start {command.FileName}."));
    }

    private sealed class ShellProcess(Process process) : IShellProcess
    {
        public int ExitCode => process.ExitCode;

        public Task WaitForExitAsync(CancellationToken cancellationToken) => process.WaitForExitAsync(cancellationToken);

        // Disposing the Process object releases the handle; it does not stop the child.
        public void Dispose() => process.Dispose();
    }

    /// <summary>
    ///  Opens the specified URL in the user's default web browser.
    /// </summary>
    /// <param name="url">The URL to open, or <see langword="null"/> to do nothing.</param>
    public static void OpenUrlInDefaultBrowser(string? url)
    {
        if (!string.IsNullOrWhiteSpace(url))
        {
            _ = CreateExecutable(url).Start(useShellExecute: true, throwOnErrorExit: false);
        }
    }

    internal struct TestAccessor
    {
        public static IExecutable? MockExecutable { get; set; }
    }
}
