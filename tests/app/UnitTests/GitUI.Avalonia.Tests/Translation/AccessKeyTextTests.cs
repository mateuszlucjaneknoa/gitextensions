using GitUI.Avalonia.Translation;

namespace GitUI.AvaloniaTests.Translation;

[TestFixture]
public sealed class AccessKeyTextTests
{
    [TestCase("&Start", "_Start")]
    [TestCase("E&xit", "E_xit")]
    [TestCase("Fetch && prune", "Fetch & prune")]
    [TestCase("my_branch", "my__branch")]
    [TestCase("No marker", "No marker")]
    [TestCase("", "")]
    public void FromWinForms_should_convert_access_keys(string winForms, string expected)
    {
        AccessKeyText.FromWinForms(winForms).Should().Be(expected);
    }

    [TestCase("E&xit", "Exit")]
    [TestCase("Fetch && prune", "Fetch & prune")]
    [TestCase("my_branch", "my_branch")]
    public void StripWinForms_should_remove_access_keys(string winForms, string expected)
    {
        AccessKeyText.StripWinForms(winForms).Should().Be(expected);
    }

    [TestCase("&Start")]
    [TestCase("Fetch && prune")]
    [TestCase("my_branch")]
    public void ToWinForms_should_reverse_FromWinForms(string winForms)
    {
        AccessKeyText.ToWinForms(AccessKeyText.FromWinForms(winForms)).Should().Be(winForms);
    }

    [TestCase("&Start", true, "_Start")]
    [TestCase("&Start", false, "Start")]
    [TestCase("my_branch && more", false, "my__branch & more")]
    [TestCase("my_branch", true, "my__branch")]
    public void ForDisplay_should_show_access_keys_only_where_the_platform_has_them(string winForms, bool showAccessKeys, string expected)
    {
        AccessKeyText.ForDisplay(winForms, showAccessKeys).Should().Be(expected);
    }
}
