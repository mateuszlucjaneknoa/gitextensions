namespace GitExtensions.Extensibility.UI;

/// <summary>
///  Convenience methods over <see cref="IMessageBoxService"/>.
/// </summary>
public static class MessageBoxServiceExtensions
{
    private const string ErrorCaption = "Error";

    /// <summary>
    ///  Shows an error message with an OK button.
    /// </summary>
    public static Task ShowErrorAsync(this IMessageBoxService service, object? owner, string text, string? caption = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.ShowAsync(owner, text, caption ?? ErrorCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    /// <summary>
    ///  Asks a Yes/No question.
    /// </summary>
    /// <returns><see langword="true"/> if the user chose Yes.</returns>
    public static async Task<bool> ConfirmAsync(
        this IMessageBoxService service,
        object? owner,
        string text,
        string caption,
        MessageBoxIcon icon = MessageBoxIcon.Question,
        MessageBoxResult defaultResult = MessageBoxResult.Yes,
        bool isDestructive = false)
    {
        ArgumentNullException.ThrowIfNull(service);
        MessageBoxResult result = await service.ShowAsync(owner, text, caption, MessageBoxButtons.YesNo, icon, defaultResult, isDestructive);
        return result == MessageBoxResult.Yes;
    }
}
