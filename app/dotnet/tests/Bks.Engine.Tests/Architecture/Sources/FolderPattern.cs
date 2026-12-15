using System;

namespace Bks.Engine.Tests.Architecture.Sources;

/// <summary>Padrões de pasta dos documentos normativos: <c>**</c> ou <c>Folder/Sub/**</c>, relativos a <c>src/Bks.Engine/</c>.</summary>
internal static class FolderPattern
{
    public const string AllFolders = "**";

    /// <summary>O prefixo literal de <paramref name="pattern"/>; vazio para <c>**</c>.</summary>
    public static string Prefix(string pattern) =>
        pattern == AllFolders ? string.Empty : pattern.TrimEnd('*');

    /// <summary>Verdadeiro quando <paramref name="enginePath"/> fica dentro da pasta de <paramref name="pattern"/>.</summary>
    public static bool Matches(string enginePath, string pattern) =>
        enginePath.StartsWith(Prefix(pattern), StringComparison.Ordinal);
}
