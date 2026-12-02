using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace GitUI.Avalonia.Controls;

/// <summary>
///  A toolbar (WinForms <c>ToolStrip</c>): its items in a row, and the toolbar's name (<see cref="Text"/>, translated
///  like the WinForms <c>Text</c>), which the show/hide menus use. The name is not drawn.
/// </summary>
public sealed class ToolStrip : StackPanel
{
    /// <summary>Defines the <see cref="Text"/> property.</summary>
    public static readonly StyledProperty<string?> TextProperty = AvaloniaProperty.Register<ToolStrip, string?>(nameof(Text));

    /// <summary>Initializes a new instance of the <see cref="ToolStrip"/> class.</summary>
    public ToolStrip()
    {
        Orientation = Orientation.Horizontal;
    }

    /// <summary>Gets or sets the toolbar's name, as shown in the show/hide menus.</summary>
    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }
}
