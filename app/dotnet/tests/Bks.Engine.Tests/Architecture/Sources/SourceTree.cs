using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Bks.Engine.Tests.Architecture.Sources;

/// <summary>Acha <c>app/dotnet/</c> a partir da saída dos testes e lê os fontes do componente.</summary>
internal static class SourceTree
{
    public const string EnginePrefix = "src/Bks.Engine/";

    private const string DotnetRootMarker = "Bks.Engine.slnx";

    /// <summary>O diretório <c>app/dotnet/</c>, achado subindo a partir de <paramref name="startDirectory"/>.</summary>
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

    /// <summary>Todo arquivo <c>.cs</c> sob <c>src/Bks.Engine/</c>, fora de <c>bin/</c> e <c>obj/</c>.</summary>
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

    /// <summary>Todo <c>.csproj</c> sob <c>app/dotnet/</c>, fora de <c>bin/</c> e <c>obj/</c>.</summary>
    public static IReadOnlyList<SourceFile> ReadProjects(string startDirectory)
    {
        var root = FindDotnetRoot(startDirectory);
        return Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories)
            .Select(path => ToRelative(root, path))
            .Where(relative => !IsBuildOutput(relative))
            .Select(relative => new SourceFile(relative, File.ReadAllText(Path.Combine(root, relative))))
            .ToList();
    }

    /// <summary>As subpastas de <paramref name="relativeRoot"/>, relativas a ela; vazio quando ela não existe.</summary>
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

    /// <summary>O caminho dentro de <c>src/Bks.Engine/</c>, ou nulo quando o arquivo está fora dele.</summary>
    public static string? EngineRelative(SourceFile file) =>
        file.RelativePath.StartsWith(EnginePrefix, StringComparison.Ordinal)
            ? file.RelativePath[EnginePrefix.Length..]
            : null;

    private static string ToRelative(string root, string path) =>
        Path.GetRelativePath(root, path).Replace('\\', '/');

    private static bool IsBuildOutput(string relative) =>
        relative.Contains("/bin/", StringComparison.Ordinal) || relative.Contains("/obj/", StringComparison.Ordinal);
}
