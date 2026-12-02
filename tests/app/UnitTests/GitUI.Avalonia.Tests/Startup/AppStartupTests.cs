using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless.NUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using GitCommands;
using GitCommands.Settings;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.UI;
using GitExtUtils.GitUI;
using GitExtUtils.GitUI.Theming;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Startup;
using GitUI.AvaloniaTests.Helpers;
using GitUI.CommandsDialogs;
using GitUI.Startup;
using NSubstitute;

namespace GitUI.AvaloniaTests.Startup;

/// <summary>GE-006 AC2: the app starts, uses the configured language, and saves and reloads its settings.</summary>
[TestFixture]
public sealed class AppStartupTests
{
    private const string TranslationKey = "translation";
    private const int DispatcherPasses = 5;
    private static readonly DesktopEnvironment _linux = new(DesktopPlatform.Linux);

    private AppStartup? _startup;
    private string _originalTranslation = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _originalTranslation = AppSettings.Translation;
    }

    [TearDown]
    public void TearDown()
    {
        _startup?.MainWindow?.Close();
        _startup?.Dispose();
        _startup = null;
        AppSettings.Translation = _originalTranslation;
        AppSettings.SaveSettings();
        ResourceManager.TranslatedStrings.Reinitialize();
        AppThemes.Pin(ThemeId.DefaultLight);
    }

    private static IGitVersion GitVersion(bool isSupported)
    {
        IGitVersion version = Substitute.For<IGitVersion>();
        version.IsSupported.Returns(isSupported);
        version.ToString().Returns("2.1.0");
        return version;
    }

    private static IClassicDesktopStyleApplicationLifetime Lifetime(params string[] args)
    {
        IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();
        lifetime.Args.Returns(args);
        return lifetime;
    }

    private static MessageBoxWindow WaitForMessageBox(MessageBoxService service, Action trigger)
    {
        MessageBoxWindow? opened = null;
        service.Opened += (_, box) => opened = box;
        trigger();
        Pump();
        return opened ?? throw new InvalidOperationException("No message box opened.");
    }

    // Everything here runs on the UI thread; a fixed number of dispatcher passes is enough (no clock).
    private static void Pump()
    {
        for (int i = 0; i < DispatcherPasses; i++)
        {
            Dispatcher.UIThread.RunJobs();
        }
    }

    // TaskManager.UnhandledException, raised on the UI thread as TaskManager does for a failed fire-and-forget task.
    private static void Report(Exception exception)
        => ThreadHelper.JoinableTaskFactory.Run(() => ThreadHelper.CreateTaskManager().ReportExceptionOnMainThreadAsync(exception));

    private AppStartup CreateWith(IMessageBoxService messageBoxes)
        => _startup = new AppStartup(
            Application.Current!,
            _linux,
            new StaticDesktopSettings(DesktopPreferences.Default),
            () => GitVersion(true),
            new CommandLine(),
            AppContext.BaseDirectory,
            (_, _) => messageBoxes);

    private AppStartup Create(DesktopEnvironment? environment = null, bool gitSupported = true)
        => _startup = new AppStartup(
            Application.Current!,
            environment ?? _linux,
            new StaticDesktopSettings(DesktopPreferences.Default),
            () => GitVersion(gitSupported),
            new CommandLine(),
            AppContext.BaseDirectory);

    [AvaloniaTest]
    [TestCase("Spanish", "Git Extensiones", "Fecha")]
    [TestCase("Turkish", "Git Extensions (Uygulamaları)", "Tarih")]
    [TestCase("", "Git Extensions", "Date")]
    public void Run_should_open_the_main_window_in_the_configured_language(string translation, string title, string date)
    {
        AppSettings.Translation = translation;
        IClassicDesktopStyleApplicationLifetime lifetime = Lifetime();

        Create().Run(lifetime);

        _startup!.MainWindow.Should().NotBeNull();
        lifetime.MainWindow.Should().BeSameAs(_startup.MainWindow);
        lifetime.ShutdownMode.Should().Be(ShutdownMode.OnMainWindowClose);
        _startup.MainWindow!.Title.Should().Be(title);
        ResourceManager.TranslatedStrings.Date.Should().Be(date);
    }

    [AvaloniaTest]
    public void Exit_should_save_the_settings_so_a_fresh_load_reads_them()
    {
        IClassicDesktopStyleApplicationLifetime lifetime = Lifetime();
        Create().Run(lifetime);
        AppSettings.Translation = "German";

        lifetime.Exit += Raise.EventWith(lifetime, new ControlledApplicationLifetimeExitEventArgs(0));

        using GitExtSettingsCache reloaded = GitExtSettingsCache.Create(AppSettings.SettingsFilePath, useSharedCache: false);
        reloaded.TryGetValue(TranslationKey, out string? saved).Should().BeTrue();
        saved.Should().Be("German");
    }

    [AvaloniaTest]
    public void A_command_that_is_not_ported_should_be_reported_without_a_window_and_exit_with_minus_one()
    {
        IClassicDesktopStyleApplicationLifetime lifetime = Lifetime("commit");
        Create();
        MessageBoxWindow? opened = null;

        _startup!.Run(lifetime);
        opened = WaitForMessageBox(_startup.MessageBoxes!, () => { });

        _startup.MainWindow.Should().BeNull();
        lifetime.ShutdownMode.Should().Be(ShutdownMode.OnExplicitShutdown);
        opened.Owner.Should().BeNull();
        opened.WindowStartupLocation.Should().Be(WindowStartupLocation.CenterScreen);
        opened.Choose(MessageBoxResult.OK);
        Pump();

        lifetime.Received().Shutdown(-1);
    }

    [AvaloniaTest]
    public async Task An_unsupported_git_should_be_reported_once_the_main_window_is_open()
    {
        Create(gitSupported: false).Run(Lifetime());
        MessageBoxWindow? opened = null;
        Window? owner = null;
        _startup!.MessageBoxes!.Opened += (_, box) =>
        {
            opened = box;
            owner = box.Owner as Window;
            box.Choose(MessageBoxResult.OK);
        };
        _startup.MainWindow!.Show();

        await _startup.OnMainWindowOpenedAsync();

        opened.Should().NotBeNull();
        owner.Should().BeSameAs(_startup.MainWindow);
        opened.GetLogicalDescendants().OfType<SelectableTextBlock>().Single().Text.Should().Contain("2.1.0");
    }

    [AvaloniaTest]
    public void An_unhandled_exception_should_be_shown()
    {
        Create().Run(Lifetime());

        MessageBoxWindow box = WaitForMessageBox(_startup!.MessageBoxes!, () => Report(new InvalidOperationException("boom")));

        box.GetLogicalDescendants().OfType<SelectableTextBlock>().Single().Text.Should().Contain("boom");
        box.Choose(MessageBoxResult.OK);
    }

    [AvaloniaTest]
    public void Unhandled_exceptions_should_open_one_box_at_a_time_and_trace_the_rest()
    {
        IMessageBoxService boxes = Substitute.For<IMessageBoxService>();
        TaskCompletionSource<MessageBoxResult> open = new();
        boxes.ShowAsync(default, default!, default!, default, default, default, default).ReturnsForAnyArgs(open.Task);
        CreateWith(boxes).Run(Lifetime());

        Report(new InvalidOperationException("first"));
        Report(new InvalidOperationException("second"));
        Report(new InvalidOperationException("third"));
        Pump();

        boxes.ReceivedWithAnyArgs(1).ShowAsync(default, default!, default!, default, default, default, default);
        open.SetResult(MessageBoxResult.OK);
        Pump();
        Report(new InvalidOperationException("after the box closed"));
        Pump();
        boxes.ReceivedWithAnyArgs(2).ShowAsync(default, default!, default!, default, default, default, default);
    }

    [AvaloniaTest]
    public void A_message_box_that_fails_should_only_be_traced_and_not_report_itself_again()
    {
        IMessageBoxService boxes = Substitute.For<IMessageBoxService>();
        boxes.ShowAsync(default, default!, default!, default, default, default, default)
            .ReturnsForAnyArgs(_ => Task.FromException<MessageBoxResult>(new InvalidOperationException("the box failed")));
        CreateWith(boxes).Run(Lifetime());

        Report(new InvalidOperationException("boom"));
        Pump();

        // A failure that went back to TaskManager.UnhandledException would call ShowAsync again, and again.
        boxes.ReceivedWithAnyArgs(1).ShowAsync(default, default!, default!, default, default, default, default);
    }

    [AvaloniaTest]
    public async Task Start_should_let_background_work_switch_back_to_the_UI_thread()
    {
        Create().Run(Lifetime());

        bool onUIThread = await Task.Run(async () =>
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            return Dispatcher.UIThread.CheckAccess();
        });

        onUIThread.Should().BeTrue();
    }

    [AvaloniaTest]
    public void On_macOS_the_app_should_be_named_and_have_its_own_app_menu()
    {
        Application application = Application.Current!;
        try
        {
            Create(new DesktopEnvironment(DesktopPlatform.MacOS)).Run(Lifetime());

            application.Name.Should().Be("Git Extensions");
            NativeMenu.GetMenu(application).Should().NotBeNull();
        }
        finally
        {
            NativeMenu.SetMenu(application, null);
        }
    }

    [AvaloniaTest]
    public void On_macOS_the_app_menu_should_offer_About()
    {
        Application application = Application.Current!;
        try
        {
            Create(new DesktopEnvironment(DesktopPlatform.MacOS)).Run(Lifetime());

            NativeMenuItem about = NativeMenu.GetMenu(application)!.Items.OfType<NativeMenuItem>().First();
            about.Header.Should().Be("About Git Extensions");
            _startup!.MainWindow!.FindControl<Menu>("mainMenuStrip")!.IsVisible.Should().BeFalse();
        }
        finally
        {
            NativeMenu.SetMenu(application, null);
        }
    }

    [AvaloniaTest]
    public void Start_should_bind_the_main_window_to_its_view_model()
    {
        Create().Run(Lifetime());

        _startup!.MainWindow!.DataContext.Should().BeOfType<FormBrowseViewModel>();
        _startup.MainWindow.FindControl<Menu>("mainMenuStrip")!.IsVisible.Should().BeTrue();
    }

    [AvaloniaTest]
    public void ShowAbout_should_open_the_translated_About_box_owned_by_the_main_window()
    {
        AppSettings.Translation = "German";
        Create().Run(Lifetime());
        _startup!.MainWindow!.Show();
        Window? opened = null;
        _startup.Dialogs!.Opened += (_, window) => opened = window;

        _ = _startup.ShowAboutAsync();
        Pump();

        FormAbout about = opened.Should().BeOfType<FormAbout>().Subject;
        about.Owner.Should().BeSameAs(_startup.MainWindow);
        about.DataContext.Should().BeOfType<FormAboutViewModel>();
        about.FindControl<TextBlock>("label2")!.Text.Should().NotBe("Git Extensions is open source. Get involved!");
        about.Close();
    }

    [AvaloniaTest]
    public void Start_Exit_in_the_app_should_close_the_main_window()
    {
        // GE-012-D4: the app's own wiring (AppStartup: ExitRequested → close), not a test handler.
        Create().Run(Lifetime());
        FormBrowse window = _startup!.MainWindow!;
        window.Show();
        bool closed = false;
        window.Closed += (_, _) => closed = true;

        window.FindMenuItem("exitToolStripMenuItem")!.Command!.Execute(null);
        Pump();

        closed.Should().BeTrue();
    }

    [AvaloniaTest]
    public void Help_About_in_the_app_should_open_the_About_box_owned_by_the_main_window()
    {
        Create().Run(Lifetime());
        FormBrowse window = _startup!.MainWindow!;
        window.Show();
        Window? opened = null;
        _startup.Dialogs!.Opened += (_, dialog) => opened = dialog;

        window.FindMenuItem("aboutToolStripMenuItem")!.Command!.Execute(null);
        Pump();

        opened.Should().BeOfType<FormAbout>().Which.Owner.Should().BeSameAs(window);
        opened!.Close();
    }

    [AvaloniaTest]
    public void A_message_box_of_the_main_view_model_should_be_owned_by_the_main_window()
    {
        // Sanity R1: message boxes use the same owner candidates as dialogs (the main window always).
        Create().Run(Lifetime());
        _startup!.MainWindow!.Show();
        MessageBoxWindow? opened = null;
        _startup.MessageBoxes!.Opened += (_, box) => opened = box;

        _startup.MainViewModel!.NotPortedCommand.Execute("Commit...");
        Pump();

        opened.Should().NotBeNull();
        opened!.Owner.Should().BeSameAs(_startup.MainWindow);
        opened.Choose(MessageBoxResult.OK);
    }
}
