using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace GitUI.Avalonia.Controls;

/// <summary>
///  A toolbar (WinForms <c>ToolStrip</c>): its items in a row, and the toolbar's name (<see cref="Text"/>, translated
///  like the WinForms <c>Text</c>), which the show/hide menus use. The name is not drawn.
/// </summary>
/// <remarks>
///  Keyboard (GE-012-D6, WCAG 2.1.1) without being in the Tab order (R7): once an item has the focus, Left and Right
///  move between the items (past a text field from its start or end), Down, Alt+Down or F4 open an item's drop-down (an
///  empty one stays closed, GE-012-D16), and Esc or Tab return the focus to where it was before the toolbar got it.
///  Every toolbar has this by itself, wherever it is hosted; a window with a menu bar adds <see cref="MenuToolbarCycle"/>
///  for the way in (sanity R2).
/// </remarks>
public sealed class ToolStrip : StackPanel
{
    /// <summary>Defines the <see cref="Text"/> property.</summary>
    public static readonly StyledProperty<string?> TextProperty = AvaloniaProperty.Register<ToolStrip, string?>(nameof(Text));

    /// <summary>Initializes a new instance of the <see cref="ToolStrip"/> class.</summary>
    public ToolStrip()
    {
        Orientation = Orientation.Horizontal;

        // Tunnel: before an item (a text box's arrows) sees the key.
        AddHandler(KeyDownEvent, OnItemKeyDown, RoutingStrategies.Tunnel);
        AddHandler(GotFocusEvent, OnItemGotFocus, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    /// <summary>Gets or sets the toolbar's name, as shown in the show/hide menus.</summary>
    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets the element that had the focus before the toolbar got it; Esc and Tab return there.</summary>
    public IInputElement? ReturnFocus { get; private set; }

    /// <summary>Gets the items that take the keyboard focus, in order.</summary>
    public IEnumerable<Control> FocusableItems => Children.Where(IsItem);

    /// <summary>Returns the toolbar that holds <paramref name="element"/>, if any.</summary>
    public static ToolStrip? Of(object? element)
        => element as ToolStrip ?? (element as Visual)?.FindAncestorOfType<ToolStrip>();

    /// <summary>Returns whether <paramref name="item"/> has a drop-down with items (an empty one does not open).</summary>
    public static bool HasDropDown(Control item)
        => item switch
        {
            SplitButton { Flyout: MenuFlyout { Items.Count: > 0 } } => true,
            DropDownButton { Flyout: MenuFlyout { Items.Count: > 0 } } => true,
            SplitButton { Flyout: { } and not MenuFlyout } => true,
            DropDownButton { Flyout: { } and not MenuFlyout } => true,
            _ => false,
        };

    /// <summary>Closes the open drop-downs of the items; returns whether one was open.</summary>
    public bool CloseDropDowns()
    {
        bool closed = false;
        foreach (Control item in Children)
        {
            if (item is SplitButton { Flyout: { IsOpen: true } split })
            {
                split.Hide();
                closed = true;
            }
            else if (item is DropDownButton { Flyout: { IsOpen: true } dropDown })
            {
                dropDown.Hide();
                closed = true;
            }
        }

        return closed;
    }

    /// <summary>Gives the focus to the first item, from the keyboard.</summary>
    /// <param name="returnFocus">Where Esc or Tab return to; by default the element that had the focus.</param>
    /// <returns>Whether an item got the focus.</returns>
    public bool FocusFirstItem(IInputElement? returnFocus = null)
    {
        bool focused = FocusableItems.FirstOrDefault()?.Focus(NavigationMethod.Directional) ?? false;
        if (focused && returnFocus is not null)
        {
            ReturnFocus = returnFocus;
        }

        return focused;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new ToolStripAutomationPeer(this);

    private static bool IsItem(Control control)
        => control is not (Separator or Label) && control.IsVisible && control.IsEffectivelyEnabled && control.Focusable;

    private static bool LeavesText(TextBox text, KeyEventArgs e)
    {
        int length = text.Text?.Length ?? 0;
        bool noSelection = text.SelectionStart == text.SelectionEnd;
        return (e.Key == Key.Tab && e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift)
            || (e.KeyModifiers == KeyModifiers.None
                && (e.Key == Key.Escape || (noSelection && ((e.Key == Key.Left && text.CaretIndex == 0) || (e.Key == Key.Right && text.CaretIndex >= length)))));
    }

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

    private void OnItemGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (e.OldFocusedElement is not Visual old || !this.IsVisualAncestorOf(old))
        {
            ReturnFocus = e.OldFocusedElement;
        }
    }

    private void OnItemKeyDown(object? sender, KeyEventArgs e)
    {
        object? focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        if (e.Handled || focused is not Control focusedControl || !this.IsVisualAncestorOf(focusedControl))
        {
            return;
        }

        if (focused is TextBox text && !LeavesText(text, e))
        {
            return;
        }

        Control current = Children.FirstOrDefault(child => child == focusedControl || child.IsVisualAncestorOf(focusedControl)) ?? focusedControl;
        switch (e.Key)
        {
            case Key.Right when e.KeyModifiers == KeyModifiers.None:
                Move(current, +1);
                e.Handled = true;
                break;
            case Key.Left when e.KeyModifiers == KeyModifiers.None:
                Move(current, -1);
                e.Handled = true;
                break;
            case Key.Down when HasDropDown(current) && (e.KeyModifiers == KeyModifiers.None || e.KeyModifiers == KeyModifiers.Alt):
            case Key.F4 when HasDropDown(current) && e.KeyModifiers == KeyModifiers.None:
                OpenDropDown(current);
                e.Handled = true;
                break;
            case Key.Escape when e.KeyModifiers == KeyModifiers.None:
            case Key.Tab when e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift:
                CloseDropDowns();
                Leave();
                e.Handled = true;
                break;
        }
    }

    private void Move(Control current, int step)
    {
        List<Control> items = [.. FocusableItems];
        if (items.Count > 0)
        {
            items[(items.IndexOf(current) + step + items.Count) % items.Count].Focus(NavigationMethod.Directional);
        }
    }

    private void Leave()
    {
        if (ReturnFocus is { } target)
        {
            target.Focus(NavigationMethod.Directional);
        }
        else
        {
            TopLevel.GetTopLevel(this)?.Focus();
        }
    }

    /// <summary>A toolbar for assistive technology, named by its <see cref="Text"/>, as WinForms exposes it (GE-012-D12).</summary>
    private sealed class ToolStripAutomationPeer(ToolStrip owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ToolBar;

        protected override string? GetNameCore() => ((ToolStrip)Owner).Text;

        protected override bool IsControlElementCore() => true;
    }
}
