using GitCommands;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.UI;
using GitUI;
using GitUI.CommandsDialogs;
using GitUI.CommandsDialogs.AboutBoxDialog;
using GitUI.CommandsDialogs.BrowseDialog;
using GitUI.Services;
using GitUITests.CommandsDialogs.BrowseDialog;
using NSubstitute;

namespace GitUITests.CommandsDialogs;

[TestFixture]
public sealed class FormBrowseViewModelTests
{
    private static readonly BrowseRepository _repository = new("/tmp/sample", "sample (main) - Git Extensions");

    private IDialogService _dialogs = null!;
    private IMessageBoxService _messageBoxes = null!;
    private FakeBrowseSettings _settings = null!;

    [SetUp]
    public void SetUp()
    {
        _dialogs = Substitute.For<IDialogService>();
        _messageBoxes = Substitute.For<IMessageBoxService>();
        _settings = new FakeBrowseSettings();
    }

    private FormBrowseViewModel Create(BrowseRepository? repository = null, Func<FormAboutViewModel>? createAbout = null)
        => new(_dialogs, createAbout ?? (() => throw new InvalidOperationException("No About box in this test.")), _messageBoxes, _settings, repository);

    [Test]
    public async Task ShowAbout_should_open_a_new_About_box_owned_by_the_main_window()
    {
        FormAboutViewModel about = new(
            new UserEnvironmentInformation("sha", isDirty: false, () => null),
            new ContributorList("A", "B", "C", "D"),
            Substitute.For<IUrlLauncher>(),
            Substitute.For<IClipboardService>(),
            _dialogs);
        FormBrowseViewModel viewModel = Create(createAbout: () => about);

        await viewModel.ShowAboutCommand.ExecuteAsync(null);

        await _dialogs.Received(1).ShowDialogAsync(about, viewModel);
    }

    [Test]
    public void Without_a_repository_the_Dashboard_should_show_and_the_title_stay_default()
    {
        FormBrowseViewModel viewModel = Create();

        viewModel.IsDashboard.Should().BeTrue();
        viewModel.HasRepository.Should().BeFalse();
        viewModel.Title.Should().BeNull();
    }

    [Test]
    public void With_a_repository_Navigate_and_View_should_show_with_its_title()
    {
        FormBrowseViewModel viewModel = Create(_repository);

        viewModel.HasRepository.Should().BeTrue();
        viewModel.IsDashboard.Should().BeFalse();
        viewModel.Title.Should().Be(_repository.WindowTitle);
    }

    [Test]
    public void CloseRepository_should_go_to_the_Dashboard_and_raise_the_changes()
    {
        FormBrowseViewModel viewModel = Create(_repository);
        List<string?> changed = [];
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        viewModel.CloseRepositoryCommand.Execute(null);

        viewModel.IsDashboard.Should().BeTrue();
        changed.Should().Contain([nameof(FormBrowseViewModel.HasRepository), nameof(FormBrowseViewModel.IsDashboard), nameof(FormBrowseViewModel.Title)]);
    }

    [Test]
    public void Repository_hosts_should_be_hidden_while_no_hosting_plugin_exists()
    {
        Create(_repository).HasRepositoryHost.Should().BeFalse();
    }

    [Test]
    public void Layout_should_start_from_the_settings()
    {
        _settings.CommitInfoPosition = CommitInfoPosition.RightwardFromList;
        _settings.ShowSplitViewLayout = false;
        _settings.DefaultPullAction = GitPullAction.FetchAll;
        _settings.Splitters[FormBrowseViewModel.MainSplitterName] = new SplitterState(1000, 300, Panel1Collapsed: true, false);

        FormBrowseViewModel viewModel = Create(_repository);

        viewModel.CommitInfoPosition.Should().Be(CommitInfoPosition.RightwardFromList);
        viewModel.IsCommitInfoRight.Should().BeTrue();
        viewModel.ShowSplitViewLayout.Should().BeFalse();
        viewModel.DefaultPullAction.Should().Be(GitPullAction.FetchAll);
        viewModel.IsLeftPanelVisible.Should().BeFalse();
    }

    [Test]
    public void Layout_commands_should_change_and_store_the_layout()
    {
        FormBrowseViewModel viewModel = Create(_repository);

        viewModel.SetCommitInfoPositionCommand.Execute(CommitInfoPosition.LeftwardFromList);
        viewModel.ToggleSplitViewLayoutCommand.Execute(null);
        viewModel.ToggleLeftPanelCommand.Execute(null);

        viewModel.IsCommitInfoLeft.Should().BeTrue();
        _settings.CommitInfoPosition.Should().Be(CommitInfoPosition.LeftwardFromList);
        viewModel.ShowSplitViewLayout.Should().BeFalse();
        _settings.ShowSplitViewLayout.Should().BeFalse();
        viewModel.IsLeftPanelVisible.Should().BeFalse();
    }

    [Test]
    public void The_commit_info_button_should_cycle_through_the_positions_as_in_WinForms()
    {
        FormBrowseViewModel viewModel = Create(_repository);

        List<CommitInfoPosition> seen = [];
        for (int i = 0; i < 3; i++)
        {
            viewModel.CycleCommitInfoPositionCommand.Execute(null);
            seen.Add(viewModel.CommitInfoPosition);
        }

        seen.Should().Equal(CommitInfoPosition.LeftwardFromList, CommitInfoPosition.RightwardFromList, CommitInfoPosition.BelowList);
    }

    [TestCase(GitPullAction.Fetch, "Fetch")]
    [TestCase(GitPullAction.FetchAll, "Fetch all")]
    [TestCase(GitPullAction.FetchPruneAll, "Fetch and prune all")]
    [TestCase(GitPullAction.Merge, "Pull - merge")]
    [TestCase(GitPullAction.Rebase, "Pull - rebase")]
    [TestCase(GitPullAction.None, "Open pull dialog")]
    public void The_pull_action_should_be_stored_and_name_the_Pull_button(GitPullAction action, string toolTip)
    {
        FormBrowseViewModel viewModel = Create(_repository);

        viewModel.SetDefaultPullActionCommand.Execute(action);

        _settings.DefaultPullAction.Should().Be(action);
        viewModel.PullToolTip.Should().Be(toolTip);
    }

    [Test]
    public async Task A_command_that_is_not_ported_should_say_so()
    {
        FormBrowseViewModel viewModel = Create(_repository);

        await viewModel.NotPortedCommand.ExecuteAsync("Commit...");

        await _messageBoxes.Received(1).ShowAsync(viewModel, NotPorted.Message("Commit..."), AppSettings.ApplicationName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        NotPorted.Message("Commit...").Should().Contain("\"Commit...\"");
    }

    [Test]
    public void Exit_should_ask_the_window_to_quit()
    {
        FormBrowseViewModel viewModel = Create();
        int raised = 0;
        viewModel.ExitRequested += (_, _) => raised++;

        viewModel.ExitCommand.Execute(null);

        raised.Should().Be(1);
    }

    [Test]
    public void Texts_should_be_the_WinForms_wording_under_the_form_category()
    {
        FormBrowseViewModel viewModel = Create();

        TranslationCategoryAttribute.Of(viewModel).Should().Be("FormBrowse");
        viewModel.CommitButtonText.Should().Be("Commit");
    }
}
