using Avalonia;

namespace GitExtensions.Avalonia;

/// <summary>Entry point of the Avalonia front end.</summary>
internal static class Program
{
    /// <summary>Starts the app; the arguments are those of <c>GitExtensions/Program</c> (for example <c>browse [path]</c>).</summary>
    [STAThread]
    public static int Main(string[] args)
        => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    /// <summary>Builds the app; also used by the designer.</summary>
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect(); // No bundled font: the platform UI font is used (D20, D50).
}
