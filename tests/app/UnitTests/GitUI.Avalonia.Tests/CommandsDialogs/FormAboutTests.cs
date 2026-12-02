using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GitCommands.Settings;
using GitExtensions.Extensibility.Translations;
using GitExtUtils.GitUI.Theming;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.CommandsDialogs.AboutBoxDialog;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Translation;
using GitUI.AvaloniaTests.Helpers;
using GitUI.CommandsDialogs;
using GitUI.CommandsDialogs.AboutBoxDialog;
using GitUI.CommandsDialogs.BrowseDialog;
using GitUI.Services;
using NSubstitute;
using Point = Avalonia.Point;

namespace GitUI.AvaloniaTests.CommandsDialogs;

/// <summary>GE-007: the About box opens from Help → About, its links and Copy work, Esc closes it, and it is translated.</summary>
[TestFixture]
public sealed class FormAboutTests
{
    private const string Sha = "0123456789abcdef0123456789abcdef01234567";
    private const int DispatcherPasses = 5;
    private static readonly DesktopEnvironment _linux = new(DesktopPlatform.Linux);

    private readonly List<Window> _opened = [];
    private IUrlLauncher _urlLauncher = null!;
    private IClipboardService _clipboard = null!;
    private DialogService _dialogs = null!;

    [SetUp]
    public void SetUp()
    {
        _urlLauncher = Substitute.For<IUrlLauncher>();
        _clipboard = Substitute.For<IClipboardService>();
        _dialogs = CreateDialogs(translation: null);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (Window window in Enumerable.Reverse(_opened))
        {
            window.Close();
        }

        _opened.Clear();
        Translator.GetTranslation(null);
        AppThemes.Pin(ThemeId.DefaultLight);
    }

    private DialogService CreateDialogs(string? translation)
    {
        DialogService dialogs = new DialogService(new ViewLocalizer(_linux, () => translation), findOwner: () => null, openWindows: () => _opened)
            .Register<FormAboutViewModel>(() => new FormAbout(_linux))
            .Register<FormContributorsViewModel>(() => new FormContributors(_linux));
        dialogs.Opened += (_, window) => _opened.Add(window);
        return dialogs;
    }

    private FormAboutViewModel CreateViewModel(IDialogService? dialogs = null)
        => new(new UserEnvironmentInformation(Sha, isDirty: false, () => "99.0.0"), ContributorList.FromResources, _urlLauncher, _clipboard, dialogs ?? _dialogs, count => count - 1);

    private FormAbout OpenAbout(DialogService? dialogs = null)
    {
        _ = (dialogs ?? _dialogs).ShowDialogAsync(CreateViewModel(dialogs));
        Pump();
        return _opened.OfType<FormAbout>().Last();
    }

