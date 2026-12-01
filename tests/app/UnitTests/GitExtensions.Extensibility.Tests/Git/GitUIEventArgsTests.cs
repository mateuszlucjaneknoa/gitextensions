using GitExtensions.Extensibility.Git;
using NSubstitute;

namespace GitExtensions.ExtensibilityTests.Git;

[TestFixture]
public sealed class GitUIEventArgsTests
{
    [Test]
    public void Owner_should_be_the_opaque_object_passed_in()
    {
        object owner = new();
        IGitUICommands commands = Substitute.For<IGitUICommands>();

        GitUIPostActionEventArgs args = new(owner, commands, actionDone: true);

        args.Owner.Should().BeSameAs(owner);
        args.GitUICommands.Should().BeSameAs(commands);
        args.ActionDone.Should().BeTrue();
        args.Cancel.Should().BeFalse();
    }
}
