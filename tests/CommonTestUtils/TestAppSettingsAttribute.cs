using GitCommands;
using NUnit.Framework;
using NUnit.Framework.Interfaces;

namespace CommonTestUtils;

[AttributeUsage(AttributeTargets.Assembly)]
public sealed class TestAppSettingsAttribute : Attribute, ITestAction
{
    private const string LockFileName = "GitExtensionsTestAssemblySerializer.lock";
    private static readonly TimeSpan _lockRetryDelay = TimeSpan.FromMilliseconds(100);

    // A file lock serializes the test assemblies across processes. Named semaphores do not exist on Linux and macOS.
    private FileStream? _lock;

    public ActionTargets Targets => ActionTargets.Suite;

    public void BeforeTest(ITest test)
    {
        _lock = AcquireLock();

        // A test host usually runs under the shared dotnet runtime rather than a native testhost apphost. Then the
        // process path - and therefore AppSettings.GetGitExtensionsDirectory() - points at the dotnet install directory
        // instead of the test output, so app-relative content such as the Themes folder cannot be found.
        // Pin the path to the test's own directory so it resolves.
        AppSettings.GetTestAccessor().ApplicationExecutablePath = Path.Combine(AppContext.BaseDirectory, "GitExtensions");

        File.Delete(AppSettings.SettingsContainer.SettingsCache.SettingsFilePath);
        AppSettings.SettingsContainer.SettingsCache.Load();

        AppSettings.CheckForUpdates = false;
        AppSettings.ShowAvailableDiffTools = false;

        // Create the settings file so that the SettingsCache does not think it should reload the file again and again
        AppSettings.SettingsContainer.SettingsCache.Save();
    }

    public void AfterTest(ITest test)
    {
        AppSettings.SettingsContainer.SettingsCache.Dispose();

        _lock?.Dispose();
        _lock = null;
    }

    private static FileStream AcquireLock()
    {
        string path = Path.Join(Path.GetTempPath(), LockFileName);
        while (true)
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, bufferSize: 1, FileOptions.DeleteOnClose);
            }
            catch (IOException)
            {
                // Another test assembly holds the lock.
                Thread.Sleep(_lockRetryDelay);
            }
        }
    }
}
