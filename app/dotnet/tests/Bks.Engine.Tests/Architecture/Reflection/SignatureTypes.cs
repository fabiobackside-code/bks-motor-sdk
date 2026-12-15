using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Bks.Engine.Tests.Architecture.Reflection;

/// <summary>Os tipos que uma assinatura pública expõe, com argumentos genéricos e elementos de array.</summary>
internal static class SignatureTypes
{
    private const BindingFlags Declared =
        BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>O próprio <paramref name="type"/>, o tipo do elemento e os argumentos genéricos, recursivamente.</summary>
    public static IEnumerable<Type> Flatten(Type type)
    {
        var element = type.HasElementType ? type.GetElementType()! : type;
        return element.IsGenericType
            ? element.GetGenericArguments().SelectMany(Flatten).Prepend(element)
            : [element];
    }

    /// <summary>Os tipos dos parâmetros e do retorno do método.</summary>
    public static IEnumerable<Type> Of(MethodBase method) =>
        method is MethodInfo info
            ? method.GetParameters().Select(parameter => parameter.ParameterType).Append(info.ReturnType)
            : method.GetParameters().Select(parameter => parameter.ParameterType);

    /// <summary>Os tipos expostos pelos membros públicos que <paramref name="type"/> declara.</summary>
    public static IEnumerable<Type> OfPublicMembers(Type type) =>
        type.GetMembers(Declared).SelectMany(member => member switch
        {
            PropertyInfo property => [property.PropertyType],
            FieldInfo field => [field.FieldType],
            EventInfo @event => [@event.EventHandlerType!],
            MethodBase method when !method.IsSpecialName || method is ConstructorInfo => Of(method),
            _ => [],
        });

    /// <summary>Verdadeiro quando o namespace de <paramref name="type"/> é <paramref name="prefix"/> ou fica abaixo dele.</summary>
    public static bool IsUnder(Type type, string prefix) =>
        type.Namespace is not null &&
        (type.Namespace == prefix || type.Namespace.StartsWith(prefix + ".", StringComparison.Ordinal));
}
