using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Catalog;
using Bks.Engine.Domain.Core.Contracts;
using Bks.Engine.Domain.Core.Pipeline;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Bks.Engine.Domain.Core.Transactions;

namespace Bks.Engine.Domain.Services;

/// <summary>A CALL única da procedure no template: monta o pedido, chama e lê o pState.</summary>
internal static class TemplateCall
{
    /// <summary>A procedure da transação tem o template e nenhuma etapa de processamento em código.</summary>
    public static bool Fits(ReadyEntry ready, StepSet steps) =>
        ready.Entry.Contract == BksContract.ContractName && ready.Entry.ProcedureName is not null && steps.Processing is null;

    public static async Task<(RunReply Reply, RunState State)> RunAsync(
        IEngineDatabase database, ReadyEntry ready, BksStepContext context, TransactionFlow flow, string input, string? completedInput, string? digest,
        CancellationToken ct)
    {
        var received = new JsonObject
        {
            ["input"] = JsonNode.Parse(input),
            ["completedInput"] = completedInput is null ? null : JsonNode.Parse(completedInput),
            ["sensitiveDigest"] = digest,
        };
        var call = new RunCall(
            ready.Entry.ProcedureName!, ready.Entry.TimeoutSeconds, ContextJson.Header(context.Transaction, flow), context.Payload.Json, received.ToJsonString());
        var reply = await database.RunAsync(call, ct).ConfigureAwait(false);
        return (reply, RunState.Read(reply.State));
    }

    /// <summary>A recusa de negócio vem no formato do log. Na decisão recusada, o estado volta Prepared e o erro vem preenchido.</summary>
    public static BksResult<BksReply> Answer(RunReply reply, RunState state, bool isReplay) => state.Status == "Refused" || reply.Error is not null
        ? BksResult<BksReply>.Failure(RefusalJson.Read(reply.Error ?? "{}"))
        : BksResult<BksReply>.Success(new(BksPayload.Parse(reply.Output ?? "{}"), state.AuthorizationCode, isReplay, state.Status switch
        {
            "Prepared" => BksTransactionStatus.Prepared,
            "Undone" => BksTransactionStatus.Undone,
            _ => BksTransactionStatus.Succeeded,
        }));

    public static BksResult<BksReply> StateMissing(ReadyEntry ready) => BksResult<BksReply>.Failure(BksError.Engine(
        BksErrorCodes.StateMissing, "A procedure voltou sem o estado do template em pState.", source: ready.Entry.ProcedureName!));
}

/// <summary>O pState do template: outcome, status e o número de autorização.</summary>
internal sealed record RunState(string? Outcome, string? Status, long? AuthorizationCode)
{
    public static RunState Read(string? json)
    {
        var fields = json is null ? null : JsonNode.Parse(json) as JsonObject;
        return new(Text(fields, "outcome"), Text(fields, "status"), fields?["authorizationCode"] is JsonValue code && code.TryGetValue(out long number) ? number : null);
    }

    private static string? Text(JsonObject? fields, string name) =>
        fields?[name] is JsonValue value && value.TryGetValue(out string? text) ? text : null;
}
