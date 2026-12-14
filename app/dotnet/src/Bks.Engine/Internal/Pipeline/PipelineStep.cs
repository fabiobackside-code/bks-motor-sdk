using System;
using System.Diagnostics;
using Bks.Engine.Diagnostics;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>O span de uma etapa: aberto no <c>Open</c> e marcado em erro, no primeiro descarte, se a etapa não fechou com sucesso.</summary>
internal sealed class PipelineStep : IDisposable
{
    private readonly Activity? _activity;
    private bool _succeeded;
    private bool _disposed;

    private PipelineStep(Activity? activity) => _activity = activity;

    /// <summary>Abre o span da etapa para o código da transação.</summary>
    public static PipelineStep Open(string spanName, string code) => new(TransactionTelemetry.StartStep(spanName, code));

    /// <summary>Abre o span do pós-processamento, com a criticidade.</summary>
    public static PipelineStep OpenPostProcessing(string code, bool critical) =>
        new(TransactionTelemetry.StartStep(BksDiagnostics.Step50SpanName, code)?.SetTag(BksDiagnostics.PostProcessingCriticalTag, critical));

    /// <summary>Abre o span da leitura do log.</summary>
    public static PipelineStep OpenRead() => new(TransactionTelemetry.StartRead());

    /// <summary>Fecha a etapa com o resultado e o devolve.</summary>
    public BksResult<T> Close<T>(BksResult<T> result)
    {
        _succeeded = result.IsSuccess;
        return result;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (!_succeeded)
        {
            TransactionTelemetry.MarkFailure(_activity);
        }

        _activity?.Dispose();
    }
}
