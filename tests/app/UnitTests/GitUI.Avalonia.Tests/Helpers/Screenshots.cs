using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;

namespace GitUI.AvaloniaTests.Helpers;

/// <summary>
///  Renders a window headless and stores the PNG as a test artefact: in <c>$GE_SCREENSHOT_DIR</c> when set,
///  otherwise in the test's work folder, and attached to the test result (it lands next to the trx).
/// </summary>
public static class Screenshots
{
    /// <summary>The environment variable that names the folder for screenshots.</summary>
    public const string DirectoryVariable = "GE_SCREENSHOT_DIR";

    private const string DefaultSubdirectory = "screenshots";
    private const string Extension = ".png";

    /// <summary>Renders <paramref name="window"/> (shown first if needed) and saves it as <paramref name="name"/>.png.</summary>
    /// <returns>The full path of the PNG.</returns>
    public static string Save(Window window, string name)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (!window.IsVisible)
        {
            window.Show();
        }

        using WriteableBitmap frame = Capture(window);
        string directory = Environment.GetEnvironmentVariable(DirectoryVariable) is { Length: > 0 } configured
            ? configured
            : Path.Join(TestContext.CurrentContext.WorkDirectory, DefaultSubdirectory);
        Directory.CreateDirectory(directory);
        string path = Path.Join(directory, name + Extension);
        frame.Save(path, PngBitmapEncoderOptions.Default);
        TestContext.AddTestAttachment(path, name);
        return path;
    }

    /// <summary>Renders <paramref name="window"/> to a bitmap.</summary>
    public static WriteableBitmap Capture(Window window)
        => window.CaptureRenderedFrame() ?? throw new InvalidOperationException("The headless platform rendered no frame.");

    /// <summary>Reads the colour of one pixel of <paramref name="bitmap"/>.</summary>
    public static Color GetPixel(WriteableBitmap bitmap, int x, int y)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        using global::Avalonia.Platform.ILockedFramebuffer buffer = bitmap.Lock();
        int offset = (y * buffer.RowBytes) + (x * 4);
        byte[] pixel = new byte[4];
        System.Runtime.InteropServices.Marshal.Copy(buffer.Address + offset, pixel, 0, 4);

        // Opaque pixels are unaffected by premultiplication; the channel order depends on the frame's format.
        return buffer.Format == global::Avalonia.Platform.PixelFormat.Bgra8888
            ? Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0])
            : Color.FromArgb(pixel[3], pixel[0], pixel[1], pixel[2]);
    }
}
