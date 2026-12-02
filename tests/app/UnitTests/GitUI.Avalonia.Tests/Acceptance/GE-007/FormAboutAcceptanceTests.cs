using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GitCommands;
using GitCommands.Settings;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.Translations.Xliff;
using GitExtUtils.GitUI.Theming;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.CommandsDialogs.AboutBoxDialog;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Services;
using GitUI.Avalonia.Startup;
using GitUI.Avalonia.Theming;
using GitUI.Avalonia.Translation;
using GitUI.AvaloniaTests.Helpers;
using GitUI.CommandsDialogs;
using GitUI.CommandsDialogs.AboutBoxDialog;
using GitUI.CommandsDialogs.BrowseDialog;
using GitUI.Services;
using GitUI.Startup;
using NSubstitute;
using Point = Avalonia.Point;
using Size = Avalonia.Size;

namespace GitUI.AvaloniaTests.Acceptance.GE007;

/// <summary>
///  GE-007 (FormAbout pattern proof), tester's acceptance tests: the README layout (AC1), the strings in English and a
///  second language through the dialog service (AC2), and open, links, keyboard, copy and close (AC3).
/// </summary>
[TestFixture]
public sealed class FormAboutAcceptanceTests
{
    private const string Sha = "0123456789abcdef0123456789abcdef01234567";
    private const string SecondLanguage = "Spanish";
    private const int DispatcherPasses = 5;
    private static readonly DesktopEnvironment _linux = new(DesktopPlatform.Linux);
    private static readonly DesktopEnvironment _macOS = new(DesktopPlatform.MacOS);

