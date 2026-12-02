using System.Runtime.CompilerServices;

namespace Bks.Engine.Sessions
{
    /// <summary>Tipo de topo interno fora da área interna.</summary>
    internal sealed class SampleHelper;

    /// <summary>Tipo de topo interno marcado como gerado pelo compilador.</summary>
    [CompilerGenerated]
    internal sealed class SampleGenerated;

    /// <summary>Tipo público com um tipo aninhado privado.</summary>
    public sealed class BksNestingSample
    {
        private sealed class Hidden;
    }
}

namespace Bks.Engine.Internal.Session
{
    /// <summary>Tipo de topo interno na área interna.</summary>
    internal sealed class SampleHelper;
}
