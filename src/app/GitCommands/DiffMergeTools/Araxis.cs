using GitCommands.Settings;

namespace GitCommands.DiffMergeTools;

internal sealed class Araxis : DiffMergeTool
{
    /// <inheritdoc />
    public override string ExeFileName => OperatingSystem.IsWindows() ? "Compare.exe" : "compare";

    /// <inheritdoc />
    public override string MergeCommand => "/merge /wait /a2 /3 \"$LOCAL\" \"$BASE\" \"$REMOTE\" \"$MERGED\"";

    /// <inheritdoc />
    public override string Name => "araxis";

    /// <summary>
    /// Araxis Merge exists for Windows and macOS only.
    /// </summary>
    public override bool IsSupportedOn(DesktopPlatform platform) => platform != DesktopPlatform.Linux;

    /// <inheritdoc />
    public override IEnumerable<string> SearchPaths => new[]
    {
        @"Araxis\"
    };
}
