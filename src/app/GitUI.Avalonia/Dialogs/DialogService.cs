using Avalonia.Controls;
using Avalonia.Threading;
using GitUI.Avalonia.Translation;
using GitUI.Services;

namespace GitUI.Avalonia.Dialogs;

/// <summary>
///  The Avalonia <see cref="IDialogService"/> and the only way a dialog is opened: it finds the view registered for the
///  view model, translates the view and the view model (<see cref="ViewLocalizer"/>), binds them, and shows the view
///  modal to its owner, centred on it. Without any open window it shows the dialog centred on the screen.
/// </summary>
public sealed class DialogService : IDialogService
{
    private readonly ViewLocalizer _localizer;
    private readonly Func<Window?> _findOwner;
    private readonly Func<IEnumerable<Window>> _openWindows;
    private readonly Dictionary<Type, Func<Window>> _views = [];

    /// <summary>Initializes a new instance of the <see cref="DialogService"/> class.</summary>
    /// <param name="localizer">Translates each dialog before it is shown.</param>
    /// <param name="findOwner">Returns the owner when the caller gives none; <see langword="null"/> for the active window.</param>
    /// <param name="openWindows">Returns the open windows, to find a view model's window; <see langword="null"/> for the app's windows.</param>
    public DialogService(ViewLocalizer localizer, Func<Window?>? findOwner = null, Func<IEnumerable<Window>>? openWindows = null)
    {
        _localizer = localizer;
        _findOwner = findOwner ?? DialogOwner.FindActiveWindow;
        _openWindows = openWindows ?? DialogOwner.OpenWindows;
    }

    /// <summary>Raised on the UI thread when a dialog has been shown (tests close it).</summary>
    public event EventHandler<Window>? Opened;

    /// <summary>Registers the view of the dialogs whose view model is <typeparamref name="TViewModel"/>.</summary>
    /// <returns>This service, to chain registrations.</returns>
    public DialogService Register<TViewModel>(Func<Window> createView)
        where TViewModel : class
    {
        ArgumentNullException.ThrowIfNull(createView);
        _views[typeof(TViewModel)] = createView;
        return this;
    }

    /// <summary>Creates the translated and bound view of <paramref name="viewModel"/> without showing it.</summary>
    /// <exception cref="InvalidOperationException">No view is registered for the view model's type.</exception>
    public Window CreateView(object viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        if (!_views.TryGetValue(viewModel.GetType(), out Func<Window>? createView))
        {
            throw new InvalidOperationException($"No dialog view is registered for {viewModel.GetType().Name}.");
        }

        Window view = createView();
        _localizer.Translate(view, viewModel);
        view.DataContext = viewModel;
        return view;
    }

    /// <inheritdoc/>
    public Task ShowDialogAsync(object viewModel, object? owner = null)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        return Dispatcher.UIThread.InvokeAsync(() => ShowOnUIThreadAsync(viewModel, owner));
    }

    private async Task ShowOnUIThreadAsync(object viewModel, object? owner)
    {
        Window view = CreateView(viewModel);
        Window? ownerWindow = DialogOwner.Resolve(owner, _findOwner, _openWindows());
        if (ownerWindow is { IsVisible: true })
        {
            view.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Task dialog = view.ShowDialog(ownerWindow);
            Opened?.Invoke(this, view);
            await dialog;
            return;
        }

        TaskCompletionSource closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        view.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        view.Closed += (_, _) => closed.TrySetResult();
        view.Show();
        Opened?.Invoke(this, view);
        await closed.Task;
    }
}
