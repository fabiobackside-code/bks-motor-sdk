using System;
using System.Diagnostics;
using Bks.Engine.Diagnostics;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>O span e a duração de uma operação pública; sem relato, como no cancelamento, fecha como falha.</summary>
internal sealed class OperationTelemetry : IDisposable
{
    private readonly long _started = Stopwatch.GetTimestamp();
    private readonly string _operation;
    private readonly string _measuredCode;
    private readonly string? _channel;
    private bool _reported;

    private OperationTelemetry(string operation, string code, bool registered, string? channel)
    {
        (_operation, _measuredCode, _channel) = (operation, registered ? code : BksDiagnostics.TransactionCodeUnregistered, channel);
        Activity = TransactionTelemetry.StartOperation(operation, code, channel);
    }

    /// <summary>O span da operação; nulo sem ouvinte.</summary>
    public Activity? Activity { get; }

    /// <summary>Abre o span da operação e começa a medir; o código sem registro entra na métrica como <c>unregistered</c>.</summary>
    public static OperationTelemetry Start(string operation, string code, bool registered, string? channel) =>
        new(operation, code, registered, channel);

    /// <summary>Mede o desfecho da operação; a falha leva a natureza do primeiro erro.</summary>
    public void Report(bool succeeded, BksErrorType? failure)
    {
        _reported = true;
        EngineMetrics.RecordTransaction(_operation, _measuredCode, _channel, succeeded, failure, Stopwatch.GetElapsedTime(_started));
    }

    public void Dispose()
    {
        if (!_reported)
        {
            TransactionTelemetry.MarkFailure(Activity);
            Report(false, null);
        }

        Activity?.Dispose();
    }
}
