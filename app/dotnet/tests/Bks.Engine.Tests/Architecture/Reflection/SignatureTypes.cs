using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Bks.Engine.Tests.Architecture.Reflection;

/// <summary>The types a public signature exposes, generic arguments and array elements included.</summary>
internal static class SignatureTypes
{
    private const BindingFlags Declared =
        BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary><paramref name="type"/> itself, its element type and its generic arguments, recursively.</summary>
    public static IEnumerable<Type> Flatten(Type type)
    {
        var element = type.HasElementType ? type.GetElementType()! : type;
        return element.IsGenericType
            ? element.GetGenericArguments().SelectMany(Flatten).Prepend(element)
            : [element];
    }

    /// <summary>The parameter and return types of the method.</summary>
    public static IEnumerable<Type> Of(MethodBase method) =>
        method is MethodInfo info
            ? method.GetParameters().Select(parameter => parameter.ParameterType).Append(info.ReturnType)
            : method.GetParameters().Select(parameter => parameter.ParameterType);

    /// <summary>The types exposed by the public members declared by <paramref name="type"/>.</summary>
    public static IEnumerable<Type> OfPublicMembers(Type type) =>
        type.GetMembers(Declared).SelectMany(member => member switch
        {
            PropertyInfo property => [property.PropertyType],
            FieldInfo field => [field.FieldType],
            EventInfo @event => [@event.EventHandlerType!],
            MethodBase method when !method.IsSpecialName || method is ConstructorInfo => Of(method),
            _ => [],
        });

    /// <summary>True when the namespace of <paramref name="type"/> is <paramref name="prefix"/> or below it.</summary>
    public static bool IsUnder(Type type, string prefix) =>
        type.Namespace is not null &&
        (type.Namespace == prefix || type.Namespace.StartsWith(prefix + ".", StringComparison.Ordinal));
}
