using Avalonia.Input;
using GitUI.Avalonia.Platform;

namespace GitUI.Avalonia.Hotkey;

/// <summary>One bound hotkey: the command, its gesture on this platform, and what it does.</summary>
/// <param name="Command">The command name.</param>
/// <param name="Gesture">The gesture on this platform.</param>
/// <param name="Execute">Runs the command; returns whether it handled the key.</param>
public sealed record HotkeyBinding(Enum Command, KeyGesture Gesture, Func<bool> Execute);

/// <summary>
///  The hotkeys a control owns (sanity S3): the window, the revision grid, later the diff and file tree. The
///  <see cref="HotkeyDispatcher"/> asks the focused control's owners first, then the window, as WinForms routed
///  <c>ProcessHotkey</c> from the form to its controls.
/// </summary>
public sealed class HotkeySet
{
    private readonly List<HotkeyBinding> _bindings;

    /// <summary>Initializes a new instance of the <see cref="HotkeySet"/> class.</summary>
    public HotkeySet(IEnumerable<HotkeyBinding> bindings)
    {
        _bindings = [.. bindings];
    }

    /// <summary>Gets the bindings.</summary>
    public IReadOnlyList<HotkeyBinding> Bindings => _bindings;

    /// <summary>
    ///  Binds every definition with a gesture on <paramref name="environment"/> to <paramref name="execute"/>,
    ///  except those <paramref name="include"/> rejects.
    /// </summary>
    public static HotkeySet Create(IEnumerable<HotkeyDefinition> definitions, DesktopEnvironment environment, Func<Enum, bool> execute, Func<HotkeyDefinition, bool>? include = null)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(execute);
        return new HotkeySet(definitions
            .Where(definition => include?.Invoke(definition) ?? true)
            .Select(definition => (definition.Command, Gesture: definition.Resolve(environment)))
            .Where(bound => bound.Gesture is not null)
            .Select(bound => new HotkeyBinding(bound.Command, bound.Gesture!, () => execute(bound.Command))));
    }

    /// <summary>Returns the binding of <paramref name="command"/>, if any.</summary>
    public HotkeyBinding? Get(Enum command) => _bindings.FirstOrDefault(binding => binding.Command.Equals(command));

    /// <summary>Returns the binding whose gesture is pressed in <paramref name="e"/>, if any.</summary>
    public HotkeyBinding? Find(KeyEventArgs e) => _bindings.FirstOrDefault(binding => binding.Gesture.Matches(e));
}
