using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using GitCommands.Settings;
using GitExtensions.Extensibility.UI;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.Platform;
using GitUI.AvaloniaTests.Helpers;
using NSubstitute;

namespace GitUI.AvaloniaTests.CommandsDialogs;

/// <summary>Repository → File Explorer opens the working folder through <c>IFileManager</c> (GE-017, D99).</summary>
[TestFixture]
public sealed class FormBrowseFileExplorerTests
{
    private static readonly DesktopEnvironment _linux = new(DesktopPlatform.Linux);

    private BrowseWindows _windows = null!;

    [SetUp]
    public void SetUp() => _windows = new BrowseWindows();

    [TearDown]
    public void TearDown() => _windows.Close();

    private static void Settle() => BrowseWindows.Pump();

    private void ShouldHaveOpenedTheWorkingFolderOnce()
        => _windows.FileManager.Received(1).OpenFolderAsync(BrowseWindows.SampleRepository.WorkingDirectory);

    [AvaloniaTest]
    public void Ctrl_Shift_O_opens_the_working_folder()
    {
        _windows.FileManager.OpenFolderAsync(Arg.Any<string>()).Returns(Task.FromResult(true));
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.Control | RawInputModifiers.Shift);
        Settle();

        ShouldHaveOpenedTheWorkingFolderOnce();
        _windows.MessageBoxes.DidNotReceiveWithAnyArgs().ShowAsync(default, default!, default!, default, default);
    }

    [AvaloniaTest]
    public void The_menu_item_and_the_toolbar_button_open_the_working_folder()
    {
        _windows.FileManager.OpenFolderAsync(Arg.Any<string>()).Returns(Task.FromResult(true));
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.fileExplorerToolStripMenuItem.Command!.Execute(null);
        window.toolStripFileExplorer.Command!.Execute(null);
        Settle();

        _windows.FileManager.Received(2).OpenFolderAsync(BrowseWindows.SampleRepository.WorkingDirectory);
    }

    [AvaloniaTest]
    public void A_failure_is_shown_through_the_message_box_service()
    {
        _windows.FileManager.OpenFolderAsync(Arg.Any<string>()).Returns(Task.FromResult(false));
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.Control | RawInputModifiers.Shift);
        Settle();

        _windows.MessageBoxes.Received(1).ShowAsync(
            Arg.Any<object?>(),
            Arg.Is<string>(text => text.Contains(BrowseWindows.SampleRepository.WorkingDirectory)),
            Arg.Any<string>(),
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    [AvaloniaTest]
    public void The_Dashboard_does_not_open_a_folder()
    {
        FormBrowse window = _windows.Open(_linux, repository: null);

        window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.Control | RawInputModifiers.Shift);
        Settle();

        _windows.FileManager.DidNotReceiveWithAnyArgs().OpenFolderAsync(default!);
    }

    // P10: through the menu with real keys, Alt+R then the item's access key X (File E_xplorer).
    [AvaloniaTest]
    public void Alt_R_then_X_opens_the_working_folder_and_closes_the_menu()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        BrowseWindows.Pump();

        window.KeyPressQwerty(PhysicalKey.R, RawInputModifiers.Alt);
        window.mainMenuStrip.IsOpen.Should().BeTrue();
        window.KeyPressQwerty(PhysicalKey.X, RawInputModifiers.None);
        Settle();

        ShouldHaveOpenedTheWorkingFolderOnce();
        window.mainMenuStrip.IsOpen.Should().BeFalse();
    }

    [AvaloniaTest]
    public void On_the_Dashboard_the_menu_item_toolbar_button_and_Alt_R_X_open_nothing_and_show_no_error()
    {
        FormBrowse window = _windows.Open(_linux, repository: null);

        window.fileExplorerToolStripMenuItem.Command!.Execute(null);
        window.toolStripFileExplorer.Command!.Execute(null);
        window.KeyPressQwerty(PhysicalKey.R, RawInputModifiers.Alt);
        window.KeyPressQwerty(PhysicalKey.X, RawInputModifiers.None);
        Settle();

        _windows.FileManager.DidNotReceiveWithAnyArgs().OpenFolderAsync(default!);
        _windows.MessageBoxes.DidNotReceiveWithAnyArgs().ShowAsync(default, default!, default!, default, default);
    }

    // A second press while the first is still running must not start a second opener or lose the error.
    [AvaloniaTest]
    public void A_failure_then_a_success_shows_one_error_box()
    {
        _windows.FileManager.OpenFolderAsync(Arg.Any<string>()).Returns(Task.FromResult(false), Task.FromResult(true));
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.Control | RawInputModifiers.Shift);
        Settle();
        window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.Control | RawInputModifiers.Shift);
        Settle();

        _windows.FileManager.Received(2).OpenFolderAsync(BrowseWindows.SampleRepository.WorkingDirectory);
        _windows.MessageBoxes.ReceivedWithAnyArgs(1).ShowAsync(default, default!, default!, default, default);
    }
}
