namespace GitExtensions.Extensibility.Git;

public class GitUIPostActionEventArgs : GitUIEventArgs
{
    public bool ActionDone { get; }

    public GitUIPostActionEventArgs(object? owner, IGitUICommands gitUICommands, bool actionDone)
        : base(owner, gitUICommands)
    {
        ActionDone = actionDone;
    }
}
