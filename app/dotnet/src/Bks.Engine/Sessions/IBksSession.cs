using System;

namespace Bks.Engine.Sessions;

/// <summary>Sessão de uma unidade de trabalho; o descarte fecha o escopo do contêiner.</summary>
public interface IBksSession : IAsyncDisposable
{
    /// <summary>Identidade resolvida na abertura.</summary>
    BksIdentity Identity { get; }

    /// <summary>Identificador de correlação da sessão.</summary>
    Guid CorrelationId { get; }

    /// <summary>Data de referência das transações da sessão; nula sem provedor.</summary>
    DateOnly? ReferenceDate { get; }
}
