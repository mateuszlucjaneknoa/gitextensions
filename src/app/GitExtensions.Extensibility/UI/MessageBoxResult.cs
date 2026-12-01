namespace GitExtensions.Extensibility.UI;

/// <summary>
///  The button the user chose in a message box. Also used to name the default button by its role, not its position.
/// </summary>
public enum MessageBoxResult
{
    /// <summary>No button: the box was closed without a choice, or no default is requested.</summary>
    None,

    /// <summary>The OK button.</summary>
    OK,

    /// <summary>The Cancel button.</summary>
    Cancel,

    /// <summary>The Yes button.</summary>
    Yes,

    /// <summary>The No button.</summary>
    No,

    /// <summary>The Retry button.</summary>
    Retry,
}
