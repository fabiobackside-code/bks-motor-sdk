using System;

namespace Bks.Engine.Tests.Architecture.Sources;

/// <summary>Folder patterns of the normative documents: <c>**</c> or <c>Folder/Sub/**</c>, relative to <c>src/Bks.Engine/</c>.</summary>
internal static class FolderPattern
{
    public const string AllFolders = "**";

    /// <summary>The literal prefix of <paramref name="pattern"/>; empty for <c>**</c>.</summary>
    public static string Prefix(string pattern) =>
        pattern == AllFolders ? string.Empty : pattern.TrimEnd('*');

    /// <summary>True when <paramref name="enginePath"/> is inside the folder of <paramref name="pattern"/>.</summary>
    public static bool Matches(string enginePath, string pattern) =>
        enginePath.StartsWith(Prefix(pattern), StringComparison.Ordinal);
}
