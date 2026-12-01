using GitExtensions.Extensibility.UI;
using GitUI.Avalonia.Platform;

namespace GitUI.Avalonia.Dialogs;

/// <summary>The buttons of a message box in display order, with the default and the cancel button.</summary>
/// <param name="Leading">A button set apart at the far left (the "don't save"-like alternative on macOS and GNOME), or <see cref="MessageBoxResult.None"/>.</param>
/// <param name="Trailing">The right-aligned buttons, left to right.</param>
/// <param name="Default">The button activated by Enter/Return, or <see cref="MessageBoxResult.None"/>.</param>
/// <param name="Cancel">The button activated by Esc, or <see cref="MessageBoxResult.None"/> when Esc does nothing.</param>
public sealed record DialogButtons(MessageBoxResult Leading, IReadOnlyList<MessageBoxResult> Trailing, MessageBoxResult Default, MessageBoxResult Cancel)
{
    /// <summary>Gets every button in display order.</summary>
    public IEnumerable<MessageBoxResult> All => Leading == MessageBoxResult.None ? Trailing : [Leading, .. Trailing];
}

/// <summary>
///  Lays out message-box buttons by the platform's convention (design sheets §7.3, D48): affirmative first as in
///  WinForms on KDE Plasma and Windows; affirmative rightmost on macOS and GNOME (and other Linux desktops), with
///  the alternative "No" of Yes/No/Cancel at the far left. The default comes from the requested result, else the
///  affirmative button; a destructive action is never the default (contract of <see cref="IMessageBoxService"/>).
/// </summary>
public static class DialogButtonLayout
{
    /// <summary>Returns the layout of <paramref name="buttons"/>.</summary>
    public static DialogButtons Create(MessageBoxButtons buttons, MessageBoxResult defaultResult, bool isDestructive, DesktopEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        MessageBoxResult[] winFormsOrder = buttons switch
        {
            MessageBoxButtons.OK => [MessageBoxResult.OK],
            MessageBoxButtons.OKCancel => [MessageBoxResult.OK, MessageBoxResult.Cancel],
            MessageBoxButtons.YesNo => [MessageBoxResult.Yes, MessageBoxResult.No],
            MessageBoxButtons.YesNoCancel => [MessageBoxResult.Yes, MessageBoxResult.No, MessageBoxResult.Cancel],
            MessageBoxButtons.RetryCancel => [MessageBoxResult.Retry, MessageBoxResult.Cancel],
            _ => throw new ArgumentOutOfRangeException(nameof(buttons), buttons, null),
        };

        MessageBoxResult affirmative = winFormsOrder[0];
        MessageBoxResult cancel = winFormsOrder.Contains(MessageBoxResult.Cancel) ? MessageBoxResult.Cancel
            : buttons == MessageBoxButtons.OK ? MessageBoxResult.OK
            : MessageBoxResult.None;

        MessageBoxResult leading = MessageBoxResult.None;
        IReadOnlyList<MessageBoxResult> trailing = winFormsOrder;
        bool affirmativeLast = !environment.IsKde && environment.Platform != GitCommands.Settings.DesktopPlatform.Windows;
        if (affirmativeLast)
        {
            if (buttons == MessageBoxButtons.YesNoCancel)
            {
                leading = MessageBoxResult.No;
                trailing = [MessageBoxResult.Cancel, MessageBoxResult.Yes];
            }
            else
            {
                trailing = [.. winFormsOrder.Reverse()];
            }
        }

        MessageBoxResult defaultButton = winFormsOrder.Contains(defaultResult) ? defaultResult : affirmative;
        if (isDestructive && defaultButton == affirmative)
        {
            // Never default to the destructive action: fall back to the safe answer, if there is one.
            defaultButton = winFormsOrder.Length > 1 ? winFormsOrder[^1] : MessageBoxResult.None;
        }

        return new DialogButtons(leading, trailing, defaultButton, cancel);
    }
}
