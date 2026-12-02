using GitExtUtils.GitUI.Theming;
using GitUI.Theming;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace GitUITests.Theming;

[TestFixture]
public sealed class ThemeSelectionTests
{
    private static readonly string[] _noVariations = [];

    [TestCase(false, "light")]
    [TestCase(true, "dark")]
    public void Resolve_should_follow_the_system_preference_only_for_the_follow_system_theme(bool systemPrefersDark, string expected)
    {
        ThemeSelection.Resolve(ThemeSelection.FollowSystem, systemPrefersDark).Name.Should().Be(expected);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Resolve_should_keep_the_configured_theme_whatever_the_system_prefers(bool systemPrefersDark)
    {
        ThemeSelection.Resolve(ThemeId.DefaultLight, systemPrefersDark).Should().Be(ThemeId.DefaultLight);
        ThemeSelection.Resolve(ThemeId.DefaultDark, systemPrefersDark).Should().Be(ThemeId.DefaultDark);
        ThemeSelection.Resolve(new ThemeId("mine"), systemPrefersDark).Should().Be(new ThemeId("mine"));
    }

    [Test]
    public void Resolve_should_use_light_for_an_unset_theme()
    {
        ThemeSelection.Resolve(default, systemPrefersDark: true).Should().Be(ThemeId.DefaultLight);
    }

    [Test]
    public void Load_should_load_the_resolved_theme_from_the_repository()
    {
        IThemeRepository repository = Substitute.For<IThemeRepository>();
        Theme dark = new(new Dictionary<AppColor, Color>(), new Dictionary<KnownColor, Color>(), ThemeId.DefaultDark);
        repository.GetInvariantTheme().Returns(Theme.CreateDefaultTheme());
        repository.GetTheme(ThemeId.DefaultDark, Arg.Any<IReadOnlyList<string>>()).Returns(dark);

        ThemeLoadResult result = ThemeSelection.Load(repository, ThemeSelection.FollowSystem, _noVariations, systemPrefersDark: true);

        result.Error.Should().BeNull();
        result.Settings.Theme.Should().BeSameAs(dark);
    }

    [Test]
    public void Load_should_fall_back_to_light_and_report_a_theme_that_fails()
    {
        IThemeRepository repository = Substitute.For<IThemeRepository>();
        repository.GetInvariantTheme().Returns(Theme.CreateDefaultTheme());
        repository.GetTheme(Arg.Any<ThemeId>(), Arg.Any<IReadOnlyList<string>>()).Throws(new ThemeException("broken", "mine.css"));

        ThemeLoadResult result = ThemeSelection.Load(repository, new ThemeId("mine"), _noVariations, systemPrefersDark: false);

        result.Settings.Theme.Id.Should().Be(ThemeId.DefaultLight);
        result.Error.Should().Contain("mine").And.Contain("broken");
    }
}
