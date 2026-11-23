using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Bks.Engine.Tests.Architecture.Reflection;

/// <summary>The C# documentation ID of a type or member: the key of the XML documentation file.</summary>
internal static class DocumentationId
{
    private const BindingFlags Declared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>The IDs of <paramref name="type"/> and of its public and protected members.</summary>
    public static IEnumerable<string> OfSurface(Type type) =>
        type.GetMembers(Declared)
            .Where(IsSurface)
            .Select(For)
            .Prepend("T:" + TypeName(type));

    private static bool IsSurface(MemberInfo member) =>
        member.GetCustomAttribute<CompilerGeneratedAttribute>() is null && member switch
        {
            MethodBase method => IsVisible(method) && !IsRuntimeImplemented(method) && (!method.IsSpecialName || method.Name.StartsWith("op_", StringComparison.Ordinal) || method is ConstructorInfo),
            PropertyInfo property => property.GetAccessors(nonPublic: true).Any(IsVisible),
            FieldInfo field => !field.IsSpecialName && (field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly),
            EventInfo @event => @event.AddMethod is not null && IsVisible(@event.AddMethod),
            _ => false,
        };

    // The delegate's constructor, Invoke, BeginInvoke and EndInvoke come from the runtime, without XML documentation.
    private static bool IsRuntimeImplemented(MethodBase method) =>
        (method.MethodImplementationFlags & MethodImplAttributes.CodeTypeMask) == MethodImplAttributes.Runtime;

    private static bool IsVisible(MethodBase method) => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;

    private static string For(MemberInfo member) => member switch
    {
        ConstructorInfo ctor => $"M:{TypeName(ctor.DeclaringType!)}.#ctor{Parameters(ctor.GetParameters())}",
        MethodInfo method => $"M:{TypeName(method.DeclaringType!)}.{method.Name}{MethodArity(method)}{Parameters(method.GetParameters())}",
        PropertyInfo property => $"P:{TypeName(property.DeclaringType!)}.{property.Name}{Parameters(property.GetIndexParameters())}",
        FieldInfo field => $"F:{TypeName(field.DeclaringType!)}.{field.Name}",
        EventInfo @event => $"E:{TypeName(@event.DeclaringType!)}.{@event.Name}",
        _ => throw new ArgumentOutOfRangeException(nameof(member), member.MemberType, "Not a surface member."),
    };

    private static string MethodArity(MethodInfo method) =>
        method.IsGenericMethodDefinition ? $"``{method.GetGenericArguments().Length}" : string.Empty;

    private static string Parameters(ParameterInfo[] parameters) =>
        parameters.Length == 0 ? string.Empty : $"({string.Join(",", parameters.Select(p => ParameterType(p.ParameterType)))})";

    private static string ParameterType(Type type) => type switch
    {
        { IsByRef: true } => ParameterType(type.GetElementType()!) + "@",
        { IsArray: true } => ParameterType(type.GetElementType()!) + "[]",
        { IsGenericParameter: true } => (type.DeclaringMethod is null ? "`" : "``") + type.GenericParameterPosition,
        { IsGenericType: true } => $"{TypeName(type.GetGenericTypeDefinition()).Split('`')[0]}{{{string.Join(",", type.GetGenericArguments().Select(ParameterType))}}}",
        _ => TypeName(type),
    };

    private static string TypeName(Type type) => (type.FullName ?? type.Name).Replace('+', '.');
}
