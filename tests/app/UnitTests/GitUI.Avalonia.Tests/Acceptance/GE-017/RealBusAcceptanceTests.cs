using System.Diagnostics;
using System.Text;
using GitCommands.Settings;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Services;
using Tmds.DBus.Protocol;

namespace GitUI.AvaloniaTests.Acceptance.GE017;

/// <summary>
///  GE-017 AC1: "Show in folder" on Linux calls <c>org.freedesktop.FileManager1.ShowItems</c> on the session bus and
///  falls back when the service is missing. These tests run the real <see cref="DBusFileManagerBus"/> against a
///  private <c>dbus-daemon</c> (own minimal config, no service activation, so no real file manager can start) and,
///  for the success cases, a tiny fake FileManager1 service written with Python/Gio. They never touch the user's
///  session bus. They are ignored where <c>dbus-daemon</c> or Python Gio is not installed.
/// </summary>
[TestFixture]
[NonParallelizable]
public class RealBusAcceptanceTests
{
    private const string AddressVariable = "DBUS_SESSION_BUS_ADDRESS";
    private const string FakeService = """
        import sys, gi
        gi.require_version('Gio', '2.0')
        from gi.repository import Gio, GLib
        log = sys.argv[1]
        XML = '<node><interface name="org.freedesktop.FileManager1"><method name="ShowItems"><arg type="as" name="uris" direction="in"/><arg type="s" name="id" direction="in"/></method></interface></node>'
        def call(conn, sender, path, iface, method, params, inv):
            uris, startup_id = params.unpack()
            with open(log, 'a', encoding='utf-8') as f:
                for u in uris:
                    f.write(u + '\n')
            inv.return_value(None)
        def acquired(conn, name):
            conn.register_object('/org/freedesktop/FileManager1', Gio.DBusNodeInfo.new_for_xml(XML).interfaces[0], call, None, None)
            print('READY', flush=True)
        Gio.bus_own_name(Gio.BusType.SESSION, 'org.freedesktop.FileManager1', Gio.BusNameOwnerFlags.NONE, acquired, None, None)
        GLib.MainLoop().run()
        """;

    private const string DaemonConfig = """
        <busconfig>
          <type>session</type>
          <listen>unix:dir={0}</listen>
          <auth>EXTERNAL</auth>
          <policy context="default"><allow send_destination="*" eavesdrop="true"/><allow eavesdrop="true"/><allow own="*"/></policy>
        </busconfig>
        """;

    private static readonly TimeSpan StartupTimeout = TimeSpan.FromSeconds(20);

    private string _directory = null!;
    private string _log = null!;
    private Process? _daemon;
    private Process? _service;
    private string? _previousAddress;
    private string? _daemonAddress;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        if (!OperatingSystem.IsLinux())
        {
            Assert.Ignore("D-Bus is Linux only.");
        }

