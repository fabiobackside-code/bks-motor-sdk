using System;
using System.Collections.Generic;
using System.Diagnostics;
using Bks.Engine.Diagnostics;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>O span da execução da transação; sem ouvinte, nenhum span é criado.</summary>
internal static class TransactionTelemetry
{
    private const string Redacted = "***";
    private const string DbSystem = "postgresql";
    private const string OperationSpanPrefix = "bks.transaction.";

    private static readonly ActivitySource Source = new(BksDiagnostics.SourceName);

    /// <summary>Abre o span <c>bks.transaction.{operação}</c>, com o código e o canal.</summary>
    public static Activity? StartOperation(string operation, string code, string? channel) =>
        Source.StartActivity(OperationSpanPrefix + operation)?
            .SetTag(BksDiagnostics.TransactionCodeTag, code)
            .SetTag(BksDiagnostics.ChannelTag, channel ?? string.Empty);

    /// <summary>A operação pública que roda pelo modo.</summary>
    public static string OperationOf(BksExecutionMode mode) => mode switch
    {
        BksExecutionMode.Pending => BksDiagnostics.OperationExecutePending,
        BksExecutionMode.ConfirmPending => BksDiagnostics.OperationConfirm,
        BksExecutionMode.CancelPending => BksDiagnostics.OperationCancel,
        BksExecutionMode.Reverse => BksDiagnostics.OperationReverse,
        BksExecutionMode.Evaluate => BksDiagnostics.OperationEvaluate,
        _ => BksDiagnostics.OperationExecute,
    };

    /// <summary>Marca no span da operação o NSU da transação, quando há.</summary>
    public static void TagTransaction(Activity? activity, long? transactionSeqLogId)
    {
        if (transactionSeqLogId is { } id)
        {
            activity?.SetTag(BksDiagnostics.TransactionIdTag, id);
        }
    }

    /// <summary>Acrescenta ao span corrente do motor o evento do estorno automático, com o desfecho do desfazer.</summary>
    public static void RecordAutomaticReversal(bool undone)
    {
        if (Activity.Current is { } current && current.Source.Name == BksDiagnostics.SourceName)
        {
            current.AddEvent(new ActivityEvent(BksDiagnostics.AutomaticReversalEventName, tags: new ActivityTagsCollection
            {
                [BksDiagnostics.OutcomeTag] = undone ? "Success" : "Failure",
            }));
        }
    }

    /// <summary>Abre o span da leitura do log.</summary>
    public static Activity? StartRead() => Source.StartActivity(BksDiagnostics.TransactionReadSpanName);

    /// <summary>Abre o span de uma etapa do pipeline, com o código da transação.</summary>
    public static Activity? StartStep(string name, string code) =>
        Source.StartActivity(name)?.SetTag(BksDiagnostics.TransactionCodeTag, code);

    /// <summary>Abre o span da conferência da chave de idempotência.</summary>
    public static Activity? StartKeyCheck(string? key) =>
        Source.StartActivity(BksDiagnostics.IdempotencyCheckSpanName)?.SetTag(BksDiagnostics.IdempotencyKeyTag, key);

    /// <summary>Abre o span <c>CALL {spt}</c> da chamada, pela convenção de banco, com a action.</summary>
    public static Activity? StartSpt(string procedure, BksAction action) =>
        Source.StartActivity(BksDiagnostics.SptSpanPrefix + procedure, ActivityKind.Client)?
            .SetTag(BksDiagnostics.DbSystemNameTag, DbSystem)
            .SetTag(BksDiagnostics.DbOperationNameTag, BksDiagnostics.DbOperationCall)
            .SetTag(BksDiagnostics.DbStoredProcedureNameTag, procedure)
            .SetTag(BksDiagnostics.TransactionActionTag, action.ToString());

    /// <summary>Marca o span da <c>spt</c> como falho na recusa e mede a chamada desde <paramref name="started"/>.</summary>
    public static void CloseSpt(Activity? activity, string procedure, BksAction action, BksErrorType? failure, long started)
    {
        if (failure is not null)
        {
            MarkFailure(activity);
        }

        EngineMetrics.RecordSpt(procedure, action, failure, Stopwatch.GetElapsedTime(started));
    }

    /// <summary>Marca o span como falho, sem evento de erro.</summary>
    public static void MarkFailure(Activity? activity) => activity?.SetStatus(ActivityStatusCode.Error);

    /// <summary>Marca o motivo da recusa, com cada valor sensível trocado por <c>***</c>.</summary>
    public static void TagRefusal(string reason, IEnumerable<string?> sensitive)
    {
        foreach (var value in sensitive)
        {
            if (!string.IsNullOrEmpty(value))
            {
                reason = reason.Replace(value, Redacted, StringComparison.Ordinal);
            }
        }

        Activity.Current?.SetTag(BksDiagnostics.AuthorizationRefusalTag, reason);
    }

    /// <summary>Marca no span corrente o tipo da exceção, sem a mensagem.</summary>
    public static void TagException(Exception exception) =>
        Activity.Current?.SetTag(BksDiagnostics.ExceptionTypeTag, exception.GetType().FullName);

    /// <summary>Marca o span como falho e acrescenta um evento de erro com o tipo da exceção, sem a mensagem.</summary>
    public static void RecordException(Activity? activity, Exception exception)
    {
        activity?.SetStatus(ActivityStatusCode.Error);
        activity?.AddEvent(new ActivityEvent(BksDiagnostics.ErrorEventName, tags: new ActivityTagsCollection
        {
            [BksDiagnostics.ExceptionTypeTag] = exception.GetType().FullName,
        }));
    }

    /// <summary>Marca o span como falho e acrescenta um evento por erro, com tipo, código e fonte.</summary>
    public static void RecordFailure(Activity? activity, IReadOnlyList<BksError> errors)
    {
        if (activity is null)
        {
            return;
        }

        activity.SetStatus(ActivityStatusCode.Error);
        foreach (var error in errors)
        {
            activity.AddEvent(new ActivityEvent(BksDiagnostics.ErrorEventName, tags: new ActivityTagsCollection
            {
                [BksDiagnostics.ErrorTypeTag] = error.Type.ToString(),
                [BksDiagnostics.ErrorCodeTag] = error.Code,
                [BksDiagnostics.ErrorSourceTag] = error.Source,
            }));
        }
    }
}
