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

        var answer = await database.QueryAsync(ready.Call(input.Context)!, ct).ConfigureAwait(false);
        var procedure = ready.Entry.ProcedureName ?? BksError.EngineSource;
        if (answer.Refusal is not null)
        {
            return BksResult<BksReply>.Failure(ProcedureRefusal.Checked(answer.Refusal, procedure));
        }

        return answer.Output!.IsObject
            ? BksResult<BksReply>.Success(await PostProcessing.RunAsync(steps, input.Context, new(answer.Output, null, IsReplay: false), ct).ConfigureAwait(false))
            : BksResult<BksReply>.Failure(ProcedureRefusal.OutputInvalid(procedure));
    }
}
