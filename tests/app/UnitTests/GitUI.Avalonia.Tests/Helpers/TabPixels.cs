using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using GitUI.Avalonia.Theming;
using Point = Avalonia.Point;

namespace GitUI.AvaloniaTests.Helpers;

/// <summary>
///  Checks the drawn tab look (design §5.8, GE-007-UX3) from the rendered pixels: unselected headers on the tab colour
///  with a frame, the selected header on the page colour, joined to the page (it covers the page's top border).
/// </summary>
public static class TabPixels
{
    private const int Tolerance = 3;
    private const int Inset = 3;

    /// <summary>Asserts the drawn look of <paramref name="selected"/> and <paramref name="unselected"/> in <paramref name="window"/>.</summary>
    public static void ShouldBeDrawnAsTabs(Window window, TabControl tabs, TabItem selected, TabItem unselected)
    {
        IResourceDictionary resources = Application.Current!.Resources;
        System.Drawing.Color tabBackground = Brush(resources, AppResources.TabBackgroundKey);
        System.Drawing.Color selectedBackground = Brush(resources, AppResources.TabBackgroundSelectedKey);
        System.Drawing.Color border = Brush(resources, AppResources.TabBorderKey);
        double pageTop = tabs.GetVisualDescendants().OfType<ContentPresenter>().Single(part => part.Name == "PART_SelectedContentHost").TranslatePoint(default, window)!.Value.Y;

        using WriteableBitmap frame = Screenshots.Capture(window);
        Point s = selected.TranslatePoint(default, window)!.Value;
        Point u = unselected.TranslatePoint(default, window)!.Value;

        Near(Pixel(frame, u.X + Inset, u.Y + Inset), tabBackground, "an unselected header is on the tab colour");
        Near(Pixel(frame, s.X + Inset, s.Y + Inset), selectedBackground, "the selected header is on the page colour");
        Near(Pixel(frame, u.X + (unselected.Bounds.Width / 2), u.Y), border, "an unselected header has a top frame");
        Near(Pixel(frame, u.X, u.Y + (unselected.Bounds.Height / 2)), border, "an unselected header has a side frame");
        Near(Pixel(frame, u.X + Inset, pageTop), border, "the page border runs under an unselected header");
        Near(Pixel(frame, s.X + Inset, pageTop), selectedBackground, "the selected header covers the page border (joined)");
    }

    private static System.Drawing.Color Pixel(WriteableBitmap frame, double x, double y)
        => Screenshots.GetPixel(frame, (int)Math.Round(x), (int)Math.Round(y));

    private static System.Drawing.Color Brush(IResourceDictionary resources, string key)
    {
        global::Avalonia.Media.Color color = ((ISolidColorBrush)resources[key]!).Color;
        return System.Drawing.Color.FromArgb(color.A, color.R, color.G, color.B);
    }

    private static void Near(System.Drawing.Color actual, System.Drawing.Color expected, string because)
    {
        Math.Abs(actual.R - expected.R).Should().BeLessThanOrEqualTo(Tolerance, because);
        Math.Abs(actual.G - expected.G).Should().BeLessThanOrEqualTo(Tolerance, because);
        Math.Abs(actual.B - expected.B).Should().BeLessThanOrEqualTo(Tolerance, because);
    }
}
