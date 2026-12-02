using System.Diagnostics;

namespace GitUI.AskPass;

/// <summary>
///  Finds the program ssh and git can run as the app's askpass. They run it with the prompt as its only argument,
///  so it must be the app's own executable, never the <c>dotnet</c> host that a <c>dotnet app.dll</c> start runs in.
/// </summary>
public static class AskPassProgramResolver
{
    /// <summary>The file name of the app's executable, without the Windows extension.</summary>
    public const string AppHostName = "GitExtensions.Avalonia";

    private const string WindowsExecutableExtension = ".exe";
    private const string DotnetHostName = "dotnet";

    /// <summary>
    ///  Returns the askpass program: the app's executable in <paramref name="baseDirectory"/> if it exists; otherwise
    ///  <paramref name="processPath"/> unless it is the <c>dotnet</c> host; otherwise <see langword="null"/>, which leaves
    ///  the askpass variables as the user set them.
    /// </summary>
    /// <param name="baseDirectory">The folder of the app (<see cref="AppContext.BaseDirectory"/>).</param>
    /// <param name="processPath">The executable of the process (<see cref="Environment.ProcessPath"/>).</param>
    /// <param name="fileExists">Tells whether a file exists.</param>
    /// <param name="isWindows">Whether the app runs on Windows.</param>
    public static string? Resolve(string? baseDirectory, string? processPath, Func<string, bool> fileExists, bool isWindows)
    {
        ArgumentNullException.ThrowIfNull(fileExists);
        string extension = isWindows ? WindowsExecutableExtension : string.Empty;
        if (!string.IsNullOrEmpty(baseDirectory))
        {
            string appHost = Path.Join(baseDirectory, AppHostName + extension);
            if (fileExists(appHost))
            {
                return appHost;
            }
        }

        if (!string.IsNullOrEmpty(processPath)
            && !string.Equals(Path.GetFileName(processPath), DotnetHostName + extension, isWindows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
        {
            return processPath;
        }

        Trace.WriteLine($"No askpass program: no {AppHostName}{extension} in '{baseDirectory}' and the process is '{processPath}'. ssh and git keep the user's own askpass.");
        return null;
    }
}
