using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace GitUI.Avalonia.Controls;

/// <summary>
///  The way from a window's menu bar into its toolbars, as WinForms ToolStrips have it (GE-012-D6): in menu mode (after
///  Alt or F10) or from a toolbar, Ctrl+Tab moves to the next toolbar and Ctrl+Shift+Tab to the previous one, in their
///  visual order. Past the last (or first) one it returns to the menu bar, or wraps round when the window has no visible
///  menu bar (macOS, sanity R3). The menu bar closes when the focus leaves it (GE-012-D10); a menu's drop-down items are
///  in a popup, so "in the menu" is the logical tree (GE-012-D15). Esc closes an open toolbar drop-down (GE-012-D16).
///  Moving inside a toolbar is the <see cref="ToolStrip"/>'s own (sanity R2).
/// </summary>
public sealed class MenuToolbarCycle
{
    private readonly TopLevel _root;
    private readonly Menu? _menu;

    // The last focus outside the menu bar and the toolbars: where Esc or Tab from a toolbar returns.
    private IInputElement? _outside;

    // Whether the focus came into the toolbars by Ctrl+Tab (WinForms' keyboard activation). A toolbar text field focused
    // otherwise (Ctrl+E into the filter box) leaves Ctrl+Tab to the hotkeys, as a WinForms ToolStripTextBox does.
    private bool _toolbarMode;

    /// <summary>Initializes a new instance of the <see cref="MenuToolbarCycle"/> class and starts listening on <paramref name="root"/>.</summary>
    /// <param name="root">The window.</param>
    /// <param name="menu">The window's menu bar, if it has one.</param>
    public MenuToolbarCycle(TopLevel root, Menu? menu)
    {
        _root = root;
        _menu = menu;

        // Tunnel: before the focus navigation takes Ctrl+Tab and before the hotkeys see it.
        root.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        root.AddHandler(InputElement.GotFocusEvent, OnGotFocus, RoutingStrategies.Bubble, handledEventsToo: true);
        if (menu is not null)
        {
            menu.Closed += OnMenuClosed;
        }
    }

    /// <summary>
    ///  Returns whether the cycle takes <paramref name="e"/>: Ctrl+Tab or Ctrl+Shift+Tab in menu mode, on a toolbar button,
    ///  or in a toolbar text field the cycle moved the focus into. The window's hotkeys leave such a key to it (their
    ///  Ctrl+Tab switches tabs otherwise): tunnelling handlers on one element do not run in the order they were added.
    /// </summary>
    /// <param name="e">The key.</param>
    public bool Takes(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.Key != Key.Tab || (e.KeyModifiers != KeyModifiers.Control && e.KeyModifiers != (KeyModifiers.Control | KeyModifiers.Shift)))
        {
            return false;
        }

        object? focused = _root.FocusManager?.GetFocusedElement();
        return _menu is { IsOpen: true } || (ToolStrip.Of(focused) is not null && (_toolbarMode || focused is not TextBox));
    }

    private bool MenuShows => _menu is { IsEffectivelyVisible: true };

    private bool IsInMenu(object? element)
        => _menu is not null && element is ILogical logical && (logical == _menu || _menu.IsLogicalAncestorOf(logical));

    private IEnumerable<ToolStrip> Toolbars()
        => _root.GetVisualDescendants().OfType<ToolStrip>().Where(bar => bar.IsEffectivelyVisible && bar.FocusableItems.Any());

    // When menu mode ends (Esc, or a command ran) the focus is still on the closed menu item: return it to where it was
    // before the menu opened, as WinForms does (GE-012-D18). If the focus has already moved elsewhere, leave it.
    // Posted: the menu moves the focus onto the top-level item itself while it closes.
    private void OnMenuClosed(object? sender, RoutedEventArgs e)
        => global::Avalonia.Threading.Dispatcher.UIThread.Post(RestoreFocus, global::Avalonia.Threading.DispatcherPriority.Input);

    private void RestoreFocus()
    {
        if (_menu is { IsOpen: true })
        {
            return;
        }

        object? focused = _root.FocusManager?.GetFocusedElement();

        // The menu bar is a "tab once" container that remembers the item last focused in it: left set, forward Tab from the
        // last tab stop wraps into the menu bar instead of to the first stop, and sticks there.
        KeyboardNavigation.SetTabOnceActiveElement(_menu!, null);
        if ((focused is null || IsInMenu(focused)) && _outside is { IsEffectivelyVisible: true, IsEffectivelyEnabled: true, Focusable: true })
        {
            _outside.Focus(NavigationMethod.Directional);
        }
    }

    private void OnGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (!IsInMenu(e.Source) && ToolStrip.Of(e.Source) is null)
        {
            _outside = e.Source as IInputElement;
            _toolbarMode = false;
        }

        if (_menu is { IsOpen: true } && !IsInMenu(e.Source))
        {
            _menu.Close();
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        object? focused = _root.FocusManager?.GetFocusedElement();
        ToolStrip? toolbar = ToolStrip.Of(focused);

        if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None && toolbar is null
            && Toolbars().Aggregate(false, (closed, bar) => bar.CloseDropDowns() | closed))
        {
            e.Handled = true;
            return;
        }

        if (!Takes(e))
        {
            return;
        }

        e.Handled = true;
        bool backward = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        List<ToolStrip> bars = [.. Toolbars()];
        if (bars.Count == 0)
        {
            return;
        }

        int index = toolbar is null ? (backward ? bars.Count : -1) : bars.IndexOf(toolbar);
        int next = index + (backward ? -1 : 1);
        if ((next < 0 || next >= bars.Count) && MenuShows)
        {
            // Past the last (or first) toolbar: back to the menu bar, as WinForms cycles.
            _menu!.Open();
            _menu.Items.OfType<MenuItem>().FirstOrDefault(item => item.IsVisible)?.Focus(NavigationMethod.Directional);
            return;
        }

        _toolbarMode = true;
        _menu?.Close();
        bars[(next + bars.Count) % bars.Count].FocusFirstItem(_outside);
    }
}
