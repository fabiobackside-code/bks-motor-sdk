using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Bks.Engine.Tests.Architecture.Reflection;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Guarda da pureza de porta: todo método de porta é assíncrono e não expõe tipo de transporte nem de driver.</summary>
internal static class PortPurityDetector
{
    private static readonly Type[] AsyncReturns = [typeof(Task), typeof(Task<>), typeof(ValueTask), typeof(ValueTask<>)];

    /// <summary>As violações dos métodos declarados pelas <paramref name="ports"/>.</summary>
    public static IReadOnlyList<string> Inspect(IEnumerable<Type> ports, IReadOnlyList<string> confinedNamespaces) =>
        ports
            .SelectMany(port => port.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .SelectMany(method => InspectMethod(method, confinedNamespaces))
            .ToList();

    private static IEnumerable<string> InspectMethod(MethodInfo method, IReadOnlyList<string> confinedNamespaces)
    {
        var name = $"{method.DeclaringType!.FullName}.{method.Name}";
        if (!IsAsync(method.ReturnType))
        {
            yield return $"{name}: returns {method.ReturnType.Name}, not Task or ValueTask";
        }

        var exposed = SignatureTypes.Of(method).SelectMany(SignatureTypes.Flatten);
        foreach (var confined in exposed.Where(type => IsConfined(type, confinedNamespaces)))
        {
            yield return $"{name}: exposes {confined.FullName} from a transport or driver namespace";
        }
    }

    private static bool IsAsync(Type type) =>
        AsyncReturns.Contains(type.IsGenericType ? type.GetGenericTypeDefinition() : type);

    private static bool IsConfined(Type type, IReadOnlyList<string> confinedNamespaces) =>
        confinedNamespaces.Any(confined => SignatureTypes.IsUnder(type, confined));
}
