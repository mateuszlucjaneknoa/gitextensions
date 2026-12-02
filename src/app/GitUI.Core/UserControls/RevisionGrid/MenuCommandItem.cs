namespace GitUI.UserControls.RevisionGrid;

/// <summary>The kind of a <see cref="MenuCommandItem"/>.</summary>
public enum MenuCommandKind
{
    /// <summary>A command.</summary>
    Item,

    /// <summary>A disabled caption that groups the next items (WinForms <c>MenuCommand.CreateGroupHeader</c>).</summary>
    Header,

    /// <summary>A separator.</summary>
    Separator,
}

/// <summary>
///  One entry of a menu built from a command list (WinForms <c>MenuCommand</c>), UI-neutral: its name (the translation
///  item id), translatable text and tooltip, the hotkey command that shows its shortcut, and an icon file name.
/// </summary>
public sealed class MenuCommandItem
{
    private MenuCommandItem(MenuCommandKind kind, string name, string text, RevisionGridCommand? hotkey, bool isCheckable, string? toolTipText, string? icon)
    {
        Kind = kind;
        Name = name;
        Text = text;
        Hotkey = hotkey;
        IsCheckable = isCheckable;
        ToolTipText = toolTipText;
        Icon = icon;
    }

    /// <summary>Gets the kind.</summary>
    public MenuCommandKind Kind { get; }

    /// <summary>Gets the WinForms name, the translation item id.</summary>
    public string Name { get; }

    /// <summary>Gets or sets the text, with WinForms access keys (<c>&amp;</c>); set by translation.</summary>
    public string Text { get; set; }

    /// <summary>Gets or sets the tooltip, if any; set by translation.</summary>
    public string? ToolTipText { get; set; }

    /// <summary>Gets the hotkey command (of the revision grid) whose shortcut the item shows, if any.</summary>
    public RevisionGridCommand? Hotkey { get; }

    /// <summary>Gets a value indicating whether the item shows a check mark.</summary>
    public bool IsCheckable { get; }

    /// <summary>Gets the icon file name in the icon folder, if any.</summary>
    public string? Icon { get; }

    /// <summary>Creates a command.</summary>
    public static MenuCommandItem Item(string name, string text, RevisionGridCommand? hotkey = null, bool isCheckable = false, string? toolTipText = null, string? icon = null)
        => new(MenuCommandKind.Item, name, text, hotkey, isCheckable, toolTipText, icon);

    /// <summary>Creates a group header named as WinForms names it (<c>Grid labels</c> → <c>Grid_labelsToolStripMenuItem</c>).</summary>
    public static MenuCommandItem Header(string text)
        => new(MenuCommandKind.Header, text.Replace(' ', '_') + "ToolStripMenuItem", text, null, false, null, null);

    /// <summary>Creates a separator.</summary>
    public static MenuCommandItem Separator() => new(MenuCommandKind.Separator, string.Empty, string.Empty, null, false, null, null);
}