    private static void Pump()
    {
        for (int i = 0; i < DispatcherPasses; i++)
        {
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static void Click(Window window, Control control)
    {
        Point centre = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)
            ?? throw new InvalidOperationException($"{control.Name} is not in {window.Title}.");
        window.MouseMove(centre);
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        Pump();
    }

    private static T Named<T>(Window window, string name)
        where T : Control
        => window.FindControl<T>(name) ?? throw new InvalidOperationException($"No {name}.");

    private static Button CopyButton(FormAbout about)
        => Named<EnvironmentInfo>(about, "environmentInfo").GetVisualDescendants().OfType<Button>().Single();

    [AvaloniaTest]
    public void Help_About_should_open_the_About_box_modal_to_the_main_window()
    {
        FormBrowse browse = new(_linux);
        FormBrowseViewModel browseViewModel = new(_dialogs, () => CreateViewModel(), Substitute.For<GitExtensions.Extensibility.UI.IMessageBoxService>(), new FakeBrowseSettings());
        browse.DataContext = browseViewModel;
        browse.Show();
        _opened.Add(browse);

        Named<MenuItem>(browse, "aboutToolStripMenuItem").Command!.Execute(null);
        Pump();

        FormAbout about = _opened.OfType<FormAbout>().Single();
        about.Owner.Should().BeSameAs(browse);
        about.WindowStartupLocation.Should().Be(WindowStartupLocation.CenterOwner);
        about.IsVisible.Should().BeTrue();
    }

    [AvaloniaTest]
    public void About_box_should_be_a_fixed_dialog_with_a_blank_title_and_an_accessible_name()
    {
        FormAbout about = OpenAbout();

        about.Title.Should().Be(" ");
        AutomationProperties.GetName(about).Should().Be("About Git Extensions");

        // What assistive technology reads: the window's automation peer (GE-007-D3).
        global::Avalonia.Automation.Peers.ControlAutomationPeer.CreatePeerForElement(about).GetName().Should().Be("About Git Extensions");
        AutomationProperties.GetName(Named<HyperlinkButton>(about, "pictureDonate")).Should().Be("Donate");
        about.CanResize.Should().BeFalse();
        about.CanMinimize.Should().BeFalse();
        about.CanMaximize.Should().BeFalse();
        about.ShowInTaskbar.Should().BeFalse();
        about.ClientSize.Width.Should().BeGreaterThanOrEqualTo(601);
        about.ClientSize.Height.Should().BeGreaterThanOrEqualTo(318);
    }

    [AvaloniaTest]
    [TestCase("_NO_TRANSLATE_labelProductName", FormAboutViewModel.ProjectUrl)]
    [TestCase("linkLabelIcons", FormAboutViewModel.IconsUrl)]
    [TestCase("pictureDonate", FormDonateLinks.DonationUrl)]
    public void Links_should_open_their_WinForms_address(string link, string url)
    {
        FormAbout about = OpenAbout();

        Click(about, Named<Control>(about, link));

        _urlLauncher.Received(1).OpenUrlAsync(url);
    }

    [AvaloniaTest]
    public void Thanks_link_should_name_a_contributor_and_open_the_contributors_dialog_owned_by_the_About_box()
    {
        FormAbout about = OpenAbout();
        HyperlinkButton thanks = Named<HyperlinkButton>(about, "_NO_TRANSLATE_ThanksTo");

        int count = ContributorList.FromResources.Names.Count;
        thanks.Content.Should().Be($"Thanks to over {count:#,##0} contributors: {ContributorList.FromResources.Names[^1]}");

        Click(about, thanks);

        FormContributors contributors = _opened.OfType<FormContributors>().Single();
        contributors.Owner.Should().BeSameAs(about);
        contributors.Title.Should().Be("The application would not be possible without...");
        contributors.GetLogicalDescendants().OfType<TabItem>().Select(tab => tab.Header).Should().Equal("Developers", "Translators", "Designers");
    }

    [AvaloniaTest]
    public void Copy_button_should_copy_the_environment_information_and_have_the_WinForms_tooltip()
    {
        FormAbout about = OpenAbout();
        Button copy = CopyButton(about);

        ToolTip.GetTip(copy).Should().Be("Copy environment info");
        Click(about, copy);

        _clipboard.Received(1).SetTextAsync(Arg.Is<string>(text => text.StartsWith("- Git Extensions ") && text.Contains($"- Build {Sha}")));
        about.GetVisualDescendants().OfType<TextBlock>().Should().Contain(block => block.Text != null && block.Text.StartsWith("Git Extensions ") && block.Text.Contains("DPI 96dpi"));
    }

    [AvaloniaTest]
    public void Esc_should_close_the_About_box()
    {
        FormAbout about = OpenAbout();

        about.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Pump();

        about.IsVisible.Should().BeFalse();
    }

    [AvaloniaTest]
    public void Enter_should_not_close_the_About_box()
    {
        // No AcceptButton in WinForms: Enter only activates the focused link.
        FormAbout about = OpenAbout();

        about.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Pump();

        about.IsVisible.Should().BeTrue();
    }

    [AvaloniaTest]
    public void Tab_should_follow_the_WinForms_order()
    {
        FormAbout about = OpenAbout();
        List<object?> stops = [about.FocusManager?.GetFocusedElement()];
        for (int i = 0; i < 3; i++)
        {
            about.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            stops.Add(about.FocusManager?.GetFocusedElement());
        }

        stops.Should().Equal(
            Named<HyperlinkButton>(about, "_NO_TRANSLATE_labelProductName"),
            Named<HyperlinkButton>(about, "_NO_TRANSLATE_ThanksTo"),
            Named<HyperlinkButton>(about, "linkLabelIcons"),
            CopyButton(about));
    }

    [AvaloniaTest]
    [TestCase("light")]
    [TestCase("dark")]
    public void About_box_and_contributors_should_render_and_be_saved(string themeName)
    {
        AppThemes.Pin(new ThemeId(themeName, isBuiltin: true));
        FormAbout about = OpenAbout();

        new FileInfo(Screenshots.Save(about, $"GE-007-FormAbout-{themeName}")).Length.Should().BePositive();

        Click(about, Named<HyperlinkButton>(about, "_NO_TRANSLATE_ThanksTo"));
        FormContributors contributors = _opened.OfType<FormContributors>().Single();
        new FileInfo(Screenshots.Save(contributors, $"GE-007-FormContributors-{themeName}")).Length.Should().BePositive();
    }

    [AvaloniaTest]
    public void Keys_should_equal_the_English_ids_of_FormAbout()
    {
        FormAbout about = new(_linux);

        IReadOnlySet<string> keys = new ViewLocalizer(_linux, () => null).CollectKeys(about, CreateViewModel());

        // No allow-list: the view and its view model emit exactly the existing keys.
        keys.Should().BeEquivalentTo(TranslationIds.Of(FormAboutViewModel.Category));
    }

    [AvaloniaTest]
    public void Contributors_keys_should_be_the_view_model_texts_that_have_no_English_ids()
    {
        FormContributors contributors = new(_linux);

        IReadOnlySet<string> keys = new ViewLocalizer(_linux, () => null).CollectKeys(contributors, new FormContributorsViewModel(ContributorList.FromResources));

        // Allow-list: WinForms built FormContributors in code and its six strings were never extracted to English.xlf,
        // so they stay English, as in WinForms (dev notes, open question 3).
        TranslationIds.Of(FormContributorsViewModel.Category).Should().BeEmpty();
        keys.Should().BeEquivalentTo(["_developers.Text", "_translators.Text", "_designers.Text", "_team.Text", "_contributors.Text", "_caption.Text"]);
    }

    [AvaloniaTest]
    public void About_box_should_be_translated_into_German()
    {
        const string German = "German";
        FormAbout about = OpenAbout(CreateDialogs(German));

        string Expected(string id) => TranslationIds.Value(FormAboutViewModel.Category, id, "Text", German + ".xlf")
            ?? throw new InvalidOperationException($"German.xlf has no {id}.");

        Named<TextBlock>(about, "label2").Text.Should().Be(Expected("label2"));
        Named<TextBlock>(about, "label1").Text.Should().Be(Expected("label1"));
        Named<HyperlinkButton>(about, "linkLabelIcons").Content.Should().Be(Expected("linkLabelIcons"));
        ToolTip.GetTip(CopyButton(about)).Should().Be(Expected("_copyTooltip"));
        int count = ContributorList.FromResources.Names.Count;
        ((string?)Named<HyperlinkButton>(about, "_NO_TRANSLATE_ThanksTo").Content).Should().StartWith(string.Format(Expected("_thanksToContributors"), count));
        Expected("label2").Should().NotBe("Git Extensions is open source. Get involved!");
    }

    [AvaloniaTest]
    public void The_logo_should_be_at_the_Designer_margin_of_12()
    {
        FormAbout about = OpenAbout();

        Named<Image>(about, "logoPictureBox").TranslatePoint(default, about)!.Value.Should().Be(new Point(12, 12));
    }

    [AvaloniaTest]
    [TestCase("light")]
    [TestCase("dark")]
    public void Contributors_tab_headers_should_be_ControlText_in_the_UI_size(string themeName)
    {
        // GE-007-UX1 (design §5.8): not the Simple theme's GrayText at 16 px; the shared style also covers the main window.
        ThemeSettings theme = AppThemes.Pin(new ThemeId(themeName, isBuiltin: true));
        FormAbout about = OpenAbout();
        Click(about, Named<HyperlinkButton>(about, "_NO_TRANSLATE_ThanksTo"));
        FormContributors contributors = _opened.OfType<FormContributors>().Single();

        foreach (TabItem tab in contributors.GetLogicalDescendants().OfType<TabItem>())
        {
            ((global::Avalonia.Media.ISolidColorBrush)tab.Foreground!).Color.Should().Be(GitUI.Avalonia.Theming.AppResources.ToMedia(GitUI.Theming.ThemeSystemColors.Resolve(theme, KnownColor.ControlText)));
            tab.FontSize.Should().Be((double)global::Avalonia.Application.Current!.Resources[GitUI.Avalonia.Theming.AppResources.UiFontSizeKey]!);
            tab.Bounds.Height.Should().BeGreaterThanOrEqualTo(21);
        }

        List<TabItem> tabs = [.. contributors.GetLogicalDescendants().OfType<TabItem>()];
        TabPixels.ShouldBeDrawnAsTabs(contributors, contributors.GetLogicalDescendants().OfType<TabControl>().Single(), tabs[0], tabs[1]);
        Screenshots.Save(contributors, $"GE-007-FormContributors-linux-{themeName}-tabs");
    }
}
