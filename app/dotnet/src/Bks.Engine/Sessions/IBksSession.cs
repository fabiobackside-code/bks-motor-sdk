using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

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

    /// <summary>Executa a transação do código; a chave é obrigatória só no código com idempotência no catálogo.</summary>
    Task<BksResult<TOut>> ExecuteAsync<TIn, TOut>(string code, TIn input, string? idempotencyKey, CancellationToken ct);

    /// <summary>Executa a transação do código e para antes do <c>Confirm</c>; exige código que grava log.</summary>
    Task<BksResult<TOut>> ExecutePendingAsync<TIn, TOut>(string code, TIn input, string? idempotencyKey, CancellationToken ct);

    /// <summary>Estorna a transação original confirmada pelo código de estorno, só no modo completo; a original é conferida antes da <c>spt</c>.</summary>
    Task<BksResult<TOut>> ReverseAsync<TIn, TOut>(string code, BksTransactionKey original, TIn input, string? idempotencyKey, CancellationToken ct);

    /// <summary>Avalia a transação até a regra, sem gravar nada; devolve verdadeiro ou a coleção de erros.</summary>
    Task<BksResult<bool>> EvaluateAsync<TIn>(string code, TIn input, CancellationToken ct);

    /// <summary>Confirma a pendente; o cabeçalho e a chave são os da execução, e a decisão repetida devolve o desfecho.</summary>
    Task<BksResult<TOut>> ConfirmPendingAsync<TOut>(BksTransactionKey pending, string? idempotencyKey, CancellationToken ct);

    /// <summary>Cancela a pendente; o cabeçalho e a chave são os da execução, e a decisão repetida devolve o desfecho.</summary>
    Task<BksResult<TOut>> CancelPendingAsync<TOut>(BksTransactionKey pending, string? idempotencyKey, CancellationToken ct);

    /// <summary>Apura o estado da transação do NSU e do código, sem gravar nada; recusa com <c>60706</c> a que não existe.</summary>
    Task<BksResult<BksTransactionState>> RecoverAsync(BksTransactionKey transaction, CancellationToken ct);

    /// <summary>Apura o estado da transação pela chave de idempotência e pelo código, sem gravar nada; recusa com <c>60706</c> a que não existe.</summary>
    Task<BksResult<BksTransactionState>> RecoverByKeyAsync(string code, string idempotencyKey, CancellationToken ct);

    /// <summary>Encerra a execução de desfecho desconhecido de quem abriu a chave e devolve o estado depois de encerrar; recusa com <c>60707</c> o estado que não é esse.</summary>
    Task<BksResult<BksTransactionState>> CloseUnknownAsync(string code, string idempotencyKey, CancellationToken ct);
}
