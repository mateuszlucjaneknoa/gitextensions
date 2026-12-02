namespace GitUI.Services;

/// <summary>
///  Shows files and folders in the desktop's file manager and opens files with their application. A failure is traced,
///  never thrown; the caller tells the user when the result is <see langword="false"/>.
/// </summary>
public interface IFileManager
{
    /// <summary>Opens the folder of <paramref name="path"/> with the file selected, where the file manager supports it.</summary>
    /// <returns><see langword="false"/> if it could not be shown.</returns>
    Task<bool> ShowInFolderAsync(string path);

    /// <summary>Opens <paramref name="folderPath"/> in the file manager.</summary>
    /// <returns><see langword="false"/> if it could not be opened.</returns>
    Task<bool> OpenFolderAsync(string folderPath);

    /// <summary>Opens <paramref name="filePath"/> with its associated application.</summary>
    /// <returns><see langword="false"/> if no application could open it.</returns>
    Task<bool> OpenAsync(string filePath);
}
