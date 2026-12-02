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

    private static readonly string[] _crossPlatformTools = ["kdiff3", "meld", "vscode", "p4merge", "smerge", "bc"];
    private static readonly string[] _windowsOnlyTools = ["TortoiseGitIDiff", "tortoisediff", "tortoisemerge", "winmerge", "vsdiffmerge", "bc3"];
    private const string MacOSOnlyTool = "opendiff";
    private const string NotOnLinuxTool = "araxis";

    [TestCase(DiffMergeToolType.Diff)]
    [TestCase(DiffMergeToolType.Merge)]
    public void All_on_Linux_should_offer_the_cross_platform_tools_and_no_Windows_or_macOS_only_tool(DiffMergeToolType toolType)
    {
        IEnumerable<string> tools = RegisteredDiffMergeTools.All(toolType, DesktopPlatform.Linux);

        tools.Should().Contain(_crossPlatformTools)
            .And.NotContain(_windowsOnlyTools)
            .And.NotContain(MacOSOnlyTool)
            .And.NotContain(NotOnLinuxTool);
    }

    [TestCase(DiffMergeToolType.Diff)]
    [TestCase(DiffMergeToolType.Merge)]
    public void All_on_macOS_should_add_opendiff_and_offer_no_Windows_only_tool(DiffMergeToolType toolType)
    {
        IEnumerable<string> tools = RegisteredDiffMergeTools.All(toolType, DesktopPlatform.MacOS);

        tools.Should().Contain(_crossPlatformTools)
            .And.Contain(MacOSOnlyTool)
            .And.Contain(NotOnLinuxTool)
            .And.NotContain(_windowsOnlyTools);
    }

    [TestCase(DiffMergeToolType.Diff)]
    [TestCase(DiffMergeToolType.Merge)]
    public void All_on_Windows_should_not_offer_opendiff(DiffMergeToolType toolType)
    {
        RegisteredDiffMergeTools.All(toolType, DesktopPlatform.Windows).Should().NotContain(MacOSOnlyTool);
    }
}
