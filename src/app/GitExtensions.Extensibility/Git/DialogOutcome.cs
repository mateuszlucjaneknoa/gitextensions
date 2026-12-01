namespace GitExtensions.Extensibility.Git;

/// <summary>
///  The outcome of a dialog that also starts an operation, such as a push or a pull.
/// </summary>
/// <param name="Done">Whether the dialog finished with an action (the former <see langword="bool"/> return value).</param>
/// <param name="Completed">Whether the started operation completed (the former <see langword="out"/> parameter).</param>
public readonly record struct DialogOutcome(bool Done, bool Completed);
