using System.Xml.Linq;
using Avalonia.Headless.NUnit;
using Avalonia.Platform;

namespace GitUI.AvaloniaTests.Startup;

/// <summary>Every icon of the WinForms <c>Images.resx</c> resolves as an Avalonia asset of GitUI.Avalonia (architecture §5).</summary>
[TestFixture]
public sealed class IconResourceTests
{
    private const string RepositoryMarker = "global.json";
    private const string IconUriFormat = "avares://GitUI.Avalonia/Resources/Icons/{0}";

    private static IEnumerable<string> ImageFiles()
    {
        DirectoryInfo? directory = new(TestContext.CurrentContext.TestDirectory);
        while (directory is not null && !File.Exists(Path.Join(directory.FullName, RepositoryMarker)))
        {
            directory = directory.Parent;
        }

        string resx = Path.Join(directory!.FullName, "src", "app", "GitUI", "Properties", "Images.resx");
        return XDocument.Load(resx).Descendants("data")
            .Select(data => (string?)data.Element("value"))
            .Where(value => value is not null && value.Contains(@"Resources\Icons\", StringComparison.Ordinal))
            .Select(value => Path.GetFileName(value!.Split(';')[0].Replace('\\', '/')));
    }

    [AvaloniaTest]
    public void Every_Images_resx_icon_should_resolve_as_an_Avalonia_asset()
    {
        List<string> files = [.. ImageFiles()];

        files.Should().HaveCountGreaterThan(200);
        files.Where(file => !AssetLoader.Exists(new Uri(string.Format(IconUriFormat, file)))).Should().BeEmpty();
    }
}
