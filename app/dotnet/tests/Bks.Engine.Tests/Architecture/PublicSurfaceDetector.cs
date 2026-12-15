using System;
using System.Collections.Generic;
using System.Linq;
using Bks.Engine.Tests.Architecture.Reflection;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Guarda da superfície pública: tipo exportado fica nas áreas públicas, leva o prefixo e não expõe material de chave.</summary>
internal static class PublicSurfaceDetector
{
    private const string InternalArea = "Bks.Engine.Internal";
    private const string CryptographyNamespace = "System.Security.Cryptography";

    private static readonly string[] PublicAreas =
    [
        "Bks.Engine.Hosting",
        "Bks.Engine.Diagnostics",
        "Bks.Engine.Sessions",
        "Bks.Engine.Sessions.Results",
        "Bks.Engine.Sessions.Transactions",
        "Bks.Engine.Extensibility",
    ];

    /// <summary>As violações de <paramref name="exported"/>; tipo aninhado é julgado pelo tipo que o declara.</summary>
    public static IReadOnlyList<string> Inspect(IEnumerable<Type> exported, IReadOnlyList<string> confinedNamespaces) =>
        exported
            .Where(type => !type.IsNested)
            .SelectMany(type => AreaViolations(type).Concat(PrefixViolations(type)).Concat(MemberViolations(type, confinedNamespaces)))
            .ToList();

    private static IEnumerable<string> AreaViolations(Type type)
    {
        if (SignatureTypes.IsUnder(type, InternalArea))
        {
            yield return $"{type.FullName}: public type in {type.Namespace}, an internal area";
        }
        else if (!PublicAreas.Contains(type.Namespace))
        {
            yield return $"{type.FullName}: namespace {type.Namespace} is not one of the public areas";
        }
    }

    private static IEnumerable<string> PrefixViolations(Type type)
    {
        var prefix = type.IsInterface ? "IBks" : "Bks";
        if (!type.Name.StartsWith(prefix, StringComparison.Ordinal))
        {
            yield return $"{type.FullName}: {type.Name} does not start with {prefix}";
        }
    }

    private static IEnumerable<string> MemberViolations(Type type, IReadOnlyList<string> confinedNamespaces) =>
        SignatureTypes.OfPublicMembers(type)
            .Where(exposed => exposed == typeof(byte[]) || SignatureTypes.Flatten(exposed).Any(inner => IsForbidden(inner, confinedNamespaces)))
            .Distinct()
            .Select(exposed => $"{type.FullName}: public member exposes {Describe(exposed)}");

    private static bool IsForbidden(Type type, IReadOnlyList<string> confinedNamespaces) =>
        SignatureTypes.IsUnder(type, CryptographyNamespace) ||
        confinedNamespaces.Any(confined => SignatureTypes.IsUnder(type, confined));

    private static string Describe(Type exposed) =>
        exposed == typeof(byte[]) ? exposed.Name : exposed.FullName ?? exposed.Name;
}
