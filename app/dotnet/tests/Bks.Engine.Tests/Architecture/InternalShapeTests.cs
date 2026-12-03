using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed partial class InternalShapeTests
{
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    private static readonly Assembly Engine = typeof(BksAction).Assembly;

    [Theory]
    [InlineData("Bks.Engine.Internal.Domain.ActionMask", "Compose")]
    [InlineData("Bks.Engine.Internal.Pipeline.SptReply", "Translate")]
    public void MaskAndTranslation_TakeTheCatalogEntry_AndNoBool(string typeName, string methodName)
    {
        var parameters = MethodOf(typeName, methodName).GetParameters();

        Assert.DoesNotContain(parameters, parameter => parameter.ParameterType == typeof(bool));
        Assert.Contains(parameters, parameter => parameter.ParameterType.Name == "CatalogEntry");
    }

    [Fact]
    public void InFlightMark_HasNoInterface()
    {
        Assert.DoesNotContain(Engine.GetTypes(), type => type.Name == "IInFlightMark");
    }

    [Fact]
    public void CatalogEntry_LivesInInternalDomain()
    {
        var entry = Assert.Single(Engine.GetTypes(), type => type.Name == "CatalogEntry");

        Assert.Equal("Bks.Engine.Internal.Domain", entry.Namespace);
    }

    [Fact]
    public void InternalDomain_DoesNotReferenceThePorts()
    {
        var referencing = SourceTree.ReadEngineSources(AppContext.BaseDirectory)
            .Where(file => file.RelativePath.StartsWith("src/Bks.Engine/Internal/Domain/", StringComparison.Ordinal))
            .Where(file => file.Content.Contains("Bks.Engine.Internal.Ports", StringComparison.Ordinal))
            .Select(file => file.RelativePath)
            .ToList();

        Assert.Empty(referencing);
    }

    [Fact]
    public void Compensation_TakesNoDelegate()
    {
        var parameters = MethodOf("Bks.Engine.Internal.Pipeline.ActionGateway", "CompensateAsync").GetParameters();

        Assert.DoesNotContain(parameters, parameter => typeof(Delegate).IsAssignableFrom(parameter.ParameterType));
    }

    [Fact]
    public void PrivateMethods_HaveVerbNames()
    {
        string[] stateNames = ["RuledAsync", "ConfirmedAsync", "Replied", "AuthorizedRowAsync", "WithReportable", "Reported"];
        string[] owners =
        [
            "Bks.Engine.Sessions.Transactions.BksTransactionalExecutor`3",
            "Bks.Engine.Internal.Pipeline.ActionGateway",
            "Bks.Engine.Internal.Pipeline.CompleteExecution",
        ];

        var found = owners
            .SelectMany(owner => TypeOf(owner).GetMethods(Declared).Where(method => method.IsPrivate)
                .Where(method => stateNames.Contains(method.Name, StringComparer.Ordinal))
                .Select(method => $"{owner}.{method.Name}"))
            .ToList();

        Assert.Empty(found);
    }

    [Fact]
    public void Engine_CreatesOneJsonSerializerOptions_SharedByMessageTranslatorAndMatcher()
    {
        var files = SourceTree.ReadEngineSources(AppContext.BaseDirectory).ToList();
        var creations = files.SelectMany(file => OptionsCreation().Matches(file.Content).Select(match => (file.RelativePath, match.Groups["name"].Value))).ToList();
        var builtIn = files.Where(file => BuiltInOptions().IsMatch(file.Content)).Select(file => file.RelativePath).ToList();

        Assert.True(creations.Count == 1, $"criações de JsonSerializerOptions: {string.Join(", ", creations)}");
        Assert.Empty(builtIn);
        var shared = creations[0].Value;
        Assert.False(string.IsNullOrEmpty(shared), "a instância compartilhada não tem nome de campo");
        string[] users =
        [
            "src/Bks.Engine/Sessions/Transactions/BksActionMessage.cs",
            "src/Bks.Engine/Internal/Pipeline/SptReply.cs",
            "src/Bks.Engine/Internal/Contract/ContractMatcher.cs",
        ];
        Assert.All(users, user => Assert.Matches($@"\b{shared}\b", files.Single(file => file.RelativePath == user).Content));
    }

    private static Type TypeOf(string name)
    {
        var type = Engine.GetType(name);
        Assert.True(type is not null, $"{name} não existe");
        return type!;
    }

    private static MethodInfo MethodOf(string typeName, string methodName)
    {
        var method = TypeOf(typeName).GetMethods(Declared).SingleOrDefault(candidate => candidate.Name == methodName);
        Assert.True(method is not null, $"{typeName}.{methodName} não existe");
        return method!;
    }

    [GeneratedRegex(@"JsonSerializerOptions\s+(?<name>\w+)\s*=\s*new\b|(?<name>)new\s+JsonSerializerOptions\s*\(")]
    private static partial Regex OptionsCreation();

    [GeneratedRegex(@"JsonSerializerOptions\.(?:Web|Default)\b")]
    private static partial Regex BuiltInOptions();
}
