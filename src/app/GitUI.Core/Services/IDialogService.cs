namespace GitUI.Services;

/// <summary>
///  Opens dialogs from their view models: the one way a view model starts another window (architecture §3).
///  The front end finds the view registered for the view model, translates it, binds it and shows it modal to the owner.
/// </summary>
public interface IDialogService
{
    /// <summary>
    ///  Shows the view of <paramref name="viewModel"/> as a modal dialog and completes when it closes.
    /// </summary>
    /// <param name="viewModel">The dialog's view model; its type must be registered with the front end.</param>
    /// <param name="owner">
    ///  The owner: a view, or the view model of an open window (usually the caller itself, <see langword="this"/>);
    ///  <see langword="null"/> for the active window.
    /// </param>
    Task ShowDialogAsync(object viewModel, object? owner = null);
}
