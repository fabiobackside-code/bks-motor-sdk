using System;

namespace Bks.Engine.Hosting;

/// <summary>Composição do motor recusada: erro de programação, nunca resultado.</summary>
public sealed class BksCompositionException : Exception
{
    /// <summary>Cria a exceção com a mensagem que nomeia o que foi recusado.</summary>
    public BksCompositionException(string message)
        : base(message)
    {
    }
}
