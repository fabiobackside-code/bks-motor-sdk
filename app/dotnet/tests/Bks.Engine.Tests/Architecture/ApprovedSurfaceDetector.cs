using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Bks.Engine.Tests.Architecture.Reflection;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Guarda da superfície aprovada: a superfície pública é igual à lista aprovada, e todo membro tem documentação.</summary>
internal static class ApprovedSurfaceDetector
{
    /// <summary>As violações de <paramref name="exported"/> contra a lista e a documentação; ordem e linha em branco não contam.</summary>
    public static IReadOnlyList<string> Inspect(
        IEnumerable<Type> exported,
        IEnumerable<string> approvedLines,
        IReadOnlySet<string> documented)
    {
        var surface = exported.SelectMany(DocumentationId.OfSurface).ToHashSet(StringComparer.Ordinal);
        var approved = approvedLines.Select(line => line.Trim()).Where(line => line.Length > 0).ToHashSet(StringComparer.Ordinal);

        var missing = surface.Except(approved).Select(id => $"{id}: public member absent from the approved list");
        var stale = approved.Except(surface).Select(id => $"{id}: line of the approved list without a public member");
        var undocumented = surface.Where(id => !documented.Contains(id)).Select(id => $"{id}: public member without XML documentation");

        return missing.Concat(stale).Concat(undocumented).Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>Os IDs de membro presentes num arquivo de documentação XML.</summary>
    public static IReadOnlySet<string> ReadDocumented(string xml) =>
        XDocument.Parse(xml)
            .Descendants("member")
            .Select(member => (string?)member.Attribute("name"))
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);
}
