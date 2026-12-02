using GitCommands;
using GitExtensions.Extensibility;

namespace GitUI;

/// <summary>
///  Shows exceptions to the user. Moved out of GitCommands, which shows no UI (WinForms, frozen).
/// </summary>
public static class ExceptionDialogs
{
    public static void ShowException(Exception e, bool canIgnore = true)
    {
        ShowException(e, string.Empty, canIgnore);
    }

    public static void ShowException(Exception e, string info, bool canIgnore = true)
    {
        ShowException(null, e, info, canIgnore);
    }

    public static void ShowException(IWin32Window? owner, Exception e, string info, bool canIgnore)
    {
        if (!(canIgnore && ExceptionUtils.IsIgnorable(e)))
        {
            MessageBoxes.ShowError(owner, string.Join(Environment.NewLine + Environment.NewLine, info, e.ToStringWithData()));
        }
    }
}
