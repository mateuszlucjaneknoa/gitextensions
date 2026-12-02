using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using GitExtensions.Extensibility.UI;
using GitUI.Avalonia.Platform;
using AvaloniaApplication = Avalonia.Application;

namespace GitUI.Avalonia.Dialogs;

/// <summary>
///  The Avalonia <see cref="IMessageBoxService"/>: buttons in the platform's order with the default and destructive
///  rules of <see cref="DialogButtonLayout"/>. With an owner (or an active window) the box is modal to it; without
///  any window (during startup) it opens centred on the screen and the call completes when it closes.
/// </summary>
public sealed class MessageBoxService : IMessageBoxService
{
    private readonly DesktopEnvironment _environment;
    private readonly MessageBoxTexts _texts;
    private readonly Func<Window?> _findOwner;

    /// <summary>Initializes a new instance of the <see cref="MessageBoxService"/> class.</summary>
    public MessageBoxService(DesktopEnvironment environment, MessageBoxTexts texts, Func<Window?>? findOwner = null)
    {
        _environment = environment;
        _texts = texts;
        _findOwner = findOwner ?? FindActiveWindow;
    }

    /// <summary>Raised on the UI thread when a box opens (tests close it through <see cref="MessageBoxWindow.Choose"/>).</summary>
    public event EventHandler<MessageBoxWindow>? Opened;

    /// <inheritdoc/>
    public Task<MessageBoxResult> ShowAsync(
        object? owner,
        string text,
        string caption,
        MessageBoxButtons buttons,
        MessageBoxIcon icon,
        MessageBoxResult defaultResult = MessageBoxResult.None,
        bool isDestructive = false)
    {
        return Dispatcher.UIThread.InvokeAsync(() => ShowOnUIThreadAsync(owner, text, caption, buttons, icon, defaultResult, isDestructive));
    }

    private static Window? FindActiveWindow()
    {
        if (AvaloniaApplication.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            return null;
        }

        return desktop.Windows.FirstOrDefault(window => window.IsActive) ?? desktop.MainWindow;
    }

    private async Task<MessageBoxResult> ShowOnUIThreadAsync(
        object? owner,
        string text,
        string caption,
        MessageBoxButtons buttons,
        MessageBoxIcon icon,
        MessageBoxResult defaultResult,
        bool isDestructive)
    {
        DialogButtons layout = DialogButtonLayout.Create(buttons, defaultResult, isDestructive, _environment);
        MessageBoxWindow box = new(text, caption, icon, layout, ButtonText, _environment.ShowsAccessKeys);
        Window? ownerWindow = owner as Window ?? (owner is Control control ? TopLevel.GetTopLevel(control) as Window : null) ?? _findOwner();

        if (ownerWindow is { IsVisible: true })
        {
            box.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Task<MessageBoxResult> dialog = box.ShowDialog<MessageBoxResult>(ownerWindow);
            Opened?.Invoke(this, box);
            await dialog;
            return box.Result;
        }

        // No window yet (startup): a normal window centred on the screen, with its own taskbar entry; wait for it to close.
        TaskCompletionSource<MessageBoxResult> closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        box.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        box.ShowInTaskbar = true;
        box.Closed += (_, _) => closed.TrySetResult(box.Result);
        box.Show();
        Opened?.Invoke(this, box);
        return await closed.Task;
    }

    private string ButtonText(MessageBoxResult result) => result switch
    {
        MessageBoxResult.OK => _texts.OK,
        MessageBoxResult.Cancel => _texts.Cancel,
        MessageBoxResult.Yes => _texts.Yes,
        MessageBoxResult.No => _texts.No,
        MessageBoxResult.Retry => _texts.Retry,
        _ => result.ToString(),
    };
}
