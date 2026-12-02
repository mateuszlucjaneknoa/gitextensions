using System.Text;
using Avalonia;
using GitUI.Avalonia.AskPass;

namespace GitUI.AvaloniaTests.AskPass;

[TestFixture]
public sealed class AskPassEntryPointTests
{
    private static readonly object?[] NormalStarts =
    [
        new object?[] { Array.Empty<string>(), null },
        new object?[] { new[] { "browse" }, null },
        new object?[] { new[] { "browse" }, "1" },
        new object?[] { new[] { "fileeditor", "/repo/.git/COMMIT_EDITMSG" }, "1" },
        new object?[] { new[] { "Enter passphrase: " }, null },
    ];

    [TestCaseSource(nameof(NormalStarts))]
    public void TryRun_on_a_normal_start_should_return_null_and_leave_the_console_alone(string[] args, string? marker)
    {
        // Sanity S8: the request is detected before standard output is protected.
        TextWriter before = Console.Out;
        bool platformUsed = false;

        int? exitCode = AskPassEntryPoint.TryRun(
            args,
            name => name == "GITEXT_ASKPASS" ? marker : null,
            builder =>
            {
                platformUsed = true;
                return builder;
            });

        exitCode.Should().BeNull();
        platformUsed.Should().BeFalse();
        Console.Out.Should().BeSameAs(before);
    }

    [Test]
    public void WriteAnswer_should_write_UTF8_without_a_byte_order_mark_and_one_line_feed()
    {
        const string answer = "zażółć gęślą";
        using MemoryStream output = new();

        AskPassEntryPoint.WriteAnswer(output, answer);

        output.ToArray().Should().Equal(new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(answer + "\n"));
    }

    [Test]
    public void WriteAnswer_without_an_answer_should_write_nothing()
    {
        using MemoryStream output = new();

        AskPassEntryPoint.WriteAnswer(output, answer: null);

        output.Length.Should().Be(0);
    }

    [Test]
    public void WriteAnswer_should_leave_the_output_open()
    {
        using MemoryStream output = new();

        AskPassEntryPoint.WriteAnswer(output, "a");

        output.CanWrite.Should().BeTrue();
    }
}
