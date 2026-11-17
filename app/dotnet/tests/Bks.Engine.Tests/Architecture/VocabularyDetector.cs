using System;
using System.Collections.Generic;
using System.Linq;
using Bks.Engine.Tests.Architecture.Documents;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Vocabulary guard: exported types and <c>VOCABULARIO.md</c> say the same thing.</summary>
internal static class VocabularyDetector
{
    /// <summary>The violations between <paramref name="exported"/> and <paramref name="entries"/>; nested types do not count.</summary>
    public static IReadOnlyList<string> Inspect(IEnumerable<Type> exported, IReadOnlyList<VocabularyEntry> entries)
    {
        var types = exported.Where(type => !type.IsNested).ToList();
        var byKey = entries.ToLookup(entry => EntryKey(entry.Type));
        var typeKeys = types.Select(TypeKey).ToHashSet(StringComparer.Ordinal);

        var typeViolations = types.SelectMany(type => InspectType(type, byKey[TypeKey(type)].FirstOrDefault()));
        var lineViolations = entries
            .Where(entry => entry.State == VocabularyState.Delivered && !typeKeys.Contains(EntryKey(entry.Type)))
            .Select(entry => $"{entry.Type}: 'entregue' in the dictionary, but no such type in the code");

        return typeViolations.Concat(lineViolations).ToList();
    }

    private static IEnumerable<string> InspectType(Type type, VocabularyEntry? entry)
    {
        if (entry is null)
        {
            yield return $"{type.FullName}: public type absent from the dictionary";
        }
        else if (entry.State == VocabularyState.Planned)
        {
            yield return $"{type.FullName}: still 'planejado' in the dictionary, but already in the code";
        }
        else if (entry.Namespace != type.Namespace)
        {
            yield return $"{type.FullName}: the dictionary places it in {entry.Namespace}";
        }
    }

    private static string TypeKey(Type type)
    {
        var tick = type.Name.IndexOf('`', StringComparison.Ordinal);
        return tick < 0 ? type.Name : $"{type.Name[..tick]}`{type.GetGenericArguments().Length}";
    }

    private static string EntryKey(string typeName)
    {
        var open = typeName.IndexOf('<', StringComparison.Ordinal);
        return open < 0 ? typeName : $"{typeName[..open]}`{typeName[open..].Split(',').Length}";
    }
}
