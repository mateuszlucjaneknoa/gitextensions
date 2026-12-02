using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using GitCommands.Settings;
using GitExtensions.Extensibility.UI;
using GitExtUtils.GitUI.Theming;
using GitUI.AskPass;
using GitUI.Avalonia.AskPass;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;
using GitUI.AvaloniaTests.Helpers;
using Point = Avalonia.Point;

namespace GitUI.AvaloniaTests.AskPass;

/// <summary>The askpass prompt with real key presses and clicks (P10): focus on open, Enter, Esc, Tab, and each mode.</summary>
[TestFixture]
public sealed class FormAskPassTests
{
    private const int DispatcherPasses = 5;
    private const string PassphrasePrompt = "Enter passphrase for key '/home/user/.ssh/id_ed25519': ";
    private const string UserNamePrompt = "Username for 'https://example.com': ";
    private const string HostKeyPrompt = "The authenticity of host 'example.com (192.0.2.1)' can't be established.\nED25519 key fingerprint is SHA256:abc.\nAre you sure you want to continue connecting (yes/no/[fingerprint])? ";
    private const string Typed = "zażółć gęślą";

    private static readonly DesktopEnvironment Linux = new(DesktopPlatform.Linux);
    private readonly List<Window> _opened = [];

    [TearDown]
    public void TearDown()
    {
        foreach (Window window in _opened)
        {
            window.Close();
        }

        _opened.Clear();
        AppThemes.Pin(ThemeId.DefaultLight);
    }

    [AvaloniaTest]
    public void A_passphrase_prompt_should_open_with_the_focus_in_a_masked_input()
    {
        FormAskPass window = Open(PassphrasePrompt, null);

        window.Input.Should().NotBeNull();
        Focused(window).Should().BeSameAs(window.Input);
        window.Input!.PasswordChar.Should().Be(FormAskPass.MaskCharacter);
        window.PromptText.Text.Should().Be(PassphrasePrompt);
    }

    [AvaloniaTest]
    public void Typing_and_Enter_should_accept_the_typed_answer()
    {
        FormAskPass window = Open(PassphrasePrompt, null);

        window.KeyTextInput(Typed);
        Press(window, PhysicalKey.Enter);

        window.Result.Should().Be(new AskPassResult(0, Typed));
        window.IsVisible.Should().BeFalse();
        window.Input!.Text.Should().BeEmpty("the answer is not kept in the window");
    }

    [AvaloniaTest]
    public void Esc_should_cancel()
    {
        FormAskPass window = Open(PassphrasePrompt, null);

        window.KeyTextInput(Typed);
        Press(window, PhysicalKey.Escape);

        window.Result.Should().Be(AskPassResult.Cancelled);
        window.IsVisible.Should().BeFalse();
    }

    [AvaloniaTest]
    public void Cmd_period_on_macOS_should_cancel()
    {
        FormAskPass window = Open(PassphrasePrompt, null, new DesktopEnvironment(DesktopPlatform.MacOS));

        window.KeyPressQwerty(PhysicalKey.Period, RawInputModifiers.Meta);
        Pump();

        window.Result.Should().Be(AskPassResult.Cancelled);
        window.IsVisible.Should().BeFalse();
    }

    [AvaloniaTest]
    public void Closing_the_window_should_cancel()
    {
        FormAskPass window = Open(PassphrasePrompt, null);

        window.KeyTextInput(Typed);
        window.Close();
        Pump();

        window.Result.Should().Be(AskPassResult.Cancelled);
    }

    [AvaloniaTest]
    public void Tab_should_walk_from_the_input_through_the_buttons_in_display_order_and_back()
    {
        FormAskPass window = Open(PassphrasePrompt, null);

        // Linux (GNOME order, D48): Cancel, then OK at the right.
        window.Buttons.Select(button => (MessageBoxResult)button.Tag!).Should().Equal(MessageBoxResult.Cancel, MessageBoxResult.OK);
        List<object?> walk = [];
        for (int i = 0; i < 3; i++)
        {
            Press(window, PhysicalKey.Tab);
            walk.Add(Focused(window));
        }

        walk.Should().Equal(window.Buttons[0], window.Buttons[1], window.Input);
    }

