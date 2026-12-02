using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.LogicalTree;
using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.Translations.Xliff;
using GitUI.Avalonia.Controls;

namespace GitUI.Avalonia.Translation;

/// <summary>
///  The Avalonia half of the translation engine (<see cref="ITranslatableItemAdapter"/>). Named items are the
///  <c>x:Name</c>d elements, which keep the WinForms control names, so the existing xlf keys apply unchanged.
///  WinForms <c>Text</c> maps to <c>Title</c>, <c>Header</c>, <c>Content</c> or <c>Text</c>, and
///  <c>ToolTipText</c> to <c>ToolTip.Tip</c>; access keys are converted (<c>&amp;File</c> to <c>_File</c>).
/// </summary>
/// <remarks>
///  Named items come from the view's fields first: Avalonia's name generator creates a field for every element
///  named in the view's XAML, including the items of a <see cref="ContextMenu"/> or flyout that are not in the
///  logical tree until they open, just as WinForms found context menus through the form's fields. The view must
///  call its generated <c>InitializeComponent()</c>. Named controls of the logical tree without a field (created
///  in code) follow. Avalonia's name scope cannot be enumerated, so it is not used.
/// </remarks>
public sealed class AvaloniaTranslatableItemAdapter : ITranslatableItemAdapter
{
    /// <summary>WinForms <c>Text</c> property id.</summary>
    public const string TextProperty = "Text";

    /// <summary>WinForms <c>ToolTipText</c> property id.</summary>
    public const string ToolTipTextProperty = "ToolTipText";

    private static readonly string[] _textOnly = [TextProperty];
    private static readonly string[] _textAndToolTip = [TextProperty, ToolTipTextProperty];
    private static readonly string[] _toolTipOnly = [ToolTipTextProperty];

    private readonly bool _showAccessKeys;

    /// <summary>Initializes a new instance of the <see cref="AvaloniaTranslatableItemAdapter"/> class.</summary>
    /// <param name="showAccessKeys">Whether menus, buttons and labels show access keys; <see langword="false"/> on macOS (D23).</param>
    public AvaloniaTranslatableItemAdapter(bool showAccessKeys = true)
    {
        _showAccessKeys = showAccessKeys;
    }

    /// <summary>Gets the instance that shows access keys (Linux, Windows).</summary>
    public static AvaloniaTranslatableItemAdapter Instance { get; } = new();

    /// <summary>Gets the instance that shows no access keys (macOS).</summary>
    public static AvaloniaTranslatableItemAdapter WithoutAccessKeys { get; } = new(showAccessKeys: false);

    /// <summary>Returns the adapter for a platform: no access keys on macOS.</summary>
    public static AvaloniaTranslatableItemAdapter For(bool showAccessKeys) => showAccessKeys ? Instance : WithoutAccessKeys;

    /// <inheritdoc/>
    public IEnumerable<(string Name, object Item)> GetNamedItems(object view)
    {
        ArgumentNullException.ThrowIfNull(view);
        yield return (ReflectionTranslatableItemAdapter.ThisName, view);

        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach ((string name, object item) in TranslationUtil.GetObjFields(view, objName: null))
        {
            if (item is StyledElement && !ReferenceEquals(item, view) && seen.Add(name))
            {
                yield return (name, item);
            }
        }

        if (view is ILogical root)
        {
            foreach (ILogical logical in root.GetLogicalDescendants())
            {
                if (logical is Control { Name: { Length: > 0 } name } control && seen.Add(name))
                {
                    yield return (name, control);
                }
            }
        }
    }

    /// <inheritdoc/>
    public IEnumerable<string> GetTranslatableProperties(object item) => item switch
    {
        Window => _textOnly,
        HeaderedSelectingItemsControl or HeaderedItemsControl or HeaderedContentControl => _textAndToolTip,

        // A view or panel host (UserControl) has no text of its own; an image-only button only has its tooltip.
        ContentControl { Content: string } => _textAndToolTip,

        // An image-and-text button (design §5.1): its text is the panel's text block, as WinForms ToolStripItem.Text.
        ContentControl { Content: Panel panel } when LabelOf(panel) is not null => _textAndToolTip,
        ContentControl => _toolTipOnly,
        TextBlock => _textAndToolTip,
        ToolStrip => _textOnly,
        _ => [],
    };

    /// <inheritdoc/>
    public string? GetValue(object item, string property)
    {
        if (property == ToolTipTextProperty)
        {
            return item is Control tipped ? ToolTip.GetTip(tipped) as string : null;
        }

        if (property != TextProperty)
        {
            return null;
        }

        return item switch
        {
            Window window => window.Title,
            HeaderedSelectingItemsControl selecting => ToWinForms(selecting.Header),
            HeaderedItemsControl headeredItems => ToWinForms(headeredItems.Header),
            HeaderedContentControl headered => ToWinForms(headered.Header),
            ContentControl { Content: Panel panel } => LabelOf(panel) is { } label ? LabelText(label) : null,
            ContentControl content => ToWinForms(content.Content),
            ToolStrip toolStrip => toolStrip.Text,
            TextBlock textBlock => textBlock.Text,
            _ => null,
        };

        static string? ToWinForms(object? value) => value is string text ? AccessKeyText.ToWinForms(text) : null;
    }

    /// <inheritdoc/>
    public void Apply(object item, string property, string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (property == ToolTipTextProperty)
        {
            if (item is Control tipped)
            {
                ToolTip.SetTip(tipped, AccessKeyText.StripWinForms(value));
            }

            return;
        }

        if (property != TextProperty)
        {
            return;
        }

        switch (item)
        {
            case Window window:
                window.Title = AccessKeyText.StripWinForms(value);
                break;
            case HeaderedSelectingItemsControl selecting:
                selecting.Header = AccessKeyText.ForDisplay(value, _showAccessKeys);
                break;
            case HeaderedItemsControl headeredItems:
                headeredItems.Header = AccessKeyText.ForDisplay(value, _showAccessKeys);
                break;
            case HeaderedContentControl headered:
                headered.Header = AccessKeyText.ForDisplay(value, _showAccessKeys);
                break;
            case ContentControl { Content: string } content:
                content.Content = AccessKeyText.ForDisplay(value, _showAccessKeys);
                break;
            case ContentControl { Content: Panel panel } when LabelOf(panel) is AccessText accessText:
                accessText.Text = AccessKeyText.ForDisplay(value, _showAccessKeys);
                break;
            case ContentControl { Content: Panel panel } when LabelOf(panel) is { } label:
                label.Text = AccessKeyText.StripWinForms(value);
                break;
            case ToolStrip toolStrip:
                toolStrip.Text = AccessKeyText.StripWinForms(value);
                break;
            case TextBlock textBlock:
                textBlock.Text = AccessKeyText.StripWinForms(value);
                break;
        }
    }

    // The text block of an image-and-text content panel, if it has one.
    private static TextBlock? LabelOf(Panel panel) => panel.Children.OfType<TextBlock>().FirstOrDefault();

    private static string? LabelText(TextBlock label) => label is AccessText ? AccessKeyText.ToWinForms(label.Text ?? string.Empty) : label.Text;
}
