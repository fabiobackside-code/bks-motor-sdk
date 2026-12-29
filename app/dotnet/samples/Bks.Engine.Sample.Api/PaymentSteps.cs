using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Bks.Engine.Sample.Api;

/// <summary>O desfazimento do pagamento pede o motivo; nas outras fases a etapa não recusa nada.</summary>
public sealed class UndoNeedsReason : BksValidationStep
{
    /// <inheritdoc />
    public override Task<IReadOnlyList<BksError>> RunAsync(BksStepContext context, CancellationToken ct) => Task.FromResult<IReadOnlyList<BksError>>(
        context.Phase == BksPhase.Undo && context.Payload.To<JsonObject>()?["reason"] is null
            ? [BksError.Business(61005, "REASON.REQUIRED", "O desfazimento pede o motivo.", "reason")]
            : []);
}

/// <summary>Registra cada fase concluída do pagamento, sem dado da conta.</summary>
public sealed partial class PaymentLog(ILogger<PaymentLog> logger) : BksPostProcessingStep
{
    /// <inheritdoc />
    public override Task RunAsync(BksPostProcessingContext context, CancellationToken ct)
    {
        Concluded(logger, context.Call.Phase, context.Reply.AuthorizationCode);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Pagamento {Phase} concluído, autorização {AuthorizationCode}")]
    private static partial void Concluded(ILogger logger, BksPhase phase, long? authorizationCode);
}
