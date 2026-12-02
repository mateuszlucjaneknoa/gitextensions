using GitExtensions.Extensibility.Translations;
using ResourceManager;

namespace GitUI.Avalonia.Dialogs;

/// <summary>
///  Button captions of the shared message box, with the keys of the WinForms <c>GitUI.TranslatedStrings</c>
///  (category <c>TranslatedStrings</c>) and <c>GitUI.MessageBoxes</c>, so every language keeps its wording.
/// </summary>
public sealed class MessageBoxTexts
{
    private readonly ButtonTexts _buttons = new();
    private readonly RetryText _retryText = new();

    /// <summary>Initializes a new instance of the <see cref="MessageBoxTexts"/> class in <paramref name="translationName"/>.</summary>
    public MessageBoxTexts(string? translationName)
    {
        Translator.Translate(_buttons, translationName);
        Translator.Translate(_retryText, translationName);
    }

    /// <summary>Gets the OK caption.</summary>
    public string OK => _buttons.OK.Text;

    /// <summary>Gets the Cancel caption.</summary>
    public string Cancel => _buttons.Cancel.Text;

    /// <summary>Gets the Yes caption.</summary>
    public string Yes => _buttons.Yes.Text;

    /// <summary>Gets the No caption.</summary>
    public string No => _buttons.No.Text;

    /// <summary>Gets the Retry caption.</summary>
    public string Retry => _retryText.Retry.Text;

    [TranslationCategory("TranslatedStrings")]
    private sealed class ButtonTexts : Translate
    {
        // Field names are the translation ids: keep them as in GitUI/TranslatedStrings.cs and GitUI/MessageBoxes.cs.
        private readonly TranslationString _yes = new("Yes");
        private readonly TranslationString _no = new("No");
        private readonly TranslationString _okText = new("OK");
        private readonly TranslationString _cancelText = new("Cancel");

        public TranslationString Yes => _yes;

        public TranslationString No => _no;

        public TranslationString OK => _okText;

        public TranslationString Cancel => _cancelText;
    }

    [TranslationCategory("MessageBoxes")]
    private sealed class RetryText : Translate
    {
        private readonly TranslationString _retry = new("Retry");

        public TranslationString Retry => _retry;
    }
}
