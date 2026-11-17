namespace Bks.Engine.Tests.Architecture.Sources;

/// <summary>A C# file to inspect; <c>RelativePath</c> is relative to <c>app/dotnet/</c>, with forward slashes.</summary>
internal sealed record SourceFile(string RelativePath, string Content);
