using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using GitExtensions.Extensibility.UI;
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
        ShowInTaskbar = false;
        MinWidth = MinBoxWidth;
        Layout = buttons;

        DockPanel footer = new() { Margin = new Thickness(0, ContentMargin, 0, 0), LastChildFill = false };
        StackPanel trailing = new() { Orientation = Orientation.Horizontal, Spacing = ButtonSpacing };
        DockPanel.SetDock(trailing, Dock.Right);
        footer.Children.Add(trailing);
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
            if (result == buttons.Leading)
            {
                DockPanel.SetDock(button, Dock.Left);
                footer.Children.Add(button);
            }
            else
            {
                trailing.Children.Add(button);
            }
        }

        Grid body = new() { ColumnDefinitions = new ColumnDefinitions("Auto,*"), RowDefinitions = new RowDefinitions("*,Auto"), Margin = new Thickness(ContentMargin) };
        Bitmap? image = LoadIcon(icon);
        if (image is not null)
        {
            Image iconImage = new() { Source = image, Width = IconSize, Height = IconSize, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, ContentMargin, 0) };
            body.Children.Add(iconImage);
        }

        SelectableTextBlock message = new() { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = MaxTextWidth, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(message, 1);
        body.Children.Add(message);
        Grid.SetRow(footer, 1);
        Grid.SetColumnSpan(footer, 2);
        body.Children.Add(footer);
        Content = body;
    }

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
