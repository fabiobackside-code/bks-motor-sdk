using System.Linq;
using Bks.Engine.Internal.Pipeline;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Xunit;

namespace Bks.Engine.Tests.Internal.Pipeline;

public sealed class KeyReplayTests
{
    private const string PostProcessing = """{"type": "Business", "code": 62902, "message": "o pós falhou", "source": "s", "origin": "Application"}""";
    private const string Undone = """{"type": "Infrastructure", "code": 50205, "message": "o pós-processamento crítico falhou e a transação foi desfeita"}""";

    [Fact]
    public void Of_KeyWithTwoErrors_ReturnsBoth_InOrder_WithTheTransaction()
    {
        var replay = KeyReplay.Of<string>(new KeyOutcome(2, "note", 7, null, $"[{PostProcessing}, {Undone}]"));

        Assert.False(replay.IsSuccess);
        Assert.Equal([62902, 50205], replay.Errors.Select(error => error.Code));
        Assert.Equal([BksErrorOrigin.Application, BksErrorOrigin.Engine], replay.Errors.Select(error => error.Origin));
        Assert.Equal(7, replay.TransactionSeqLogId);
    }

    [Fact]
    public void Of_KeyWithOneError_ReadsItAsToday()
    {
        var replay = KeyReplay.Of<string>(new KeyOutcome(2, "note", 7, null, PostProcessing));

        Assert.Equal(62902, Assert.Single(replay.Errors).Code);
    }

    [Fact]
    public void Of_UnreadableError_IsOutOfContract()
    {
        var replay = KeyReplay.Of<string>(new KeyOutcome(2, "note", 7, null, "[{"));

        Assert.Equal(BksErrorCodes.SptReplyOutOfContract, Assert.Single(replay.Errors).Code);
    }
}
