using GitCommands.Settings;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Services;

namespace GitUI.Avalonia.Tests.Services;

[TestFixture]
public class FileManagerTests
{
    private sealed class FakeBus(Func<IReadOnlyList<string>, CancellationToken, Task> onShow) : IFileManagerBus
    {
        public List<string> Uris { get; } = [];

        public int Calls { get; private set; }

        public Task ShowItemsAsync(IReadOnlyList<string> uris, CancellationToken cancellationToken)
        {
            Calls++;
            Uris.AddRange(uris);
            return onShow(uris, cancellationToken);
        }
    }

    private readonly List<(DesktopPlatform Platform, string Path)> _revealed = [];

    [SetUp]
    public void SetUp() => _revealed.Clear();

    private FileManager Create(DesktopPlatform platform, FakeBus bus, bool fallbackResult = true)
        => new(
            platform,
            bus,
            TimeSpan.FromMilliseconds(100),
            reveal: (p, path) =>
            {
                _revealed.Add((p, path));
                return Task.FromResult(fallbackResult);
            });

    [Test]
    public async Task Linux_sends_the_file_uri_to_the_bus_without_fallback()
    {
        FakeBus bus = new((_, _) => Task.CompletedTask);

        bool result = await Create(DesktopPlatform.Linux, bus).ShowInFolderAsync("/tmp/a b/#x%41.txt");

        result.Should().BeTrue();
        bus.Uris.Should().Equal("file:///tmp/a%20b/%23x%2541.txt");
        _revealed.Should().BeEmpty();
    }

    [Test]
    public async Task Linux_falls_back_to_the_process_when_the_service_is_missing()
    {
        FakeBus bus = new((_, _) => throw new FileManagerServiceMissingException("none"));

        bool result = await Create(DesktopPlatform.Linux, bus).ShowInFolderAsync("/tmp/f.txt");

        result.Should().BeTrue();
        _revealed.Should().Equal((DesktopPlatform.Linux, "/tmp/f.txt"));
    }

    [Test]
    public async Task Linux_fallback_failure_is_reported()
    {
        FakeBus bus = new((_, _) => throw new FileManagerServiceMissingException("none"));

        (await Create(DesktopPlatform.Linux, bus, fallbackResult: false).ShowInFolderAsync("/tmp/f.txt")).Should().BeFalse();
    }

    [Test]
    public async Task Linux_timeout_counts_as_success_and_does_not_open_a_second_window()
    {
        FakeBus bus = new((_, token) => Task.Delay(Timeout.Infinite, token));

        bool result = await Create(DesktopPlatform.Linux, bus).ShowInFolderAsync("/tmp/f.txt");

        result.Should().BeTrue();
        _revealed.Should().BeEmpty();
    }

    [Test]
    public async Task Linux_other_bus_error_is_a_failure_without_fallback()
    {
        FakeBus bus = new((_, _) => throw new InvalidOperationException("boom"));

        bool result = await Create(DesktopPlatform.Linux, bus).ShowInFolderAsync("/tmp/f.txt");

        result.Should().BeFalse();
        _revealed.Should().BeEmpty();
    }

    [TestCase(DesktopPlatform.MacOS)]
    [TestCase(DesktopPlatform.Windows)]
    public async Task Other_platforms_never_use_the_bus(DesktopPlatform platform)
    {
        FakeBus bus = new((_, _) => Task.CompletedTask);

        await Create(platform, bus).ShowInFolderAsync("/tmp/f.txt");

        bus.Calls.Should().Be(0);
        _revealed.Should().Equal((platform, "/tmp/f.txt"));
    }

    [TestCase("/tmp/f%41.txt", "file:///tmp/f%2541.txt")]
    [TestCase("/tmp/zażółć.txt", "file:///tmp/za%C5%BC%C3%B3%C5%82%C4%87.txt")]
    [TestCase("/tmp/a?b&c=d'e.txt", "file:///tmp/a%3Fb%26c%3Dd%27e.txt")]
    [TestCase("/tmp/-._~/x", "file:///tmp/-._~/x")]
    public void ToFileUri_percent_encodes_the_utf8_bytes_and_escapes_percent(string path, string expected)
        => FileManager.ToFileUri(path).Should().Be(expected);

    [TestCase("org.freedesktop.DBus.Error.ServiceUnknown", true)]
    [TestCase("org.freedesktop.DBus.Error.NameHasNoOwner", true)]
    [TestCase("org.freedesktop.DBus.Error.Spawn.ExecFailed", true)]
    [TestCase("org.freedesktop.DBus.Error.Spawn.ChildExited", true)]
    [TestCase("org.freedesktop.DBus.Error.Spawn.ServiceNotFound", true)]
    [TestCase("org.freedesktop.DBus.Error.AccessDenied", false)]
    [TestCase(null, false)]
    public void IsServiceMissingError_classifies_activation_failures_as_missing(string? errorName, bool expected)
        => DBusFileManagerBus.IsServiceMissingError(errorName).Should().Be(expected);
}
