using GitExtensions.Extensibility.Translations;
using GitUI.CommandsDialogs.AboutBoxDialog;

namespace GitUITests.CommandsDialogs.AboutBoxDialog;

[TestFixture]
public sealed class FormContributorsViewModelTests
{
    private static readonly ContributorList _list = new("Alpha One,\nBeta Two", "Gamma Three,\r\nDelta Four", "Eta Seven,\nTheta Eight", "Iota Nine");

    [Test]
    public void DevelopersText_should_show_the_team_then_the_contributors_each_on_one_line()
    {
        FormContributorsViewModel viewModel = new(_list);

        string nl = Environment.NewLine;
        viewModel.DevelopersText.Should().Be($"Team:{nl}Alpha One, Beta Two{nl}{nl}Contributors:{nl}Gamma Three, Delta Four");
    }

    [Test]
    public void Translators_and_designers_should_be_one_line_each()
    {
        FormContributorsViewModel viewModel = new(_list);

        viewModel.TranslatorsText.Should().Be("Eta Seven, Theta Eight");
        viewModel.DesignersText.Should().Be("Iota Nine");
    }

    [Test]
    public void Texts_should_be_the_WinForms_wording_under_the_form_category()
    {
        FormContributorsViewModel viewModel = new(_list);

        TranslationCategoryAttribute.Of(viewModel).Should().Be("FormContributors");
        viewModel.Caption.Should().Be("The application would not be possible without...");
        new[] { viewModel.DevelopersHeader, viewModel.TranslatorsHeader, viewModel.DesignersHeader }
            .Should().Equal("Developers", "Translators", "Designers");
    }
}
