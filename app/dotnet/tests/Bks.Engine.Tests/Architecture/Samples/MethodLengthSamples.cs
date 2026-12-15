using System.Linq;

namespace Bks.Engine.Tests.Architecture.Samples;

/// <summary>Fontes plantados para o teste do tamanho de método: um método de 31 linhas, os outros dentro do teto.</summary>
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
