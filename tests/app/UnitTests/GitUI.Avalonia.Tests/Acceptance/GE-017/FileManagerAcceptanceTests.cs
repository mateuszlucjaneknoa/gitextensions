using GitCommands.Settings;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Services;

namespace GitUI.AvaloniaTests.Acceptance.GE017;

/// <summary>GE-017 AC1/AC3 at the <see cref="FileManager"/> level, with fakes only (nothing is started).</summary>
[TestFixture]
public class FileManagerAcceptanceTests
{
    private sealed class FakeBus(Func<CancellationToken, Task> onShow) : IFileManagerBus
    {
        public Task ShowItemsAsync(IReadOnlyList<string> uris, CancellationToken cancellationToken) => onShow(cancellationToken);
    }

    // AC1: a relative path is sent as an absolute file URI.
    [Test]
    public async Task ShowInFolder_RelativePath_SendsAbsoluteUri()
    {
        List<string> sent = [];
        FakeUriBus bus = new(sent);

        await new FileManager(DesktopPlatform.Linux, bus).ShowInFolderAsync("rel/file.txt");

        sent.Should().ContainSingle().Which.Should().Be(new Uri(Path.GetFullPath("rel/file.txt")).AbsoluteUri).And.StartWith("file:///");
    }

    // AC1: a path containing '?' must not turn into a URI query (the folder would be wrong).
    [Test]
    public async Task ShowInFolder_PathWithQuestionMark_UriKeepsItInThePath()
    {
        List<string> sent = [];

        await new FileManager(DesktopPlatform.Linux, new FakeUriBus(sent)).ShowInFolderAsync("/tmp/what?/f.txt");

        sent.Should().Equal("file:///tmp/what%3F/f.txt");
    }

    // AC1 (GE-017-D1): a file name that itself contains a valid percent-escape ("%41", "%20", "%2F") is a different
    // file than the decoded one; the URI must escape the '%'.
    [TestCase("/tmp/f%41.txt", "file:///tmp/f%2541.txt")]
    [TestCase("/tmp/a%20b.txt", "file:///tmp/a%2520b.txt")]
    [TestCase("/tmp/a%2Fb.txt", "file:///tmp/a%252Fb.txt")]
    [TestCase("/tmp/%E2%82%AC/x", "file:///tmp/%25E2%2582%25AC/x")]
    public async Task ShowInFolder_NameWithPercentEscape_UriEscapesThePercent(string path, string expectedUri)
    {
        List<string> sent = [];

        await new FileManager(DesktopPlatform.Linux, new FakeUriBus(sent)).ShowInFolderAsync(path);

        sent.Should().Equal(expectedUri);
    }

    // AC3: Open and OpenFolder pass the platform and path through and report the opener's failure.
    [TestCase(false)]
    [TestCase(true)]
    public async Task Open_ReportsTheOpenersResult(bool openerResult)
    {
        List<(DesktopPlatform, string)> calls = [];
        FileManager manager = new(
            DesktopPlatform.Linux,
            new FakeBus(_ => Task.CompletedTask),
            open: (p, path) =>
            {
                calls.Add((p, path));
                return Task.FromResult(openerResult);
            });

        (await manager.OpenAsync("/tmp/x.unknown")).Should().Be(openerResult);

        calls.Should().Equal((DesktopPlatform.Linux, "/tmp/x.unknown"));
    }

    // GE-017-D1 re-test: the hand-made encoder agrees with RFC 3986 for every byte class.
    [TestCase("/tmp/~-._/AZaz09", "file:///tmp/~-._/AZaz09")]
    [TestCase("/tmp/a'b\"c<d>e|f[g]h{i}j^k`l@m:n;o=p+q,r$s&t!u(v)w*x", "file:///tmp/a%27b%22c%3Cd%3Ee%7Cf%5Bg%5Dh%7Bi%7Dj%5Ek%60l%40m%3An%3Bo%3Dp%2Bq%2Cr%24s%26t%21u%28v%29w%2Ax")]
    [TestCase("/tmp/line\nbreak\ttab.txt", "file:///tmp/line%0Abreak%09tab.txt")]
    [TestCase("/tmp/\U0001F600/f", "file:///tmp/%F0%9F%98%80/f")]
    [TestCase("/", "file:///")]
    public void ToFileUri_EscapesEverythingOutsideTheUnreservedSet(string path, string expected)
        => FileManager.ToFileUri(path).Should().Be(expected);

    [Test]
    public void ToFileUri_RoundTripsThroughUriUnescape_ForAwkwardNames()
    {
        foreach (string path in new[] { "/tmp/f%41.txt", "/tmp/100%/a b#c?d.txt", "/tmp/zażółć/%E2%82%AC" })
        {
            Uri.UnescapeDataString(new Uri(FileManager.ToFileUri(path)).AbsolutePath).Should().Be(path);
        }
    }

    private sealed class FakeUriBus(List<string> sent) : IFileManagerBus
    {
        public Task ShowItemsAsync(IReadOnlyList<string> uris, CancellationToken cancellationToken)
        {
            sent.AddRange(uris);
            return Task.CompletedTask;
        }
    }
}
