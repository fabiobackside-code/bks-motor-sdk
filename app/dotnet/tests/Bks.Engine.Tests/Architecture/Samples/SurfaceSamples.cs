using System.Security.Cryptography;

namespace Bks.Engine.Internal.Sample
{
    /// <summary>Public type in an internal area.</summary>
    public sealed class BksSurfaceInternalSample;
}

namespace Bks.Engine.Other
{
    /// <summary>Public type outside the six public areas.</summary>
    public sealed class BksSurfaceOutsideSample;
}

namespace Bks.Engine.Sessions
{
    /// <summary>Public type in a public area, with the prefix.</summary>
    public sealed class BksSurfaceSample
    {
        /// <summary>Plain member.</summary>
        public string Name { get; init; } = string.Empty;
    }

    /// <summary>Public type without the prefix.</summary>
    public sealed class SampleWithoutPrefix;

    /// <summary>Public member exposing key material.</summary>
    public sealed class BksSurfaceKeySample
    {
        /// <summary>Key bytes.</summary>
        public byte[] Key { get; init; } = [];
    }

    /// <summary>Public member exposing a cryptography type.</summary>
    public sealed class BksSurfaceCryptoSample
    {
        /// <summary>Takes the algorithm.</summary>
        public void Use(Aes algorithm) => _ = algorithm;
    }
}

namespace Bks.Engine.Extensibility
{
    /// <summary>Interface without the port prefix.</summary>
    public interface ISamplePort;

    /// <summary>Interface with the port prefix.</summary>
    public interface IBksSamplePort;
}
