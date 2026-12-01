using System.IO.Abstractions;
using GitCommands.Git.Extensions;
using GitExtensions.Extensibility.Git;

namespace GitCommands.Git.Tag;

public interface IGitTagController
{
    /// <summary>
    /// Create the Tag depending on input parameter.
    /// </summary>
    /// <param name="args">tag creation arguments</param>
    /// <param name="owner">the opaque owner window of the process dialog, provided by the front end</param>
    /// <returns>the true if the tag is created.</returns>
    Task<bool> CreateTagAsync(GitCreateTagArgs args, object? owner);
}

public class GitTagController : IGitTagController
{
    private readonly IFileSystem _fileSystem;
    private readonly IGitUICommands _uiCommands;

    public GitTagController(IGitUICommands uiCommands, IFileSystem fileSystem)
    {
        _fileSystem = fileSystem;
        _uiCommands = uiCommands;
    }

    public GitTagController(IGitUICommands uiCommands)
        : this(uiCommands, new FileSystem())
    {
    }

    /// <summary>
    /// Create the Tag depending on input parameter.
    /// </summary>
    /// <param name="args">tag creation arguments</param>
    /// <param name="owner">the opaque owner window of the process dialog, provided by the front end</param>
    /// <returns>the true if the tag is created.</returns>
    public async Task<bool> CreateTagAsync(GitCreateTagArgs args, object? owner)
    {
        string? tagMessageFileName = null;
        if (args.Operation.CanProvideMessage())
        {
            tagMessageFileName = Path.Join(GetWorkingDirPath(), "TAGMESSAGE");
            _fileSystem.File.WriteAllText(tagMessageFileName, args.TagMessage);
        }

        try
        {
            return await _uiCommands.StartCommandLineProcessDialogAsync(owner, Commands.CreateTag(args, tagMessageFileName, _uiCommands.Module.GetPathForGitExecution));
        }
        finally
        {
            if (tagMessageFileName is not null && _fileSystem.File.Exists(tagMessageFileName))
            {
                _fileSystem.File.Delete(tagMessageFileName);
            }
        }
    }

    private string GetWorkingDirPath()
    {
        return _uiCommands.Module.WorkingDir;
    }
}
