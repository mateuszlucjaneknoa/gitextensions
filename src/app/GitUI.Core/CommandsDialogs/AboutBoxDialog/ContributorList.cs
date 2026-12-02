using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace GitUI.CommandsDialogs.AboutBoxDialog;

/// <summary>
///  The people credited in the About box and the contributors dialog: the four comma-separated lists of the existing
///  resources (<c>GitUI/Properties/Resources.resx</c>: Team, Coders, Translators, Designers).
/// </summary>
public sealed partial class ContributorList
{
    /// <summary>The resource key of the core team.</summary>
    public const string TeamKey = "Team";

    /// <summary>The resource key of the code contributors.</summary>
    public const string CodersKey = "Coders";

    /// <summary>The resource key of the translators.</summary>
    public const string TranslatorsKey = "Translators";

    /// <summary>The resource key of the designers.</summary>
    public const string DesignersKey = "Designers";

    /// <summary>The name of the embedded copy of the resources (see <c>GitUI.Core.csproj</c>).</summary>
    internal const string ResourceName = "GitUI.Core.Properties.GitUIResources.resx";

    private const string DataElement = "data";
    private const string NameAttribute = "name";
    private const string ValueElement = "value";
    private const char Separator = ',';

    private static readonly Lazy<ContributorList> _resources = new(() =>
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource {ResourceName} is missing.");
        return Load(stream);
    });

    /// <summary>Initializes a new instance of the <see cref="ContributorList"/> class.</summary>
    public ContributorList(string team, string coders, string translators, string designers)
    {
        Team = team;
        Coders = coders;
        Translators = translators;
        Designers = designers;
        Names = new[] { team, coders, translators, designers }
            .Select(list => NewlineRegex.Replace(list, string.Empty))
            .SelectMany(list => list.Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToList();
    }

    /// <summary>Gets the list of the existing resources.</summary>
    public static ContributorList FromResources => _resources.Value;

    /// <summary>Gets the core team, as written in the resources.</summary>
    public string Team { get; }

    /// <summary>Gets the code contributors, as written in the resources.</summary>
    public string Coders { get; }

    /// <summary>Gets the translators, as written in the resources.</summary>
    public string Translators { get; }

    /// <summary>Gets the designers, as written in the resources.</summary>
    public string Designers { get; }

    /// <summary>Gets every credited name, in the order team, coders, translators, designers (WinForms <c>GetContributorList</c>).</summary>
    public IReadOnlyList<string> Names { get; }

    [GeneratedRegex(@"\r\n?|\n", RegexOptions.ExplicitCapture)]
    private static partial Regex NewlineRegex { get; }

    /// <summary>Reads the four lists from a resx document.</summary>
    /// <exception cref="InvalidOperationException">A list is missing or empty.</exception>
    internal static ContributorList Load(Stream resx)
    {
        Dictionary<string, string> values = XDocument.Load(resx).Root!
            .Elements(DataElement)
            .Where(data => data.Attribute(NameAttribute) is not null)
            .ToDictionary(data => data.Attribute(NameAttribute)!.Value, data => data.Element(ValueElement)?.Value ?? string.Empty, StringComparer.Ordinal);

        return new ContributorList(Get(TeamKey), Get(CodersKey), Get(TranslatorsKey), Get(DesignersKey));

        string Get(string key)
            => values.TryGetValue(key, out string? value) && !string.IsNullOrWhiteSpace(value)
                ? value
                : throw new InvalidOperationException($"The contributor list '{key}' is missing from {ResourceName}.");
    }

    /// <summary>Joins the lines of a list into one line (WinForms <c>FormContributors</c>).</summary>
    internal static string ToSingleLine(string list) => NewlineRegex.Replace(list, " ");
}
