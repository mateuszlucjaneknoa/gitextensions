using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using GitExtensions.Extensibility.UI;
using GitUI.Avalonia.Theming;
using GitUI.Avalonia.Translation;

namespace GitUI.Avalonia.Dialogs;

/// <summary>
///  The shared message box (design sheets §5.11): icon, text and the buttons in the platform's order.
///  It returns the chosen button, or <see cref="MessageBoxResult.None"/> when closed without a choice.
/// </summary>
public sealed class MessageBoxWindow : Window
{
    private const double ContentMargin = 12;
    private const double ButtonSpacing = 6;
    private const double ButtonMinWidth = 75;
    private const double IconSize = 32;
    private const double MinBoxWidth = 300;
    private const double MaxTextWidth = 520;
    private const double FooterPadding = 5;
    private const string IconUriFormat = "avares://GitUI.Avalonia/Resources/Icons/{0}.png";

    /// <summary>Initializes a new instance of the <see cref="MessageBoxWindow"/> class.</summary>
    public MessageBoxWindow(string text, string caption, MessageBoxIcon icon, DialogButtons buttons, Func<MessageBoxResult, string> buttonText, bool showAccessKeys)
    {
        ArgumentNullException.ThrowIfNull(buttons);
        ArgumentNullException.ThrowIfNull(buttonText);
        Title = caption;
        AutomationProperties.SetName(this, caption);
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        CanMinimize = false;

        // A dialog window type: KWin ignores the no-minimise hints of an ordinary window (GE-006-D4).
        X11Properties.SetNetWmWindowType(this, X11NetWmWindowType.Dialog);
        ShowInTaskbar = false;
        MinWidth = MinBoxWidth;
        Layout = buttons;

        // Content on the panel colour, buttons on a footer band with a divider on top (§3.1, §5.11, as GitExtensionsDialog).
        DockPanel buttonRow = new() { LastChildFill = false };
        StackPanel trailing = new() { Orientation = Orientation.Horizontal, Spacing = ButtonSpacing };
        DockPanel.SetDock(trailing, Dock.Right);
        buttonRow.Children.Add(trailing);
        foreach (MessageBoxResult result in buttons.All)
        {
            Button button = new()
            {
                Content = AccessKeyText.ForDisplay(buttonText(result), showAccessKeys),
                MinWidth = ButtonMinWidth,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                IsDefault = result == buttons.Default,
                IsCancel = result == buttons.Cancel,
                Tag = result,
            };
            AutomationProperties.SetName(button, AccessKeyText.StripWinForms(buttonText(result)));
            button.Click += OnButtonClick;
            _buttons.Add(button);
            if (result == buttons.Leading)
            {
                DockPanel.SetDock(button, Dock.Left);
                buttonRow.Children.Add(button);
            }
            else
            {
                trailing.Children.Add(button);
            }
        }

        Border footer = new()
        {
            Child = buttonRow,
            Padding = new Thickness(FooterPadding),
            BorderThickness = new Thickness(0, 1, 0, 0),
            [!BackgroundProperty] = new DynamicResourceExtension(AppResources.DialogFooterBackgroundKey),
            [!Border.BorderBrushProperty] = new DynamicResourceExtension(AppResources.DialogFooterDividerKey),
        };
        DockPanel.SetDock(footer, Dock.Bottom);

        Grid body = new() { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Margin = new Thickness(ContentMargin) };
        Bitmap? image = LoadIcon(icon);
        if (image is not null)
        {
            Image iconImage = new() { Source = image, Width = IconSize, Height = IconSize, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, ContentMargin, 0) };
            body.Children.Add(iconImage);
        }

        SelectableTextBlock message = new() { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = MaxTextWidth, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(message, 1);
        body.Children.Add(message);
        Border panel = new() { Child = body, [!BackgroundProperty] = new DynamicResourceExtension(AppResources.PanelBackgroundKey) };

        DockPanel root = new();
        root.Children.Add(footer);
        root.Children.Add(panel);
        Content = root;
    }

    private readonly List<Button> _buttons = [];

    /// <summary>Gets the button layout.</summary>
    public DialogButtons Layout { get; }

    /// <summary>Gets the chosen button, or <see cref="MessageBoxResult.None"/>.</summary>
    public MessageBoxResult Result { get; private set; }

    /// <summary>Chooses <paramref name="result"/> and closes the box, as a click on that button does.</summary>
    public void Choose(MessageBoxResult result)
    {
        Result = result;
        Close(result);
    }

    /// <inheritdoc/>
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        // As in WinForms and GNOME: the default button has the focus, so Space presses it and Tab moves on from it.
        Button? initial = _buttons.FirstOrDefault(button => button.IsDefault) ?? _buttons.FirstOrDefault();
        initial?.Focus(NavigationMethod.Tab);
    }

    private static Bitmap? LoadIcon(MessageBoxIcon icon)
    {
        string? name = icon switch
        {
            MessageBoxIcon.Information or MessageBoxIcon.Question => "information",
            MessageBoxIcon.Warning => "Warning",
            MessageBoxIcon.Error => "StatusBadgeError",
            _ => null,
        };

        return name is null ? null : new Bitmap(AssetLoader.Open(new Uri(string.Format(IconUriFormat, name))));
    }

    private void OnButtonClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: MessageBoxResult result })
        {
            Choose(result);
        }
    }
}
