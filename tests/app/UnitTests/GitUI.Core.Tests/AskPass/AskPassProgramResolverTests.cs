using GitUI.AskPass;

namespace GitUITests.AskPass;

[TestFixture]
public sealed class AskPassProgramResolverTests
{
    private const string AppDirectory = "/opt/gitextensions/";
    private const string AppHost = "/opt/gitextensions/GitExtensions.Avalonia";

    [Test]
    public void Resolve_should_prefer_the_app_host_next_to_the_app()
    {
        AskPassProgramResolver.Resolve(AppDirectory, "/usr/bin/dotnet", path => path == AppHost, isWindows: false).Should().Be(AppHost);
    }

    [Test]
    public void Resolve_should_use_the_process_when_it_is_the_app_itself()
    {
        const string processPath = "/home/user/apps/gitextensions/GitExtensions.Avalonia";

        AskPassProgramResolver.Resolve(AppDirectory, processPath, _ => false, isWindows: false).Should().Be(processPath);
    }

    [TestCase("/usr/bin/dotnet", false)]
    [TestCase("/usr/share/dotnet/dotnet", false)]
    [TestCase("C:/Program Files/dotnet/dotnet.exe", true)]
    [TestCase("C:/Program Files/dotnet/DOTNET.EXE", true)]
    public void Resolve_should_never_return_the_dotnet_host_when_the_app_host_is_missing(string processPath, bool isWindows)
    {
        // ssh and git pass only the prompt: "dotnet <prompt>" cannot work.
        AskPassProgramResolver.Resolve(AppDirectory, processPath, _ => false, isWindows).Should().BeNull();
    }

    [Test]
    public void Resolve_without_any_path_should_return_null()
    {
        AskPassProgramResolver.Resolve(baseDirectory: null, processPath: null, _ => true, isWindows: false).Should().BeNull();
    }

    [Test]
    public void Resolve_on_Windows_should_look_for_the_exe()
    {
        List<string> checkedPaths = [];

        bool FileExists(string path)
        {
            checkedPaths.Add(path);
            return true;
        }

        AskPassProgramResolver.Resolve("C:/GitExtensions", "C:/Program Files/dotnet/dotnet.exe", FileExists, isWindows: true)
            .Should().Be("C:/GitExtensions/GitExtensions.Avalonia.exe");
        checkedPaths.Should().Equal("C:/GitExtensions/GitExtensions.Avalonia.exe");
    }
}
