using GitCommands.DiffMergeTools;
using GitCommands.Settings;

namespace GitCommandsTests.DiffMergeTools;
public class RegisteredDiffMergeToolsTests
{
    [Test]
    public void All_DiffTools()
    {
        IEnumerable<string> tools = RegisteredDiffMergeTools.All(DiffMergeToolType.Diff, DesktopPlatform.Windows);

        tools.Should().BeEquivalentTo("araxis", "bc", "bc3", "diffmerge", "kdiff3", "meld", "p4merge", "semanticmerge", "smerge", "tortoisediff", "TortoiseGitIDiff", "vscode", "vsdiffmerge", "winmerge");
    }

    [Test]
    public void All_MergeTools()
    {
        IEnumerable<string> tools = RegisteredDiffMergeTools.All(DiffMergeToolType.Merge, DesktopPlatform.Windows);

        tools.Should().BeEquivalentTo("araxis", "bc", "bc3", "diffmerge", "kdiff3", "meld", "p4merge", "semanticmerge", "smerge", "tortoisediff", "tortoisemerge", "vscode", "vsdiffmerge", "winmerge");
    }

    [TestCase(DiffMergeToolType.Diff)]
    [TestCase(DiffMergeToolType.Merge)]
    public void All_on_Linux_should_list_the_cross_platform_tools(DiffMergeToolType toolType)
    {
        IEnumerable<string> tools = RegisteredDiffMergeTools.All(toolType, DesktopPlatform.Linux);

        tools.Should().BeEquivalentTo("araxis", "bc", "diffmerge", "kdiff3", "meld", "p4merge", "semanticmerge", "smerge", "vscode");
    }

    [TestCase(DiffMergeToolType.Diff)]
    [TestCase(DiffMergeToolType.Merge)]
    public void All_on_macOS_should_add_opendiff(DiffMergeToolType toolType)
    {
        IEnumerable<string> tools = RegisteredDiffMergeTools.All(toolType, DesktopPlatform.MacOS);

        tools.Should().BeEquivalentTo("araxis", "bc", "diffmerge", "kdiff3", "meld", "opendiff", "p4merge", "semanticmerge", "smerge", "vscode");
    }
}
