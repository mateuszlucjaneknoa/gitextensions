using GitCommands;
using GitUI;
using GitUI.CommandsDialogs.BrowseDialog;

namespace GitUITests.CommandsDialogs.BrowseDialog;

/// <summary>The keys of the WinForms app (AC2: the layout is restored from the existing settings).</summary>
[TestFixture]
public sealed class AppBrowseSettingsTests
{
    private const string Splitter = "GE012TestSplitContainer";
    private const string ToolbarItem = "GE012TestButton";

    [TearDown]
    public void TearDown()
    {
        AppBrowseSettings settings = new();
        settings.SetSplitter(Splitter, SplitterState.None);
        settings.SetToolbarItemVisible(ToolbarItem, visible: true, defaultValue: true);
    }

    [Test]
    public void A_splitter_should_be_stored_under_the_FormBrowse_keys_of_WinForms()
    {
        AppBrowseSettings settings = new();

        settings.SetSplitter(Splitter, new SplitterState(1000, 300, true, false));

        AppSettingsPath path = new("FormBrowse");
        path.GetInt(Splitter + "_Size").Should().Be(1000);
        path.GetInt(Splitter + "_Distance").Should().Be(300);
        path.GetInt(Splitter + "_Dpi").Should().Be(SplitterLayout.StoredDpi);
        path.GetBool(Splitter + "_Panel1Collapsed").Should().BeTrue();
        new AppBrowseSettings().GetSplitter(Splitter).Should().Be(new SplitterState(1000, 300, true, false));
    }

    [Test]
    public void A_toolbar_item_should_store_only_a_change_from_its_default()
    {
        AppBrowseSettings settings = new();

        settings.SetToolbarItemVisible(ToolbarItem, visible: false, defaultValue: true);
        AppSettings.GetBool("formbrowse_toolbar_visibility_" + ToolbarItem).Should().BeFalse();
        settings.GetToolbarItemVisible(ToolbarItem, defaultValue: true).Should().BeFalse();

        settings.SetToolbarItemVisible(ToolbarItem, visible: true, defaultValue: true);
        AppSettings.GetBool("formbrowse_toolbar_visibility_" + ToolbarItem).Should().BeNull();
    }
}
