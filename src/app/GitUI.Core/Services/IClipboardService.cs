namespace GitUI.Services;

/// <summary>The clipboard (WinForms <c>ClipboardUtil</c>).</summary>
public interface IClipboardService
{
    /// <summary>Puts <paramref name="text"/> on the clipboard; a failure is traced, never thrown.</summary>
    Task SetTextAsync(string text);
}
