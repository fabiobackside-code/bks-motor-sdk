namespace Bks.Engine.Tests.Architecture.Sources;

/// <summary>Um arquivo C# a inspecionar; <c>RelativePath</c> é relativo a <c>app/dotnet/</c>, com barras normais.</summary>
internal sealed record SourceFile(string RelativePath, string Content);
