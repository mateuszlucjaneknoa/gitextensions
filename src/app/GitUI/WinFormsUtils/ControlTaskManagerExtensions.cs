using Microsoft.VisualStudio.Threading;

namespace GitUI;

/// <summary>
///  The <see cref="Control"/> members of <see cref="TaskManager"/> and <see cref="ThreadHelper"/>, moved out of the
///  cross-platform GitExtUtils (WinForms, frozen). Exceptions go to <see cref="TaskManager.UnhandledException"/>.
/// </summary>
public static class ControlTaskManagerExtensions
{
    /// <summary>
    /// Asynchronously run <paramref name="asyncAction"/> on the UI thread and forward all exceptions to <see cref="Application.OnThreadException"/> except for <see cref="OperationCanceledException"/>, which is ignored.
    /// </summary>
    public static void InvokeAndForget(this TaskManager taskManager, Control control, Func<Task> asyncAction, CancellationToken cancellationToken = default)
    {
        _ = taskManager.JoinableTaskFactory.RunAsync(() =>
            TaskManager.HandleExceptionsAsync(async () =>
                {
                    if (!taskManager.JoinableTaskContext.IsOnMainThread)
                    {
                        await control.SwitchToMainThreadAsync(cancellationToken.CombineWith(_switchToMainThreadCancellationToken).Token);
                    }

                    await asyncAction();
                },
                taskManager.ReportExceptionOnMainThreadAsync));
    }

    /// <summary>
    /// Asynchronously run <paramref name="action"/> on the UI thread and forward all exceptions to <see cref="Application.OnThreadException"/> except for <see cref="OperationCanceledException"/>, which is ignored.
    /// </summary>
    public static void InvokeAndForget(this TaskManager taskManager, Control control, Action action, CancellationToken cancellationToken = default)
    {
        taskManager.InvokeAndForget(control, TaskManager.AsyncAction(action), cancellationToken);
    }

    /// <summary>
    /// Asynchronously run <paramref name="asyncAction"/> on the UI thread and forward all exceptions to <see cref="Application.OnThreadException"/> except for <see cref="OperationCanceledException"/>, which is ignored.
    /// </summary>
    public static void InvokeAndForget(this Control control, Func<Task> asyncAction, TaskManager? taskManager = null, CancellationToken cancellationToken = default)
        => (taskManager ?? ThreadHelper.TaskManager).InvokeAndForget(control, asyncAction, cancellationToken);

    /// <summary>
    /// Asynchronously run <paramref name="action"/> on the UI thread and forward all exceptions to <see cref="Application.OnThreadException"/> except for <see cref="OperationCanceledException"/>, which is ignored.
    /// </summary>
    public static void InvokeAndForget(this Control control, Action action, TaskManager? taskManager = null, CancellationToken cancellationToken = default)
        => InvokeAndForget(control, TaskManager.AsyncAction(action), taskManager, cancellationToken);
}