    [AvaloniaTest]
    public void Shift_Tab_from_the_input_should_go_to_the_last_button()
    {
        FormAskPass window = Open(PassphrasePrompt, null);

        window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Shift);
        Pump();

        Focused(window).Should().BeSameAs(window.Buttons[^1]);
    }

    [AvaloniaTest]
    public void On_KDE_the_buttons_should_be_in_the_WinForms_order()
    {
        FormAskPass window = Open(PassphrasePrompt, null, new DesktopEnvironment(DesktopPlatform.Linux, IsKde: true));

        window.Buttons.Select(button => (MessageBoxResult)button.Tag!).Should().Equal(MessageBoxResult.OK, MessageBoxResult.Cancel);
    }

    [AvaloniaTest]
    public void Clicking_Cancel_should_cancel()
    {
        FormAskPass window = Open(PassphrasePrompt, null);
        window.KeyTextInput(Typed);

        Click(window, window.Buttons.Single(button => (MessageBoxResult)button.Tag! == MessageBoxResult.Cancel));

        window.Result.Should().Be(AskPassResult.Cancelled);
    }

    [AvaloniaTest]
    public void Clicking_OK_should_accept_the_typed_answer()
    {
        FormAskPass window = Open(PassphrasePrompt, null);
        window.KeyTextInput(Typed);

        Click(window, window.Buttons.Single(button => (MessageBoxResult)button.Tag! == MessageBoxResult.OK));

        window.Result.Should().Be(new AskPassResult(0, Typed));
    }

    [AvaloniaTest]
    public void Gits_user_name_prompt_should_show_the_typed_text()
    {
        FormAskPass window = Open(UserNamePrompt, null);

        Focused(window).Should().BeSameAs(window.Input);
        window.Input!.PasswordChar.Should().Be(default(char));
        window.KeyTextInput("user");
        Press(window, PhysicalKey.Enter);

        window.Result.Should().Be(new AskPassResult(0, "user"));
    }

    [AvaloniaTest]
    public void Confirm_should_ask_Yes_or_No_with_the_focus_on_Yes_and_Enter_answering_yes()
    {
        FormAskPass window = Open("Allow use of key /home/user/.ssh/id_ed25519?", AskPassRequest.ConfirmPromptMode);

        window.Input.Should().BeNull();
        window.Buttons.Select(button => (MessageBoxResult)button.Tag!).Should().Equal(MessageBoxResult.No, MessageBoxResult.Yes);
        Focused(window).Should().BeSameAs(window.Buttons[1]);
        Press(window, PhysicalKey.Enter);

        window.Result.Should().Be(new AskPassResult(0, null));
    }

    [AvaloniaTest]
    public void Confirm_No_should_exit_1()
    {
        FormAskPass window = Open("Allow use of key?", AskPassRequest.ConfirmPromptMode);

        Click(window, window.Buttons.Single(button => (MessageBoxResult)button.Tag! == MessageBoxResult.No));

        window.Result.Should().Be(AskPassResult.Cancelled);
    }

    [AvaloniaTest]
    public void Confirm_Esc_should_exit_1()
    {
        FormAskPass window = Open("Allow use of key?", AskPassRequest.ConfirmPromptMode);

        Press(window, PhysicalKey.Escape);

        window.Result.Should().Be(AskPassResult.Cancelled);
    }

    [AvaloniaTest]
    public void The_host_key_question_should_answer_yes_on_Yes_and_give_up_on_No()
    {
        FormAskPass window = Open(HostKeyPrompt, null);

        window.Input.Should().BeNull();
        Focused(window).Should().BeSameAs(window.Buttons.Single(button => button.IsDefault));
        Press(window, PhysicalKey.Enter);
        window.Result.Should().Be(new AskPassResult(0, "yes"));

        FormAskPass declined = Open(HostKeyPrompt, null);
        Click(declined, declined.Buttons.Single(button => (MessageBoxResult)button.Tag! == MessageBoxResult.No));
        declined.Result.Should().Be(AskPassResult.Cancelled);
    }

    [AvaloniaTest]
    [TestCase(HostKeyPrompt, null)]
    [TestCase("Allow use of key?", AskPassRequest.ConfirmPromptMode)]
    [TestCase("Confirm user presence for key ED25519-SK SHA256:abc", AskPassRequest.NoticePromptMode)]
    public void The_focused_button_should_carry_the_question_to_a_screen_reader(string prompt, string? promptMode)
    {
        FormAskPass window = Open(prompt, promptMode);

        Button focused = Focused(window).Should().BeOfType<Button>().Subject;
        AutomationPeer peer = ControlAutomationPeer.CreatePeerForElement(focused);
        peer.GetName().Should().NotBeNullOrEmpty();
        peer.GetHelpText().Should().Be(prompt);
    }

    [AvaloniaTest]
    public void A_notice_should_show_only_OK_which_exits_0()
    {
        FormAskPass window = Open("Confirm user presence for key ED25519-SK SHA256:abc", AskPassRequest.NoticePromptMode);

        window.Input.Should().BeNull();
        window.Buttons.Should().ContainSingle();
        Focused(window).Should().BeSameAs(window.Buttons[0]);
        Press(window, PhysicalKey.Enter);

        window.Result.Should().Be(new AskPassResult(0, null));
    }

    [AvaloniaTest]
    public void The_prompt_should_have_a_taskbar_entry_and_a_title_because_it_has_no_owner()
    {
        FormAskPass window = Open(PassphrasePrompt, null);

        window.ShowInTaskbar.Should().BeTrue();
        window.Title.Should().Be(FormAskPassViewModel.Title);
        window.Owner.Should().BeNull();
        window.WindowStartupLocation.Should().Be(WindowStartupLocation.CenterScreen);
        window.IsActive.Should().BeTrue();
        X11Properties.GetNetWmWindowType(window).Should().Be(X11NetWmWindowType.Dialog);
    }

    [AvaloniaTest]
    public void The_input_should_be_named_by_the_prompt_for_assistive_technology()
    {
        FormAskPass window = Open(PassphrasePrompt, null);

        global::Avalonia.Automation.AutomationProperties.GetName(window.Input!).Should().Be(PassphrasePrompt);
        global::Avalonia.Automation.AutomationProperties.GetLabeledBy(window.Input!).Should().BeSameAs(window.PromptText);
    }

    [AvaloniaTest]
    public void Screenshots_light_and_dark()
    {
        foreach ((ThemeId theme, string name) in new[] { (ThemeId.DefaultLight, "light"), (ThemeId.DefaultDark, "dark") })
        {
            AppThemes.Pin(theme);
            FormAskPass passphrase = Open(PassphrasePrompt, null);
            passphrase.KeyTextInput("secret");
            Pump();
            Screenshots.Save(passphrase, $"GE-016-FormAskPass-linux-{name}-passphrase");

            FormAskPass hostKey = Open(HostKeyPrompt, null);
            Screenshots.Save(hostKey, $"GE-016-FormAskPass-linux-{name}-hostkey");
        }
    }

    private FormAskPass Open(string prompt, string? promptMode, DesktopEnvironment? environment = null)
    {
        AskPassRequest request = new(prompt, AskPassRequest.GetMode(prompt, promptMode));
        FormAskPass window = new(new FormAskPassViewModel(request), environment ?? Linux, new MessageBoxTexts(translationName: null));
        _opened.Add(window);
        window.Show();
        Pump();
        return window;
    }

    private static object? Focused(Window window) => window.FocusManager?.GetFocusedElement();

    private static void Press(Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        Pump();
    }

    private static void Click(Window window, Control control)
    {
        Point centre = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)
            ?? throw new InvalidOperationException("The control is not in the window.");
        window.MouseMove(centre);
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        Pump();
    }

    private static void Pump()
    {
        for (int i = 0; i < DispatcherPasses; i++)
        {
            Dispatcher.UIThread.RunJobs();
        }
    }
}
