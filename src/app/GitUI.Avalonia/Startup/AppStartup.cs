using System.ComponentModel.Design;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Avalonia.Threading;
using GitCommands;
using GitCommands.Git;
using GitCommands.UserRepositoryHistory;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.UI;
using GitExtUtils;
using GitExtUtils.GitUI.Theming;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.CommandsDialogs.AboutBoxDialog;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Fonts;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Services;
using GitUI.Avalonia.Theming;
using GitUI.Avalonia.Translation;
using GitUI.CommandsDialogs;
using GitUI.CommandsDialogs.AboutBoxDialog;
using GitUI.CommandsDialogs.BrowseDialog;
using GitUI.Services;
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

    /// <summary>The app-menu item that opens the About box on macOS (§7.2). English: it has no translation key (D76).</summary>
    public const string MacOSAboutHeader = "About " + ApplicationName;

    /// <summary>The app-menu item that opens Settings on macOS (§7.2). English: it has no translation key (D76).</summary>
    public const string MacOSSettingsHeader = "Settings…";

    private static SynchronizationContext? _taskContextSynchronizationContext;

    private readonly AvaloniaApplication _application;
    private readonly DesktopEnvironment _environment;
    private readonly IDesktopSettings _desktopSettings;
    private readonly Func<IGitVersion> _getGitVersion;
    private readonly CommandLine _commandLine;
    private readonly string _appDirectory;
    private readonly Func<DesktopEnvironment, MessageBoxTexts, IMessageBoxService> _createMessageBoxes;
    private readonly UserEnvironmentInformation _environmentInformation;
    private ThemeLoadResult? _theme;
    private IMessageBoxService? _messageBoxes;
    private int _reportingUnhandledException;
    private bool _subscribed;

    /// <summary>Initializes a new instance of the <see cref="AppStartup"/> class.</summary>
    /// <param name="application">The Avalonia application whose resources receive the theme.</param>
    /// <param name="environment">The platform seam.</param>
    /// <param name="desktopSettings">The desktop preferences reader.</param>
    /// <param name="getGitVersion">Returns the version of the configured git.</param>
    /// <param name="commandLine">The command-line parser.</param>
    /// <param name="appDirectory">The folder of the app, where the <c>Themes</c> folder is.</param>
    /// <param name="createMessageBoxes">Creates the message boxes; <see langword="null"/> for <see cref="MessageBoxService"/>.</param>
    /// <param name="environmentInformation">The environment information of the build; <see langword="null"/> for an unknown build.</param>
    public AppStartup(
        AvaloniaApplication application,
        DesktopEnvironment environment,
        IDesktopSettings desktopSettings,
        Func<IGitVersion> getGitVersion,
        CommandLine commandLine,
        string appDirectory,
        Func<DesktopEnvironment, MessageBoxTexts, IMessageBoxService>? createMessageBoxes = null,
        UserEnvironmentInformation? environmentInformation = null)
    {
        _environmentInformation = environmentInformation ?? new UserEnvironmentInformation(sha: string.Empty, isDirty: false);
        _createMessageBoxes = createMessageBoxes ?? ((platform, texts) => new MessageBoxService(platform, texts, openWindows: OwnerCandidates));
        _application = application;
        _environment = environment;
        _desktopSettings = desktopSettings;
        _getGitVersion = getGitVersion;
        _commandLine = commandLine;
        _appDirectory = Path.TrimEndingDirectorySeparator(appDirectory);
    }

    /// <summary>Gets the message boxes of the app (available after <see cref="Start"/>), if they are the Avalonia ones.</summary>
    public MessageBoxService? MessageBoxes => _messageBoxes as MessageBoxService;

    /// <summary>Gets the main window's view model (available after <see cref="Start"/>).</summary>
    public FormBrowseViewModel? MainViewModel { get; private set; }

    /// <summary>Gets or sets the frame settings; <see langword="null"/> for the app's settings (<see cref="AppBrowseSettings"/>).</summary>
    public IBrowseSettings? BrowseSettings { get; init; }

    /// <summary>Gets or sets the stored window positions; <see langword="null"/> for <c>WindowPositions.xml</c> in the app's local data folder.</summary>
    public WindowPositionStore? WindowPositions { get; init; }

    /// <summary>Gets the dialogs of the app (available after <see cref="Start"/>).</summary>
    public DialogService? Dialogs { get; private set; }

    /// <summary>Gets the web-address launcher of the app.</summary>
    public IUrlLauncher UrlLauncher { get; init; } = new UrlLauncher();

    /// <summary>Gets the file manager (show in folder, open) of the app.</summary>
    public IFileManager FileManager { get; init; } = new FileManager();

    /// <summary>Gets the clipboard of the app.</summary>
    public IClipboardService Clipboard { get; init; } = new ClipboardService();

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

        // The task context captures the current SynchronizationContext: it must be Avalonia's, or switching back to the
        // UI thread (SwitchToMainThreadAsync) cannot work. A new UI dispatcher (a new app or test session) needs a new one.
        AvaloniaSynchronizationContext.InstallIfNeeded();
        SynchronizationContext? uiContext = SynchronizationContext.Current;
        if (!ThreadHelper.HasJoinableTaskContext
            || ThreadHelper.JoinableTaskContext.MainThread != Thread.CurrentThread
            || !ReferenceEquals(uiContext, _taskContextSynchronizationContext))
        {
            ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
            _taskContextSynchronizationContext = uiContext;
        }

        _application.Name = ApplicationName;
        if (_environment.IsMacOS)
        {
            // Our own app menu replaces Avalonia's default one with "About Avalonia"; macOS adds Hide, Hide Others,
            // Show All and Quit ⌘Q (D21, D47). GE-012 adds Settings.
            NativeMenuItem about = new(MacOSAboutHeader);
            about.Click += (_, _) => ShowAboutAsync().FileAndForget();
            NativeMenuItem settings = new(MacOSSettingsHeader) { Gesture = Hotkey.FormBrowseHotkeys.Get(FormBrowseCommand.OpenSettings).Resolve(_environment) };
            settings.Click += (_, _) => MainViewModel?.NotPortedCommand.Execute(MacOSSettingsHeader);
            NativeMenu.SetMenu(_application, new NativeMenu { Items = { about, new NativeMenuItemSeparator(), settings } });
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
        _messageBoxes = _createMessageBoxes(_environment, new MessageBoxTexts(translation));
        ViewLocalizer localizer = ViewLocalizer.ForApp(_environment);
        Dialogs = new DialogService(localizer, openWindows: OwnerCandidates)
            .Register<FormAboutViewModel>(() => new FormAbout(_environment))
            .Register<FormContributorsViewModel>(() => new FormContributors(_environment));

        ApplyTheme();
        ApplyDesktop();
        ThreadHelper.JoinableTaskFactory.RunAsync(LoadDesktopSettingsAsync).FileAndForget();

        Command = _commandLine.Parse(args);
        if (Command.Action == StartupAction.NotPorted)
        {
            return null;
        }

        FormBrowse window = new(_environment);
        FormBrowseViewModel viewModel = new(Dialogs, CreateAboutViewModel, _messageBoxes, BrowseSettings ?? new AppBrowseSettings(), OpenRepository(Command.WorkingDirectory), FileManager);
        FormBrowse.Localize(window, viewModel, localizer);
        window.DataContext = viewModel;
        window.RestorePosition(WindowPositions ?? new WindowPositionStore(Path.Join(AppSettings.LocalApplicationDataPath.Value!, WindowPositionStore.FileName)));
        viewModel.ExitRequested += (_, _) => window.Close();
        MainViewModel = viewModel;

        MainWindow = window;
        return window;
    }

    /// <summary>
    ///  Returns the repository to open at <paramref name="workingDirectory"/> with its window title (WinForms
    ///  <c>AppTitleGenerator</c>), or <see langword="null"/> for the Dashboard.
    /// </summary>
    internal static BrowseRepository? OpenRepository(string? workingDirectory)
    {
        if (string.IsNullOrWhiteSpace(workingDirectory))
        {
            return null;
        }

        try
        {
            if (!GitModule.IsValidGitWorkingDir(workingDirectory))
            {
                return null;
            }

            GitDirectoryResolver directoryResolver = new();
            using ServiceContainer services = new();
            services.AddService<IGitDirectoryResolver>(directoryResolver);
            GitCommands.ServiceContainerRegistry.RegisterServices(services);
            GitModule module = new(services.GetRequiredService<IGitExecutorProvider>(), workingDirectory);
            if (!module.IsValidGitWorkingDir())
            {
                return null;
            }

            string title = new AppTitleGenerator(new RepositoryDescriptionProvider(directoryResolver))
                .Generate(module.WorkingDir, isValidWorkingDir: true, module.GetSelectedBranch());
            return new BrowseRepository(module.WorkingDir, title);
        }
        catch (Exception exception)
        {
            // As WinForms: a folder git cannot read opens the Dashboard.
            Trace.WriteLine(exception);
            return null;
        }
    }

    /// <summary>
    ///  The owner candidates of every dialog and message box of the app: its open windows and always its main window,
    ///  whatever the lifetime lists (a view model passes itself as owner; sanity R1).
    /// </summary>
    internal IEnumerable<Window> OwnerCandidates()
        => MainWindow is { } main ? DialogOwner.OpenWindows().Append(main).Distinct() : DialogOwner.OpenWindows();

    /// <summary>Creates the view model of the About box with the app's services.</summary>
    public FormAboutViewModel CreateAboutViewModel()
    {
        IDialogService dialogs = Dialogs ?? throw new InvalidOperationException("Start first.");
        return new FormAboutViewModel(_environmentInformation, ContributorList.FromResources, UrlLauncher, Clipboard, dialogs);
    }

    /// <summary>Opens the About box, owned by the main window (the macOS app menu, D21).</summary>
    public Task ShowAboutAsync()
    {
        IDialogService dialogs = Dialogs ?? throw new InvalidOperationException("Start first.");
        return dialogs.ShowDialogAsync(CreateAboutViewModel(), MainWindow);
    }

    /// <summary>The checks that need a window to own their message boxes: theme errors and an unsupported git.</summary>
    public async Task OnMainWindowOpenedAsync()
    {
        IMessageBoxService messageBoxes = _messageBoxes ?? throw new InvalidOperationException("Start first.");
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
        IMessageBoxService messageBoxes = _messageBoxes ?? throw new InvalidOperationException("Start first.");
        return messageBoxes.ShowAsync(owner: null, NotPorted.Message(Command?.Command), ApplicationName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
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

        // One box at a time: while it is open, further errors are only traced (no wall of boxes, no loop at shutdown).
        if (Interlocked.Exchange(ref _reportingUnhandledException, 1) == 1)
        {
            return;
        }

        ReportUnhandledExceptionAsync(exception).Forget();
    }

    private async Task ReportUnhandledExceptionAsync(Exception exception)
    {
        try
        {
            if (_messageBoxes is { } messageBoxes)
            {
                await messageBoxes.ShowAsync(MainWindow, exception.ToString(), ApplicationName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        catch (Exception reportFailure)
        {
            // Never hand this back to TaskManager.UnhandledException: that is this handler.
            Trace.WriteLine(reportFailure);
        }
        finally
        {
            Volatile.Write(ref _reportingUnhandledException, 0);
        }
    }
}
