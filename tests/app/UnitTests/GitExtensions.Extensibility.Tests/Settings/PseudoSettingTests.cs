using GitExtensions.Extensibility.Settings;

namespace GitExtensions.ExtensibilityTests.Settings;

[TestFixture]
public sealed class PseudoSettingTests
{
    [Test]
    public void PseudoSetting_should_be_single_line_without_height()
    {
        PseudoSetting setting = new("Generate a token", "Token");

        setting.Text.Should().Be("Generate a token");
        setting.Caption.Should().Be("Token");
        setting.Height.Should().BeNull();
        setting.IsMultiline.Should().BeFalse();
    }

    [Test]
    public void PseudoSetting_should_be_multiline_with_height()
    {
        PseudoSetting setting = new("Restart needed", height: 40);

        setting.Height.Should().Be(40);
        setting.IsMultiline.Should().BeTrue();
    }
}
