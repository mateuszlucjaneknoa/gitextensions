using GitCommands.Settings;
using GitUI.Avalonia.Platform;

namespace GitUI.AvaloniaTests.Platform;

[TestFixture]
public sealed class DesktopSettingsFactoryTests
{
    // §7.5: macOS "Show scroll bars: automatically" (the default) hides them until used.
    [TestCase(DesktopPlatform.MacOS, true)]
    [TestCase(DesktopPlatform.Linux, false)]
    [TestCase(DesktopPlatform.Windows, false)]
    public void DefaultsFor_should_hide_scroll_bars_until_used_only_on_macOS(DesktopPlatform platform, bool overlay)
    {
        DesktopSettingsFactory.DefaultsFor(new DesktopEnvironment(platform)).OverlayScrollBars.Should().Be(overlay);
    }

    [Test]
    public void Create_on_macOS_should_start_with_auto_hiding_scroll_bars()
    {
        using IDesktopSettings settings = DesktopSettingsFactory.Create(new DesktopEnvironment(DesktopPlatform.MacOS));

        settings.Current.OverlayScrollBars.Should().BeTrue();
    }
}
