using GitUI.Theming;

namespace GitUITests.Theming;

[TestFixture]
public sealed class ContrastAdjusterTests
{
    [Test]
    public void ContrastRatio_should_match_WCAG_extremes()
    {
        ContrastAdjuster.ContrastRatio(Color.Black, Color.White).Should().BeApproximately(21, 0.01);
        ContrastAdjuster.ContrastRatio(Color.White, Color.White).Should().BeApproximately(1, 0.001);
    }

    [Test]
    public void ContrastRatio_should_match_a_known_pair()
    {
        // #767676 on white is the well-known 4.54:1 (the lightest grey that passes AA for normal text).
        ContrastAdjuster.ContrastRatio(Color.FromArgb(0x76, 0x76, 0x76), Color.White).Should().BeApproximately(4.54, 0.01);
    }

    [Test]
    public void EnsureContrast_should_keep_a_colour_that_is_already_enough()
    {
        Color black = Color.FromArgb(0, 0, 0);

        ContrastAdjuster.EnsureContrast(black, Color.White, ContrastAdjuster.NormalTextRatio).Should().Be(black);
    }

    [TestCase(0x80, 0x80, 0x80, 0xFF, 0xFF, 0xFF, ContrastAdjuster.NormalTextRatio)]
    [TestCase(0x6D, 0x6D, 0x6D, 0xF0, 0xF0, 0xF0, ContrastAdjuster.NormalTextRatio)]
    [TestCase(0x80, 0x80, 0x80, 0x1E, 0x1E, 0x1E, ContrastAdjuster.NormalTextRatio)]
    [TestCase(0x99, 0x99, 0x99, 0xFF, 0xFF, 0xFF, ContrastAdjuster.SecondaryTextRatio)]
    [TestCase(0x30, 0x80, 0xFF, 0xFF, 0xFF, 0xFF, ContrastAdjuster.NonTextRatio)]
    public void EnsureContrast_should_reach_the_ratio_on_light_and_dark_backgrounds(int r, int g, int b, int br, int bg, int bb, double ratio)
    {
        Color background = Color.FromArgb(br, bg, bb);

        Color adjusted = ContrastAdjuster.EnsureContrast(Color.FromArgb(r, g, b), background, ratio);

        ContrastAdjuster.ContrastRatio(adjusted, background).Should().BeGreaterThanOrEqualTo(ratio);
    }

    [Test]
    public void EnsureContrast_should_move_toward_white_on_a_dark_background()
    {
        Color adjusted = ContrastAdjuster.EnsureContrast(Color.FromArgb(0x60, 0x60, 0x60), Color.FromArgb(0x1E, 0x1E, 0x1E), ContrastAdjuster.NormalTextRatio);

        adjusted.R.Should().BeGreaterThan(0x60);
    }
}
