using GitExtensions.Extensibility.Translations;
using GitUI;
using GitUI.CommandsDialogs;
using GitUI.CommandsDialogs.AboutBoxDialog;
using GitUI.CommandsDialogs.BrowseDialog;
using GitUI.Services;
using NSubstitute;

namespace GitUITests.CommandsDialogs;

[TestFixture]
public sealed class FormAboutViewModelTests
{
    private const string Sha = "0123456789abcdef0123456789abcdef01234567";

    private static readonly ContributorList _list = new("Alpha One, Beta Two", "Gamma Three", "Delta Four", "Epsilon Five");

    private IUrlLauncher _urlLauncher = null!;
    private IClipboardService _clipboard = null!;
    private IDialogService _dialogs = null!;
    private Queue<int> _indexes = null!;

    [SetUp]
    public void SetUp()
    {
        _urlLauncher = Substitute.For<IUrlLauncher>();
        _clipboard = Substitute.For<IClipboardService>();
        _dialogs = Substitute.For<IDialogService>();
        _indexes = new Queue<int>();
    }

    private FormAboutViewModel Create()
        => new(new UserEnvironmentInformation(Sha, isDirty: false, () => "2.50.0"), _list, _urlLauncher, _clipboard, _dialogs, NextIndex);

    private int NextIndex(int count)
    {
        int index = _indexes.Dequeue();
        index.Should().BeLessThan(count);
        return index;
    }

    [Test]
    public void ThankNextContributor_should_thank_the_chosen_name_with_the_count_of_all_names()
    {
        FormAboutViewModel viewModel = Create();
        _indexes.Enqueue(2);
        _indexes.Enqueue(4);

        viewModel.ThankNextContributor();
        viewModel.ThanksTo.Should().Be("Thanks to over 5 contributors: Gamma Three");

        viewModel.ThankNextContributor();
        viewModel.ThanksTo.Should().Be("Thanks to over 5 contributors: Epsilon Five");
    }

    [Test]
    public void ThankNextContributor_should_raise_the_change_of_the_text()
    {
        FormAboutViewModel viewModel = Create();
        _indexes.Enqueue(0);
        List<string?> changed = [];
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        viewModel.ThankNextContributor();

        changed.Should().Contain(nameof(FormAboutViewModel.ThanksTo));
    }

    [Test]
    public void ThanksInterval_should_be_one_second_as_in_WinForms()
    {
        FormAboutViewModel.ThanksInterval.Should().Be(TimeSpan.FromSeconds(1));
    }

    [Test]
    public async Task Links_should_open_the_WinForms_addresses()
    {
        FormAboutViewModel viewModel = Create();

        await viewModel.OpenProjectPageCommand.ExecuteAsync(null);
        await viewModel.OpenIconsPageCommand.ExecuteAsync(null);
        await viewModel.OpenDonationPageCommand.ExecuteAsync(null);

        Received.InOrder(() =>
        {
            _urlLauncher.OpenUrlAsync("https://github.com/gitextensions/gitextensions");
            _urlLauncher.OpenUrlAsync("http://p.yusukekamiyamane.com/");
            _urlLauncher.OpenUrlAsync(FormDonateLinks.DonationUrl);
        });
        FormDonateLinks.DonationUrl.Should().Be("https://opencollective.com/gitextensions");
    }

    [Test]
    public async Task ShowContributors_should_open_the_contributors_dialog_owned_by_the_About_box()
    {
        FormAboutViewModel viewModel = Create();

        await viewModel.ShowContributorsCommand.ExecuteAsync(null);

        await _dialogs.Received(1).ShowDialogAsync(Arg.Any<FormContributorsViewModel>(), viewModel);
    }

    [Test]
    public void UpdateEnvironmentInformation_should_show_the_information_without_list_markers()
    {
        FormAboutViewModel viewModel = Create();

        viewModel.UpdateEnvironmentInformation(renderScaling: 1.5);

        viewModel.EnvironmentText.Should().StartWith("Git Extensions ")
            .And.Contain($"Build {Sha}")
            .And.Contain("DPI 144dpi (150% scaling)")
            .And.NotContain("- ")
            .And.NotEndWith(Environment.NewLine);
    }

    [Test]
    public async Task CopyEnvironmentInformation_should_copy_the_marked_list_for_the_shown_scaling()
    {
        FormAboutViewModel viewModel = Create();
        viewModel.UpdateEnvironmentInformation(renderScaling: 2);

        await viewModel.CopyEnvironmentInformationCommand.ExecuteAsync(null);

        string expected = new UserEnvironmentInformation(Sha, isDirty: false, () => "2.50.0").GetInformation(renderScaling: 2);
        await _clipboard.Received(1).SetTextAsync(expected);
        expected.Should().StartWith("- Git Extensions ");
    }

    [Test]
    public void Texts_should_be_the_WinForms_wording_under_the_form_category()
    {
        FormAboutViewModel viewModel = Create();

        TranslationCategoryAttribute.Of(viewModel).Should().Be("FormAbout");
        viewModel.CopyTooltip.Should().Be("Copy environment info");
        viewModel.ProductName.Should().Be("Git Extensions");
    }
}
