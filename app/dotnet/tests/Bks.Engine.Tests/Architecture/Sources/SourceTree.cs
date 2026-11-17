using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Bks.Engine.Tests.Architecture.Sources;

/// <summary>Locates <c>app/dotnet/</c> from the test output and reads the component sources.</summary>
internal static class SourceTree
{
    public const string EnginePrefix = "src/Bks.Engine/";

    private const string DotnetRootMarker = "Bks.Engine.slnx";

    /// <summary>The <c>app/dotnet/</c> directory, found walking up from <paramref name="startDirectory"/>.</summary>
    public static string FindDotnetRoot(string startDirectory)
    {
        for (var directory = new DirectoryInfo(startDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, DotnetRootMarker)))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException($"{DotnetRootMarker} not found above {startDirectory}.");
    }

    /// <summary>Every <c>.cs</c> file under <c>src/Bks.Engine/</c>, outside <c>bin/</c> and <c>obj/</c>.</summary>
    public static IReadOnlyList<SourceFile> ReadEngineSources(string startDirectory)
    {
        var root = FindDotnetRoot(startDirectory);
        var engine = Path.Combine(root, EnginePrefix);
        return Directory.EnumerateFiles(engine, "*.cs", SearchOption.AllDirectories)
            .Select(path => ToRelative(root, path))
            .Where(relative => !IsBuildOutput(relative))
            .Select(relative => new SourceFile(relative, File.ReadAllText(Path.Combine(root, relative))))
            .ToList();
    }

    /// <summary>Every <c>.csproj</c> under <c>app/dotnet/</c>, outside <c>bin/</c> and <c>obj/</c>.</summary>
    public static IReadOnlyList<SourceFile> ReadProjects(string startDirectory)
    {
        var root = FindDotnetRoot(startDirectory);
        return Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories)
            .Select(path => ToRelative(root, path))
            .Where(relative => !IsBuildOutput(relative))
            .Select(relative => new SourceFile(relative, File.ReadAllText(Path.Combine(root, relative))))
            .ToList();
    }

    /// <summary>The subfolders of <paramref name="relativeRoot"/>, relative to it; empty when it does not exist.</summary>
    public static IReadOnlyList<string> ReadFolders(string startDirectory, string relativeRoot)
    {
        var root = Path.Combine(FindDotnetRoot(startDirectory), relativeRoot);
        if (!Directory.Exists(root))
        {
            return [];
        }

        return Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories)
            .Select(path => ToRelative(root, path))
            .Where(relative => !IsBuildOutput("/" + relative + "/"))
            .ToList();
    }

    /// <summary>The path inside <c>src/Bks.Engine/</c>, or null when the file is outside it.</summary>
    public static string? EngineRelative(SourceFile file) =>
        file.RelativePath.StartsWith(EnginePrefix, StringComparison.Ordinal)
            ? file.RelativePath[EnginePrefix.Length..]
            : null;

    private static string ToRelative(string root, string path) =>
        Path.GetRelativePath(root, path).Replace('\\', '/');

    private static bool IsBuildOutput(string relative) =>
        relative.Contains("/bin/", StringComparison.Ordinal) || relative.Contains("/obj/", StringComparison.Ordinal);
}
