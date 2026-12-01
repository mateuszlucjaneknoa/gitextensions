using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Avalonia.Threading;
using GitCommands;
using GitCommands.Git;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.Translations.Xliff;
using GitExtensions.Extensibility.UI;
using GitExtUtils.GitUI.Theming;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Fonts;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Theming;
using GitUI.Avalonia.Translation;
using GitUI.Startup;
using GitUI.Theming;
using Microsoft.VisualStudio.Threading;
using AvaloniaApplication = Avalonia.Application;

namespace GitUI.Avalonia.Startup;

/// <summary>
///  The startup sequence of the Avalonia app, after <c>GitExtensions/Program.RunApplication</c> without its
///  WinForms-only steps: UI-thread task context, unhandled-exception reporting, settings, language, theme and
///  desktop preferences, the command line, the main window; the git-version check once the window is open;
///  settings saved when the application exits.
/// </summary>
public sealed class AppStartup : IDisposable
{
    /// <summary>The application name shown by the platform (macOS app menu, D21).</summary>
    public const string ApplicationName = "Git Extensions";

    private const string NotPortedFormat = "The command \"{0}\" is not available in the Avalonia version of Git Extensions yet.";

    private readonly AvaloniaApplication _application;
    private readonly DesktopEnvironment _environment;
    private readonly IDesktopSettings _desktopSettings;
    private readonly Func<IGitVersion> _getGitVersion;
    private readonly CommandLine _commandLine;
    private readonly string _appDirectory;
    private ThemeLoadResult? _theme;
    private bool _subscribed;

    /// <summary>Initializes a new instance of the <see cref="AppStartup"/> class.</summary>
    /// <param name="application">The Avalonia application whose resources receive the theme.</param>
    /// <param name="environment">The platform seam.</param>
    /// <param name="desktopSettings">The desktop preferences reader.</param>
    /// <param name="getGitVersion">Returns the version of the configured git.</param>
    /// <param name="commandLine">The command-line parser.</param>
    /// <param name="appDirectory">The folder of the app, where the <c>Themes</c> folder is.</param>
    public AppStartup(AvaloniaApplication application, DesktopEnvironment environment, IDesktopSettings desktopSettings, Func<IGitVersion> getGitVersion, CommandLine commandLine, string appDirectory)
    {
        _application = application;
        _environment = environment;
        _desktopSettings = desktopSettings;
        _getGitVersion = getGitVersion;
        _commandLine = commandLine;
        _appDirectory = Path.TrimEndingDirectorySeparator(appDirectory);
    }

    /// <summary>Gets the message boxes of the app (available after <see cref="Start"/>).</summary>
    public MessageBoxService? MessageBoxes { get; private set; }

    /// <summary>Gets the parsed command line (available after <see cref="Start"/>).</summary>
    public StartupCommand? Command { get; private set; }

    /// <summary>Gets the main window, if <see cref="Start"/> opened one.</summary>
    public FormBrowse? MainWindow { get; private set; }

    /// <summary>Gets the loaded theme settings.</summary>
    public ThemeSettings? ThemeSettings => _theme?.Settings;

    /// <summary>
    ///  Runs the app in a desktop lifetime: <see cref="Start"/>, the main window, the checks once it is open, and the
    ///  settings saved on exit (which also covers ⌘Q on macOS, C2).
    /// </summary>
    public void Run(IClassicDesktopStyleApplicationLifetime desktop)
    {
        ArgumentNullException.ThrowIfNull(desktop);
        desktop.Exit += (_, _) => AppSettings.SaveSettings();

        FormBrowse? window = Start(desktop.Args ?? []);
        if (window is null)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            ThreadHelper.JoinableTaskFactory.RunAsync(async () =>
            {
                await ReportNotPortedAsync();
                desktop.Shutdown(-1);
            }).FileAndForget();
            return;
        }

