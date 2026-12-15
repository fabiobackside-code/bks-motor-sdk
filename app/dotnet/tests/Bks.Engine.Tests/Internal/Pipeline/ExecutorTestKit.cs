using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Domain;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bks.Engine.Tests.Internal.Pipeline;

/// <summary>A nota sobre um runner e um repositório de chave que gravam as chamadas, para os testes que passam do contrato.</summary>
internal static class ExecutorTestKit
{
    /// <summary>A leitura da nota: sem log e sem idempotência.</summary>
    public static CatalogEntry ReadRow(bool ruleInSpt = false) => PipelineTestKit.NoteRow(false, false, ruleInSpt);

    /// <summary>Um provedor com a nota, o runner que grava e, quando dado, o repositório de chave que grava.</summary>
    public static ServiceProvider Build(
        RecordingRunner runner,
        CatalogEntry? row = null,
        RecordingKeyStore? keys = null,
        PortLog? log = null,
        Action<IServiceCollection>? configure = null) =>
        PipelineTestKit.Build(log ?? new PortLog(), row, configure: services =>
        {
            services.AddSingleton<ISptRunner>(runner);
            if (keys is not null)
            {
                services.AddSingleton<IIdempotencyStore>(keys);
            }

            configure?.Invoke(services);
        });

    /// <summary>O p_context confere com o modo de regra da linha do catálogo.</summary>
    public static void AssertRuleContext(SptCall call, bool ruleInSpt)
    {
        var expected = JsonNode.Parse($$$"""{"bks": {"rule_in_spt": {{{(ruleInSpt ? "true" : "false")}}}}}""");
        Assert.True(JsonNode.DeepEquals(expected, JsonNode.Parse(call.ContextJson)), call.ContextJson);
    }
}

/// <summary>A ordem em que os dublês e os executores foram chamados.</summary>
internal sealed class FlowLog
{
    private readonly List<string> _events = [];

    public IReadOnlyList<string> Events
    {
        get
        {
            lock (_events)
            {
                return [.. _events];
            }
        }
    }

    public void Add(string entry)
    {
        lock (_events)
        {
            _events.Add(entry);
        }
    }
}

/// <summary>Grava toda chamada; responde com <see cref="Respond"/> e segura o Execute enquanto pedido.</summary>
internal sealed class RecordingRunner(FlowLog? flow = null) : ISptRunner
{
    public const long GeneratedId = 41;

    private readonly List<SptCall> _calls = [];

    public Func<SptCall, SptOutcome> Respond { get; init; } = Ok;

    public TaskCompletionSource? HoldExecute { get; init; }

    public TaskCompletionSource ExecuteReached { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public IReadOnlyList<SptCall> Calls
    {
        get
        {
            lock (_calls)
            {
                return [.. _calls];
            }
        }
    }

    public IReadOnlyList<int> Masks => Calls.Select(call => call.Action).ToList();

    public static SptOutcome Ok(SptCall call) =>
        new(0, "{}", null, Has(call, BksAction.Execute) ? GeneratedId : call.TransactionSeqLogId);

    public static bool Has(SptCall call, BksAction action) => (call.Action & (int)action) != 0;

    public int CountOf(BksAction action) => Calls.Count(call => Has(call, action));

    public async Task<BksResult<SptOutcome>> RunAsync(SptCall call, CancellationToken ct)
    {
        lock (_calls)
        {
            _calls.Add(call);
        }

        flow?.Add($"spt:{call.Action}");
        if (HoldExecute is not null && Has(call, BksAction.Execute))
        {
            ExecuteReached.TrySetResult();
            await HoldExecute.Task.WaitAsync(ct);
        }

        return BksResult<SptOutcome>.Success(Respond(call));
    }
}

/// <summary>Um repositório de chave que acha toda chave ausente, concede o estado 1 e grava a chave pedida.</summary>
internal sealed class RecordingKeyStore(FlowLog flow) : IIdempotencyStore
{
    public int Calls { get; private set; }

    public Task<BksResult<KeyOutcome>> ReadAsync(BksTransactionContext context, CancellationToken ct)
    {
        Calls++;
        flow.Add($"key-read:{context.IdempotencyKey}");
        return Task.FromResult(BksResult<KeyOutcome>.Success(KeyOutcome.Absent));
    }

    public Task<BksResult<int>> RequestAsync(BksTransactionContext context, CancellationToken ct)
    {
        Calls++;
        flow.Add($"key-request:{context.IdempotencyKey}");
        return Task.FromResult(BksResult<int>.Success(1));
    }

    public CancellationToken AwaitToken { get; private set; }

    public Task<BksResult<int>> AwaitDecisionAsync(BksTransactionContext context, long transactionId, string? rawData, CancellationToken ct)
    {
        Calls++;
        AwaitToken = ct;
        flow.Add($"key-await:{context.IdempotencyKey}:{transactionId}");
        return Task.FromResult(BksResult<int>.Success(1));
    }

    public bool FailThrows { get; init; }

    public Task<BksResult<int>> FailAsync(BksTransactionContext context, BksError error, CancellationToken ct)
    {
        Calls++;
        flow.Add($"key-fail:{context.IdempotencyKey}:{error.Code}");
        if (FailThrows)
        {
            throw new InvalidOperationException("escrita da chave quebrou");
        }

        return Task.FromResult(BksResult<int>.Success(1));
    }

    public Task<BksResult<int>> CloseUnloggedAsync(BksTransactionContext context, BksError error, CancellationToken ct)
    {
        Calls++;
        flow.Add($"key-close-unlogged:{context.IdempotencyKey}:{error.Code}");
        return Task.FromResult(BksResult<int>.Success(1));
    }

    public Task<BksResult<int>> RecordAttemptAsync(BksTransactionContext context, BksAction action, BksError error, CancellationToken ct)
    {
        Calls++;
        flow.Add($"key-attempt:{context.IdempotencyKey}:{action}:{error.Code}");
        return Task.FromResult(BksResult<int>.Success(1));
    }
}
