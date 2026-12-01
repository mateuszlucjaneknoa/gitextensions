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
}
