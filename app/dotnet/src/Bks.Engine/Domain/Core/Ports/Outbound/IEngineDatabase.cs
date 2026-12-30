using System;
using System.Collections.Generic;
using System.Data.Common;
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

    Task<BksProcedureReply> QueryAsync(ProcedureCall call, CancellationToken ct);

    Task<IEngineTransaction> BeginAsync(CancellationToken ct);

    /// <summary>Uma CALL só, fora de transação aberta pelo motor: a procedure abre, grava o estado e comita.</summary>
    Task<RunReply> RunAsync(RunCall call, CancellationToken ct);

    /// <summary>A chave vale no canal dado; com número e chave, a linha precisa ter os dois.</summary>
    Task<BksLogEntry?> FindLogAsync(string tenantId, string channel, BksTransactionLocator target, CancellationToken ct);
}

/// <summary>Uma transação de banco. O descarte sem <see cref="CommitAsync"/> desfaz tudo.</summary>
internal interface IEngineTransaction : IAsyncDisposable
{
    DbConnection Connection { get; }

    Task<Registration> RegisterAsync(
        CatalogEntry entry, BksTransactionContext context, string safeInput, string? safeCompletedInput, string? sensitiveDigest, CancellationToken ct);

    Task<BksProcedureReply> CallAsync(ProcedureCall call, CancellationToken ct);

    /// <summary>Roda código da aplicação traduzindo a falha do driver.</summary>
    Task<T> GuardAsync<T>(Func<Task<T>> run);

    /// <summary>Falso quando a transação aberta já não existe; com a conexão quebrada, falha como Infraestrutura.</summary>
    Task<bool> IsOpenAsync(Exception? cause, CancellationToken ct);

    /// <summary>Conclui o log; na recusa, desfaz antes o que a procedure gravou. <paramref name="prepare"/> grava a preparada.</summary>
    Task FinishAsync(string tenantId, long authorizationCode, string? safeOutput, string? refusal, bool prepare, CancellationToken ct);

    /// <summary>Trava a linha do log e devolve o estado dela; a entrada, o resumo e o usuário são comparados aos da decisão gravada.</summary>
    Task<Locked> LockAsync(BksTransactionContext context, DecisionInput input, int timeoutSeconds, CancellationToken ct);

    /// <summary>Grava a decisão na preparada travada.</summary>
    Task ConcludeAsync(
        BksTransactionContext context, PreparedDecision decision, DecisionInput input, string? safeOutput, int timeoutSeconds, CancellationToken ct);

    Task CommitAsync();
}

internal interface IEngineDatabaseFactory
{
    IEngineDatabase For(BksSecret connectionString);
}

internal sealed class EngineDatabaseException(BksError error, Exception inner) : Exception(error.Description, inner)
{
    public BksError Error { get; } = error;
}
