using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Settings;

namespace GitExtensions.ExtensibilityTests.Settings;

[TestFixture]
public sealed class SettingsSourceFontTests
{
    private const string FontSetting = "font";

    [Test]
    public void GetFont_should_return_null_for_an_unset_setting_meaning_the_platform_font()
    {
        new MemorySettingsSource().GetFont(FontSetting).Should().BeNull();
    }

    [Test]
    public void SetFont_and_GetFont_should_round_trip()
    {
        MemorySettingsSource settings = new();
        FontDescriptor font = new("DejaVu Sans Mono", 10, Bold: true);

        settings.SetFont(FontSetting, font);

        settings.GetFont(FontSetting).Should().Be(font);
    }

    [Test]
    public void SetFont_null_should_remove_the_setting()
    {
        MemorySettingsSource settings = new();
        settings.SetFont(FontSetting, new FontDescriptor("Noto Sans", 9));

        settings.SetFont(FontSetting, null);

        settings.GetValue(FontSetting).Should().BeNull();
        settings.GetFont(FontSetting).Should().BeNull();
    }

    private sealed class MemorySettingsSource : SettingsSource
    {
        private readonly Dictionary<string, string?> _values = [];

        public override string? GetValue(string name) => _values.GetValueOrDefault(name);

        public override void SetValue(string name, string? value) => _values[name] = value;
    }
}
