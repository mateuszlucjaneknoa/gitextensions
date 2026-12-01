using GitCommands;

namespace GitCommandsTests;
public class PathEqualityComparerTests
{
    private PathEqualityComparer _comparer = null!;

    [SetUp]
    public void Setup()
    {
        _comparer = new PathEqualityComparer();
    }

    [Platform(Include = "Win", Reason = "Expects the case-insensitive Windows file system")]
    [TestCase("C:\\WORK\\GitExtensions\\", "C:/Work/GitExtensions/")]
    [TestCase("\\\\my-pc\\Work\\GitExtensions\\", "//my-pc/WORK/GitExtensions/")]
    public void Equals(string input, string expected)
    {
        true.Should().Be(_comparer.Equals(input, expected));
    }

    // POSIX twins of Equals: the same normalisation (full path, no trailing separator) with POSIX paths.
    [Platform(Exclude = "Win", Reason = "POSIX paths")]
    [TestCase("/work/GitExtensions/", "/work/GitExtensions")]
    [TestCase("/work/./GitExtensions/", "/work/GitExtensions/")]
    [TestCase("/work/other/../GitExtensions", "/work/GitExtensions/")]
    [TestCase("/", "/")]
    public void Equals_posix(string input, string expected)
    {
        _comparer.Equals(input, expected).Should().BeTrue();
        _comparer.GetHashCode(input).Should().Be(_comparer.GetHashCode(expected));
    }

    [Test]
    [Platform(Exclude = "Win", Reason = "Linux and macOS compare paths case-sensitively here")]
    public void Equals_posix_should_be_case_sensitive()
    {
        _comparer.Equals("/work/GitExtensions", "/WORK/GitExtensions").Should().BeFalse();
    }
}
