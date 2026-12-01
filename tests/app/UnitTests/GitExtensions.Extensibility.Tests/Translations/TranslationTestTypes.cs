using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.Translations.Xliff;

namespace GitExtensions.ExtensibilityTests.Translations;

#pragma warning disable SA1401 // Fields should be private -- public mutable fields are what the engine must skip
#pragma warning disable SA1402 // File may only contain a single type -- small test doubles

internal sealed class SampleItem
{
    public string? Text { get; set; }

    public string? ToolTipText { get; set; }

    public string? Other { get; set; }
}

[LocalizableProperties(nameof(Other), nameof(Items))]
internal sealed class SampleListItem
{
    public string? Other { get; set; }

    public string? Text { get; set; }

    public List<string> Items { get; } = [];
}

internal sealed class SampleString(string text)
{
    public string Text { get; private set; } = text;
}

internal sealed class SampleView
{
    public string SampleField = "Public mutable field";

    private readonly SampleItem _button = new() { Text = "&Commit", ToolTipText = "Commit the changes", Other = "Not translated" };
    private readonly SampleItem _NO_TRANSLATE_label = new() { Text = "Branch name" };
    private readonly SampleItem _number = new() { Text = "123" };
    private readonly SampleListItem _choices = new() { Other = "Choose", Text = "Not listed", Items = { "First", "Second" } };

    public string Text { get; set; } = "Sample view";

    public SampleItem Button => _button;

    public SampleItem Label => _NO_TRANSLATE_label;

    public SampleItem Number => _number;

    public SampleListItem Choices => _choices;
}

[TranslationCategory(Category)]
internal sealed class CategorizedView
{
    public const string Category = "FormSample";

    private readonly SampleItem _title = new() { Text = "Title" };

    public SampleItem Title => _title;
}

[TranslationCategory(CategorizedView.Category)]
internal sealed class CategorizedViewModel
{
    private readonly SampleString _closeAll = new("Close all windows");

    public SampleString CloseAll => _closeAll;
}

[TranslationCategory("OtherForm")]
internal sealed class OtherViewModel
{
    private readonly SampleString _message = new("Message");

    public SampleString Message => _message;
}
