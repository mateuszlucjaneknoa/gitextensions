using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace GitExtensions.Extensibility;

/// <summary>
///  Set of DEBUG-only helpers.
/// </summary>
public static class DebugHelpers
{
    [Conditional("DEBUG")]
    public static void Assert([DoesNotReturnIf(false)] bool condition, string message)
    {
        if (!condition)
        {
            Fail(message);
        }
    }

    [Conditional("DEBUG")]
    public static void Fail(string message)
    {
        if (Debugger.IsAttached || IsTestRunning)
        {
            Debug.Fail(message);
        }
        else
        {
            Debugger.Launch();

            if (!Debugger.IsAttached)
            {
                throw new InvalidOperationException(message);
            }
        }
    }

    [Conditional("DEBUG")]
    public static void Trace(string message, [CallerMemberName] string caller = "")
    {
        // colon and noBreakSpace are used to detect such messages in order to show them in the Output History
        const char noBreakSpace = '\u00a0';
        Debug.WriteLine($"{caller}:{noBreakSpace}{message}");
    }

    [Conditional("DEBUG")]
    public static void TraceIf(bool condition, string message, [CallerMemberName] string caller = "")
    {
        if (condition)
        {
            Trace(message, caller);
        }
    }

    private const string TestHostName = "testhost";

    // On Windows the test host is an apphost (testhost.exe); on Linux and macOS it runs as "dotnet testhost.dll".
    private static bool IsTestRunning
        => string.Equals(Path.GetFileNameWithoutExtension(Environment.ProcessPath), TestHostName, StringComparison.OrdinalIgnoreCase)
            || string.Equals(System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name, TestHostName, StringComparison.OrdinalIgnoreCase);
}
