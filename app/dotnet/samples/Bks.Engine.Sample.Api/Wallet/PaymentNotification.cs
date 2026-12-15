using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Microsoft.Extensions.Logging;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>O pós-processamento não crítico do pagamento: registra a notificação no log da aplicação.</summary>
public sealed partial class PaymentNotification(ILogger<PaymentNotification> logger)
    : BksPostProcessingStep<PaymentEnvelope, PaymentReserved>
{
    /// <summary>Registra o NSU e o desfecho; a conta e o valor não vão ao log.</summary>
    protected override Task<BksResult<bool>> ProcessAsync(
        PaymentEnvelope envelope, BksResult<PaymentReserved> outcome, BksPendingDecision<PaymentReserved> decision, CancellationToken ct)
    {
        Notified(logger, outcome.TransactionSeqLogId, outcome.IsSuccess);
        return Task.FromResult(BksResult<bool>.Success(true));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Notificação do pagamento {TransactionId}: sucesso {Succeeded}")]
    private static partial void Notified(ILogger logger, long? transactionId, bool succeeded);
}
