using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using GitCommands.Settings;
using GitExtensions.Extensibility.UI;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;

namespace GitUI.AvaloniaTests.Acceptance.GE006;

/// <summary>
///  GE-006 (parity checklist H2, H3 and G2, message box): Enter chooses the default button, Esc chooses Cancel
///  (or OK in an OK-only box), and the default button has the focus when the box opens, as in WinForms.
/// </summary>
[TestFixture]
public sealed class MessageBoxKeyboardAcceptanceTests
{
    private const string Text = "Delete the branch?";
    private const string Caption = "Git Extensions";

    private static (MessageBoxWindow Box, Task<MessageBoxResult> Result) Open(MessageBoxButtons buttons, MessageBoxResult defaultResult = MessageBoxResult.None, bool isDestructive = false)
    {
        MessageBoxService service = new(new DesktopEnvironment(DesktopPlatform.Linux), new MessageBoxTexts(null), () => null);
        MessageBoxWindow? opened = null;
        service.Opened += (_, box) => opened = box;
        Task<MessageBoxResult> result = service.ShowAsync(owner: null, Text, Caption, buttons, MessageBoxIcon.Question, defaultResult, isDestructive);
        Dispatcher.UIThread.RunJobs();
        return (opened!, result);
    }

    private static void Press(MessageBoxWindow box, PhysicalKey key)
    {
        box.KeyPressQwerty(key, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        // The key-down may already close the box; a key-up on a closed window would throw.
        if (box.IsVisible)
        {
            box.KeyReleaseQwerty(key, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
    }

    // H2: Enter chooses the default button (here the requested default, No).
    [AvaloniaTest]
    public async Task H2_EnterInAYesNoBox_ChoosesTheDefaultButton()
    {
        (MessageBoxWindow box, Task<MessageBoxResult> result) = Open(MessageBoxButtons.YesNo, MessageBoxResult.No);

        Press(box, PhysicalKey.Enter);

        result.IsCompleted.Should().BeTrue();
        (await result).Should().Be(MessageBoxResult.No);
    }

    // H3: Esc chooses Cancel.
    [AvaloniaTest]
    public async Task H3_EscInAnOKCancelBox_ChoosesCancel()
    {
        (MessageBoxWindow box, Task<MessageBoxResult> result) = Open(MessageBoxButtons.OKCancel);

        Press(box, PhysicalKey.Escape);

        result.IsCompleted.Should().BeTrue();
        (await result).Should().Be(MessageBoxResult.Cancel);
    }

    // H3: in an OK-only box (the "not available yet" box), Esc closes it with OK, as in WinForms.
    [AvaloniaTest]
    public async Task H3_EscInAnOKBox_ChoosesOK()
    {
        (MessageBoxWindow box, Task<MessageBoxResult> result) = Open(MessageBoxButtons.OK);

        Press(box, PhysicalKey.Escape);

        result.IsCompleted.Should().BeTrue();
        (await result).Should().Be(MessageBoxResult.OK);
    }

    // G2: the focused button on open is the default one, for every button set.
    [AvaloniaTest]
    [TestCase(MessageBoxButtons.OK, MessageBoxResult.None, MessageBoxResult.OK)]
    [TestCase(MessageBoxButtons.YesNo, MessageBoxResult.None, MessageBoxResult.Yes)]
    [TestCase(MessageBoxButtons.YesNoCancel, MessageBoxResult.Cancel, MessageBoxResult.Cancel)]
    [TestCase(MessageBoxButtons.RetryCancel, MessageBoxResult.None, MessageBoxResult.Retry)]
    public void G2_BoxOpens_TheDefaultButtonHasTheFocus(MessageBoxButtons buttons, MessageBoxResult defaultResult, MessageBoxResult expected)
    {
        (MessageBoxWindow box, _) = Open(buttons, defaultResult);

        Button? focused = box.FocusManager?.GetFocusedElement() as Button;

        focused.Should().NotBeNull();
        focused!.Tag.Should().Be(expected);
        box.Choose(expected);
    }

    // G2: the default button has the keyboard focus when the box opens (a destructive Yes/No box: No).
    [AvaloniaTest]
    public void G2_DestructiveYesNoBox_FocusesTheSafeDefaultButtonOnOpen()
    {
        (MessageBoxWindow box, _) = Open(MessageBoxButtons.YesNo, MessageBoxResult.Yes, isDestructive: true);

        Button? focused = box.FocusManager?.GetFocusedElement() as Button;

        focused.Should().NotBeNull();
        focused!.Tag.Should().Be(MessageBoxResult.No);
        box.Choose(MessageBoxResult.No);
    }
}
