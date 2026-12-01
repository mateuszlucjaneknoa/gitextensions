namespace GitExtUtils.GitUI.Theming;

/// <summary>
///  The WinForms members of <see cref="ColorHelper"/>, moved out of the cross-platform GitExtUtils (WinForms, frozen).
/// </summary>
public static class ColorHelperWinFormsExtensions
{
    public static void SetForeColorForBackColor(this Control control)
        => control.ForeColor = control.ForeColor.AdaptForeColor(control.BackColor);

    public static void AdaptImageLightness(this ToolStripItem item) =>
        item.Image = ((Bitmap?)item.Image)?.AdaptLightness();

    public static void AdaptImageLightness(this ButtonBase button) =>
        button.Image = ((Bitmap?)button.Image)?.AdaptLightness();

    public static Bitmap AdaptLightness(this Bitmap original)
    {
        if (ColorHelper.IsDefaultTheme)
        {
            return original;
        }

        // Not Bitmap.Clone(): that is a shallow GDI+ clone which inherits the lazy stream backing of
        // its source. Icon.ToBitmap() returns a bitmap over a MemoryStream it has already disposed
        // when the selected icon frame is PNG compressed, and locking the bits of such a clone fails
        // with "A generic error occurred in GDI+.". The copy constructor rasterises eagerly into a
        // fresh Format32bppArgb bitmap, which is the format the transformation asks for anyway.
        Bitmap clone = new(original);
        new LightnessCorrection(clone).Execute();
        return clone;
    }
}
