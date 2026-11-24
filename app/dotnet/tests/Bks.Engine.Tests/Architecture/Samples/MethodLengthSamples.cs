using System.Linq;

namespace Bks.Engine.Tests.Architecture.Samples;

/// <summary>Sources planted for the method length test: one method of 31 lines, the others within the ceiling.</summary>
internal static class MethodLengthSamples
{
    public static readonly string Planted = $$"""
        internal sealed class Planted
        {
            public int TooLong()
            {
        {{Body(28)}}
            }

            public int AtTheCeiling()
            {
        {{Body(27)}}
            }

            private static int Short(int value) =>
                value + 1;
        }
        """;

    private static string Body(int lines) =>
        string.Join('\n', Enumerable.Range(1, lines).Select(line => line == lines ? "        return 0;" : $"        var v{line} = {line};"));
}
