using GitCommands.Settings;

namespace GitCommands.DiffMergeTools;

/// <summary>
/// FileMerge, which comes with the Xcode command line tools on macOS (git's <c>opendiff</c> tool).
/// </summary>
internal sealed class OpenDiff : DiffMergeTool
{
    /// <inheritdoc />
    public override string ExeFileName => "opendiff";

    /// <inheritdoc />
    public override string MergeCommand => "\"$LOCAL\" \"$REMOTE\" -ancestor \"$BASE\" -merge \"$MERGED\"";

    /// <inheritdoc />
    public override string Name => "opendiff";

    /// <inheritdoc />
    public override IEnumerable<string> SearchPaths => [];

    /// <inheritdoc />
    public override IEnumerable<string> MacOSExecutablePaths => ["/usr/bin/opendiff"];

    /// <inheritdoc />
    public override bool IsSupportedOn(DesktopPlatform platform) => platform == DesktopPlatform.MacOS;
}
