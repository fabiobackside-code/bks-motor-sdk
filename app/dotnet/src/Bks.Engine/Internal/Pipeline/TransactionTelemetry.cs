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

    private static readonly ActivitySource Source = new(BksDiagnostics.SourceName);

    /// <summary>Abre o span da transação, com o código e o canal.</summary>
    public static Activity? StartExecute(string code, string? channel) =>
        Source.StartActivity(BksDiagnostics.TransactionExecuteSpanName)?
            .SetTag(BksDiagnostics.TransactionCodeTag, code)
            .SetTag(BksDiagnostics.ChannelTag, channel ?? string.Empty);

    /// <summary>Abre o span de uma etapa do pipeline, com o código da transação.</summary>
    public static Activity? StartStep(string name, string code) =>
        Source.StartActivity(name)?.SetTag(BksDiagnostics.TransactionCodeTag, code);

    /// <summary>Abre o span da conferência da chave de idempotência.</summary>
    public static Activity? StartKeyCheck(string? key) =>
        Source.StartActivity(BksDiagnostics.IdempotencyCheckSpanName)?.SetTag(BksDiagnostics.IdempotencyKeyTag, key);

    /// <summary>Abre o span da chamada à <c>spt</c>, com a procedure e a action.</summary>
    public static Activity? StartSpt(string procedure, BksAction action) =>
        Source.StartActivity(BksDiagnostics.SptExecSpanName)?
            .SetTag(BksDiagnostics.ProcedureTag, procedure)
            .SetTag(BksDiagnostics.TransactionActionTag, action.ToString());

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
