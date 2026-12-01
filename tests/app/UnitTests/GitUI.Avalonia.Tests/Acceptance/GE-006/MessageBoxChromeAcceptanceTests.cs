using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using GitCommands.Settings;
using GitExtensions.Extensibility.UI;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;

namespace GitUI.AvaloniaTests.Acceptance.GE006;

/// <summary>
///  GE-006 (parity checklist I1 and H5, message box): like a WinForms message box, the box has no minimise button,
///  and a box without an owner window can be found in the taskbar. On Linux (KDE) a minimisable box that is also
///  hidden from the taskbar vanishes when minimised, while the app keeps running ("commit": no main window).
/// </summary>
[TestFixture]
public sealed class MessageBoxChromeAcceptanceTests
{
    private const string Text = "The command \"commit\" is not available yet.";
    private const string Caption = "Git Extensions";

    private static MessageBoxWindow Open(Window? owner)
    {
        MessageBoxService service = new(new DesktopEnvironment(DesktopPlatform.Linux), new MessageBoxTexts(null), () => null);
        MessageBoxWindow? opened = null;
        service.Opened += (_, box) => opened = box;
        _ = service.ShowAsync(owner, Text, Caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        Dispatcher.UIThread.RunJobs();
        return opened!;
    }

    // I1: a message box has no minimise button, with or without an owner.
    [AvaloniaTest]
    public void I1_MessageBoxWithoutOwner_CannotBeMinimised()
    {
        MessageBoxWindow box = Open(owner: null);

        box.CanMinimize.Should().BeFalse();
        box.Choose(MessageBoxResult.OK);
    }

    // I1: the same for a box that is modal to a window.
    [AvaloniaTest]
    public void I1_MessageBoxWithOwner_CannotBeMinimised()
    {
        Window owner = new();
        owner.Show();

        MessageBoxWindow box = Open(owner);

        box.CanMinimize.Should().BeFalse();
        box.Choose(MessageBoxResult.OK);
        owner.Close();
    }

    // H5: a box with an owner is modal to it and, as in WinForms, has no taskbar entry of its own.
    [AvaloniaTest]
    public void H5_MessageBoxWithOwner_StaysOutOfTheTaskbar()
    {
        Window owner = new();
        owner.Show();

        MessageBoxWindow box = Open(owner);

        box.ShowInTaskbar.Should().BeFalse();
        box.Choose(MessageBoxResult.OK);
        owner.Close();
    }

    // H5: a box without an owner is a top-level window of its own, so it appears in the taskbar
    // (otherwise, once behind other windows, only Alt+Tab finds it).
    [AvaloniaTest]
    public void H5_MessageBoxWithoutOwner_ShowsInTheTaskbar()
    {
        MessageBoxWindow box = Open(owner: null);

        box.ShowInTaskbar.Should().BeTrue();
        box.Choose(MessageBoxResult.OK);
    }
}
