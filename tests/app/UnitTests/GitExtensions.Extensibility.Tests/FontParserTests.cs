using GitExtensions.Extensibility;

namespace GitUIPluginInterfacesTests;

public class FontParserTests
{
    private static readonly FontDescriptor _defaultFont = new("Arial", 9);

    [TestCase(false, false, "Arial;9;_IC_;0;0")]
    [TestCase(true, false, "Arial;9;_IC_;1;0")]
    [TestCase(false, true, "Arial;9;_IC_;0;1")]
    [TestCase(true, true, "Arial;9;_IC_;1;1")]
    public void AsString_should_persist_font_with_styles(bool bold, bool italic, string? serialised)
    {
        FontDescriptor font = new("Arial", 9, bold, italic);
        font.AsString().Should().Be(serialised);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("\t")]
    public void Parse_should_return_default_if_null_or_empty(string? serialised)
    {
        FontDescriptor? font = serialised.Parse(_defaultFont);

        font.Should().Be(_defaultFont);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("Arial")]
    [TestCase("Courier;abc")]
    public void Parse_should_return_null_for_unset_or_invalid_text_without_default(string? serialised)
    {
        // null means "the platform's font", resolved by the front end
        serialised.Parse(defaultValue: null).Should().BeNull();
    }

    [TestCase("Arial")]
    [TestCase("Arial;")]
    public void Parse_should_return_default_if_less_then_two_parts(string? serialised)
    {
        FontDescriptor? font = serialised.Parse(_defaultFont);

        font.Should().Be(_defaultFont);
    }

    [TestCase(";9")]
    [TestCase("Arial;0")]
    [TestCase("Arial;-1")]
    [TestCase("Arial;abc")]
    public void Parse_should_return_default_if_invalid(string? serialised)
    {
        FontDescriptor? font = serialised.Parse(_defaultFont);

        font.Should().Be(_defaultFont);
    }

    [TestCase("Courier;8.25;", "Courier", 8.25f, false, false)]
    [TestCase("Courier;12;_IC_", "Courier", 12f, false, false)]
    [TestCase("Courier;11,3;", "Courier", 11.3f, false, false)]
    [TestCase("Courier;11,3;ru", "Courier", 11.3f, false, false)]
    [TestCase("Courier;12;_IC_;0;0", "Courier", 12f, false, false)]
    [TestCase("Courier;12;_IC_;1;0", "Courier", 12f, true, false)]
    [TestCase("Courier;12;_IC_;0;1", "Courier", 12f, false, true)]
    [TestCase("Courier;12;_IC_;1;1", "Courier", 12f, true, true)]
    public void Parse_should_parse(string? serialised, string name, float size, bool bold, bool italic)
    {
        FontDescriptor? font = serialised.Parse(_defaultFont);

        font.Should().NotBe(_defaultFont);
        font.Should().Be(new FontDescriptor(name, size, bold, italic));
    }

    [TestCase("DejaVu Sans Mono", 10.5f, false, false)]
    [TestCase("Noto Sans", 11f, true, true)]
    public void AsString_and_Parse_should_round_trip(string family, float size, bool bold, bool italic)
    {
        FontDescriptor font = new(family, size, bold, italic);

        font.AsString().Parse(defaultValue: null).Should().Be(font);
    }
}
