using GitCommands.Settings;
using GitExtensions.Extensibility.UI;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;

namespace GitUI.AvaloniaTests.Dialogs;

[TestFixture]
public sealed class DialogButtonLayoutTests
{
    private static readonly DesktopEnvironment _gnome = new(DesktopPlatform.Linux);
    private static readonly DesktopEnvironment _kde = new(DesktopPlatform.Linux, IsKde: true);
    private static readonly DesktopEnvironment _macOS = new(DesktopPlatform.MacOS);
    private static readonly DesktopEnvironment _windows = new(DesktopPlatform.Windows);

    private static IEnumerable<TestCaseData> Orders()
    {
        yield return new TestCaseData(_gnome, MessageBoxButtons.OKCancel, "Cancel OK");
        yield return new TestCaseData(_macOS, MessageBoxButtons.OKCancel, "Cancel OK");
        yield return new TestCaseData(_kde, MessageBoxButtons.OKCancel, "OK Cancel");
        yield return new TestCaseData(_windows, MessageBoxButtons.OKCancel, "OK Cancel");
        yield return new TestCaseData(_gnome, MessageBoxButtons.YesNo, "No Yes");
        yield return new TestCaseData(_kde, MessageBoxButtons.YesNo, "Yes No");
        yield return new TestCaseData(_gnome, MessageBoxButtons.YesNoCancel, "No Cancel Yes");
        yield return new TestCaseData(_macOS, MessageBoxButtons.YesNoCancel, "No Cancel Yes");
        yield return new TestCaseData(_kde, MessageBoxButtons.YesNoCancel, "Yes No Cancel");
        yield return new TestCaseData(_gnome, MessageBoxButtons.RetryCancel, "Cancel Retry");
        yield return new TestCaseData(_gnome, MessageBoxButtons.OK, "OK");
    }

    [TestCaseSource(nameof(Orders))]
    public void Create_should_order_the_buttons_by_platform(DesktopEnvironment environment, MessageBoxButtons buttons, string expected)
    {
        string.Join(' ', DialogButtonLayout.Create(buttons, MessageBoxResult.None, isDestructive: false, environment).All).Should().Be(expected);
    }

    [Test]
    public void Create_should_set_the_alternative_No_apart_on_the_left_on_macOS_and_GNOME()
    {
        DialogButtonLayout.Create(MessageBoxButtons.YesNoCancel, MessageBoxResult.None, false, _macOS).Leading.Should().Be(MessageBoxResult.No);
        DialogButtonLayout.Create(MessageBoxButtons.YesNoCancel, MessageBoxResult.None, false, _kde).Leading.Should().Be(MessageBoxResult.None);
    }

    [TestCase(MessageBoxButtons.OKCancel, MessageBoxResult.OK)]
    [TestCase(MessageBoxButtons.YesNo, MessageBoxResult.Yes)]
    [TestCase(MessageBoxButtons.RetryCancel, MessageBoxResult.Retry)]
    public void Create_should_default_to_the_affirmative_button(MessageBoxButtons buttons, MessageBoxResult expected)
    {
        DialogButtonLayout.Create(buttons, MessageBoxResult.None, isDestructive: false, _gnome).Default.Should().Be(expected);
    }

    [Test]
    public void Create_should_use_the_requested_default()
    {
        DialogButtonLayout.Create(MessageBoxButtons.YesNo, MessageBoxResult.No, isDestructive: false, _gnome).Default.Should().Be(MessageBoxResult.No);
    }

    [TestCase(MessageBoxButtons.YesNo, MessageBoxResult.Yes, MessageBoxResult.No)]
    [TestCase(MessageBoxButtons.YesNo, MessageBoxResult.None, MessageBoxResult.No)]
    [TestCase(MessageBoxButtons.OKCancel, MessageBoxResult.OK, MessageBoxResult.Cancel)]
    [TestCase(MessageBoxButtons.YesNoCancel, MessageBoxResult.Yes, MessageBoxResult.Cancel)]
    [TestCase(MessageBoxButtons.OK, MessageBoxResult.OK, MessageBoxResult.None)]
    public void Create_should_never_default_to_a_destructive_action(MessageBoxButtons buttons, MessageBoxResult requested, MessageBoxResult expected)
    {
        DialogButtonLayout.Create(buttons, requested, isDestructive: true, _gnome).Default.Should().Be(expected);
    }

    [TestCase(MessageBoxButtons.OK, MessageBoxResult.OK)]
    [TestCase(MessageBoxButtons.OKCancel, MessageBoxResult.Cancel)]
    [TestCase(MessageBoxButtons.YesNoCancel, MessageBoxResult.Cancel)]
    [TestCase(MessageBoxButtons.YesNo, MessageBoxResult.None)]
    public void Create_should_map_Esc_to_the_cancel_answer(MessageBoxButtons buttons, MessageBoxResult expected)
    {
        DialogButtonLayout.Create(buttons, MessageBoxResult.None, isDestructive: false, _gnome).Cancel.Should().Be(expected);
    }
}
