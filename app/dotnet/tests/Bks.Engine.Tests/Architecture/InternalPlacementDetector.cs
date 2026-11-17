using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Bks.Engine.Tests.Architecture.Reflection;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Internal placement guard: a non-public top-level type lives under <c>Bks.Engine.Internal</c>.</summary>
internal static class InternalPlacementDetector
{
    private const string InternalArea = "Bks.Engine.Internal";

    /// <summary>The violations among <paramref name="types"/>; nested and compiler-generated types do not count.</summary>
    public static IReadOnlyList<string> Inspect(IEnumerable<Type> types) =>
        types
            .Where(type => !type.IsNested && !type.IsPublic && !IsCompilerGenerated(type))
            .Where(type => !SignatureTypes.IsUnder(type, InternalArea))
            .Select(type => $"{type.FullName}: internal top-level type outside {InternalArea}")
            .ToList();

    private static bool IsCompilerGenerated(Type type) =>
        type.Name.StartsWith('<') || type.GetCustomAttribute<CompilerGeneratedAttribute>() is not null;
}
