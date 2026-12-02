namespace GitUI.AvaloniaTests.Acceptance.GE005;

/// <summary>
///  GE-005 AC1: the translation engine's tests run on Linux, isolated from the user's settings. This project loads
///  GitCommands (through ResourceManager), so it must run Git Extensions in portable mode like the other test projects.
/// </summary>
[TestFixture]
public sealed class TestIsolationAcceptanceTests
{
    // The product's documented portable-mode marker (AppSettings.IsPortable). AppSettings itself is not touched here:
    // without the marker, its static constructor would create the user's real ~/.config/gitextensions.
    private const string PortableMarkerFileName = "GitExtensions.portable";

    // AC1: the test output folder holds the portable marker, so any test that reaches AppSettings keeps its settings there.
    [Test]
    public void AC1_TestOutputFolder_HasThePortableMarker()
    {
        File.Exists(Path.Join(AppContext.BaseDirectory, PortableMarkerFileName)).Should().BeTrue();
    }
}
