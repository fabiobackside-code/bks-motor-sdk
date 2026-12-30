using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Catalog;
using Bks.Engine.Domain.Core.Contracts;
using Bks.Engine.Domain.Core.Pipeline;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Bks.Engine.Domain.Core.Transactions;

namespace Bks.Engine.Domain.Services;

/// <summary>Consulta: sem log, sem chave e em somente leitura.</summary>
internal sealed class QueryService(EntryLookupService lookup)
{
    public async Task<BksResult<BksReply>> ExecuteAsync(
        IEngineDatabase database, Caller caller, StepSet steps, int code, BksPayload payload, CancellationToken ct)
    {
        var found = await lookup.FindAsync(database, code, CallKind.Query, steps, reload: false, ct).ConfigureAwait(false);
        if (!found.IsSuccess)
        {
            return BksResult<BksReply>.Failure(found.Errors);
        }

        var ready = found.Value!;
        var context = caller.Context(ready.Entry.Code, ready.Entry.Tag, ready.Entry.Version, BksPhase.Query, idempotencyKey: null);
        var input = await InputSteps.RunAsync(ready.Entry, context, steps, payload, ct).ConfigureAwait(false);
        if (input.Errors.Count > 0)
        {
            return BksResult<BksReply>.Failure(input.Errors);
        }

        var call = new QueryCall(
            ready.ProcedureName, ready.Entry.TimeoutSeconds, ContextJson.Header(input.Context.Transaction).ToJsonString(), input.Context.Payload.Json);
        var answer = await database.QueryAsync(call, ct).ConfigureAwait(false);
        if (answer.Error is { } refusal && refusal != "null")
        {
            return BksResult<BksReply>.Failure(ProcedureRefusal.Checked(RefusalJson.FromProcedure(JsonNode.Parse(refusal)), ready.ProcedureName));
        }

        var output = BksPayload.Parse(answer.Output ?? string.Empty);
        return output.IsObject
            ? BksResult<BksReply>.Success(await PostProcessing.RunAsync(steps, input.Context, new(output, null, isReplay: false), ct).ConfigureAwait(false))
            : BksResult<BksReply>.Failure(ProcedureRefusal.OutputInvalid(ready.ProcedureName));
    }
}
