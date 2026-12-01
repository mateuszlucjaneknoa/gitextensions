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
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Startup;
using GitUI.AvaloniaTests.Helpers;
using GitUI.Startup;
using NSubstitute;

namespace GitUI.AvaloniaTests.Startup;

/// <summary>GE-006 AC2: the app starts, uses the configured language, and saves and reloads its settings.</summary>
[TestFixture]
public sealed class AppStartupTests
{
    private const string TranslationKey = "translation";
    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(10);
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

    private static MessageBoxWindow WaitForMessageBox(MessageBoxService service)
    {
        MessageBoxWindow? opened = null;
        service.Opened += (_, box) => opened = box;
        DateTime limit = DateTime.UtcNow + _waitLimit;
        while (opened is null && DateTime.UtcNow < limit)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(10);
        }

        return opened ?? throw new TimeoutException("No message box opened.");
    }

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
    [TestCase("German", "Git Extensions", "Datum")]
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
        opened = WaitForMessageBox(_startup.MessageBoxes!);

        _startup.MainWindow.Should().BeNull();
        lifetime.ShutdownMode.Should().Be(ShutdownMode.OnExplicitShutdown);
        opened.Owner.Should().BeNull();
        opened.WindowStartupLocation.Should().Be(WindowStartupLocation.CenterScreen);
        opened.Choose(MessageBoxResult.OK);
        DateTime limit = DateTime.UtcNow + _waitLimit;
        while (lifetime.ReceivedCalls().All(call => call.GetMethodInfo().Name != nameof(IClassicDesktopStyleApplicationLifetime.Shutdown)) && DateTime.UtcNow < limit)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(10);
        }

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
    public void An_unhandled_background_exception_should_be_shown()
    {
        Create().Run(Lifetime());

        ThreadHelper.FileAndForget(() => throw new InvalidOperationException("boom"));
        MessageBoxWindow box = WaitForMessageBox(_startup!.MessageBoxes!);

        box.GetLogicalDescendants().OfType<SelectableTextBlock>().Single().Text.Should().Contain("boom");
        box.Choose(MessageBoxResult.OK);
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
}
