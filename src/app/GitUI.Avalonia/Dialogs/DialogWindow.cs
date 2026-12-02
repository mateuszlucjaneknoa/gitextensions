using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Input;
using GitUI.Avalonia.Platform;

namespace GitUI.Avalonia.Dialogs;

/// <summary>
///  The base of ported dialogs (WinForms <c>GitExtensionsForm</c> shown as a dialog): Esc closes it, as does ⌘. on
///  macOS (§7.3, checklist H3); it is a dialog window for the window manager and has no taskbar entry.
/// </summary>
public class DialogWindow : Window
{
    /// <summary>Initializes a new instance of the <see cref="DialogWindow"/> class.</summary>
    public DialogWindow()
        : this(DesktopEnvironment.Current)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DialogWindow"/> class for <paramref name="environment"/>.</summary>
    public DialogWindow(DesktopEnvironment environment)
    {
        Environment = environment;
        ShowInTaskbar = false;
        X11Properties.SetNetWmWindowType(this, X11NetWmWindowType.Dialog);
    }

    /// <summary>Gets the platform, for its cancel keys.</summary>
    protected DesktopEnvironment Environment { get; }

    /// <summary>Returns whether <paramref name="e"/> cancels a dialog on <paramref name="environment"/>.</summary>
    public static bool IsCancelKey(KeyEventArgs e, DesktopEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(e);
        ArgumentNullException.ThrowIfNull(environment);
        return (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None)
            || (environment.IsMacOS && e.Key == Key.OemPeriod && e.KeyModifiers == KeyModifiers.Meta);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new DialogWindowAutomationPeer(this);

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && IsCancelKey(e, Environment))
        {
            e.Handled = true;
            Close();
        }
    }

    /// <summary>
    ///  The window's peer: the accessible name (<see cref="AutomationProperties.NameProperty"/>) wins over the title, so a
    ///  dialog with a blank title is still announced by name (D37, GE-007-D3). Avalonia's window peer reads only the title.
    /// </summary>
    private sealed class DialogWindowAutomationPeer(Window owner) : WindowAutomationPeer(owner)
    {
        protected override string? GetNameCore()
            => AutomationProperties.GetName(Owner) is { Length: > 0 } name ? name : base.GetNameCore();
    }
}
