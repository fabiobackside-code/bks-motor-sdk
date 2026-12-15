using System;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Bks.Engine.Diagnostics;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>Os instrumentos do motor fora da sessão, criados uma vez no medidor; atributo só de conjunto fechado.</summary>
internal static class EngineMetrics
{
    private const string Success = "Success";
    private const string Failure = "Failure";
    private const string DbSystem = "postgresql";

    private static readonly Meter Meter = new(BksDiagnostics.MeterName);

    private static readonly Histogram<double> TransactionDuration = Meter.CreateHistogram<double>(
        BksDiagnostics.TransactionDurationName, unit: "s", description: "Duração de cada operação pública da sessão.");

    private static readonly Histogram<double> SptDuration = Meter.CreateHistogram<double>(
        BksDiagnostics.DbClientOperationDurationName, unit: "s", description: "Duração de cada chamada à spt.");

    private static readonly Counter<long> KeyOutcomes = Meter.CreateCounter<long>(
        BksDiagnostics.IdempotencyOutcomesName, description: "Desfecho de cada consulta da chave de idempotência.");

    private static readonly Counter<long> CacheFailures = Meter.CreateCounter<long>(
        BksDiagnostics.IdempotencyCacheFailuresName, description: "Falhas do cache de idempotência.");

    private static readonly Counter<long> Reversals = Meter.CreateCounter<long>(
        BksDiagnostics.PostProcessingReversalsName, description: "Estornos automáticos pela falha do pós crítico.");

    /// <summary>Mede a operação pública; <paramref name="failure"/> é a natureza do primeiro erro, quando houve.</summary>
    public static void RecordTransaction(string operation, string code, string? channel, bool succeeded, BksErrorType? failure, TimeSpan elapsed)
    {
        var tags = new TagList
        {
            { BksDiagnostics.OperationTag, operation },
            { BksDiagnostics.TransactionCodeTag, code },
            { BksDiagnostics.ChannelTag, channel ?? string.Empty },
            { BksDiagnostics.OutcomeTag, succeeded ? Success : Failure },
        };
        AddFailure(ref tags, failure);
        TransactionDuration.Record(elapsed.TotalSeconds, tags);
    }

    /// <summary>Mede a chamada à <c>spt</c>, pela convenção de banco.</summary>
    public static void RecordSpt(string procedure, BksAction action, BksErrorType? failure, TimeSpan elapsed)
    {
        var tags = new TagList
        {
            { BksDiagnostics.DbSystemNameTag, DbSystem },
            { BksDiagnostics.DbOperationNameTag, BksDiagnostics.DbOperationCall },
            { BksDiagnostics.DbStoredProcedureNameTag, procedure },
            { BksDiagnostics.TransactionActionTag, action.ToString() },
        };
        AddFailure(ref tags, failure);
        SptDuration.Record(elapsed.TotalSeconds, tags);
    }

    /// <summary>Conta o desfecho da consulta da chave.</summary>
    public static void CountKey(string outcome) => KeyOutcomes.Add(1, new TagList { { BksDiagnostics.IdempotencyOutcomeTag, outcome } });

    /// <summary>Conta a falha do cache de idempotência, sem atributo.</summary>
    public static void CountCacheFailure() => CacheFailures.Add(1);

    /// <summary>Conta o estorno automático, com o desfecho do desfazer.</summary>
    public static void CountReversal(string code, bool undone) => Reversals.Add(1, new TagList
    {
        { BksDiagnostics.TransactionCodeTag, code },
        { BksDiagnostics.OutcomeTag, undone ? Success : Failure },
    });

    private static void AddFailure(ref TagList tags, BksErrorType? failure)
    {
        if (failure is { } type)
        {
            tags.Add(BksDiagnostics.ErrorTypeTag, type.ToString());
        }
    }
}
