using GitExtensions.Extensibility.UI;
using NSubstitute;

namespace GitExtensions.ExtensibilityTests.UI;

[TestFixture]
public sealed class MessageBoxServiceExtensionsTests
{
    private const string Text = "text";
    private const string Caption = "caption";

    private IMessageBoxService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _service = Substitute.For<IMessageBoxService>();
    }

    [Test]
    public async Task ShowErrorAsync_should_show_an_error_with_OK()
    {
        object owner = new();

        await _service.ShowErrorAsync(owner, Text);

        await _service.Received(1).ShowAsync(owner, Text, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxResult.None, false);
    }

    [Test]
    public async Task ShowErrorAsync_should_use_the_given_caption()
    {
        await _service.ShowErrorAsync(owner: null, Text, Caption);

        await _service.Received(1).ShowAsync(null, Text, Caption, MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxResult.None, false);
    }

    [TestCase(MessageBoxResult.Yes, ExpectedResult = true)]
    [TestCase(MessageBoxResult.No, ExpectedResult = false)]
    [TestCase(MessageBoxResult.None, ExpectedResult = false)]
    public async Task<bool> ConfirmAsync_should_return_true_only_for_Yes(MessageBoxResult result)
    {
        _service.ShowAsync(Arg.Any<object?>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<MessageBoxButtons>(), Arg.Any<MessageBoxIcon>(), Arg.Any<MessageBoxResult>(), Arg.Any<bool>())
            .Returns(result);

        return await _service.ConfirmAsync(owner: null, Text, Caption);
    }

    [Test]
    public async Task ConfirmAsync_should_name_the_default_by_result_and_pass_the_destructive_flag()
    {
        await _service.ConfirmAsync(owner: null, Text, Caption, MessageBoxIcon.Warning, MessageBoxResult.No, isDestructive: true);

        await _service.Received(1).ShowAsync(null, Text, Caption, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxResult.No, true);
    }

    [Test]
    public async Task ConfirmAsync_should_default_to_Yes_and_not_destructive()
    {
        await _service.ConfirmAsync(owner: null, Text, Caption);

        await _service.Received(1).ShowAsync(null, Text, Caption, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxResult.Yes, false);
    }
}
