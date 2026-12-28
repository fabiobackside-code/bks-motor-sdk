using System;

namespace Bks.Engine;

/// <summary>Segredo que não aparece em texto: o valor só sai por <see cref="Reveal"/>.</summary>
public sealed class BksSecret
{
    private readonly string value;

    /// <summary>Guarda o valor.</summary>
    public BksSecret(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        this.value = value;
    }

    /// <summary>O valor do segredo.</summary>
    public string Reveal() => value;

    /// <summary>Sempre <c>***</c>.</summary>
    public override string ToString() => "***";
}
