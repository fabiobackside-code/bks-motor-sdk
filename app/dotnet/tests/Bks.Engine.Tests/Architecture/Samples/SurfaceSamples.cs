using System.Security.Cryptography;

namespace Bks.Engine.Internal.Sample
{
    /// <summary>Tipo público numa área interna.</summary>
    public sealed class BksSurfaceInternalSample;
}

namespace Bks.Engine.Other
{
    /// <summary>Tipo público fora das seis áreas públicas.</summary>
    public sealed class BksSurfaceOutsideSample;
}

namespace Bks.Engine.Sessions
{
    /// <summary>Tipo público numa área pública, com o prefixo.</summary>
    public sealed class BksSurfaceSample
    {
        /// <summary>Membro comum.</summary>
        public string Name { get; init; } = string.Empty;
    }

    /// <summary>Tipo público sem o prefixo.</summary>
    public sealed class SampleWithoutPrefix;

    /// <summary>Membro público que expõe material de chave.</summary>
    public sealed class BksSurfaceKeySample
    {
        /// <summary>Os bytes da chave.</summary>
        public byte[] Key { get; init; } = [];
    }

    /// <summary>Membro público que expõe um tipo de criptografia.</summary>
    public sealed class BksSurfaceCryptoSample
    {
        /// <summary>Recebe o algoritmo.</summary>
        public void Use(Aes algorithm) => _ = algorithm;
    }
}

namespace Bks.Engine.Extensibility
{
    /// <summary>Interface sem o prefixo de porta.</summary>
    public interface ISamplePort;

    /// <summary>Interface com o prefixo de porta.</summary>
    public interface IBksSamplePort;
}
