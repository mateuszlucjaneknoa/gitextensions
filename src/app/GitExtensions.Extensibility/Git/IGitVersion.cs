namespace GitExtensions.Extensibility.Git;

public interface IGitVersion : IComparable<IGitVersion>
{
    bool IsUnknown { get; }

    /// <summary>
    ///  Gets whether this version has no known limitations. When it is <see langword="false"/>, the front end
    ///  warns the user that some commands can fail. An unknown version counts as supported; a missing git
    ///  executable is reported separately.
    /// </summary>
    bool IsSupported { get; }
    bool SupportAmendCommits { get; }
    bool SupportGuiMergeTool { get; }
    bool SupportLsFilesFormat { get; }
    bool SupportNewGitConfigSyntax { get; }
    bool SupportRangeDiffPath { get; }
    bool SupportRangeDiffTool { get; }
    bool SupportRebaseMerges { get; }
    bool SupportStashStaged { get; }
    bool SupportUpdateRefs { get; }
    bool SupportWorktreeZ { get; }

    string ToString();

    public static bool operator >(IGitVersion left, IGitVersion? right) => left.CompareTo(right) > 0;
    public static bool operator <(IGitVersion left, IGitVersion? right) => left.CompareTo(right) < 0;
    public static bool operator >=(IGitVersion left, IGitVersion? right) => left.CompareTo(right) >= 0;
    public static bool operator <=(IGitVersion left, IGitVersion? right) => left.CompareTo(right) <= 0;
}
