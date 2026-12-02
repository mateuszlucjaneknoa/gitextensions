using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using GitCommands;
using GitCommands.Git;
using GitExtensions.Extensibility;
using GitExtUtils;

namespace GitUI;

/// <summary>
///  The environment information shown in the About box and copied for bug reports: the versions of Git Extensions,
///  its build, git, the OS and .NET, the display scaling and whether the app is portable.
/// </summary>
/// <remarks>
///  One instance per app, built at startup from the build's commit (<c>ThisAssembly.Git</c>), so tests pass their own
///  values. The WinForms version was a static class with first-wins state and read the scaling from WinForms.
/// </remarks>
public sealed partial class UserEnvironmentInformation
{
    private const string DotnetCommand = "dotnet";
    private const double DefaultDpi = 96;
    private const double PercentFactor = 100;

    private readonly string _sha;
    private readonly bool _isDirty;
    private readonly Func<string?> _getGitVersion;

    /// <summary>Initializes a new instance of the <see cref="UserEnvironmentInformation"/> class.</summary>
    /// <param name="sha">The commit the app was built from.</param>
    /// <param name="isDirty">Whether the build had uncommitted changes.</param>
    /// <param name="getGitVersion">Returns the version of the configured git, <see langword="null"/> when unknown; defaults to <see cref="GitVersion.Current"/>.</param>
    public UserEnvironmentInformation(string sha, bool isDirty, Func<string?>? getGitVersion = null)
    {
        _sha = sha ?? string.Empty;
        _isDirty = isDirty;
        _getGitVersion = getGitVersion ?? CurrentGitVersion;
    }

    [GeneratedRegex(@"^Microsoft\.WindowsDesktop\.App\s+(?<version>[\w.-]+)\s+.*$", RegexOptions.Multiline | RegexOptions.ExplicitCapture)]
    private static partial Regex DesktopAppRegex { get; }

    /// <summary>
    ///  Returns the environment information, one <c>- </c> line per item, as copied for bug reports.
    /// </summary>
    /// <param name="renderScaling">The display scaling of the window showing it (1 = 96 dpi).</param>
    public string GetInformation(double renderScaling)
    {
        string gitVersionInfo = GetGitVersionInfo(_getGitVersion(), GitVersion.LastSupportedVersion, GitVersion.LastRecommendedVersion);

        // Build and open FormAbout to make sure the info still looks good if you change this code.
        StringBuilder sb = new();

        sb.Append("- Git Extensions ").AppendLine(AppSettings.ProductVersion);
        sb.Append("- Build ").Append(_sha).AppendLine(_isDirty ? " (Dirty)" : "");
        sb.Append("- Git ").AppendLine(gitVersionInfo);
        sb.Append("- ").Append(Environment.OSVersion).AppendLine();
        sb.Append("- ").AppendLine(RuntimeInformation.FrameworkDescription);
        sb.Append("- DPI ").Append(Math.Round(DefaultDpi * renderScaling).ToString(CultureInfo.InvariantCulture)).Append("dpi (")
            .Append(renderScaling == 1 ? "no" : $"{Math.Round(renderScaling * PercentFactor).ToString(CultureInfo.InvariantCulture)}%").AppendLine(" scaling)");
        sb.Append("- Portable: ").Append(AppSettings.IsPortable()).AppendLine();

        return sb.ToString();
    }

    /// <summary>Describes <paramref name="gitVersion"/> against the supported and recommended versions.</summary>
    public static string GetGitVersionInfo(string? gitVersion, GitVersion lastSupportedVersion, GitVersion recommendedVersion)
    {
        if (string.IsNullOrWhiteSpace(gitVersion))
        {
            return $"- (minimum: {lastSupportedVersion}, recommended: {recommendedVersion})";
        }

        GitVersion actualVersion = new(gitVersion);
        if (actualVersion < lastSupportedVersion)
        {
            return $"{gitVersion} (minimum: {lastSupportedVersion}, please update!)";
        }

        if (actualVersion < recommendedVersion)
        {
            return $"{gitVersion} (recommended: {recommendedVersion} or later)";
        }

        return gitVersion;
    }

    /// <summary>Returns the versions of the Windows desktop runtime that <c>dotnet --list-runtimes</c> reports.</summary>
    public static IEnumerable<Version> GetDotnetDesktopRuntimeVersions()
        => GetDotnetDesktopRuntimeVersions(GetDotnetDesktopRuntimeEntries());

    internal static IEnumerable<Version> GetDotnetDesktopRuntimeVersions(string versions)
    {
        try
        {
            return DesktopAppRegex.Matches(versions)
                .Select(match => Parse(match.Groups["version"].ValueSpan))
                .WhereNotNull();
        }
        catch (Exception ex)
        {
            Trace.WriteLine(ex);
        }

        return [];

        Version? Parse(ReadOnlySpan<char> version)
        {
            try
            {
                int suffixPos = version.IndexOf('-');
                if (suffixPos > 0)
                {
                    version = version[..suffixPos];
                }

                return Version.Parse(version);
            }
            catch (Exception ex)
            {
                Trace.WriteLine(ex);
                return null;
            }
        }
    }

    private static string GetDotnetDesktopRuntimeEntries()
    {
        Executable dotnet = new(DotnetCommand);
        ArgumentString args = new ArgumentBuilder()
        {
            "--list-runtimes"
        };

        return dotnet.GetOutput(args);
    }

    private static string? CurrentGitVersion()
    {
        try
        {
            return GitVersion.Current?.ToString();
        }
        catch (Exception)
        {
            return null;
        }
    }
}
