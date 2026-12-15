using System;
using System.Linq;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class ContractConfinementTests
{
    private const string ContractFolder = "Internal/Contract/";

    private static readonly string[] Confined = ["NJsonSchema", "Newtonsoft.Json"];

    [Fact]
    public void JsonSchemaPackages_AppearOnlyInTheContractFolder()
    {
        var offenders = SourceTree.ReadEngineSources(AppContext.BaseDirectory)
            .Select(file => (Path: SourceTree.EngineRelative(file), file.Content))
            .Where(file => file.Path is not null && !file.Path.StartsWith(ContractFolder, StringComparison.Ordinal))
            .SelectMany(file => UsingDirectiveReader.Read(file.Content)
                .Where(directive => Confined.Any(ns => UsingDirectiveReader.IsUnder(directive.Namespace, ns)))
                .Select(directive => $"{file.Path}:{directive.Line}: {directive.Text}"))
            .ToList();

        Assert.Empty(offenders);
    }
}
