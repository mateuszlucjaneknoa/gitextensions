namespace GitExtensions.Extensibility.UI;

/// <summary>
///  The set of buttons a message box shows. The front end orders them according to the platform's conventions.
/// </summary>
public enum MessageBoxButtons
{
    /// <summary>An OK button.</summary>
    OK,

    /// <summary>OK and Cancel buttons.</summary>
    OKCancel,

    /// <summary>Yes and No buttons.</summary>
    YesNo,

    /// <summary>Yes, No and Cancel buttons.</summary>
    YesNoCancel,

    /// <summary>Retry and Cancel buttons.</summary>
    RetryCancel,
}
