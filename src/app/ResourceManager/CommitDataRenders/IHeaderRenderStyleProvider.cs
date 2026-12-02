using GitExtensions.Extensibility;

namespace ResourceManager.CommitDataRenders;

public interface IHeaderRenderStyleProvider
{
    /// <summary>
    ///  Gets the font of the commit header; <see langword="null"/> means the platform's UI font, or its monospace
    ///  font if <see cref="IsMonospaced"/>. The front end resolves it.
    /// </summary>
    FontDescriptor? Font { get; }

    /// <summary>
    ///  Gets whether the header needs a fixed-width font, because its columns are aligned with spaces.
    /// </summary>
    bool IsMonospaced { get; }

    int GetMaxWidth();
    IEnumerable<int> GetTabStops();
}
