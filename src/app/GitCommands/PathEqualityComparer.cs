namespace GitCommands;

public class PathEqualityComparer : IEqualityComparer<string>
{
    public bool Equals(string? path1, string? path2)
    {
        if (path1 is null || path2 is null)
        {
            return path1 is null && path2 is null;
        }

        path1 = Normalize(path1);
        path2 = Normalize(path2);
        StringComparison comparison = !OperatingSystem.IsWindows()
            ? StringComparison.InvariantCulture
            : StringComparison.InvariantCultureIgnoreCase;

        return string.Compare(path1, path2, comparison) == 0;
    }

    public int GetHashCode(string path)
    {
        path = Normalize(path);
        if (OperatingSystem.IsWindows())
        {
            path = path.ToLower();
        }

        return path.GetHashCode();
    }

    // Trims the trailing separator of the platform ('/' on Linux and macOS; '\\' and '/' on Windows), but not of a root.
    private static string Normalize(string path)
        => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
}
