using GitUI;

namespace GitUITests;

[TestFixture]
public sealed class WindowPositionsTests
{
    private static readonly Rectangle[] _screens = [new(0, 0, 1920, 1080), new(1920, 0, 1280, 1024)];

    private string _folder = null!;

    [SetUp]
    public void SetUp()
    {
        _folder = Path.Join(Path.GetTempPath(), "GE-012-" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private string FilePath => Path.Join(_folder, WindowPositionStore.FileName);

    [Test]
    public void A_saved_position_should_be_read_back_by_a_new_store()
    {
        new WindowPositionStore(FilePath).Save(new WindowPosition(new Rectangle(100, 50, 1280, 800), 144, WindowPositionState.Maximized, "FormBrowse"));

        WindowPosition? read = new WindowPositionStore(FilePath).Get("FormBrowse");

        read.Should().NotBeNull();
        read!.Rect.Should().Be(new Rectangle(100, 50, 1280, 800));
        read.DeviceDpi.Should().Be(144);
        read.State.Should().Be(WindowPositionState.Maximized);
    }

    [Test]
    public void Saving_should_replace_the_window_and_keep_the_others()
    {
        WindowPositionStore store = new(FilePath);
        store.Save(new WindowPosition(new Rectangle(1, 1, 10, 10), 96, WindowPositionState.Normal, "FormBrowse"));
        store.Save(new WindowPosition(new Rectangle(2, 2, 20, 20), 96, WindowPositionState.Normal, "FormCommit"));
        store.Save(new WindowPosition(new Rectangle(3, 3, 30, 30), 96, WindowPositionState.Normal, "FormBrowse"));

        WindowPositionStore read = new(FilePath);
        read.Get("FormBrowse")!.Rect.Should().Be(new Rectangle(3, 3, 30, 30));
        read.Get("FormCommit")!.Rect.Should().Be(new Rectangle(2, 2, 20, 20));
    }

    [Test]
    public void The_file_should_use_the_WinForms_element_names()
    {
        new WindowPositionStore(FilePath).Save(new WindowPosition(new Rectangle(1, 2, 3, 4), 96, WindowPositionState.Normal, "FormBrowse"));

        string xml = File.ReadAllText(FilePath);

        xml.Should().Contain("<WindowPositionList").And.Contain("<WindowPositions>").And.Contain("<Name>FormBrowse</Name>").And.Contain("<State>Normal</State>");
    }

    [TestCase("")]
    [TestCase("not xml")]
    [TestCase("<WindowPositionList><WindowPositions><WindowPosition><State>Sideways</State></WindowPosition></WindowPositions></WindowPositionList>")]
    public void A_damaged_or_missing_file_should_read_as_no_positions(string content)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, content);

        new WindowPositionStore(FilePath).Get("FormBrowse").Should().BeNull();
        new WindowPositionStore(Path.Join(_folder, "missing.xml")).Get("FormBrowse").Should().BeNull();
    }

    [Test]
    public void A_window_on_a_screen_should_keep_its_location()
    {
        WindowPlacement.FitWindowOnScreen(new Rectangle(2000, 100, 800, 600), _screens).Should().Be(new Point(2000, 100));
    }

    [Test]
    public void A_window_mostly_off_its_screen_but_still_reachable_should_keep_its_location()
    {
        WindowPlacement.FitWindowOnScreen(new Rectangle(-300, 100, 800, 600), _screens).Should().Be(new Point(-300, 100));
    }

    [TestCase(5000, 100)]
    [TestCase(100, 3000)]
    [TestCase(-2000, -2000)]
    public void A_window_off_every_screen_should_be_placed_by_the_caller(int x, int y)
    {
        // The caller centres it (checklist J2).
        WindowPlacement.FitWindowOnScreen(new Rectangle(x, y, 800, 600), _screens).Should().BeNull();
    }

    [Test]
    public void Without_screens_a_window_should_be_placed_by_the_caller()
    {
        WindowPlacement.FitWindowOnScreen(new Rectangle(0, 0, 800, 600), []).Should().BeNull();
    }
}
