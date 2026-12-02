using System.Reflection;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.Plugins;
using GitExtensions.Extensibility.UI;

namespace GitExtensions.ExtensibilityTests;

/// <summary>
///  GE-002 AC2 (D14): every UI-neutral dialog and message-box contract is asynchronous.
/// </summary>
[TestFixture]
public sealed class DialogContractTests
{
    private const string OwnerParameter = "owner";

    // Members that do not show UI, so they stay synchronous.
    private static readonly HashSet<string> _nonUIGitUICommands =
    [
        nameof(IGitUICommands.AddCommitTemplate),        // registers a template, no UI
        nameof(IGitUICommands.CreateRemoteCommand),      // creates a command object
        nameof(IGitUICommands.RaisePostBrowseInitialize), // raises an event
        nameof(IGitUICommands.RaisePostRegisterPlugin),  // raises an event
        nameof(IGitUICommands.RemoveCommitTemplate),     // unregisters a template, no UI
        nameof(IGitUICommands.RunCommand),               // dispatches command-line arguments
        nameof(IGitUICommands.WithGitModule),            // creates a new commands object
        nameof(IGitUICommands.WithWorkingDirectory),     // creates a new commands object
        nameof(IServiceProvider.GetService),             // service lookup
    ];

    private static readonly HashSet<string> _nonUIGitPlugin =
    [
        nameof(IGitPlugin.GetSettings), // returns the setting model
        nameof(IGitPlugin.Register),    // subscribes to events
        nameof(IGitPlugin.Unregister),  // unsubscribes from events
    ];

    // Members that use UI but whose owner comes from the arguments object.
    private static readonly HashSet<string> _ownerFromArguments =
    [
        nameof(IGitUICommands.DoActionOnRepoAsync),
    ];

    private static IEnumerable<MethodInfo> GetMethods(Type type)
        => type.GetMethods().Where(method => !method.IsSpecialName);

    [Test]
    public void MessageBoxService_methods_should_return_Task()
    {
        GetMethods(typeof(IMessageBoxService)).Should().OnlyContain(method => IsTask(method.ReturnType));
    }

    [Test]
    public void GitUICommands_UI_methods_should_return_Task()
    {
        IEnumerable<string> synchronous = GetMethods(typeof(IGitUICommands))
            .Where(method => !_nonUIGitUICommands.Contains(method.Name) && !IsTask(method.ReturnType))
            .Select(method => method.Name);

        synchronous.Should().BeEmpty();
    }

    [Test]
    public void GitUICommands_UI_methods_should_take_an_owner_first()
    {
        IEnumerable<string> withoutOwner = GetMethods(typeof(IGitUICommands))
            .Where(method => !_nonUIGitUICommands.Contains(method.Name) && !_ownerFromArguments.Contains(method.Name))
            .Where(method => method.GetParameters() is not [{ Name: OwnerParameter } owner, ..] || owner.ParameterType != typeof(object))
            .Select(method => method.Name);

        withoutOwner.Should().BeEmpty();
    }

    [Test]
    public void GitPlugin_UI_methods_should_return_Task()
    {
        IEnumerable<string> synchronous = GetMethods(typeof(IGitPlugin))
            .Where(method => !_nonUIGitPlugin.Contains(method.Name) && !IsTask(method.ReturnType))
            .Select(method => method.Name);

        synchronous.Should().BeEmpty();
    }

    [Test]
    public void GitUICommands_overloads_should_not_differ_only_in_a_nullable_second_parameter()
    {
        // StartXxxAsync(owner, null) must compile: overloads that differ only in a second parameter that accepts
        // null are ambiguous for such a call (CS0121).
        IEnumerable<string> ambiguous = GetMethods(typeof(IGitUICommands))
            .Where(method => method.GetParameters().Length >= 2 && AcceptsNull(method.GetParameters()[1].ParameterType))
            .GroupBy(method => (method.Name, method.GetParameters().Length))
            .Where(group => group.Count() > 1)
            .Select(group => group.Key.Name);

        ambiguous.Should().BeEmpty();
    }

    private static bool AcceptsNull(Type type) => !type.IsValueType || Nullable.GetUnderlyingType(type) is not null;

    private static bool IsTask(Type type)
        => type == typeof(Task) || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>));
}
