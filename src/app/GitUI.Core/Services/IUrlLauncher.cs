namespace GitUI.Services;

/// <summary>Opens a web address in the user's default browser (WinForms <c>OsShellUtil.OpenUrlInDefaultBrowser</c>).</summary>
public interface IUrlLauncher
{
    /// <summary>Opens <paramref name="url"/>; a failure is traced, never thrown.</summary>
    Task OpenUrlAsync(string url);
}
