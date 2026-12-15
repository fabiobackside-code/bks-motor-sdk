using System;

namespace Bks.Engine.Extensibility;

/// <summary>Segredo que não se revela no texto: o valor sai só por <see cref="Reveal"/>.</summary>
public sealed class BksSecret
{
    private readonly string _value;

    /// <summary>Guarda o valor do segredo.</summary>
    public BksSecret(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        _value = value;
    }

    /// <summary>O valor do segredo.</summary>
    public string Reveal() => _value;

    /// <summary>Sempre <c>***</c>, para o valor não ir a log, mensagem ou span.</summary>
    public override string ToString() => "***";
}
