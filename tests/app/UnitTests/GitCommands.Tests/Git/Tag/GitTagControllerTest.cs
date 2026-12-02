using System.IO.Abstractions;
using GitCommands.Git;
using GitCommands.Git.Tag;
using GitExtensions.Extensibility.Git;
using NSubstitute;

namespace GitCommandsTests.Git.Tag;
public class GitTagControllerTest
{
    private readonly string _workingDir = TestContext.CurrentContext.TestDirectory;
    private string _tagMessageFile = null!;
    private IGitTagController _controller = null!;
    private IFileSystem _fileSystem = null!;
    private IGitUICommands _uiCommands = null!;

    [SetUp]
    public void Setup()
    {
        _tagMessageFile = Path.Combine(_workingDir, "TAGMESSAGE");

        _fileSystem = Substitute.For<IFileSystem>();
        _fileSystem.File.Returns(Substitute.For<FileBase>());

        _uiCommands = Substitute.For<IGitUICommands>();
        _uiCommands.Module.WorkingDir.Returns(_workingDir);
        _uiCommands.Module.GetPathForGitExecution(_tagMessageFile).Returns(_tagMessageFile);

        _controller = new GitTagController(_uiCommands, _fileSystem);
    }

    [Test]
    public async Task CreateTagWithMessagePassesANullOwnerThrough()
    {
        // The owner is an opaque front-end window; null means the active window.
        GitCreateTagArgs args = CreateAnnotatedTagArgs();

        await _controller.CreateTagAsync(args, owner: null);

        await _uiCommands.Received(1).StartCommandLineProcessDialogAsync(Arg.Is<object?>(owner => owner == null), Arg.Is<IGitCommand>(cmd => cmd.Arguments.StartsWith("tag")));
    }

    [Test]
    public async Task CreateTagWithMessageWritesTagMessageFile()
    {
        GitCreateTagArgs args = CreateAnnotatedTagArgs();

        await _controller.CreateTagAsync(args, CreateTestingWindow());

        _fileSystem.File.Received(1).WriteAllText(_tagMessageFile, "hello world");
    }

    [Test]
    [TestCase(true)]
    [TestCase(false)]
    public async Task CreateTagWithMessageDeletesTheTemporaryFileForUiResult(bool uiResult)
    {
        GitCreateTagArgs args = CreateAnnotatedTagArgs();

        _fileSystem.File.Exists(Arg.Is<string>(s => s != null)).Returns(true);

        _uiCommands.StartCommandLineProcessDialogAsync(Arg.Any<object?>(), Arg.Is<IGitCommand>(cmd => cmd.Arguments.StartsWith("tag")))
            .Returns(uiResult);

        (await _controller.CreateTagAsync(args, CreateTestingWindow())).Should().Be(uiResult);

        _fileSystem.File.Received(1).Delete(_tagMessageFile);
    }

    [Test]
    public async Task PassesCreatedArgsAndWindowToCommands()
    {
        GitCreateTagArgs args = CreateAnnotatedTagArgs();
        object window = CreateTestingWindow();

        await _controller.CreateTagAsync(args, window);

        await _uiCommands.Received(1).StartCommandLineProcessDialogAsync(window, Arg.Is<IGitCommand>(cmd => cmd.Arguments.StartsWith("tag")));
    }

    private static object CreateTestingWindow()
    {
        return new object();
    }

    private static GitCreateTagArgs CreateAnnotatedTagArgs()
    {
        return new GitCreateTagArgs("tagname", ObjectId.Random(), TagOperation.Annotate, "hello world");
    }
}
