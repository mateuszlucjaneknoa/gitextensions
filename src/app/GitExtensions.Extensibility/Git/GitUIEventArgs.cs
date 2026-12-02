using System.ComponentModel;

namespace GitExtensions.Extensibility.Git;

/// <summary>
///  Arguments of the plugin and UI events.
/// </summary>
/// <remarks>
///  The events are synchronous. Handlers of the <c>Pre*</c> events may set <see cref="CancelEventArgs.Cancel"/>,
///  but must not show UI, because they cannot await it.
/// </remarks>
public class GitUIEventArgs : CancelEventArgs
{
    private readonly IFilteredGitRefsProvider _getRefs;

    public GitUIEventArgs(object? owner, IGitUICommands gitUICommands, Lazy<IReadOnlyList<IGitRef>>? getRefs = null)
        : base(cancel: false)
    {
        Owner = owner;
        GitUICommands = gitUICommands;
        if (getRefs is null)
        {
            _getRefs = new FilteredGitRefsProvider(GitModule);
        }
        else
        {
            _getRefs = new FilteredGitRefsProvider(getRefs);
        }
    }

    public IGitUICommands GitUICommands { get; }

    /// <summary>
    ///  Gets the opaque owner window provided by the front end. It is only passed back to host services.
    /// </summary>
    public object? Owner { get; }

    public IGitModule GitModule => GitUICommands.Module;

    public IReadOnlyList<IGitRef> GetRefs(RefsFilter filter) => _getRefs.GetRefs(filter);
}
