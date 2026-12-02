using Avalonia;
using Avalonia.Headless;
using Avalonia.Input;
using GitUI.Avalonia.AskPass;

namespace GitUI.Avalonia.AskPassTestHost;

/// <summary>
///  Runs <see cref="AskPassEntryPoint"/>.TryRun as the app does, on the headless platform. Once the prompt is open it
///  reports <see cref="OpenedSignal"/> on standard error, types <see cref="TextVariable"/> and presses
///  <see cref="KeyVariable"/> (<c>Enter</c>, <c>Escape</c>, or <c>None</c> to leave the prompt open).
/// </summary>
internal static class Program
{
    /// <summary>The variable with the text to type.</summary>
    public const string TextVariable = "GE_ASKPASS_TEST_TEXT";

    /// <summary>The variable with the key to press after typing.</summary>
    public const string KeyVariable = "GE_ASKPASS_TEST_KEY";

    /// <summary>The line written to standard error once the prompt is open.</summary>
    public const string OpenedSignal = "askpass-test-host: opened";

    /// <summary>The exit code when the arguments and environment are not an askpass request.</summary>
    public const int NotAskPassExitCode = 2;

    private const string NoKey = "None";

    public static int Main(string[] args)
        => AskPassEntryPoint.TryRun(
            args,
            Environment.GetEnvironmentVariable,
            builder => builder.UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = true }),
            AnswerAsync)
        ?? NotAskPassExitCode;

    private static async Task AnswerAsync(FormAskPass window)
    {
        await Console.Error.WriteLineAsync(OpenedSignal);
        await Console.Error.FlushAsync();

        string? text = Environment.GetEnvironmentVariable(TextVariable);
        if (!string.IsNullOrEmpty(text))
        {
            window.KeyTextInput(text);
        }

        string key = Environment.GetEnvironmentVariable(KeyVariable) ?? NoKey;
        if (key != NoKey)
        {
            window.KeyPressQwerty(Enum.Parse<PhysicalKey>(key), RawInputModifiers.None);
        }
    }
}
