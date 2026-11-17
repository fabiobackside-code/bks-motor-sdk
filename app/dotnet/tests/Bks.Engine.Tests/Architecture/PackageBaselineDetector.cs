using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Bks.Engine.Tests.Architecture.Documents;
using Bks.Engine.Tests.Architecture.Sources;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Package baseline guard: each project references only its approved packages, at the documented version.</summary>
internal static class PackageBaselineDetector
{
    private const string PendingVersion = "a fixar";

    private sealed record PackageReference(string Name, string? Version);

    /// <summary>The violations of the <c>.csproj</c> files; the project name is the file name.</summary>
    public static IReadOnlyList<string> Inspect(IEnumerable<SourceFile> projects, PackagesDocument document) =>
        projects.SelectMany(project => InspectProject(project, document)).ToList();

    private static IEnumerable<string> InspectProject(SourceFile project, PackagesDocument document)
    {
        var projectName = Path.GetFileNameWithoutExtension(project.RelativePath);
        var approved = document.Packages.Where(package => package.Project == projectName).ToList();
        foreach (var reference in ReadReferences(project.Content))
        {
            var entry = approved.FirstOrDefault(package => package.Name == reference.Name);
            if (entry is null)
            {
                yield return $"{project.RelativePath}: {reference.Name} is not approved for {projectName}{Forbidden(reference, document)}";
            }
            else if (entry.Version != reference.Version)
            {
                yield return $"{project.RelativePath}: {reference.Name} {reference.Version} differs from {entry.Version ?? PendingVersion} in the baseline";
            }
        }
    }

    private static IEnumerable<PackageReference> ReadReferences(string content) =>
        XDocument.Parse(content)
            .Descendants()
            .Where(element => element.Name.LocalName == "PackageReference")
            .Select(element => new PackageReference(
                (string?)element.Attribute("Include") ?? string.Empty,
                (string?)element.Attribute("Version") ?? element.Elements().FirstOrDefault(child => child.Name.LocalName == "Version")?.Value));

    private static string Forbidden(PackageReference reference, PackagesDocument document) =>
        document.ForbiddenPackages.Contains(reference.Name, StringComparer.Ordinal) ? " (forbidden)" : string.Empty;
}
