using System.Reflection;
using GitExtensions.Extensibility.Git;

namespace GitExtensions.ExtensibilityTests;

/// <summary>
///  GE-002 AC1: the plugin interface uses no WinForms and no System.Drawing.Common-only type.
/// </summary>
[TestFixture]
public sealed class ExtensibilityAssemblyTests
{
    private const string DrawingNamespace = "System.Drawing";

    // D12: System.Drawing.Primitives types are cross-platform and may stay.
    private static readonly HashSet<string> _allowedDrawingTypes =
    [
        "System.Drawing.Color",
        "System.Drawing.Point",
        "System.Drawing.PointF",
        "System.Drawing.Size",
        "System.Drawing.SizeF",
        "System.Drawing.Rectangle",
        "System.Drawing.RectangleF",
        "System.Drawing.KnownColor",
        "System.Drawing.ColorTranslator",
    ];

    private static readonly Assembly _assembly = typeof(IGitUICommands).Assembly;

    [Test]
    public void Assembly_should_not_reference_WinForms_or_System_Drawing_Common()
    {
        IEnumerable<string?> references = _assembly.GetReferencedAssemblies().Select(name => name.Name);

        references.Should().NotContain(name => name!.StartsWith("System.Windows.Forms", StringComparison.Ordinal));
        references.Should().NotContain("System.Drawing.Common");
        references.Should().NotContain("System.Drawing");
    }

    [Test]
    public void Public_members_should_use_only_allowed_System_Drawing_types()
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        List<string> offenders = [];
        foreach (Type type in _assembly.GetExportedTypes())
        {
            foreach (MemberInfo member in type.GetMembers(flags))
            {
                foreach (Type used in GetUsedTypes(member).SelectMany(Flatten))
                {
                    if (used.Namespace == DrawingNamespace && !_allowedDrawingTypes.Contains(used.FullName!))
                    {
                        offenders.Add($"{type.FullName}.{member.Name}: {used.FullName}");
                    }
                }
            }
        }

        offenders.Should().BeEmpty();
    }

    private static IEnumerable<Type> GetUsedTypes(MemberInfo member)
        => member switch
        {
            MethodInfo method => method.GetParameters().Select(p => p.ParameterType).Append(method.ReturnType),
            ConstructorInfo constructor => constructor.GetParameters().Select(p => p.ParameterType),
            PropertyInfo property => [property.PropertyType],
            FieldInfo field => [field.FieldType],
            EventInfo @event => [@event.EventHandlerType!],
            _ => [],
        };

    private static IEnumerable<Type> Flatten(Type type)
    {
        Type element = type.HasElementType ? type.GetElementType()! : type;
        yield return element;
        if (element.IsGenericType)
        {
            foreach (Type argument in element.GetGenericArguments().SelectMany(Flatten))
            {
                yield return argument;
            }
        }
    }
}
