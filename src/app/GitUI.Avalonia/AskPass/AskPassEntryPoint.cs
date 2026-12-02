using System.Text;
using Avalonia;
using Avalonia.Threading;
using GitUI.AskPass;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;

namespace GitUI.Avalonia.AskPass;

/// <summary>
///  The askpass path of the app (GE-016), run before the normal start: ssh and git run the app's executable with the
///  prompt as the only argument and read the answer from standard output. Shared by the app's <c>Main</c> and the
///  test host, which only adds the headless platform and its key presses.
/// </summary>
public static class AskPassEntryPoint
{
    private const string ErrorPrefix = "Git Extensions askpass: ";

    /// <summary>
    ///  Shows the prompt and returns the exit code when the app was started as an askpass program; returns
    ///  <see langword="null"/> otherwise, before touching anything, and the app starts normally.
    /// </summary>
    /// <param name="args">The command-line arguments after the executable.</param>
    /// <param name="getEnvironmentVariable">Reads an environment variable.</param>
    /// <param name="usePlatform">Adds the windowing platform to the app builder (<c>UsePlatformDetect</c> in the app).</param>
    public static int? TryRun(
        IReadOnlyList<string> args,
        Func<string, string?> getEnvironmentVariable,
        Func<AppBuilder, AppBuilder> usePlatform)
        => TryRun(args, getEnvironmentVariable, usePlatform, afterOpened: null);

    /// <summary>As <see cref="TryRun(IReadOnlyList{string}, Func{string, string?}, Func{AppBuilder, AppBuilder})"/>, for the test host.</summary>
    /// <param name="args">The command-line arguments after the executable.</param>
    /// <param name="getEnvironmentVariable">Reads an environment variable.</param>
    /// <param name="usePlatform">Adds the windowing platform to the app builder.</param>
    /// <param name="afterOpened">Runs once the prompt is open (the test host types its keys).</param>
    internal static int? TryRun(
        IReadOnlyList<string> args,
        Func<string, string?> getEnvironmentVariable,
        Func<AppBuilder, AppBuilder> usePlatform,
        Func<FormAskPass, Task>? afterOpened)
    {
        ArgumentNullException.ThrowIfNull(usePlatform);

        // Detect first: a normal start must keep its console as it is (sanity S8).
        if (!AskPassRequest.TryCreate(args, getEnvironmentVariable, Console.IsOutputRedirected, out AskPassRequest? request))
        {
            return null;
        }

        // ssh and git take all of standard output as the answer: nothing else may reach it (sanity S2).
        TextWriter originalOut = Console.Out;
        using Stream answerOutput = Console.OpenStandardOutput();
        Console.SetOut(Console.Error);
        try
        {
            AskPassResult result = Show(request, usePlatform, afterOpened);
            WriteAnswer(answerOutput, result.Answer);
            return result.ExitCode;
        }
        catch (Exception exception)
        {
            // Never the answer: only the failure.
            Console.Error.WriteLine($"{ErrorPrefix}{exception.GetType().Name}: {exception.Message}");
            return AskPassResult.CancelledExitCode;
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>Writes <paramref name="answer"/> once, as UTF-8 without a byte-order mark and with a line feed; nothing for <see langword="null"/>.</summary>
    public static void WriteAnswer(Stream output, string? answer)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (answer is null)
        {
            return;
        }

        using StreamWriter writer = new(output, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), bufferSize: -1, leaveOpen: true);
        writer.Write(answer);
        writer.Write('\n');
        writer.Flush();
    }

    private static AskPassResult Show(AskPassRequest request, Func<AppBuilder, AppBuilder> usePlatform, Func<FormAskPass, Task>? afterOpened)
    {
        DesktopEnvironment environment = DesktopEnvironment.Current;
        usePlatform(AppBuilder.Configure(() => new AskPassApplication(environment, DesktopSettingsFactory.Create(environment)))).SetupWithoutStarting();

        FormAskPass window = new(new FormAskPassViewModel(request), environment, new MessageBoxTexts(translationName: null));
        using CancellationTokenSource closed = new();
        window.Closed += (_, _) => closed.Cancel();
        if (afterOpened is not null)
        {
            window.Opened += (_, _) => _ = Dispatcher.UIThread.InvokeAsync(() => RunAfterOpenedAsync(window, afterOpened));
        }

        window.Show();
        Dispatcher.UIThread.MainLoop(closed.Token);
        return window.Result;
    }

    private static async Task RunAfterOpenedAsync(FormAskPass window, Func<FormAskPass, Task> afterOpened)
    {
        try
        {
            await afterOpened(window);
        }
        catch (Exception exception)
        {
            await Console.Error.WriteLineAsync($"{ErrorPrefix}{exception.GetType().Name}: {exception.Message}");
            window.Close();
        }
    }
}
