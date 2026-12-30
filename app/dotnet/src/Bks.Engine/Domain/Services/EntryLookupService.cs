using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Adapters.Outbound.Telemetry;
using Bks.Engine.Domain.Core.Catalog;
using Bks.Engine.Domain.Core.Contracts;
using Bks.Engine.Domain.Core.Pipeline;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Bks.Engine.Domain.Core.Transactions;

namespace Bks.Engine.Domain.Services;

/// <summary>Como a sessão chamou a transação.</summary>
internal enum CallKind
{
    Execute,
    Prepare,
    Query,
    Reverse,
}

/// <summary>Uma linha do catálogo que esta aplicação sabe executar: tem procedure no contrato do template.</summary>
internal sealed record ReadyEntry(CatalogEntry Entry)
{
    public string ProcedureName => Entry.ProcedureName!;
}

/// <summary>Acha a linha do catálogo e recusa a que rodaria incompleta nesta aplicação.</summary>
internal sealed class EntryLookupService(CatalogMemory memory)
{
    public async Task<BksResult<ReadyEntry>> FindAsync(
        IEngineDatabase database, int code, CallKind kind, StepSet steps, bool reload, CancellationToken ct)
    {
        var entry = await memory.FindAsync(database, code, reload, ct).ConfigureAwait(false);
        if (entry is null)
        {
            return Refuse(BksErrorCodes.CodeNotFound, "A transação não tem versão corrente no catálogo.");
        }

        if (!Fits(entry, kind))
        {
            return Refuse(BksErrorCodes.ModeMismatch, "Use QueryAsync para consulta, ExecuteAsync para gravação, PrepareAsync para preparar a de duas fases e ReverseAsync para estorno.");
        }

        return CodeRefusal(entry, steps) is { } refusal ? Refuse(BksErrorCodes.NotSupported, refusal) : Ready(entry);
    }

    /// <summary>A versão que preparou a transação, para a decisão.</summary>
    public async Task<BksResult<ReadyEntry>> FindVersionAsync(IEngineDatabase database, int code, int version, StepSet steps, CancellationToken ct)
    {
        var entry = await memory.FindVersionAsync(database, code, version, ct).ConfigureAwait(false);
        if (entry is null)
        {
            return Refuse(BksErrorCodes.NotSupported, "A versão que preparou a transação não está no catálogo.");
        }

        return CodeRefusal(entry, steps) is { } refusal ? Refuse(BksErrorCodes.NotSupported, refusal) : Ready(entry);
    }

    private static bool Fits(CatalogEntry entry, CallKind kind) => kind switch
    {
        CallKind.Query => entry.Mode == TransactionMode.Query,
        CallKind.Reverse => entry.Reverses is not null,
        CallKind.Prepare => entry.Mode == TransactionMode.TwoPhase && entry.Reverses is null,
        _ => entry.Mode != TransactionMode.Query && entry.Reverses is null,
    };

    private static BksResult<ReadyEntry> Ready(CatalogEntry entry)
    {
        EngineTelemetry.Identify(entry.Code, entry.Tag);
        return BksResult<ReadyEntry>.Success(new(entry));
    }

    private static string? CodeRefusal(CatalogEntry entry, StepSet steps) => entry switch
    {
        { RequiresCode: true } when !steps.HasCode => "A transação exige etapa em código, que esta aplicação não registrou.",
        { RequiresCode: false } when steps.HasCode => "A aplicação tem etapa em código, mas a linha do catálogo não leva a marca requiresCode.",
        { ProcedureName: null } => "A linha do catálogo não tem procedure; registre uma versão com a procedure no template.",
        { Contract: not CatalogEntry.TemplateContract } => "A linha do catálogo é de outro contrato; registre uma versão com a procedure no template.",
        _ => null,
    };

    private static BksResult<ReadyEntry> Refuse(int code, string message) =>
        BksResult<ReadyEntry>.Failure(BksError.Engine(code, message));
}
