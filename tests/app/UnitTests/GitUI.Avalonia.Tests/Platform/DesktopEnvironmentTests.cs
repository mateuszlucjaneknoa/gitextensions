using GitCommands.Settings;
using GitUI.Avalonia.Platform;

namespace GitUI.AvaloniaTests.Platform;

[TestFixture]
public sealed class DesktopEnvironmentTests
{
    [TestCase("KDE", true)]
    [TestCase("ubuntu:GNOME", false)]
    [TestCase("X-Cinnamon", false)]
    [TestCase("kde", true)]
    [TestCase(null, false)]
    public void Detect_should_recognise_KDE_Plasma_on_Linux(string? currentDesktop, bool isKde)
    {
        DesktopEnvironment.Detect(DesktopPlatform.Linux, _ => currentDesktop).IsKde.Should().Be(isKde);
    }

    [Test]
    public void Detect_should_never_report_KDE_on_macOS()
    {
        DesktopEnvironment environment = DesktopEnvironment.Detect(DesktopPlatform.MacOS, _ => "KDE");

        environment.IsKde.Should().BeFalse();
        environment.ShowsAccessKeys.Should().BeFalse();
    }

    [TestCase(DesktopPlatform.Linux, true)]
    [TestCase(DesktopPlatform.Windows, true)]
    [TestCase(DesktopPlatform.MacOS, false)]
    public void ShowsAccessKeys_should_be_false_only_on_macOS(DesktopPlatform platform, bool expected)
    {
        new DesktopEnvironment(platform).ShowsAccessKeys.Should().Be(expected);
    }
}
