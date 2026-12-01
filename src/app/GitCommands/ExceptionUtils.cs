using System.Collections;
using System.Text;

namespace GitCommands;

public static class ExceptionUtils
{
    public static bool IsIgnorable(Exception e)
    {
        return e is ThreadAbortException;
    }

    public static string ToStringWithData(this Exception e)
    {
        StringBuilder sb = new();
        sb.AppendLine(e.ToString());
        sb.AppendLine();
        foreach (DictionaryEntry entry in e.Data)
        {
            sb.AppendLine(entry.Key + " = " + entry.Value);
        }

        return sb.ToString();
    }
}
