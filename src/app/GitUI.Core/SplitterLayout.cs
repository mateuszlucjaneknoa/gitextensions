namespace GitUI;

/// <summary>Which side of a splitter keeps its size when the window is resized (WinForms <c>SplitContainer.FixedPanel</c>).</summary>
public enum FixedPanel
{
    /// <summary>Both sides keep their ratio.</summary>
    None,

    /// <summary>The first (left or top) side keeps its size.</summary>
    Panel1,

    /// <summary>The second (right or bottom) side keeps its size.</summary>
    Panel2,
}

/// <summary>The length of one side of a splitter: pixels (device-independent) or a star weight.</summary>
public readonly record struct PanelLength(double Value, bool IsStar)
{
    /// <summary>A fixed length in device-independent pixels.</summary>
    public static PanelLength Pixel(double value) => new(value, IsStar: false);

    /// <summary>A share of the remaining space.</summary>
    public static PanelLength Star(double value) => new(value, IsStar: true);
}

/// <summary>A splitter of a window as the WinForms Designer declared it.</summary>
/// <param name="Name">The WinForms control name, also the settings prefix (<c>MainSplitContainer_Distance</c>).</param>
/// <param name="FixedPanel">The side that keeps its size.</param>
/// <param name="Size">The default total length along the splitter's axis, splitter included.</param>
/// <param name="Distance">The default length of the first side (WinForms <c>SplitterDistance</c>).</param>
/// <param name="SplitterWidth">The width of the splitter bar.</param>
/// <param name="Panel1Collapsed">Whether the first side is hidden by default.</param>
/// <param name="Panel2Collapsed">Whether the second side is hidden by default.</param>
/// <param name="Panel1MinSize">The first side's minimum length (WinForms <c>Panel1MinSize</c>, default 25).</param>
/// <param name="Panel2MinSize">The second side's minimum length (WinForms <c>Panel2MinSize</c>, default 25).</param>
public sealed record SplitterDefinition(
    string Name,
    FixedPanel FixedPanel,
    int Size,
    int Distance,
    int SplitterWidth,
    bool Panel1Collapsed = false,
    bool Panel2Collapsed = false,
    int Panel1MinSize = SplitterDefinition.DefaultMinSize,
    int Panel2MinSize = SplitterDefinition.DefaultMinSize)
{
    /// <summary>The WinForms default of <c>Panel1MinSize</c> and <c>Panel2MinSize</c>.</summary>
    public const int DefaultMinSize = 25;
}

/// <summary>The stored state of a splitter; <see langword="null"/> values were never stored.</summary>
public sealed record SplitterState(int? Size, int? Distance, bool? Panel1Collapsed, bool? Panel2Collapsed)
{
    /// <summary>Gets the state of a splitter that was never stored.</summary>
    public static SplitterState None { get; } = new(null, null, null, null);
}

/// <summary>
///  Maps a stored splitter position to the two lengths of a grid, before the window is shown (sanity S1). A fixed side
///  becomes a pixel length and the other side takes the rest; with no fixed side both sides keep the stored ratio.
///  The result does not depend on the current window size, so nothing has to wait until the window is laid out.
/// </summary>
/// <remarks>
///  The Avalonia app works in device-independent pixels and stores them as such, with <c>_Dpi</c> = 96. The WinForms
///  conversion of other DPIs is gone: no file the WinForms app wrote is read (D13, D41).
/// </remarks>
public static class SplitterLayout
{
    /// <summary>The DPI written with a stored state: the lengths are device-independent pixels.</summary>
    public const int StoredDpi = 96;

    /// <summary>Returns the lengths of the first and second side of <paramref name="definition"/>.</summary>
    public static (PanelLength First, PanelLength Second) Lengths(SplitterDefinition definition, SplitterState stored)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(stored);

        (int size, int distance) = IsUsable(stored.Size, stored.Distance, definition.SplitterWidth)
            ? (stored.Size!.Value, stored.Distance!.Value)
            : (definition.Size, definition.Distance);
        int second = size - distance - definition.SplitterWidth;

        return definition.FixedPanel switch
        {
            FixedPanel.Panel1 => (PanelLength.Pixel(distance), PanelLength.Star(1)),
            FixedPanel.Panel2 => (PanelLength.Star(1), PanelLength.Pixel(second)),
            _ => (PanelLength.Star(distance), PanelLength.Star(second)),
        };
    }

    /// <summary>Returns whether the first side is hidden: stored, otherwise the default.</summary>
    public static bool IsPanel1Collapsed(SplitterDefinition definition, SplitterState stored)
        => stored.Panel1Collapsed ?? definition.Panel1Collapsed;

    /// <summary>Returns whether the second side is hidden: stored, otherwise the default.</summary>
    public static bool IsPanel2Collapsed(SplitterDefinition definition, SplitterState stored)
        => stored.Panel2Collapsed ?? definition.Panel2Collapsed;

    /// <summary>
    ///  Returns the pixel length of the fixed side once the splitter's actual length (<paramref name="total"/>, splitter
    ///  included) is known: at least its own minimum, and small enough to leave the other side its minimum (sanity I3).
    ///  A clamp after the first layout, not a deferred restore.
    /// </summary>
    public static double ClampFixedSide(SplitterDefinition definition, double fixedLength, double total)
    {
        ArgumentNullException.ThrowIfNull(definition);
        (int ownMinimum, int otherMinimum) = definition.FixedPanel == FixedPanel.Panel2
            ? (definition.Panel2MinSize, definition.Panel1MinSize)
            : (definition.Panel1MinSize, definition.Panel2MinSize);
        double maximum = total - definition.SplitterWidth - otherMinimum;
        return Math.Max(ownMinimum, Math.Min(fixedLength, maximum));
    }

    /// <summary>Returns the state to store for the rendered lengths of both sides.</summary>
    public static SplitterState Capture(SplitterDefinition definition, double first, double second, bool panel1Collapsed, bool panel2Collapsed)
    {
        ArgumentNullException.ThrowIfNull(definition);
        int distance = (int)Math.Round(first);
        int size = distance + definition.SplitterWidth + (int)Math.Round(second);
        return new SplitterState(size, distance, panel1Collapsed, panel2Collapsed);
    }

    private static bool IsUsable(int? size, int? distance, int splitterWidth)
        => size is > 0 && distance is > 0 && distance.Value + splitterWidth < size.Value;
}
