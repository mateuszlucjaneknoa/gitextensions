using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using GitCommands.Git;
using GitUI;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Startup;
using GitUI.Startup;

namespace GitExtensions.Avalonia;

/// <summary>The Avalonia application: hands the desktop lifetime to <see cref="AppStartup"/>.</summary>
public sealed class App : Application
{
    private AppStartup? _startup;

    /// <inheritdoc/>
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc/>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            DesktopEnvironment environment = DesktopEnvironment.Current;
            _startup = new AppStartup(
                this,
                environment,
                DesktopSettingsFactory.Create(environment),
                () => GitVersion.Current,
                new CommandLine(),
                AppContext.BaseDirectory,
                environmentInformation: new UserEnvironmentInformation(ThisAssembly.Git.Sha, ThisAssembly.Git.IsDirty));
            desktop.Exit += (_, _) => _startup.Dispose();
            _startup.Run(desktop);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
