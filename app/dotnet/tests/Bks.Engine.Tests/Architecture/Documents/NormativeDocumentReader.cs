using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Bks.Engine.Tests.Architecture.Documents;

/// <summary>Reads the normative documents of <c>docs/canonical/</c> that the guards depend on.</summary>
internal static class NormativeDocumentReader
{
    public const string PackagesFileName = "PACOTES.md";
    public const string VocabularyFileName = "VOCABULARIO.md";

    private const string CanonicalFolder = "docs/canonical";
    private const string PackagesSection = "Pacotes por projeto";
    private const string ForbiddenSubsection = "Proibidos";
    private const string RolesSection = "Referências por papel de pasta";
    private const string TransportSection = "Fronteira de transporte";
    private const string ExceptionSection = "Exceção nomeada";
    private const string VocabularySection = "Tipos públicos";
    private const string PendingVersion = "a fixar";
    private const string NoFolder = "em nenhuma pasta";

    /// <summary>Parses the markdown of <c>PACOTES.md</c>.</summary>
    public static PackagesDocument ParsePackages(string markdown)
    {
        var packages = new List<PackageEntry>();
        var forbidden = new List<string>();
        var roles = new List<FolderRole>();
        var transport = new List<NamespaceConfinement>();
        var exceptions = new List<NamespaceConfinement>();

        foreach (var row in ReadRows(markdown))
        {
            switch (row.Section)
            {
                case PackagesSection when row.Subsection == ForbiddenSubsection:
                    forbidden.Add(row.Cells[0]);
                    break;
                case PackagesSection when row.Subsection is not null:
                    var version = row.Cells[1] == PendingVersion ? null : row.Cells[1];
                    packages.Add(new PackageEntry(row.Subsection, row.Cells[0], version));
                    break;
                case RolesSection:
                    roles.Add(new FolderRole(row.Cells[0], SplitList(row.Cells[1]), SplitList(row.Cells[2])));
                    break;
                case TransportSection:
                    transport.Add(new NamespaceConfinement(row.Cells[0], ReadFolders(row.Cells[1])));
                    break;
                case ExceptionSection:
                    exceptions.Add(new NamespaceConfinement(row.Cells[0], ReadFolders(row.Cells[1])));
                    break;
            }
        }

        return new PackagesDocument(packages, forbidden, roles, transport, exceptions);
    }

    /// <summary>Parses the markdown of <c>VOCABULARIO.md</c>.</summary>
    public static VocabularyDocument ParseVocabulary(string markdown)
    {
        var entries = ReadRows(markdown)
            .Where(row => row.Section == VocabularySection)
            .Select(row => new VocabularyEntry(row.Cells[0], row.Cells[1], row.Cells[2], ReadState(row.Cells[3])))
            .ToList();

        return new VocabularyDocument(entries);
    }

    /// <summary>Finds <c>PACOTES.md</c> walking up from <paramref name="startDirectory"/> and parses it.</summary>
    public static PackagesDocument LoadPackages(string startDirectory) =>
        ParsePackages(File.ReadAllText(Find(startDirectory, PackagesFileName)));

    /// <summary>Finds <c>VOCABULARIO.md</c> walking up from <paramref name="startDirectory"/> and parses it.</summary>
    public static VocabularyDocument LoadVocabulary(string startDirectory) =>
        ParseVocabulary(File.ReadAllText(Find(startDirectory, VocabularyFileName)));

    private static string Find(string startDirectory, string fileName)
    {
        for (var directory = new DirectoryInfo(startDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, CanonicalFolder, fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(
            $"Normative document {fileName} not found in {CanonicalFolder} above {startDirectory}.", fileName);
    }

    private static VocabularyState ReadState(string value) => value switch
    {
        "planejado" => VocabularyState.Planned,
        "entregue" => VocabularyState.Delivered,
        _ => throw new InvalidDataException($"Unknown vocabulary state '{value}'."),
    };

    private static IReadOnlyList<string> ReadFolders(string cell) => cell == NoFolder ? [] : SplitList(cell);

    private static IReadOnlyList<string> SplitList(string cell) =>
        cell.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(StripCode)
            .ToList();

    private static string StripCode(string value) => value.Trim().Trim('`');

    private static IEnumerable<TableRow> ReadRows(string markdown)
    {
        string? section = null;
        string? subsection = null;
        var previousWasTable = false;

        foreach (var rawLine in markdown.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                section = line[3..].Trim();
                subsection = null;
            }
            else if (line.StartsWith("### ", StringComparison.Ordinal))
            {
                subsection = line[4..].Trim();
            }

            var isTable = line.StartsWith('|');
            var isHeader = isTable && !previousWasTable;
            previousWasTable = isTable;
            if (!isTable || isHeader || IsSeparator(line) || section is null)
            {
                continue;
            }

            var cells = line.Trim('|').Split('|').Select(StripCode).ToList();
            yield return new TableRow(section, subsection, cells);
        }
    }

    private static bool IsSeparator(string line) => line.All(c => c is '|' or '-' or ':' or ' ');

    private sealed record TableRow(string Section, string? Subsection, IReadOnlyList<string> Cells);
}