    private readonly List<Window> _opened = [];
    private IUrlLauncher _urlLauncher = null!;
    private IClipboardService _clipboard = null!;
    private AppStartup? _startup;
    private string _originalTranslation = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _urlLauncher = Substitute.For<IUrlLauncher>();
        _clipboard = Substitute.For<IClipboardService>();
        _originalTranslation = AppSettings.Translation;
    }

    [TearDown]
    public void TearDown()
    {
        foreach (Window window in Enumerable.Reverse(_opened))
        {
            window.Close();
        }

        _opened.Clear();
        _startup?.MainWindow?.Close();
        _startup?.Dispose();
        _startup = null;
        AppSettings.Translation = _originalTranslation;
        AppSettings.SaveSettings();
        ResourceManager.TranslatedStrings.Reinitialize();
        Translator.GetTranslation(null);
        AppThemes.Pin(ThemeId.DefaultLight);
    }

    private static void Pump()
    {
        for (int i = 0; i < DispatcherPasses; i++)
        {
            Dispatcher.UIThread.RunJobs();
        }
    }

    private DialogService CreateDialogs(DesktopEnvironment environment, string? translation = null)
    {
        DialogService dialogs = new DialogService(new ViewLocalizer(environment, () => translation), findOwner: () => null, openWindows: () => _opened)
            .Register<FormAboutViewModel>(() => new FormAbout(environment))
            .Register<FormContributorsViewModel>(() => new FormContributors(environment));
        dialogs.Opened += (_, window) => _opened.Add(window);
        return dialogs;
    }

    private static UserEnvironmentInformation EnvironmentInformation() => new(Sha, isDirty: false, () => "99.0.0");

    private FormAbout OpenAbout(DesktopEnvironment? environment = null, string? translation = null, IClipboardService? clipboard = null)
    {
        DialogService dialogs = CreateDialogs(environment ?? _linux, translation);
        FormAboutViewModel viewModel = new(EnvironmentInformation(), ContributorList.FromResources, _urlLauncher, clipboard ?? _clipboard, dialogs, count => count - 1);
        _ = dialogs.ShowDialogAsync(viewModel);
        Pump();
        return _opened.OfType<FormAbout>().Last();
    }

    private static T Named<T>(Window window, string name)
        where T : Control
        => window.FindControl<T>(name) ?? throw new InvalidOperationException($"No {name}.");

    private static Button CopyButton(FormAbout about)
        => Named<EnvironmentInfo>(about, "environmentInfo").GetVisualDescendants().OfType<Button>().Single();

    private static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPressQwerty(key, modifiers);
        Pump();
        if (window.IsVisible)
        {
            window.KeyReleaseQwerty(key, modifiers);
            Pump();
        }
    }

    private static Rect BoundsIn(Window window, Control control)
    {
        Point topLeft = control.TranslatePoint(default, window) ?? throw new InvalidOperationException($"{control.Name} is not in the window.");
        return new Rect(topLeft, control.Bounds.Size);
    }

    // AC1 (README "What GE-007 compares"): the left column (logo 128 × 128 with a 12 px margin, note at most 133 wide,
    // Donate badge 145 × 32) and the window at least the Designer ClientSize 601 × 318.
    [AvaloniaTest]
    public void AC1_LeftColumn_HasTheDesignerSizes()
    {
        FormAbout about = OpenAbout();

        Image logo = Named<Image>(about, "logoPictureBox");
        logo.Bounds.Size.Should().Be(new Size(128, 128));
        logo.Margin.Should().Be(new Thickness(12));
        Named<TextBlock>(about, "label2").Bounds.Width.Should().BeLessThanOrEqualTo(133);
        Named<HyperlinkButton>(about, "pictureDonate").Bounds.Size.Should().Be(new Size(145, 32));
        about.ClientSize.Width.Should().BeGreaterThanOrEqualTo(601);
        about.ClientSize.Height.Should().BeGreaterThanOrEqualTo(318);
    }

    // AC1: the right table (padding 12, 24, 12, 12; bold title centred and larger than the bold description, which is
    // centred too; the 25 × 26 Copy button; the grey disclaimer below everything).
    [AvaloniaTest]
    public void AC1_RightTable_HasTheDesignerPaddingFontsAndOrder()
    {
        AppThemes.Pin(ThemeId.DefaultLight);
        FormAbout about = OpenAbout();
        Grid table = Named<Grid>(about, "tableLayoutPanel1");
        HyperlinkButton title = Named<HyperlinkButton>(about, "_NO_TRANSLATE_labelProductName");
        TextBlock description = Named<TextBlock>(about, "_NO_TRANSLATE_labelProductDescription");
        TextBlock disclaimer = Named<TextBlock>(about, "label1");

        table.Margin.Should().Be(new Thickness(12, 24, 12, 12));
        title.FontWeight.Should().Be(FontWeight.Bold);
        description.FontWeight.Should().Be(FontWeight.Bold);
        title.FontSize.Should().BeGreaterThan(description.FontSize);
        Rect tableBounds = BoundsIn(about, table);
        BoundsIn(about, title).Center.X.Should().BeApproximately(tableBounds.Center.X, 1);
        BoundsIn(about, description).Center.X.Should().BeApproximately(tableBounds.Center.X, 1);
        CopyButton(about).Bounds.Size.Should().Be(new Size(25, 26));
        ISolidColorBrush grayText = (ISolidColorBrush)Application.Current!.Resources[AppResources.SysColorPrefix + "GrayText"]!;
        disclaimer.Foreground.Should().BeAssignableTo<ISolidColorBrush>().Which.Color.Should().Be(grayText.Color);

        // Vertical order of the Designer rows: title, description, copyright, thanks, icons, environment, disclaimer.
        string[] rows = ["_NO_TRANSLATE_labelProductName", "_NO_TRANSLATE_labelProductDescription", "_NO_TRANSLATE_labelCopyright", "_NO_TRANSLATE_ThanksTo", "linkLabelIcons", "environmentInfo", "label1"];
        rows.Select(name => BoundsIn(about, Named<Control>(about, name)).Top).Should().BeInAscendingOrder();
    }

    // AC2: every FormAbout text with a translation in a second language shows that translation, when the About box
    // is opened by the dialog service (the only path to a dialog, porting guide §4).
    [AvaloniaTest]
    public void AC2_SecondLanguage_EveryTranslatedTextIsShown()
    {
        FormAbout about = OpenAbout(translation: SecondLanguage);

        string Expected(string id) => TranslationIds.Value(FormAboutViewModel.Category, id, "Text", SecondLanguage + ".xlf")
            ?? throw new InvalidOperationException($"{SecondLanguage}.xlf has no {id}.");

        Named<TextBlock>(about, "label2").Text.Should().Be(Expected("label2"));
        Named<TextBlock>(about, "label1").Text.Should().Be(Expected("label1"));
        Named<HyperlinkButton>(about, "linkLabelIcons").Content.Should().Be(Expected("linkLabelIcons"));
        ToolTip.GetTip(CopyButton(about)).Should().Be(Expected("_copyTooltip"));
        int count = ContributorList.FromResources.Names.Count;
        ((string?)Named<HyperlinkButton>(about, "_NO_TRANSLATE_ThanksTo").Content).Should().StartWith(string.Format(Expected("_thanksToContributors"), count));
        Expected("label2").Should().NotBe("Git Extensions is open source. Get involved!", "the check must not pass with English texts");
    }

    // AC2: the English texts are the WinForms ones (the source texts of English.xlf), shown when no language is set.
    [AvaloniaTest]
    public void AC2_English_EveryTextIsTheEnglishXlfText()
    {
        FormAbout about = OpenAbout(translation: null);

        TranslationFile english = TranslationSerializer.Deserialize(Path.Join(Translator.GetTranslationDir(), TranslationIds.EnglishFile))!;
        string English(string id) => english.GetTranslationCategory(FormAboutViewModel.Category)?.Body.GetTranslationItem(id, "Text")?.Source
            ?? throw new InvalidOperationException($"English.xlf has no {id}.");

        Named<TextBlock>(about, "label2").Text.Should().Be(English("label2"));
        Named<TextBlock>(about, "label1").Text.Should().Be(English("label1"));
        Named<HyperlinkButton>(about, "linkLabelIcons").Content.Should().Be(English("linkLabelIcons"));
        ToolTip.GetTip(CopyButton(about)).Should().Be(English("_copyTooltip"));
    }

    // AC2: the app's own path (AppStartup, the composition root) opens Help → About translated into the configured language.
    [AvaloniaTest]
    public void AC2_HelpAboutFromTheRunningApp_IsTranslated()
    {
        AppSettings.Translation = SecondLanguage;
        _startup = new AppStartup(Application.Current!, _linux, new StaticDesktopSettings(DesktopPreferences.Default), () => GitVersion(), new CommandLine(), AppContext.BaseDirectory)
        {
            UrlLauncher = _urlLauncher,
            Clipboard = _clipboard,
        };
        _startup.Run(Substitute.For<IClassicDesktopStyleApplicationLifetime>());
        _startup.MainWindow!.Show();
        Window? opened = null;
        _startup.Dialogs!.Opened += (_, window) => opened = window;

        _startup.MainWindow.FindMenuItem("aboutToolStripMenuItem")!.Command!.Execute(null);
        Pump();

        // The owner (the window of the view model) is resolved from the app lifetime's windows, which the headless test
        // app does not have; FormAboutTests.Help_About_should_open_the_About_box_modal_to_the_main_window covers it.
        FormAbout about = opened.Should().BeOfType<FormAbout>().Subject;
        _opened.Add(about);
        Named<TextBlock>(about, "label2").Text.Should().Be(TranslationIds.Value(FormAboutViewModel.Category, "label2", "Text", SecondLanguage + ".xlf"));
    }

    // AC2 (robustness of the translated format): every shipped translation of "Thanks to over {0} contributors" formats
    // without an exception; a broken one would throw from the one-second timer.
    [AvaloniaTest]
    [TestCaseSource(nameof(Languages))]
    public void AC2_EveryLanguage_ThanksTextFormatsWithoutError(string language)
    {
        FormAboutViewModel viewModel = new(EnvironmentInformation(), ContributorList.FromResources, _urlLauncher, _clipboard, Substitute.For<IDialogService>(), count => 0);
        new ViewLocalizer(_linux, () => language).Translate(new FormAbout(_linux), viewModel);

        Action thank = viewModel.ThankNextContributor;

        thank.Should().NotThrow();
        viewModel.ThanksTo.Should().EndWith(ContributorList.FromResources.Names[0]);
    }

    private static IEnumerable<string> Languages()
        => Directory.EnumerateFiles(Translator.GetTranslationDir(), "*.xlf")
            .Select(Path.GetFileNameWithoutExtension)
            .OfType<string>()
            .Where(name => !name.EndsWith(".Plugins", StringComparison.Ordinal) && name != "English")
            .Order(StringComparer.Ordinal);

    // AC3: links can be used from the keyboard, as in WinForms (Tab to a link, Enter opens it); the box stays open.
    [AvaloniaTest]
    [TestCase(0, FormAboutViewModel.ProjectUrl)]
    [TestCase(2, FormAboutViewModel.IconsUrl)]
    public void AC3_EnterOnAFocusedLink_OpensItsAddressOnceAndKeepsTheBoxOpen(int tabs, string url)
    {
        FormAbout about = OpenAbout();
        for (int i = 0; i < tabs; i++)
        {
            Press(about, PhysicalKey.Tab);
        }

        Press(about, PhysicalKey.Enter);

        _urlLauncher.Received(1).OpenUrlAsync(url);
        _urlLauncher.ReceivedWithAnyArgs(1).OpenUrlAsync(default!);
        about.IsVisible.Should().BeTrue();
    }

    // AC3: the Thanks link from the keyboard opens the contributors dialog through the dialog service, owned by the About box.
    [AvaloniaTest]
    public void AC3_EnterOnTheThanksLink_OpensTheContributorsDialog()
    {
        FormAbout about = OpenAbout();
        Press(about, PhysicalKey.Tab);

        Press(about, PhysicalKey.Enter);

        _opened.OfType<FormContributors>().Should().ContainSingle().Which.Owner.Should().BeSameAs(about);
    }

    // AC3 (close): Esc in the contributors dialog closes only it; Esc again closes the About box.
    [AvaloniaTest]
    public void AC3_EscInTheContributorsDialog_ClosesOnlyIt_ThenEscClosesTheAboutBox()
    {
        FormAbout about = OpenAbout();
        Named<HyperlinkButton>(about, "_NO_TRANSLATE_ThanksTo").Command!.Execute(null);
        Pump();
        FormContributors contributors = _opened.OfType<FormContributors>().Single();

        Press(contributors, PhysicalKey.Escape);

        contributors.IsVisible.Should().BeFalse();
        about.IsVisible.Should().BeTrue();

        Press(about, PhysicalKey.Escape);

        about.IsVisible.Should().BeFalse();
    }

    // AC3 (close): Esc closes the box whichever control has the focus (here the Copy button).
    [AvaloniaTest]
    public void AC3_EscWithTheCopyButtonFocused_ClosesTheBox()
    {
        FormAbout about = OpenAbout();
        CopyButton(about).Focus(NavigationMethod.Tab);

        Press(about, PhysicalKey.Escape);

        about.IsVisible.Should().BeFalse();
    }

    // AC3 (close, platform convention §7.3/H3): on macOS ⌘. closes a dialog like Esc.
    [AvaloniaTest]
    public void AC3_CommandPeriodOnMacOS_ClosesTheBox()
    {
        FormAbout about = OpenAbout(_macOS);

        Press(about, PhysicalKey.Period, RawInputModifiers.Meta);

        about.IsVisible.Should().BeFalse();
    }

    // AC3 (close, negative): Ctrl+. on Linux is not a cancel key.
    [AvaloniaTest]
    public void AC3_ControlPeriodOnLinux_DoesNotCloseTheBox()
    {
        FormAbout about = OpenAbout();

        Press(about, PhysicalKey.Period, RawInputModifiers.Control);

        about.IsVisible.Should().BeTrue();
    }

    // AC3 (tab order, G1/G4): Tab cycles product name → Thanks → icons → Copy and back to the product name; Shift+Tab walks back.
    [AvaloniaTest]
    public void AC3_TabAndShiftTab_CycleThroughTheFourStopsWithoutATrap()
    {
        FormAbout about = OpenAbout();
        Control productName = Named<HyperlinkButton>(about, "_NO_TRANSLATE_labelProductName");

        for (int i = 0; i < 4; i++)
        {
            Press(about, PhysicalKey.Tab);
        }

        about.FocusManager!.GetFocusedElement().Should().BeSameAs(productName);

        Press(about, PhysicalKey.Tab, RawInputModifiers.Shift);

        about.FocusManager.GetFocusedElement().Should().BeSameAs(CopyButton(about));
    }

    // AC3 (copy): the clipboard receives the WinForms text, with its "- " list markers, for the window's scaling.
    [AvaloniaTest]
    public void AC3_Copy_PutsTheFullEnvironmentInformationOnTheClipboard()
    {
        FormAbout about = OpenAbout();

        CopyButton(about).Command!.Execute(null);
        Pump();

        _clipboard.Received(1).SetTextAsync(EnvironmentInformation().GetInformation(about.RenderScaling));
    }

    // AC3 (copy, end to end): the app's clipboard service puts the text on the window's clipboard.
    [AvaloniaTest]
    public async Task AC3_CopyWithTheAppClipboardService_TheWindowClipboardHoldsTheText()
    {
        FormAbout? about = null;
        about = OpenAbout(clipboard: new ClipboardService(() => about));

        CopyButton(about).Command!.Execute(null);
        Pump();

        (await about.Clipboard!.TryGetTextAsync()).Should().Be(EnvironmentInformation().GetInformation(about.RenderScaling));
    }

    // AC3 (failure paths): without a window the URL and clipboard services do nothing and do not throw.
    [AvaloniaTest]
    public async Task AC3_ServicesWithoutAWindow_DoNotThrow()
    {
        await new UrlLauncher(() => null).OpenUrlAsync(FormAboutViewModel.ProjectUrl);
        await new ClipboardService(() => null).SetTextAsync("text");
    }

    // AC3 (running twice): the About box opens again after it was closed, as a new window that works.
    [AvaloniaTest]
    public void AC3_OpenCloseOpen_TheSecondBoxWorks()
    {
        FormAbout first = OpenAbout();
        Press(first, PhysicalKey.Escape);

        FormAbout second = OpenAbout();
        Named<HyperlinkButton>(second, "linkLabelIcons").Command!.Execute(null);
        Pump();

        second.Should().NotBeSameAs(first);
        second.IsVisible.Should().BeTrue();
        _urlLauncher.Received(1).OpenUrlAsync(FormAboutViewModel.IconsUrl);
    }

    // AC3 (screenshot): the second-language About box is rendered and stored.
    [AvaloniaTest]
    public void AC3_SecondLanguage_ScreenshotIsStored()
    {
        AppThemes.Pin(ThemeId.DefaultLight);
        FormAbout about = OpenAbout(translation: SecondLanguage);

        new FileInfo(Screenshots.Save(about, $"GE-007-FormAbout-light-{SecondLanguage}")).Length.Should().BePositive();
    }

    private static IGitVersion GitVersion()
    {
        IGitVersion version = Substitute.For<IGitVersion>();
        version.IsSupported.Returns(true);
        version.ToString().Returns("2.1.0");
        return version;
    }
}
