using System.Globalization;
using System.Text.Json.Nodes;

namespace Bks.Engine.Domain.Core.Contracts;

/// <summary>O contexto da transação em JSON: inteiro no cabeçalho da procedure, sem o espaço do cliente no log.</summary>
internal static class ContextJson
{
    public static JsonObject Header(BksTransactionContext context)
    {
        var header = Fixed(context);
        header["custom"] = context.Custom is null ? null : JsonNode.Parse(context.Custom.Json);
        return header;
    }

    public static string ForLog(BksTransactionContext context) => Fixed(context).ToJsonString();

    private static JsonObject Fixed(BksTransactionContext context) => new()
    {
        ["tenantId"] = context.TenantId,
        ["userId"] = context.UserId,
        ["approverId"] = context.ApproverId,
        ["channel"] = context.Channel,
        ["deviceId"] = context.DeviceId,
        ["sourceSystem"] = context.SourceSystem,
        ["transactionCode"] = context.TransactionCode,
        ["transactionTag"] = context.TransactionTag,
        ["version"] = context.Version,
        ["phase"] = context.Phase.ToString(),
        ["idempotencyKey"] = context.IdempotencyKey,
        ["authorizationCode"] = context.AuthorizationCode,
        ["reversesAuthorizationCode"] = context.ReversesAuthorizationCode,
        ["referenceDate"] = context.ReferenceDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        ["correlationId"] = context.CorrelationId.ToString(),
        ["traceId"] = context.TraceId,
        ["spanId"] = context.SpanId,
        ["startedAt"] = context.StartedAt.ToString("O", CultureInfo.InvariantCulture),
    };
}
