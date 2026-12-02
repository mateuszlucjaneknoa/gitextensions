using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using GitExtensions.Extensibility.UI;
using GitUI.AskPass;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Theming;
using GitUI.Avalonia.Translation;

namespace GitUI.Avalonia.AskPass;

/// <summary>
///  The askpass prompt that ssh and git open through the app (GE-016; it replaces the native <c>GitExtSshAskPass</c>
///  dialog and keeps its layout): the prompt, a masked or plain input when one is needed, and the buttons in the
///  platform's order (D48). Enter accepts, Esc cancels. It has no owner (another process asks), so it has a taskbar
///  entry and activates itself, or the user could not find it behind the app.
/// </summary>
public sealed class FormAskPass : DialogWindow
{
    /// <summary>The character that masks a secret.</summary>
    public const char MaskCharacter = '•';

    private const double ContentMargin = 12;
    private const double InputSpacing = 6;
    private const double ButtonSpacing = 6;
    private const double ButtonMinWidth = 75;
    private const double MinPromptWidth = 320;
    private const double MaxPromptWidth = 520;
    private const double FooterPadding = 5;

    private readonly FormAskPassViewModel _viewModel;
    private readonly List<Button> _buttons = [];

    /// <summary>Initializes a new instance of the <see cref="FormAskPass"/> class.</summary>
    /// <param name="viewModel">The prompt.</param>
    /// <param name="environment">The platform, for the button order and the cancel keys.</param>
    /// <param name="texts">The button captions.</param>
    public FormAskPass(FormAskPassViewModel viewModel, DesktopEnvironment environment, MessageBoxTexts texts)
        : base(environment)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(texts);
        _viewModel = viewModel;
        DataContext = viewModel;
        Title = FormAskPassViewModel.Title;
        AutomationProperties.SetName(this, FormAskPassViewModel.Title);
        AutomationProperties.SetHelpText(this, viewModel.Prompt);
        ShowInTaskbar = true;
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        CanMinimize = false;
        CanMaximize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        Layout = DialogButtonLayout.Create(
            viewModel.IsQuestion ? MessageBoxButtons.YesNo : viewModel.HasInput ? MessageBoxButtons.OKCancel : MessageBoxButtons.OK,
            viewModel.IsQuestion ? MessageBoxResult.Yes : MessageBoxResult.OK,
            isDestructive: false,
            environment);

        PromptText = new TextBlock { Text = viewModel.Prompt, TextWrapping = TextWrapping.Wrap, MinWidth = MinPromptWidth, MaxWidth = MaxPromptWidth };
        StackPanel body = new() { Spacing = InputSpacing, Margin = new Thickness(ContentMargin) };
        body.Children.Add(PromptText);
        if (viewModel.HasInput)
        {
            Input = new TextBox { PasswordChar = viewModel.IsMasked ? MaskCharacter : default, AcceptsReturn = false };
            AutomationProperties.SetName(Input, viewModel.Prompt);
            AutomationProperties.SetLabeledBy(Input, PromptText);
            body.Children.Add(Input);
        }

        Border panel = new() { Child = body, [!BackgroundProperty] = new DynamicResourceExtension(AppResources.PanelBackgroundKey) };

        DockPanel buttonRow = new() { LastChildFill = false };
        StackPanel trailing = new() { Orientation = Orientation.Horizontal, Spacing = ButtonSpacing };
        DockPanel.SetDock(trailing, Dock.Right);
        buttonRow.Children.Add(trailing);
        foreach (MessageBoxResult result in Layout.All)
        {
            string caption = Caption(texts, result);
            Button button = new()
            {
                Content = AccessKeyText.ForDisplay(caption, environment.ShowsAccessKeys),
                MinWidth = ButtonMinWidth,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                IsDefault = result == Layout.Default,
                IsCancel = result == Layout.Cancel,
                Tag = result,
            };
            AutomationProperties.SetName(button, AccessKeyText.StripWinForms(caption));

            // The focus lands on a button when there is no input: a screen reader must hear the question with it (D51).
            if (!viewModel.HasInput)
            {
                AutomationProperties.SetHelpText(button, viewModel.Prompt);
            }

            button.Click += OnButtonClick;
            _buttons.Add(button);
            if (result == Layout.Leading)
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

        DockPanel root = new();
        root.Children.Add(footer);
        root.Children.Add(panel);
        Content = root;

        viewModel.CloseRequested += (_, _) => Close();
    }

    /// <summary>Gets the button layout.</summary>
    public DialogButtons Layout { get; }

    /// <summary>Gets the prompt text.</summary>
    public TextBlock PromptText { get; }

    /// <summary>Gets the input box, if the prompt has one.</summary>
    public TextBox? Input { get; }

    /// <summary>Gets the buttons in display order.</summary>
    public IReadOnlyList<Button> Buttons => _buttons;

    /// <summary>Gets the result: cancelled until the user accepts.</summary>
    public AskPassResult Result => _viewModel.Result;

    /// <summary>Answers as a click on the button of <paramref name="result"/> does.</summary>
    public void Choose(MessageBoxResult result)
    {
        if (result is MessageBoxResult.OK or MessageBoxResult.Yes)
        {
            _viewModel.Answer = Input?.Text ?? string.Empty;
            if (Input is not null)
            {
                Input.Text = string.Empty;
            }

            _viewModel.Accept();
        }
        else
        {
            _viewModel.Cancel();
        }
    }

    /// <inheritdoc/>
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        // Started by another process: come to the front (focus-stealing prevention may still only flash the entry).
        Activate();
        if (Input is not null)
        {
            Input.Focus(NavigationMethod.Tab);
        }
        else
        {
            (_buttons.FirstOrDefault(button => button.IsDefault) ?? _buttons.FirstOrDefault())?.Focus(NavigationMethod.Tab);
        }
    }

    private static string Caption(MessageBoxTexts texts, MessageBoxResult result) => result switch
    {
        MessageBoxResult.OK => texts.OK,
        MessageBoxResult.Cancel => texts.Cancel,
        MessageBoxResult.Yes => texts.Yes,
        MessageBoxResult.No => texts.No,
        _ => throw new ArgumentOutOfRangeException(nameof(result), result, null),
    };

    private void OnButtonClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: MessageBoxResult result })
        {
            Choose(result);
        }
    }
}
