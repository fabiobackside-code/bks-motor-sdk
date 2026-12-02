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

/// <summary>The note over a recording runner and key store, for the tests that go past the contract.</summary>
internal static class ExecutorTestKit
{
    /// <summary>The read of the note: no log, no idempotency.</summary>
    public static CatalogEntry ReadRow(bool ruleInSpt = false) => PipelineTestKit.NoteRow(false, false, ruleInSpt);

    /// <summary>A provider with the note, the recording runner and, when given, the recording key store.</summary>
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

    /// <summary>The p_context matches the rule mode of the catalog row.</summary>
    public static void AssertRuleContext(SptCall call, bool ruleInSpt)
    {
        var expected = JsonNode.Parse($$$"""{"bks": {"rule_in_spt": {{{(ruleInSpt ? "true" : "false")}}}}}""");
        Assert.True(JsonNode.DeepEquals(expected, JsonNode.Parse(call.ContextJson)), call.ContextJson);
    }
}

/// <summary>The order in which the doubles and the executors were called.</summary>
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

/// <summary>Records every call; answers with <see cref="Respond"/>, and holds the Execute while asked to.</summary>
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
        new(0, "{}", null, Has(call, BksAction.Execute) ? GeneratedId : call.TransactionId);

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

/// <summary>A key store that finds every key absent, grants state 1, and records the key it was asked for.</summary>
internal sealed class RecordingKeyStore(FlowLog flow) : IIdempotencyStore
{
    public int Calls { get; private set; }

    public Task<BksResult<int>> ReadOutcomeAsync(BksTransactionContext context, CancellationToken ct)
    {
        Calls++;
        flow.Add($"key-read:{context.IdempotencyKey}");
        return Task.FromResult(BksResult<int>.Success(0));
    }

    public Task<BksResult<int>> RequestAsync(BksTransactionContext context, CancellationToken ct)
    {
        Calls++;
        flow.Add($"key-request:{context.IdempotencyKey}");
        return Task.FromResult(BksResult<int>.Success(1));
    }

    public Task<BksResult<int>> FailAsync(BksTransactionContext context, BksError error, CancellationToken ct)
    {
        Calls++;
        flow.Add($"key-fail:{context.IdempotencyKey}:{error.Code}");
        return Task.FromResult(BksResult<int>.Success(1));
    }
}
