using System;
using System.IO;
using Xunit;

namespace Bks.Engine.Tests.Architecture.Documents;

public sealed class NormativeDocumentReaderTests
{
    private const string PackagesSample = """
        # PACOTES — sample

        ## Pacotes por projeto

        ### Sample.Core

        | Pacote | Versão | Fonte |
        |---|---|---|
        | `Sample.Package.Fixed` | 1.2.3 | RN0 |
        | `Sample.Package.Open` | a fixar | RN0 |

        ### Sample.Core.Tests

        | Pacote | Versão | Fonte |
        |---|---|---|
        | `Sample.Package.Test` | 4.5.6 | RN0 |

        ### Proibidos

        | Pacote | Motivo | Fonte |
        |---|---|---|
        | `Sample.Package.Banned` | motivo | RN0 |

        ## Referências por papel de pasta

        | Papel | Pastas | Referências permitidas |
        |---|---|---|
        | base | `**` | `System`, `Sample.Core` |
        | composição | `Hosting/**` | `Sample.Hosting` |
        | adaptador | `Internal/Database/Sample/**` | `Sample.Driver`, `System.Data` |

        ## Fronteira de transporte

        | Namespace | Onde é permitido | Fonte |
        |---|---|---|
        | `Sample.Http` | em nenhuma pasta | NF0 |
        | `Sample.Driver` | `Internal/Database/Sample/**` | ADR-000 |
        | `Sample.Core.Internal.Database` | `Internal/Database/**`, `Hosting/**` | ADR-000 |

        ## Exceção nomeada

        | Namespace | Onde é permitido | Por quê | Fonte |
        |---|---|---|---|
        | `Sample.Exporter` | `Hosting/**` | motivo | ADR-000 |
        """;

    private const string VocabularySample = """
        # VOCABULÁRIO — sample

        ## Tipos públicos

        | Papel | Tipo | Namespace | Estado |
        |---|---|---|---|
        | resultado | `SampleResult<T>` | `Sample.Core.Results` | planejado |
        | porta | `ISamplePort` | `Sample.Core.Extensibility` | entregue |
        """;

    [Fact]
    public void ParsePackages_ReadsApprovedPackagesPerProject()
    {
        var document = NormativeDocumentReader.ParsePackages(PackagesSample);

        Assert.Equal(3, document.Packages.Count);
        Assert.Contains(new PackageEntry("Sample.Core", "Sample.Package.Fixed", "1.2.3"), document.Packages);
        Assert.Contains(new PackageEntry("Sample.Core.Tests", "Sample.Package.Test", "4.5.6"), document.Packages);
    }

    [Fact]
    public void ParsePackages_ReadsPendingVersionAsNull()
    {
        var document = NormativeDocumentReader.ParsePackages(PackagesSample);

        var open = Assert.Single(document.Packages, p => p.Name == "Sample.Package.Open");
        Assert.Null(open.Version);
    }

    [Fact]
    public void ParsePackages_KeepsForbiddenOutOfApprovedList()
    {
        var document = NormativeDocumentReader.ParsePackages(PackagesSample);

        Assert.Equal(["Sample.Package.Banned"], document.ForbiddenPackages);
        Assert.DoesNotContain(document.Packages, p => p.Name == "Sample.Package.Banned");
    }

    [Fact]
    public void ParsePackages_ReadsFolderRoles()
    {
        var document = NormativeDocumentReader.ParsePackages(PackagesSample);

        Assert.Equal(3, document.Roles.Count);
        var adapter = Assert.Single(document.Roles, r => r.Name == "adaptador");
        Assert.Equal(["Internal/Database/Sample/**"], adapter.Folders);
        Assert.Equal(["Sample.Driver", "System.Data"], adapter.AllowedPrefixes);
    }

    [Fact]
    public void ParsePackages_ReadsTransportBoundary()
    {
        var document = NormativeDocumentReader.ParsePackages(PackagesSample);

        var http = Assert.Single(document.TransportBoundary, c => c.Namespace == "Sample.Http");
        Assert.Empty(http.AllowedFolders);
        var database = Assert.Single(document.TransportBoundary, c => c.Namespace == "Sample.Core.Internal.Database");
        Assert.Equal(["Internal/Database/**", "Hosting/**"], database.AllowedFolders);
    }

    [Fact]
    public void ParsePackages_ReadsNamedException()
    {
        var document = NormativeDocumentReader.ParsePackages(PackagesSample);

        var exception = Assert.Single(document.NamedExceptions);
        Assert.Equal("Sample.Exporter", exception.Namespace);
        Assert.Equal(["Hosting/**"], exception.AllowedFolders);
    }

    [Fact]
    public void ParseVocabulary_ReadsEntriesAndStates()
    {
        var document = NormativeDocumentReader.ParseVocabulary(VocabularySample);

        Assert.Equal(
            [
                new VocabularyEntry("resultado", "SampleResult<T>", "Sample.Core.Results", VocabularyState.Planned),
                new VocabularyEntry("porta", "ISamplePort", "Sample.Core.Extensibility", VocabularyState.Delivered),
            ],
            document.Entries);
    }

    [Fact]
    public void ParseVocabulary_RejectsUnknownState()
    {
        var markdown = VocabularySample.Replace("| entregue |", "| pronto |", StringComparison.Ordinal);

        var error = Assert.Throws<InvalidDataException>(() => NormativeDocumentReader.ParseVocabulary(markdown));
        Assert.Contains("pronto", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void LoadPackages_FindsRealDocumentFromTestOutput()
    {
        var document = NormativeDocumentReader.LoadPackages(AppContext.BaseDirectory);

        Assert.Contains(document.Packages, p => p.Project == "Bks.Engine");
        Assert.Contains(document.Packages, p => p.Project == "Bks.Engine.Tests");
        Assert.Equal(5, document.Roles.Count);
        Assert.NotEmpty(document.NamedExceptions);
    }

    [Fact]
    public void LoadVocabulary_FindsRealDocumentFromTestOutput()
    {
        var document = NormativeDocumentReader.LoadVocabulary(AppContext.BaseDirectory);

        Assert.NotEmpty(document.Entries);
        Assert.All(document.Entries, e => Assert.False(string.IsNullOrWhiteSpace(e.Namespace)));
    }

    [Fact]
    public void LoadPackages_FailsNamingTheMissingDocument()
    {
        var directory = CreateEmptyDirectory();

        var error = Assert.Throws<FileNotFoundException>(() => NormativeDocumentReader.LoadPackages(directory));
        Assert.Contains(NormativeDocumentReader.PackagesFileName, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void LoadVocabulary_FailsNamingTheMissingDocument()
    {
        var directory = CreateEmptyDirectory();

        var error = Assert.Throws<FileNotFoundException>(() => NormativeDocumentReader.LoadVocabulary(directory));
        Assert.Contains(NormativeDocumentReader.VocabularyFileName, error.Message, StringComparison.Ordinal);
    }

    private static string CreateEmptyDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "bks-guards-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
