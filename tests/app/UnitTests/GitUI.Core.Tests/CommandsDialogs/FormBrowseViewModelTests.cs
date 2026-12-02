using GitUI;
using GitUI.CommandsDialogs;
using GitUI.CommandsDialogs.AboutBoxDialog;
using GitUI.Services;
using NSubstitute;

namespace GitUITests.CommandsDialogs;

[TestFixture]
public sealed class FormBrowseViewModelTests
{
    [Test]
    public async Task ShowAbout_should_open_a_new_About_box_owned_by_the_main_window()
    {
        IDialogService dialogs = Substitute.For<IDialogService>();
        FormAboutViewModel about = new(
            new UserEnvironmentInformation("sha", isDirty: false, () => null),
            new ContributorList("A", "B", "C", "D"),
            Substitute.For<IUrlLauncher>(),
            Substitute.For<IClipboardService>(),
            dialogs);
        FormBrowseViewModel viewModel = new(dialogs, () => about);

        await viewModel.ShowAboutCommand.ExecuteAsync(null);

        await dialogs.Received(1).ShowDialogAsync(about, viewModel);
    }
}