        // Closing the main window quits, on macOS too (D51).
        desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
        desktop.MainWindow = window;
        window.Opened += (_, _) => ThreadHelper.JoinableTaskFactory.RunAsync(OnMainWindowOpenedAsync).FileAndForget();
    }

    /// <summary>Runs the startup steps up to the main window; returns <see langword="null"/> for a command that is not ported.</summary>
    public FormBrowse? Start(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        if (!ThreadHelper.HasJoinableTaskContext)
        {
            ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
        }

        _application.Name = ApplicationName;
        if (_environment.IsMacOS)
        {
            // Our own (empty for now) app menu replaces Avalonia's default one with "About Avalonia"; macOS adds
            // Hide, Hide Others, Show All and Quit ⌘Q. GE-007 adds About and GE-012 Settings (D21, D47).
            NativeMenu.SetMenu(_application, new NativeMenu());
        }

        if (!_subscribed)
        {
            _subscribed = true;
            TaskManager.UnhandledException += OnUnhandledException;
            _desktopSettings.Changed += OnDesktopSettingsChanged;
            if (_application.PlatformSettings is { } platformSettings)
            {
                platformSettings.ColorValuesChanged += OnPlatformColorValuesChanged;
            }
        }

        AppSettings.LoadSettings();
        string? translation = AppSettings.CurrentTranslation;
        ResourceManager.TranslatedStrings.Reinitialize();
        MessageBoxes = new MessageBoxService(_environment, new MessageBoxTexts(translation));

        ApplyTheme();
        ApplyDesktop();
        ThreadHelper.JoinableTaskFactory.RunAsync(LoadDesktopSettingsAsync).FileAndForget();

        Command = _commandLine.Parse(args);
        if (Command.Action == StartupAction.NotPorted)
        {
            return null;
        }

        FormBrowse window = new();
        AvaloniaTranslatableItemAdapter adapter = AvaloniaTranslatableItemAdapter.For(_environment.ShowsAccessKeys);
        foreach (TranslationFile file in Translator.GetTranslation(translation).Values)
        {
            ViewTranslator.Translate(window, viewModel: null, file, adapter);
        }

        MainWindow = window;
        return window;
    }

    /// <summary>The checks that need a window to own their message boxes: theme errors and an unsupported git.</summary>
    public async Task OnMainWindowOpenedAsync()
    {
        IMessageBoxService messageBoxes = MessageBoxes ?? throw new InvalidOperationException("Start first.");
        if (_theme?.Error is { } themeError)
        {
            await messageBoxes.ShowAsync(MainWindow, themeError, ApplicationName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        IGitVersion version = await Task.Run(_getGitVersion);
        if (!version.IsSupported)
        {
            string text = new GitVersionWarning(AppSettings.CurrentTranslation).Format(version.ToString() ?? string.Empty, GitVersion.LastRecommendedVersion.ToString());
            await messageBoxes.ShowAsync(MainWindow, text, ApplicationName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>Tells the user that the command line asks for something not ported yet.</summary>
    public Task ReportNotPortedAsync()
    {
        IMessageBoxService messageBoxes = MessageBoxes ?? throw new InvalidOperationException("Start first.");
        return messageBoxes.ShowAsync(owner: null, string.Format(NotPortedFormat, Command?.Command), ApplicationName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_subscribed)
        {
            TaskManager.UnhandledException -= OnUnhandledException;
            _desktopSettings.Changed -= OnDesktopSettingsChanged;
            if (_application.PlatformSettings is { } platformSettings)
            {
                platformSettings.ColorValuesChanged -= OnPlatformColorValuesChanged;
            }
        }

        _desktopSettings.Dispose();
    }

    private bool HighContrast
        => _desktopSettings.Current.HighContrast
            || _application.PlatformSettings?.GetColorValues().ContrastPreference == ColorContrastPreference.High;

    private bool SystemPrefersDark
        => _application.PlatformSettings?.GetColorValues().ThemeVariant == PlatformThemeVariant.Dark;

    private void ApplyTheme()
    {
        ThemeRepository repository = new(
            new ThemePersistence(new ThemeLoader(new ThemeCssUrlResolver(new ThemePathProvider(_appDirectory)), new ThemeFileReader())),
            new ThemePathProvider(_appDirectory));
        _theme = ThemeSelection.Load(repository, AppSettings.ThemeId, AppSettings.ThemeVariations, SystemPrefersDark);
        _application.RequestedThemeVariant = AppResources.ApplyTheme(_application.Resources, _theme.Settings, HighContrast);
    }

    private void ApplyDesktop()
    {
        PlatformFontSet fonts = PlatformFonts.Resolve(
            _environment,
            _desktopSettings.Current,
            AppSettings.Font,
            AppSettings.CommitFont,
            AppSettings.MonospaceFont,
            AppSettings.FixedWidthFont);
        AppResources.ApplyDesktop(_application.Resources, fonts, _desktopSettings.Current);
    }

    private async Task LoadDesktopSettingsAsync()
    {
        await _desktopSettings.LoadAsync(CancellationToken.None);
    }

    private void OnDesktopSettingsChanged(object? sender, EventArgs e)
    {
        Dispatcher.UIThread.Post(() =>
        {
            ApplyTheme();
            ApplyDesktop();
        });
    }

    private void OnPlatformColorValuesChanged(object? sender, PlatformColorValues e)
    {
        // Follow-system themes and the macOS/Windows contrast preference.
        Dispatcher.UIThread.Post(ApplyTheme);
    }

    private void OnUnhandledException(object? sender, UnhandledExceptionEventArgs e)
    {
        Exception exception = e.ExceptionObject as Exception ?? new InvalidOperationException(e.ExceptionObject?.ToString());
        Trace.WriteLine(exception);
        MessageBoxes?.ShowAsync(MainWindow, exception.ToString(), ApplicationName, MessageBoxButtons.OK, MessageBoxIcon.Error)
            .FileAndForget();
    }
}
