namespace GitExtensions.Extensibility.UI;

/// <summary>
///  The kind of message a message box shows, which decides its icon.
/// </summary>
public enum MessageBoxIcon
{
    /// <summary>No icon.</summary>
    None,

    /// <summary>An informational message.</summary>
    Information,

    /// <summary>A question to the user.</summary>
    Question,

    /// <summary>A warning.</summary>
    Warning,

    /// <summary>An error.</summary>
    Error,
}
