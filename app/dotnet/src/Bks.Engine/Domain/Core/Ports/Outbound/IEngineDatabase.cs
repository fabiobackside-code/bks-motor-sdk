using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Catalog;
using Bks.Engine.Domain.Core.Transactions;

namespace Bks.Engine.Domain.Core.Ports.Outbound;

/// <summary>O banco de um tenant. Falha do driver sai como <see cref="EngineDatabaseException"/>.</summary>
internal interface IEngineDatabase
{
    /// <summary>Identifica o banco na memória do catálogo.</summary>
    string Name { get; }

    Task<CatalogEntry?> ReadCatalogAsync(int code, CancellationToken ct);

    /// <summary>Uma versão qualquer, corrente ou não; a versão publicada não muda.</summary>
    Task<CatalogEntry?> ReadCatalogVersionAsync(int code, int version, CancellationToken ct);

    /// <summary>As preparadas abertas do tenant, da mais antiga para a mais nova.</summary>
    Task<IReadOnlyList<BksPreparedEntry>> ListPreparedAsync(string tenantId, int limit, CancellationToken ct);

    /// <summary>A consulta por bks.spxQueryRun, que põe o banco em somente leitura antes de chamar a procedure.</summary>
    Task<QueryReply> QueryAsync(QueryCall call, CancellationToken ct);

    /// <summary>Uma CALL só, fora de transação aberta pelo motor: a procedure abre, grava o estado e comita.</summary>
    Task<RunReply> RunAsync(RunCall call, CancellationToken ct);

    /// <summary>A chave vale no canal dado; com número e chave, a linha precisa ter os dois.</summary>
    Task<BksLogEntry?> FindLogAsync(string tenantId, string channel, BksTransactionLocator target, CancellationToken ct);
}

internal interface IEngineDatabaseFactory
{
    IEngineDatabase For(BksSecret connectionString);
}

internal sealed class EngineDatabaseException(BksError error, Exception inner) : Exception(error.Description, inner)
{
    public BksError Error { get; } = error;
}
