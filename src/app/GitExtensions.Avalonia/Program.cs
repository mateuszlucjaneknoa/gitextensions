using Avalonia;
using GitCommands;
using GitUI.AskPass;
using GitUI.Avalonia.AskPass;

namespace GitExtensions.Avalonia;

/// <summary>Entry point of the Avalonia front end.</summary>
internal static class Program
{
    /// <summary>Starts the app; the arguments are those of <c>GitExtensions/Program</c> (for example <c>browse [path]</c>).</summary>
    [STAThread]
    public static int Main(string[] args)
    {
        // Started by ssh or git as their askpass program: show only the prompt (GE-016).
        int? askPassExitCode = AskPassEntryPoint.TryRun(args, Environment.GetEnvironmentVariable, builder => builder.UsePlatformDetect());
        if (askPassExitCode is int exitCode)
        {
            return exitCode;
        }

        // ssh and git ask for passphrases and passwords through this app's own prompt.
        EnvironmentConfiguration.AskPassProgram = AskPassProgramResolver.Resolve(
            AppContext.BaseDirectory,
            Environment.ProcessPath,
            File.Exists,
            OperatingSystem.IsWindows());
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    /// <summary>Builds the app; also used by the designer.</summary>
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect(); // No bundled font: the platform UI font is used (D20, D50).
}
