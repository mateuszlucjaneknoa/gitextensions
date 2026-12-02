namespace GitExtensions.Extensibility.Settings;

/// <summary>
///  A plugin setting: a neutral model (name, caption, default value). Each front end builds the editing control
///  for each setting type.
/// </summary>
public interface ISetting
{
    /// <summary>
    /// Name of the setting
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Caption of the setting
    /// </summary>
    string Caption { get; }
}
