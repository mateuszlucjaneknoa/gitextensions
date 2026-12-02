namespace GitCommands.DiffMergeTools;

internal sealed class P4Merge : DiffMergeTool
{
    /// <inheritdoc />
    public override string ExeFileName => OperatingSystem.IsWindows() ? "p4merge.exe" : "p4merge";

    /// <inheritdoc />
    public override string MergeCommand => "\"$BASE\" \"$LOCAL\" \"$REMOTE\" \"$MERGED\"";

    /// <inheritdoc />
    public override IEnumerable<string> MacOSExecutablePaths => ["/Applications/p4merge.app/Contents/Resources/launchp4merge"];

    /// <inheritdoc />
    public override string Name => "p4merge";

    /// <inheritdoc />
    public override IEnumerable<string> SearchPaths => new[]
    {
        @"Perforce\"
    };
}
