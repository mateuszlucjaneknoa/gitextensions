using GitUI;

namespace GitUITests;

[TestFixture]
public sealed class SplitterLayoutTests
{
    private const int Width = 6;
    private static readonly SplitterDefinition _left = new("MainSplitContainer", FixedPanel.Panel1, Size: 923, Distance: 260, Width);
    private static readonly SplitterDefinition _right = new("RevisionsSplitContainer", FixedPanel.Panel2, Size: 650, Distance: 137, Width);
    private static readonly SplitterDefinition _ratio = new("RightSplitContainer", FixedPanel.None, Size: 502, Distance: 209, Width);

    [Test]
    public void A_fixed_first_side_should_keep_its_stored_pixels_and_give_the_rest_to_the_other()
    {
        SplitterLayout.Lengths(_left, new SplitterState(1200, 300, null, null))
            .Should().Be((PanelLength.Pixel(300), PanelLength.Star(1)));
    }

    [Test]
    public void A_fixed_second_side_should_keep_its_stored_pixels()
    {
        SplitterLayout.Lengths(_right, new SplitterState(1000, 400, null, null))
            .Should().Be((PanelLength.Star(1), PanelLength.Pixel(1000 - 400 - Width)));
    }

    [Test]
    public void Without_a_fixed_side_both_sides_should_keep_the_stored_ratio()
    {
        SplitterLayout.Lengths(_ratio, new SplitterState(800, 300, null, null))
            .Should().Be((PanelLength.Star(300), PanelLength.Star(800 - 300 - Width)));
    }

    [Test]
    public void Nothing_stored_should_give_the_Designer_layout()
    {
        SplitterLayout.Lengths(_left, SplitterState.None).Should().Be((PanelLength.Pixel(260), PanelLength.Star(1)));
        SplitterLayout.Lengths(_ratio, SplitterState.None).Should().Be((PanelLength.Star(209), PanelLength.Star(502 - 209 - Width)));
    }

    [TestCase(0, 100)]
    [TestCase(500, 0)]
    [TestCase(500, 500)]
    [TestCase(500, 497)]
    [TestCase(-10, 5)]
    public void A_stored_position_that_does_not_fit_should_give_the_Designer_layout(int size, int distance)
    {
        SplitterLayout.Lengths(_left, new SplitterState(size, distance, null, null)).Should().Be((PanelLength.Pixel(260), PanelLength.Star(1)));
    }

    [Test]
    public void Collapsed_states_should_be_stored_else_the_Designer_ones()
    {
        SplitterDefinition collapsed = _left with { Panel2Collapsed = true };

        SplitterLayout.IsPanel2Collapsed(collapsed, SplitterState.None).Should().BeTrue();
        SplitterLayout.IsPanel2Collapsed(collapsed, new SplitterState(null, null, null, false)).Should().BeFalse();
        SplitterLayout.IsPanel1Collapsed(_left, new SplitterState(null, null, true, null)).Should().BeTrue();
        SplitterLayout.IsPanel1Collapsed(_left, SplitterState.None).Should().BeFalse();
    }

    [Test]
    public void Capture_should_store_what_Lengths_restores()
    {
        SplitterState state = SplitterLayout.Capture(_right, first: 612.4, second: 381.6, panel1Collapsed: false, panel2Collapsed: false);

        state.Should().Be(new SplitterState(612 + Width + 382, 612, false, false));
        SplitterLayout.Lengths(_right, state).Second.Should().Be(PanelLength.Pixel(382));
    }

    [Test]
    public void Stored_lengths_should_be_device_independent_pixels()
    {
        SplitterLayout.StoredDpi.Should().Be(96);
    }

    [TestCase(900, 923, 923 - Width - 25)]
    [TestCase(300, 923, 300)]
    [TestCase(100, 923, 192)]
    public void A_fixed_first_side_should_be_clamped_to_both_minimums(double stored, double total, double expected)
    {
        SplitterDefinition main = _left with { Panel1MinSize = 192 };

        SplitterLayout.ClampFixedSide(main, stored, total).Should().Be(expected);
    }

    [Test]
    public void A_fixed_second_side_should_leave_the_first_its_minimum()
    {
        SplitterLayout.ClampFixedSide(_right, fixedLength: 640, total: 650).Should().Be(650 - Width - SplitterDefinition.DefaultMinSize);
    }

    [Test]
    public void Minimums_should_default_to_the_WinForms_25()
    {
        _left.Panel1MinSize.Should().Be(25);
        _left.Panel2MinSize.Should().Be(25);
    }
}
