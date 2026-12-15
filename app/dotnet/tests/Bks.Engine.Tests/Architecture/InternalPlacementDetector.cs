using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Bks.Engine.Tests.Architecture.Reflection;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Guarda do lugar do interno: tipo de topo não público fica sob <c>Bks.Engine.Internal</c>.</summary>
internal static class InternalPlacementDetector
{
    private const string InternalArea = "Bks.Engine.Internal";

    /// <summary>As violações entre os <paramref name="types"/>; tipo aninhado e tipo gerado pelo compilador não contam.</summary>
    public static IReadOnlyList<string> Inspect(IEnumerable<Type> types) =>
        types
            .Where(type => !type.IsNested && !type.IsPublic && !IsCompilerGenerated(type))
            .Where(type => !SignatureTypes.IsUnder(type, InternalArea))
            .Select(type => $"{type.FullName}: internal top-level type outside {InternalArea}")
            .ToList();

    private static bool IsCompilerGenerated(Type type) =>
        type.Name.StartsWith('<') || type.GetCustomAttribute<CompilerGeneratedAttribute>() is not null;
}