        _directory = Path.Combine(Path.GetTempPath(), "ge017-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _log = Path.Combine(_directory, "log.txt");
        _previousAddress = Environment.GetEnvironmentVariable(AddressVariable);

        string config = Path.Combine(_directory, "bus.conf");
        File.WriteAllText(config, string.Format(DaemonConfig, _directory));
        _daemon = Start("dbus-daemon", ["--config-file=" + config, "--print-address", "--nofork"]);
        string? address = await ReadLineAsync(_daemon);
        if (string.IsNullOrEmpty(address))
        {
            Assert.Ignore("dbus-daemon is not available.");
        }

        // Tmds.DBus reads the session address once per process, so the private bus must be set before anything reads it.
        // If something did read it already, it would be the user's real bus: stop rather than use it.
        _daemonAddress = address;
        Environment.SetEnvironmentVariable(AddressVariable, address);
        if (DBusAddress.Session != address)
        {
            Assert.Ignore("The session bus address was already read in this process; not using the real session bus.");
        }
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        Environment.SetEnvironmentVariable(AddressVariable, _previousAddress);
        Stop(_daemon);
        _daemon?.Dispose();
        _daemon = null;
        if (_directory is not null)
        {
            try
            {
                Directory.Delete(_directory, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    [SetUp]
    public void SetUp() => File.Delete(_log);

    [TearDown]
    public void TearDown()
    {
        Stop(_service);
        _service?.Dispose();
        _service = null;
    }

    private static Process Start(string fileName, IEnumerable<string> arguments, string? busAddress = null)
    {
        ProcessStartInfo startInfo = new(fileName) { RedirectStandardOutput = true, UseShellExecute = false };
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        if (busAddress is not null)
        {
            startInfo.Environment[AddressVariable] = busAddress;
        }

        try
        {
            return Process.Start(startInfo)!;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            Assert.Ignore($"{fileName} is not installed.");
            throw;
        }
    }

    private static async Task<string?> ReadLineAsync(Process process)
    {
        try
        {
            return await process.StandardOutput.ReadLineAsync().WaitAsync(StartupTimeout);
        }
        catch (TimeoutException)
        {
            return null;
        }
    }

    private static void Stop(Process? process)
    {
        if (process is null)
        {
            return;
        }

        if (!process.HasExited)
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
        }
    }

    private async Task StartFakeFileManager()
    {
        string script = Path.Combine(_directory, "fake.py");
        File.WriteAllText(script, FakeService, new UTF8Encoding(false));
        _service = Start("python3", ["-I", script, _log], _daemonAddress);
        if (await ReadLineAsync(_service) != "READY")
        {
            Assert.Ignore("python3 with Gio (PyGObject) is not available.");
        }
    }

    private string[] Received() => File.Exists(_log) ? File.ReadAllLines(_log, Encoding.UTF8) : [];

    // AC1: the file's URI reaches ShowItems; paths with space, '#', '%', '?', quotes and non-ASCII characters survive.
    [TestCase("/tmp/plain/file.txt", "file:///tmp/plain/file.txt")]
    [TestCase("/tmp/with space/f.txt", "file:///tmp/with%20space/f.txt")]
    [TestCase("/tmp/#hash/f#1.txt", "file:///tmp/%23hash/f%231.txt")]
    [TestCase("/tmp/100%/f%41.txt", "file:///tmp/100%25/f%2541.txt")]
    [TestCase("/tmp/zażółć/gęślą.txt", "file:///tmp/za%C5%BC%C3%B3%C5%82%C4%87/g%C4%99%C5%9Bl%C4%85.txt")]
    [TestCase("/tmp/what?/is it.txt", "file:///tmp/what%3F/is%20it.txt")]
    public async Task ShowInFolder_FileManagerOnBus_ReceivesTheFileUri(string path, string expectedUri)
    {
        await StartFakeFileManager();
        FileManager manager = new(DesktopPlatform.Linux, new DBusFileManagerBus(), reveal: (_, _) => throw new AssertionException("fallback must not run"));

        bool result = await manager.ShowInFolderAsync(path);

        result.Should().BeTrue();
        Received().Should().Equal(expectedUri);
    }

    // AC1: with no FileManager1 owner on the bus the xdg-open fallback runs (here a fake, nothing is started).
    [Test]
    public async Task ShowInFolder_NoOwnerOnBus_FallsBackToTheFolderOpener()
    {
        List<string> fallback = [];
        FileManager manager = new(DesktopPlatform.Linux, new DBusFileManagerBus(), reveal: (_, path) =>
        {
            fallback.Add(path);
            return Task.FromResult(true);
        });

        bool result = await manager.ShowInFolderAsync("/tmp/a/f.txt");

        result.Should().BeTrue();
        fallback.Should().Equal("/tmp/a/f.txt");
    }

    [Test]
    public async Task ShowItemsAsync_NoOwnerOnBus_ThrowsServiceMissing()
    {
        Func<Task> act = () => new DBusFileManagerBus().ShowItemsAsync(["file:///tmp/f.txt"], CancellationToken.None);

        await act.Should().ThrowAsync<FileManagerServiceMissingException>();
    }

    [Test]
    public async Task ShowInFolder_RunTwice_SendsTwoCalls()
    {
        await StartFakeFileManager();
        FileManager manager = new(DesktopPlatform.Linux, new DBusFileManagerBus());

        (await manager.ShowInFolderAsync("/tmp/a.txt")).Should().BeTrue();
        (await manager.ShowInFolderAsync("/tmp/b.txt")).Should().BeTrue();

        Received().Should().Equal("file:///tmp/a.txt", "file:///tmp/b.txt");
    }
}
