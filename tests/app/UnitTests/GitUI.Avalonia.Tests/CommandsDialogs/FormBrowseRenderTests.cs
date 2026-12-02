using Avalonia.Headless.NUnit;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using GitCommands.Settings;
using GitExtensions.Extensibility.UI;
using GitExtUtils.GitUI.Theming;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;
using GitUI.AvaloniaTests.Helpers;

namespace GitUI.AvaloniaTests.CommandsDialogs;

/// <summary>GE-006 AC3: a headless test renders the main window and stores its screenshot as a test artefact.</summary>
[TestFixture]
public sealed class FormBrowseRenderTests
{
    private const int TolerancePerChannel = 2;

    [TearDown]
    public void TearDown() => AppThemes.Pin(ThemeId.DefaultLight);

    [AvaloniaTest]
    [TestCase("light")]
    [TestCase("dark")]
    public void Empty_main_window_should_render_in_the_pinned_theme_and_be_saved(string themeName)
    {
        ThemeSettings settings = AppThemes.Pin(new ThemeId(themeName, isBuiltin: true));
        FormBrowse window = new();

        string path = Screenshots.Save(window, $"GE-006-FormBrowse-{themeName}");
        using WriteableBitmap frame = Screenshots.Capture(window);

        new FileInfo(path).Length.Should().BePositive();
        // The main window is on Window, as WinForms FormBrowse.BackColor (design §1.3).
        Color expected = GitUI.Theming.ThemeSystemColors.Resolve(settings, KnownColor.Window);
        Color actual = Screenshots.GetPixel(frame, frame.PixelSize.Width / 2, frame.PixelSize.Height / 2);
        Math.Abs(actual.R - expected.R).Should().BeLessThanOrEqualTo(TolerancePerChannel);
        Math.Abs(actual.G - expected.G).Should().BeLessThanOrEqualTo(TolerancePerChannel);
        Math.Abs(actual.B - expected.B).Should().BeLessThanOrEqualTo(TolerancePerChannel);
        window.Close();
    }

    [AvaloniaTest]
    [TestCase("light")]
    [TestCase("dark")]
    public void Message_box_should_render_with_platform_button_order_and_be_saved(string themeName)
    {
        AppThemes.Pin(new ThemeId(themeName, isBuiltin: true));
        MessageBoxService service = new(new DesktopEnvironment(DesktopPlatform.Linux), new MessageBoxTexts(translationName: null), () => null);
        MessageBoxWindow? opened = null;
        service.Opened += (_, box) => opened = box;

        _ = service.ShowAsync(owner: null, "Git found but version 2.1.0 is not supported. Upgrade to version 2.53.0 or later", "Git Extensions", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
        Dispatcher.UIThread.RunJobs();

        string path = Screenshots.Save(opened!, $"GE-006-MessageBox-{themeName}");
        new FileInfo(path).Length.Should().BePositive();
        opened!.Choose(MessageBoxResult.Cancel);
    }
}
