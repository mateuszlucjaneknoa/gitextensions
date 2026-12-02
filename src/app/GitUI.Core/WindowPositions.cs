using System.ComponentModel;
using System.Diagnostics;
using System.Xml.Serialization;

namespace GitUI;

/// <summary>The state of a window (WinForms <c>FormWindowState</c>, same names).</summary>
public enum WindowPositionState
{
    /// <summary>A normal window.</summary>
    Normal,

    /// <summary>Minimised.</summary>
    Minimized,

    /// <summary>Maximised.</summary>
    Maximized,
}

/// <summary>The stored state and normal bounds of one window, in physical pixels (WinForms <c>WindowPosition</c>).</summary>
[DebuggerDisplay("Name={Name} Rect={Rect} DeviceDpi={DeviceDpi} State={State}")]
public class WindowPosition
{
    /// <summary>The DPI of an unscaled screen.</summary>
    public const int DefaultDpi = 96;

    /// <summary>Initializes a new instance of the <see cref="WindowPosition"/> class (for the serializer).</summary>
    public WindowPosition()
    {
        DeviceDpi = DefaultDpi;
    }

    /// <summary>Initializes a new instance of the <see cref="WindowPosition"/> class.</summary>
    public WindowPosition(Rectangle rect, int deviceDpi, WindowPositionState state, string name)
    {
        Rect = rect;
        DeviceDpi = deviceDpi;
        State = state;
        Name = name;
    }

    /// <summary>Gets or sets the normal bounds in physical pixels.</summary>
    public Rectangle Rect { get; set; }

    /// <summary>Gets or sets the DPI of the screen the window was on.</summary>
    [DefaultValue(DefaultDpi)]
    public int DeviceDpi { get; set; }

    /// <summary>Gets or sets the state.</summary>
    public WindowPositionState State { get; set; }

    /// <summary>Gets or sets the window's name (its WinForms form name).</summary>
    public string? Name { get; set; }
}

/// <summary>The stored window positions, in the XML format of WinForms <c>WindowPositionList</c>.</summary>
public class WindowPositionList
{
    /// <summary>Gets or sets the positions.</summary>
    public List<WindowPosition> WindowPositions { get; set; } = [];

    /// <summary>Returns the position of <paramref name="name"/>, if stored.</summary>
    public WindowPosition? Get(string name) => WindowPositions.FirstOrDefault(position => position.Name == name);

    /// <summary>Stores <paramref name="position"/>, replacing the one of the same window.</summary>
    public void AddOrUpdate(WindowPosition position)
    {
        ArgumentNullException.ThrowIfNull(position);
        WindowPositions.RemoveAll(stored => stored.Name == position.Name);
        WindowPositions.Add(position);
    }
}

/// <summary>
///  Reads and writes <c>WindowPositions.xml</c>. The file is given to the constructor (the app's local data folder;
///  a temporary folder in tests), not captured in a static (sanity S2). A missing or damaged file reads as empty.
/// </summary>
public sealed class WindowPositionStore
{
    /// <summary>The file name, as WinForms used it.</summary>
    public const string FileName = "WindowPositions.xml";

    private static readonly XmlSerializer _serializer = new(typeof(WindowPositionList));

    private readonly string _filePath;
    private WindowPositionList? _list;

    /// <summary>Initializes a new instance of the <see cref="WindowPositionStore"/> class.</summary>
    public WindowPositionStore(string filePath)
    {
        _filePath = filePath;
    }

    /// <summary>Returns the position of <paramref name="name"/>, if stored.</summary>
    public WindowPosition? Get(string name) => Load().Get(name);

    /// <summary>Stores <paramref name="position"/> and writes the file.</summary>
    public void Save(WindowPosition position)
    {
        WindowPositionList list = Load();
        list.AddOrUpdate(position);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            using FileStream stream = File.Open(_filePath, FileMode.Create, FileAccess.Write);
            _serializer.Serialize(stream, list);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.WriteLine(exception);
        }
    }

    private WindowPositionList Load()
    {
        if (_list is not null)
        {
            return _list;
        }

        try
        {
            if (File.Exists(_filePath))
            {
                using FileStream stream = File.Open(_filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                _list = _serializer.Deserialize(stream) as WindowPositionList;
            }
        }
        catch (Exception exception)
        {
            // As WinForms: a damaged file means no stored positions.
            Trace.WriteLine(exception);
        }

        return _list ??= new WindowPositionList();
    }
}

/// <summary>Keeps a restored window reachable (WinForms <c>WindowPositionManager.FitWindowOnScreen</c>).</summary>
public static class WindowPlacement
{
    // A window must cover at least 10 % of a screen, horizontally and vertically, or its own size if smaller.
    private const float MinimumScreenPresence = 0.1f;

    /// <summary>
    ///  Returns where to put a window with <paramref name="bounds"/>: its own location if it is visible enough on one of
    ///  the <paramref name="workingAreas"/>, otherwise <see langword="null"/> (the caller centres it, checklist J2).
    /// </summary>
    public static Point? FitWindowOnScreen(Rectangle bounds, IEnumerable<Rectangle> workingAreas)
    {
        ArgumentNullException.ThrowIfNull(workingAreas);
        return workingAreas.Any(screen => IsDisplayedOn10Percent(screen, bounds)) ? bounds.Location : null;
    }

    private static bool IsDisplayedOn10Percent(Rectangle screen, Rectangle window)
    {
        if (screen.IsEmpty || window.IsEmpty)
        {
            return false;
        }

        int requiredHeight = Math.Min((int)(screen.Height * MinimumScreenPresence), window.Height);
        int requiredWidth = Math.Min((int)(screen.Width * MinimumScreenPresence), window.Width);

        if (screen.Contains(window.Location)
            && screen.Contains(new Point(window.Left + requiredWidth, window.Top + requiredHeight)))
        {
            return true;
        }

        if (screen.Contains(new Point(window.Left + (window.Width / 2), window.Top))
            && (screen.Contains(new Point(window.Left + (window.Width / 2) - requiredWidth, window.Top + requiredHeight))
                || screen.Contains(new Point(window.Left + (window.Width / 2) + requiredWidth, window.Top + requiredHeight))))
        {
            return true;
        }

        if (screen.Contains(new Point(window.Left, window.Top + (window.Height / 2)))
            && (screen.Contains(new Point(window.Left + requiredWidth, window.Top + (window.Height / 2) - requiredHeight))
                || screen.Contains(new Point(window.Left + requiredWidth, window.Top + (window.Height / 2) + requiredHeight))))
        {
            return true;
        }

        return screen.Contains(new Point(window.Right, window.Top))
            && screen.Contains(new Point(window.Right - requiredWidth, window.Top + requiredHeight));
    }
}
