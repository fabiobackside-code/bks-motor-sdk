using System;
using System.Diagnostics;

namespace Bks.Engine.Domain.Core.Transactions;

/// <summary>Quem chama e o que a sessão sabe, sem segredo.</summary>
internal sealed record Caller(
    string TenantId, string UserId, string Channel, string? ApproverId, string? DeviceId, DateOnly? ReferenceDate, Guid CorrelationId,
    BksPayload? Custom, string SourceSystem, TimeProvider Clock)
{
    public BksTransactionContext Context(
        int code, string tag, int version, BksPhase phase, string? idempotencyKey, long? authorizationCode = null, long? reversesAuthorizationCode = null) => new()
    {
        TenantId = TenantId,
        UserId = UserId,
        ApproverId = ApproverId,
        Channel = Channel,
        DeviceId = DeviceId,
        SourceSystem = SourceSystem,
        TransactionCode = code,
        TransactionTag = tag,
        Version = version,
        Phase = phase,
        IdempotencyKey = idempotencyKey,
        AuthorizationCode = authorizationCode,
        ReversesAuthorizationCode = reversesAuthorizationCode,
        ReferenceDate = ReferenceDate,
        CorrelationId = CorrelationId,
        TraceId = Activity.Current?.TraceId.ToString(),
        SpanId = Activity.Current?.SpanId.ToString(),
        StartedAt = Clock.GetUtcNow(),
        Custom = Custom,
    };
}

internal enum RegistrationOutcome
{
    Registered,
    Stale,
    Conflict,
    Prepared,
    Succeeded,
    Refused,
    Undone,
    OriginalNotFound,
    OriginalNotConfirmed,
    AlreadyReversed,
}

/// <summary>O que o registro achou.</summary>
internal sealed record Registration(RegistrationOutcome Outcome, long AuthorizationCode, string? Output, string? Refusal);

/// <summary>A decisão sobre uma preparada.</summary>
internal enum PreparedDecision
{
    Confirm,
    Undo,
}

/// <summary>A entrada da decisão sem os campos sensíveis e o resumo deles.</summary>
internal sealed record DecisionInput(string Safe, string? SensitiveDigest);

/// <summary>A linha travada para a decisão. <c>SameInput</c> diz se a decisão já gravada teve a mesma entrada e o mesmo usuário.</summary>
internal sealed record Locked(string? Status, string? Decision, bool SameInput, string? DecisionOutput);

/// <summary>A CALL única da procedure no template: cabeçalho, entrada conferida e o pedido sem campo sensível, com o HMAC.</summary>
internal sealed record RunCall(string ProcedureName, int TimeoutSeconds, string Header, string Payload, string Request);

/// <summary>O que a procedure devolveu nos três parâmetros de saída, em JSON.</summary>
internal sealed record RunReply(string? State, string? Output, string? Error);

/// <summary>A procedure do catálogo, o contrato dela e o pedido.</summary>
internal sealed record ProcedureCall(string ProcedureName, int TimeoutSeconds, BksTransactionContract Contract, BksProcedureRequest Request);
