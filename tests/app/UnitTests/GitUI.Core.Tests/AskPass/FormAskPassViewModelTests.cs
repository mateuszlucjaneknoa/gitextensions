using GitUI.AskPass;

namespace GitUITests.AskPass;

[TestFixture]
public sealed class FormAskPassViewModelTests
{
    private const string Secret = "correct horse";

    private static FormAskPassViewModel Create(AskPassMode mode) => new(new AskPassRequest("Prompt text: ", mode));

    [TestCase(AskPassMode.Secret, true, true, false)]
    [TestCase(AskPassMode.Text, true, false, false)]
    [TestCase(AskPassMode.Confirm, false, false, true)]
    [TestCase(AskPassMode.HostKey, false, false, true)]
    [TestCase(AskPassMode.Notice, false, false, false)]
    public void Mode_should_decide_the_input_masking_and_question(AskPassMode mode, bool hasInput, bool isMasked, bool isQuestion)
    {
        FormAskPassViewModel viewModel = Create(mode);

        viewModel.HasInput.Should().Be(hasInput);
        viewModel.IsMasked.Should().Be(isMasked);
        viewModel.IsQuestion.Should().Be(isQuestion);
    }

    [TestCase(AskPassMode.Secret)]
    [TestCase(AskPassMode.Text)]
    public void Accept_with_an_input_should_print_the_answer_and_forget_it(AskPassMode mode)
    {
        FormAskPassViewModel viewModel = Create(mode);
        int closeRequests = 0;
        viewModel.CloseRequested += (_, _) => closeRequests++;
        viewModel.Answer = Secret;

        viewModel.Accept();

        viewModel.Result.Should().Be(new AskPassResult(0, Secret));
        viewModel.Answer.Should().BeEmpty();
        closeRequests.Should().Be(1);
    }

    [Test]
    public void Accept_of_the_host_key_question_should_print_yes()
    {
        FormAskPassViewModel viewModel = Create(AskPassMode.HostKey);

        viewModel.Accept();

        viewModel.Result.Should().Be(new AskPassResult(0, "yes"));
    }

    [TestCase(AskPassMode.Confirm)]
    [TestCase(AskPassMode.Notice)]
    public void Accept_without_an_input_should_exit_0_and_print_nothing(AskPassMode mode)
    {
        FormAskPassViewModel viewModel = Create(mode);

        viewModel.Accept();

        viewModel.Result.Should().Be(new AskPassResult(0, null));
    }

    [TestCase(AskPassMode.Secret)]
    [TestCase(AskPassMode.Text)]
    [TestCase(AskPassMode.Confirm)]
    [TestCase(AskPassMode.HostKey)]
    public void Cancel_should_exit_1_and_print_nothing(AskPassMode mode)
    {
        FormAskPassViewModel viewModel = Create(mode);
        viewModel.Answer = Secret;
        int closeRequests = 0;
        viewModel.CloseRequested += (_, _) => closeRequests++;

        viewModel.Cancel();

        viewModel.Result.Should().Be(AskPassResult.Cancelled);
        viewModel.Result.ExitCode.Should().Be(1);
        viewModel.Answer.Should().BeEmpty();
        closeRequests.Should().Be(1);
    }

    [Test]
    public void Result_before_an_answer_should_be_cancelled()
    {
        // Closing the window without a choice gives up.
        Create(AskPassMode.Secret).Result.Should().Be(AskPassResult.Cancelled);
    }
}
