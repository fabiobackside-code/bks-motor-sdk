using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Bks.Engine;

/// <summary>O motor. É singleton e não guarda tenant.</summary>
public interface IBksEngine
{
    /// <summary>Abre a sessão: resolve tenant, banco e identidade.</summary>
    Task<BksResult<IBksSession>> OpenSessionAsync(BksSessionRequest request, CancellationToken ct = default);
}

/// <summary>A sessão de um tenant. Cada execução usa a própria conexão do pool.</summary>
public interface IBksSession : IAsyncDisposable
{
    /// <summary>Executa uma transação que grava. A mesma chave devolve a mesma resposta, sem repetir o efeito.</summary>
    Task<BksResult<BksReply>> ExecuteAsync(int transactionCode, BksPayload payload, string idempotencyKey, CancellationToken ct = default);

    /// <summary>Prepara a transação de duas fases, que fica à espera da confirmação ou do desfazimento. A mesma chave devolve a mesma resposta.</summary>
    Task<BksResult<BksReply>> PrepareAsync(int transactionCode, BksPayload payload, string idempotencyKey, CancellationToken ct = default);

    /// <summary>Só valida a gravação, sem chave e sem log; a execução depois valida de novo. A resposta não tem número de autorização.</summary>
    Task<BksResult<BksReply>> ValidateAsync(int transactionCode, BksPayload payload, CancellationToken ct = default);

    /// <summary>Executa uma transação tipada, com o código em <see cref="BksCodeAttribute"/>.</summary>
    Task<BksResult<TResponse>> ExecuteAsync<TResponse>(BksTransaction<TResponse> transaction, string idempotencyKey, CancellationToken ct = default);

    /// <summary>Executa uma consulta: sem log, sem chave e com o banco em somente leitura.</summary>
    Task<BksResult<BksReply>> QueryAsync(int transactionCode, BksPayload payload, CancellationToken ct = default);

    /// <summary>Confirma a preparada com a entrada no layout dela. A mesma confirmação com a mesma entrada devolve a primeira.</summary>
    Task<BksResult<BksReply>> ConfirmAsync(BksTransactionLocator target, BksPayload payload, CancellationToken ct = default);

    /// <summary>Desfaz a preparada com a entrada no layout dela. O mesmo desfazimento com a mesma entrada devolve o primeiro.</summary>
    Task<BksResult<BksReply>> UndoAsync(BksTransactionLocator target, BksPayload payload, CancellationToken ct = default);

    /// <summary>Estorna a transação confirmada pelo código de estorno do catálogo. Um estorno por original.</summary>
    Task<BksResult<BksReply>> ReverseAsync(
        int reversalCode, long authorizationCode, BksPayload payload, string idempotencyKey, CancellationToken ct = default);

    /// <summary>Até <paramref name="limit"/> preparadas abertas deste tenant, da mais antiga para a mais nova, sem passar pelo autorizador; quem expõe a lista controla o acesso.</summary>
    Task<BksResult<IReadOnlyList<BksPreparedEntry>>> ListPreparedAsync(int limit = 100, CancellationToken ct = default);

    /// <summary>Lê uma linha do log deste tenant; nula quando não existe ou é de outro; não passa pelo autorizador.</summary>
    Task<BksResult<BksLogEntry?>> FindTransactionAsync(BksTransactionLocator target, CancellationToken ct = default);
}
