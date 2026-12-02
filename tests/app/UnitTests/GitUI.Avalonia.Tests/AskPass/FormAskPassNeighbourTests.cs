using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using GitCommands.Settings;
using GitExtensions.Extensibility.UI;
using GitUI.AskPass;
using GitUI.Avalonia.AskPass;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;

namespace GitUI.AvaloniaTests.AskPass;

/// <summary>Neighbour cases of the askpass prompt with real key presses (P10, G12).</summary>
[TestFixture]
public sealed class FormAskPassNeighbourTests
{
    private const int DispatcherPasses = 5;
    private const int LongPromptLength = 20_000;
    private const double MaxPromptWidth = 520;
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
    }

    [AvaloniaTest]
    public void D51_a_prompt_with_an_input_should_not_repeat_the_question_as_help_text_on_the_buttons()
    {
        FormAskPass window = Open("Enter passphrase: ", null);

        window.Buttons.Should().OnlyContain(button => string.IsNullOrEmpty(AutomationProperties.GetHelpText(button)));
        AutomationProperties.GetHelpText(window).Should().Be("Enter passphrase: ");
    }

    [AvaloniaTest]
    public void D51_every_button_without_an_input_and_the_window_should_carry_the_question()
    {
        const string Prompt = "Allow use of key?";

        FormAskPass window = Open(Prompt, "confirm");

        window.Buttons.Should().HaveCount(2).And.OnlyContain(button => AutomationProperties.GetHelpText(button) == Prompt);
        AutomationProperties.GetHelpText(window).Should().Be(Prompt);
    }

    [AvaloniaTest]
    public void AC2_Enter_on_an_empty_input_should_accept_an_empty_answer()
    {
        FormAskPass window = Open("Enter passphrase: ", null);

        Press(window, PhysicalKey.Enter);

        window.Result.Should().Be(new AskPassResult(0, string.Empty));
    }

    [AvaloniaTest]
    public void AC3_Tab_to_Cancel_and_Enter_should_cancel_and_not_accept_the_typed_text()
    {
        FormAskPass window = Open("Enter passphrase: ", null);
        window.KeyTextInput("secret");

        Press(window, PhysicalKey.Tab);
        Focused(window).Should().BeSameAs(window.Buttons[0]);
        Press(window, PhysicalKey.Enter);

        window.Result.Should().Be(AskPassResult.Cancelled);
        window.IsVisible.Should().BeFalse();
    }

    [AvaloniaTest]
    public void AC3_Esc_in_a_user_name_prompt_should_cancel()
    {
        FormAskPass window = Open("Username for 'https://example.com': ", null);
        window.Input!.PasswordChar.Should().Be(default(char));
        window.KeyTextInput("alice");

        Press(window, PhysicalKey.Escape);

        window.Result.Should().Be(AskPassResult.Cancelled);
    }

    [AvaloniaTest]
    public void A_very_long_prompt_should_wrap_within_the_maximum_width_and_keep_the_buttons()
    {
        FormAskPass window = Open("Enter passphrase for key '" + new string('k', LongPromptLength) + "': ", null);

        window.PromptText.Bounds.Width.Should().BeLessThanOrEqualTo(MaxPromptWidth);
        window.Buttons.Should().HaveCount(2);
        Press(window, PhysicalKey.Enter);
        window.Result.ExitCode.Should().Be(0);
    }

    [AvaloniaTest]
    public void A_prompt_with_non_ASCII_text_should_show_it_unchanged()
    {
        const string Prompt = "Hasło dla klucza 'żółć': ";

        FormAskPass window = Open(Prompt, null);

        window.PromptText.Text.Should().Be(Prompt);
    }

    [AvaloniaTest]
    public void The_host_key_question_with_Tab_to_No_and_Enter_should_give_up()
    {
        FormAskPass window = Open("Are you sure you want to continue connecting (yes/no/[fingerprint])? ", null);
        MessageBoxResult first = (MessageBoxResult)((Button)Focused(window)!).Tag!;
        first.Should().Be(MessageBoxResult.Yes);

        Press(window, PhysicalKey.Tab);
        ((MessageBoxResult)((Button)Focused(window)!).Tag!).Should().Be(MessageBoxResult.No);
        Press(window, PhysicalKey.Enter);

        window.Result.Should().Be(AskPassResult.Cancelled);
    }

    [AvaloniaTest]
    public void Typing_after_Space_should_keep_the_spaces_in_the_answer()
    {
        FormAskPass window = Open("Enter passphrase: ", null);

        window.KeyTextInput("  a b  ");
        Press(window, PhysicalKey.Enter);

        window.Result.Should().Be(new AskPassResult(0, "  a b  "), "a passphrase is not trimmed");
    }

    private FormAskPass Open(string prompt, string? promptMode)
    {
        AskPassRequest request = new(prompt, AskPassRequest.GetMode(prompt, promptMode));
        FormAskPass window = new(new FormAskPassViewModel(request), Linux, new MessageBoxTexts(translationName: null));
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

    private static void Pump()
    {
        for (int i = 0; i < DispatcherPasses; i++)
        {
            Dispatcher.UIThread.RunJobs();
        }
    }
}
