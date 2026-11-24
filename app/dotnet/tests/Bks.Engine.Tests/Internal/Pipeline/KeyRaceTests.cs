using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Sql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class KeyRaceTests(PostgreSqlFixture fixture)
{
    private const int Rounds = 100;

    private readonly EndToEndTestKit _kit = new(fixture);

    [Fact]
    public async Task TwoSessionsHeldAfterTheKeyRead_OneConfirms_TheOtherReturns40008()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var reads = 0;
        var both = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _kit.Calls.AfterKeyRead = () =>
        {
            if (Interlocked.Increment(ref reads) == 2)
            {
                both.TrySetResult();
            }

            return both.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        };

        var results = await Task.WhenAll(NoteAsync(engine, "olá", "k-55"), NoteAsync(engine, "olá", "k-55"));

        AssertOneWinner(results);
        Assert.Equal(1L, await CountAsync(database, "bks.business_log", "idempotency_key = 'k-55'"));
        Assert.Equal("2,", await KeyStateAsync(database, "k-55"));
    }

    [Fact]
    public async Task TwoSessionsOnTheSameKey_AHundredTimes_AlwaysOneWinner()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        for (var round = 0; round < Rounds; round++)
        {
            var key = $"k-e4-{round}";
            var results = await Task.WhenAll(NoteAsync(engine, "olá", key), NoteAsync(engine, "olá", key));

            AssertOneWinner(results);
            Assert.Equal("2,", await KeyStateAsync(database, key));
        }
    }

    private static void AssertOneWinner(BksResult<Created>[] results)
    {
        Assert.True(results.Count(result => result.IsSuccess) == 1, string.Join(" | ", results.Select(Errors)));
        var loser = results.Single(result => !result.IsSuccess);
        Assert.True(loser.Errors[0].Code == 40008, Errors(loser));
        PipelineTestKit.AssertFailure(loser, BksErrorType.Contract, 40008);
    }
}
