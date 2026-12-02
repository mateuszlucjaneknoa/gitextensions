using System.Text;
using GitUI.CommandsDialogs.AboutBoxDialog;

namespace GitUITests.CommandsDialogs.AboutBoxDialog;

[TestFixture]
public sealed class ContributorListTests
{
    // Invented names only: the real lists are product content and are not copied into tests.
    private const string Resx = """
        <?xml version="1.0" encoding="utf-8"?>
        <root>
          <data name="RepoOpen" type="System.Resources.ResXFileRef, System.Windows.Forms">
            <value>..\Resources\Icons\RepoOpen.png;System.Drawing.Bitmap</value>
          </data>
          <data name="Team" xml:space="preserve"><value>Alpha One, Beta Two</value></data>
          <data name="Coders" xml:space="preserve"><value>Gamma Three, Delta Four,
        Epsilon Five,
        Zeta Six</value></data>
          <data name="Translators" xml:space="preserve"><value>Eta Seven</value></data>
          <data name="Designers" xml:space="preserve"><value>Theta Eight, , Iota Nine</value></data>
        </root>
        """;

    private static ContributorList Load(string resx) => ContributorList.Load(new MemoryStream(Encoding.UTF8.GetBytes(resx)));

    [Test]
    public void Names_should_list_every_credited_person_in_resource_order()
    {
        ContributorList list = Load(Resx);

        list.Names.Should().Equal("Alpha One", "Beta Two", "Gamma Three", "Delta Four", "Epsilon Five", "Zeta Six", "Eta Seven", "Theta Eight", "Iota Nine");
    }

    [Test]
    public void Load_should_keep_the_lists_as_written()
    {
        ContributorList list = Load(Resx);

        list.Team.Should().Be("Alpha One, Beta Two");
        list.Translators.Should().Be("Eta Seven");
        list.Coders.Should().Contain("Zeta Six");
        list.Designers.Should().Be("Theta Eight, , Iota Nine");
    }

    [TestCase(ContributorList.TeamKey)]
    [TestCase(ContributorList.CodersKey)]
    [TestCase(ContributorList.TranslatorsKey)]
    [TestCase(ContributorList.DesignersKey)]
    public void Load_should_fail_when_a_list_is_missing(string key)
    {
        string resx = Resx.Replace($"name=\"{key}\"", "name=\"Renamed\"");

        Action load = () => Load(resx);

        load.Should().Throw<InvalidOperationException>().WithMessage($"*'{key}'*");
    }

    [Test]
    public void FromResources_should_read_every_list_of_the_linked_resources()
    {
        ContributorList list = ContributorList.FromResources;

        list.Team.Should().NotBeNullOrWhiteSpace();
        list.Coders.Should().NotBeNullOrWhiteSpace();
        list.Translators.Should().NotBeNullOrWhiteSpace();
        list.Designers.Should().NotBeNullOrWhiteSpace();
        list.Names.Should().HaveCountGreaterThan(list.Team.Split(',').Length)
            .And.OnlyContain(name => name.Length > 0 && name == name.Trim() && !name.Contains('\n') && !name.Contains(','));
    }

    [Test]
    public void ToSingleLine_should_join_the_lines_of_a_list_with_spaces()
    {
        ContributorList.ToSingleLine("Alpha,\r\nBeta,\nGamma").Should().Be("Alpha, Beta, Gamma");
    }
}
