using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using GitUI.Avalonia.Translation;

namespace GitUI.Avalonia.Menus;

/// <summary>
///  Builds the macOS global menu from the window's own menu (design §7.2, D21): the same tree and wording, kept in step
///  with it (sanity S6). Each native item follows its menu item's header, visibility, enabled and checked state, and a
///  click runs the menu item's command. Items that move to the app menu (About, Settings, Exit and the separator
///  before Exit) are left out.
/// </summary>
public sealed class MacOSMenuExporter
{
    private readonly ISet<string> _movedToAppMenu;
    private readonly Func<MenuItem, KeyGesture?> _nativeGesture;
    private readonly HashSet<MenuItem> _withNativeGesture = [];

    /// <summary>Initializes a new instance of the <see cref="MacOSMenuExporter"/> class.</summary>
    /// <param name="movedToAppMenu">The names of the items the app menu holds instead (they and the separator before the last are left out).</param>
    /// <param name="nativeGesture">
    ///  Returns the key equivalent the native item gets, or <see langword="null"/>. The native menu then runs that
    ///  command itself, so the window's hotkeys must leave it alone (sanity S5); a command that belongs to a control
    ///  (D56) gets none (D77).
    /// </param>
    public MacOSMenuExporter(ISet<string> movedToAppMenu, Func<MenuItem, KeyGesture?> nativeGesture)
    {
        _movedToAppMenu = movedToAppMenu;
        _nativeGesture = nativeGesture;
    }

    /// <summary>Gets the menu items exported with a key equivalent.</summary>
    public IReadOnlySet<MenuItem> WithNativeGesture => _withNativeGesture;

    /// <summary>Returns the native menu for <paramref name="menu"/>.</summary>
    public NativeMenu Export(Menu menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        NativeMenu native = new();
        AddItems(native, menu.Items);
        return native;
    }

    /// <summary>Exports the children of <paramref name="item"/> again (after code changed them).</summary>
    public void Refresh(MenuItem item, NativeMenuItem native)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(native);
        native.Menu = item.Items.Count == 0 ? null : new NativeMenu();
        if (native.Menu is { } submenu)
        {
            AddItems(submenu, item.Items);
        }
    }

    private void AddItems(NativeMenu native, ItemCollection items)
    {
        List<object?> list = [.. items];
        for (int index = 0; index < list.Count; index++)
        {
            switch (list[index])
            {
                case MenuItem { Name: { } name } when _movedToAppMenu.Contains(name):
                    break;
                case Separator when index + 1 < list.Count && list[index + 1] is MenuItem { Name: { } next } && _movedToAppMenu.Contains(next) && index + 2 >= list.Count:
                    // The separator before Exit, the last item of Start.
                    break;
                case Separator:
                    native.Items.Add(new NativeMenuItemSeparator());
                    break;
                case MenuItem item:
                    native.Items.Add(Export(item));
                    break;
            }
        }
    }

    private NativeMenuItem Export(MenuItem item)
    {
        NativeMenuItem native = new()
        {
            Header = HeaderText(item),
            IsVisible = item.IsVisible,
            IsEnabled = item.IsEnabled,
            ToggleType = item.ToggleType,
            IsChecked = item.IsChecked,
        };

        if (_nativeGesture(item) is { } gesture)
        {
            native.Gesture = gesture;
            _withNativeGesture.Add(item);
        }

        item.PropertyChanged += (_, e) =>
        {
            if (e.Property == MenuItem.HeaderProperty)
            {
                native.Header = HeaderText(item);
            }
            else if (e.Property == Visual.IsVisibleProperty)
            {
                native.IsVisible = item.IsVisible;
            }
            else if (e.Property == InputElement.IsEnabledProperty)
            {
                native.IsEnabled = item.IsEnabled;
            }
            else if (e.Property == MenuItem.IsCheckedProperty)
            {
                native.IsChecked = item.IsChecked;
            }
        };
        native.Click += (_, _) =>
        {
            if (item.Command is { } command && command.CanExecute(item.CommandParameter))
            {
                command.Execute(item.CommandParameter);
            }
        };

        if (item.Items.Count > 0)
        {
            native.Menu = new NativeMenu();
            AddItems(native.Menu, item.Items);
        }

        return native;
    }

    // macOS menus show no access keys (§7.1): the adapter already left them out; strip any left from XAML defaults.
    private static string HeaderText(MenuItem item)
        => item.Header is string header ? AccessKeyText.StripWinForms(AccessKeyText.ToWinForms(header)) : string.Empty;
}
