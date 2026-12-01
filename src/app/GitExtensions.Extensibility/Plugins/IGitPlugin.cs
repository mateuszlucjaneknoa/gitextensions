using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.Settings;

namespace GitExtensions.Extensibility.Plugins;

public interface IGitPlugin
{
    Guid Id { get; }

    string? Name { get; }

    string? Description { get; }

    /// <summary>
    ///  Gets the plugin's icon as PNG-encoded bytes, or <see langword="null"/> if it has none. The host creates the bitmap.
    /// </summary>
    ReadOnlyMemory<byte>? Icon { get; }

    IGitPluginSettingsContainer? SettingsContainer { get; set; }

    bool HasSettings { get; }

    IEnumerable<ISetting> GetSettings();

    void Register(IGitUICommands gitUiCommands);

    void Unregister(IGitUICommands gitUiCommands);

    /// <summary>
    ///  Runs the plugin, which may show its UI, and returns whether the RevisionGrid should be refreshed.
    /// </summary>
    Task<bool> ExecuteAsync(GitUIEventArgs args);
}
