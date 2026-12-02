using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace GitUI.Avalonia.Controls;

/// <summary>
///  Keyboard entry into a window's toolbars, as WinForms ToolStrips have it (GE-012-D6, WCAG 2.1.1), while their items
///  stay out of the Tab order (R7). In menu mode (after Alt or F10), Ctrl+Tab moves to the first toolbar and on to the
///  next; Ctrl+Shift+Tab goes back; past the last toolbar it returns to the menu bar. In a toolbar, Left and Right move
///  between its items (past a text field from its start or end), Down, Alt+Down or F4 opens an item's drop-down, and Esc or Tab returns focus to where it was
///  before. The menu bar closes when the focus leaves it (GE-012-D10).
/// </summary>
public sealed class ToolbarKeyboard
{
    private readonly TopLevel _root;
    private readonly Menu _menu;
    private readonly IReadOnlyList<ToolStrip> _toolbars;
    private IInputElement? _returnFocus;

    /// <summary>Initializes a new instance of the <see cref="ToolbarKeyboard"/> class and starts listening on <paramref name="root"/>.</summary>
    public ToolbarKeyboard(TopLevel root, Menu menu, IReadOnlyList<ToolStrip> toolbars)
    {
        _root = root;
        _menu = menu;
        _toolbars = toolbars;

        // Tunnel: before the focus navigation (Ctrl+Tab) and the hotkeys see the key.
        root.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        root.AddHandler(InputElement.GotFocusEvent, OnGotFocus, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    /// <summary>Returns the toolbar that holds <paramref name="element"/>, if any.</summary>
    public static ToolStrip? ToolbarOf(object? element)
        => element as ToolStrip ?? (element as Visual)?.FindAncestorOfType<ToolStrip>();

    private static bool LeavesText(TextBox text, KeyEventArgs e)
    {
        int length = text.Text?.Length ?? 0;
        bool noSelection = text.SelectionStart == text.SelectionEnd;
        return e.KeyModifiers == KeyModifiers.None && noSelection
            && ((e.Key == Key.Left && text.CaretIndex == 0) || (e.Key == Key.Right && text.CaretIndex >= length) || e.Key is Key.Escape or Key.Tab);
    }

    private static bool IsItem(Control control)
        => control is not (Separator or Label) && control.IsVisible && control.IsEffectivelyEnabled && control.Focusable;

    private static bool Opens(Control item) => item is SplitButton or DropDownButton;

    private static void OpenDropDown(Control item)
    {
        switch (item)
        {
            case SplitButton { Flyout: { } flyout } split:
                flyout.ShowAt(split);
                break;
            case DropDownButton { Flyout: { } flyout } dropDown:
                flyout.ShowAt(dropDown);
                break;
        }
    }

    private bool IsInMenu(object? element) => element is Visual visual && (visual == _menu || _menu.IsVisualAncestorOf(visual));

    private void OnGotFocus(object? sender, FocusChangedEventArgs e)
    {
        bool inMenu = IsInMenu(e.Source);
        if (!inMenu && ToolbarOf(e.Source) is null)
        {
            _returnFocus = e.Source as IInputElement;
        }

        if (_menu.IsOpen && !inMenu)
        {
            _menu.Close();
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        object? focused = _root.FocusManager?.GetFocusedElement();
        ToolStrip? toolbar = ToolbarOf(focused);
        bool ctrlTab = e.Key == Key.Tab && (e.KeyModifiers == KeyModifiers.Control || e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift));

        if (ctrlTab && (_menu.IsOpen || toolbar is not null))
        {
            e.Handled = true;
            MoveBetweenBars(toolbar, backward: e.KeyModifiers.HasFlag(KeyModifiers.Shift));
            return;
        }

        if (toolbar is null || focused is not Control item)
        {
            return;
        }

        // In a text field the arrows edit the text; at the start (Left) or end (Right) of it they move on.
        if (focused is TextBox text && !LeavesText(text, e))
        {
            return;
        }

        Control current = toolbar.Children.FirstOrDefault(child => child == item || child.IsVisualAncestorOf(item)) ?? item;
        switch (e.Key)
        {
            case Key.Right when e.KeyModifiers == KeyModifiers.None:
                Move(toolbar, current, +1);
                e.Handled = true;
                break;
            case Key.Left when e.KeyModifiers == KeyModifiers.None:
                Move(toolbar, current, -1);
                e.Handled = true;
                break;
            case Key.Down when Opens(current) && (e.KeyModifiers == KeyModifiers.None || e.KeyModifiers == KeyModifiers.Alt):
            case Key.F4 when Opens(current) && e.KeyModifiers == KeyModifiers.None:
                OpenDropDown(current);
                e.Handled = true;
                break;
            case Key.Escape when e.KeyModifiers == KeyModifiers.None:
            case Key.Tab:
                Leave();
                e.Handled = true;
                break;
        }
    }

    private void MoveBetweenBars(ToolStrip? from, bool backward)
    {
        List<ToolStrip> bars = [.. _toolbars.Where(bar => bar.IsEffectivelyVisible && bar.Children.Any(IsItem))];
        int index = from is null ? (backward ? bars.Count : -1) : bars.IndexOf(from);
        int next = index + (backward ? -1 : 1);
        if (next < 0 || next >= bars.Count)
        {
            // Past the last (or first) toolbar: back to the menu bar, as WinForms cycles.
            _menu.Open();
            return;
        }

        _menu.Close();
        bars[next].Children.First(IsItem).Focus(NavigationMethod.Directional);
    }

    private static void Move(ToolStrip toolbar, Control current, int step)
    {
        List<Control> items = [.. toolbar.Children.Where(IsItem)];
        if (items.Count == 0)
        {
            return;
        }

        int index = items.IndexOf(current);
        items[(index + step + items.Count) % items.Count].Focus(NavigationMethod.Directional);
    }

    private void Leave()
    {
        if (_returnFocus is { } target)
        {
            target.Focus(NavigationMethod.Directional);
        }
        else
        {
            _root.Focus();
        }
    }
}
