using GitCommands.Settings;

namespace GitCommands.DiffMergeTools;

/// <summary>
/// A dictionary of all configured diff/merge tools.
/// </summary>
public static class RegisteredDiffMergeTools
{
    private static readonly IDictionary<string, DiffMergeTool> RegisteredTools = new Dictionary<string, DiffMergeTool>(StringComparer.InvariantCultureIgnoreCase);

    static RegisteredDiffMergeTools()
    {
        IEnumerable<DiffMergeTool> diffTools = AppDomain.CurrentDomain.GetAssemblies()
                                               .SelectMany(asm =>
                                               {
                                                   try
                                                   {
                                                       return asm.GetTypes();
                                                   }
                                                   catch (Exception)
                                                   {
                                                       return [];
                                                   }
                                               })
                                               .Where(t => t.IsSubclassOf(typeof(DiffMergeTool)))
                                               .Select(t => (DiffMergeTool)Activator.CreateInstance(t)!);
        foreach (DiffMergeTool tool in diffTools)
        {
            RegisteredTools.Add(tool.Name, tool);
        }
    }

    /// <summary>
    /// Gets the diff/merge tools that exist on the current platform.
    /// </summary>
    public static IEnumerable<string> All(DiffMergeToolType toolType)
        => All(toolType, SettingsDirectory.Current);

    /// <summary>
    /// Gets the diff/merge tools that exist on <paramref name="platform"/>.
    /// </summary>
    public static IEnumerable<string> All(DiffMergeToolType toolType, DesktopPlatform platform)
    {
        return RegisteredTools.Where(t =>
                t.Value.IsSupportedOn(platform) &&
                ((t.Value.IsDiffTool && toolType == DiffMergeToolType.Diff) ||
                 (t.Value.IsMergeTool && toolType == DiffMergeToolType.Merge)))
            .Select(t => t.Key);
    }

    internal static DiffMergeTool? Get(string toolName)
    {
        if (RegisteredTools.TryGetValue(toolName, out DiffMergeTool? tool))
        {
            return tool;
        }

        return null;
    }
}
