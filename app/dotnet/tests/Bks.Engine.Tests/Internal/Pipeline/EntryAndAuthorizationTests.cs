using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Diagnostics;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.PipelineTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(nameof(TelemetryCollection))]
public sealed class EntryAndAuthorizationTests
{
    private const string ExecuteSpan = "bks.transaction.execute";
    private const string RefusalTag = "bks.authorization.refusal";

    [Theory]
    [InlineData("canal não permitido")]
    [InlineData("código não permitido")]
    public async Task RefusedAuthorization_Returns70002_BeforeTheCatalog(string reason)
    {
        using var spans = new SpanCapture();
        var log = new PortLog();
        using var provider = Build(log, authorizer: new RecordingAuthorizer(reason));

        var result = await ExecuteAsync<NoteOutput>(provider, "k-1");

        AssertFailure(result, BksErrorType.Security, 70002);
        Assert.Equal(0, log.CatalogCalls);
        Assert.True(log.NothingAfterTheCatalog);
        Assert.Equal(reason, spans.Single(ExecuteSpan).GetTagItem(RefusalTag));
    }

    [Fact]
    public async Task Authorizer_ReceivesTheIdentity_TheCode_AndTheCompleteMask()
    {
        var authorizer = new RecordingAuthorizer();
        using var provider = Build(new PortLog(), authorizer: authorizer);

        await ExecuteAsync<NoteOutput>(provider, "k-1");

        var call = Assert.Single(authorizer.Calls);
        Assert.Equal("u-1", call.Identity.Subject);
        Assert.Equal("wallet", call.Identity.Channel);
        Assert.Equal(Note, call.Code);
        Assert.Equal((BksAction)7, call.Action);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task MissingKey_WithIdempotency_Returns40007_AfterTheCatalog(string? key)
    {
        var log = new PortLog();
        var authorizer = new RecordingAuthorizer();
        using var provider = Build(log, NoteRow(usesIdempotency: true), authorizer);

        var result = await ExecuteAsync<NoteOutput>(provider, key);

        AssertFailure(result, BksErrorType.Contract, 40007);
        Assert.Single(authorizer.Calls);
        Assert.Equal(1, log.CatalogCalls);
        Assert.True(log.NothingAfterTheCatalog);
    }

    [Fact]
    public async Task CancelledToken_Throws_WithoutCallingAnyPort()
    {
        var log = new PortLog();
        var authorizer = new RecordingAuthorizer();
        using var provider = Build(log, authorizer: authorizer);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ExecuteAsync<NoteOutput>(provider, "k-1", ct: cancelled.Token));

        Assert.Empty(authorizer.Calls);
        Assert.Equal(0, log.CatalogCalls);
        Assert.True(log.NothingAfterTheCatalog);
    }

    [Fact]
    public async Task ThrowingAuthorizer_Returns50002_WithoutReadingTheCatalog()
    {
        var log = new PortLog();
        using var provider = Build(log, authorizer: new ThrowingAuthorizer());

        var result = await ExecuteAsync<NoteOutput>(provider, "k-1");

        AssertFailure(result, BksErrorType.Infrastructure, 50002);
        Assert.Equal(0, log.CatalogCalls);
    }

    [Fact]
    public async Task UnregisteredCode_Returns40002_WithoutCallingTheAuthorizer()
    {
        var authorizer = new RecordingAuthorizer();
        using var provider = Build(new PortLog(), authorizer: authorizer);

        var result = await ExecuteAsync<NoteOutput>(provider, "k-1", code: "NAO.EXISTE");

        AssertFailure(result, BksErrorType.Contract, 40002);
        Assert.Empty(authorizer.Calls);
    }

    [Fact]
    public async Task OutputTypeOtherThanTheRegistration_Returns40003()
    {
        using var provider = Build(new PortLog());

        var result = await ExecuteAsync<string>(provider, "k-1");

        AssertFailure(result, BksErrorType.Contract, 40003);
    }

    [Fact]
    public async Task RefusalReason_ReachesTheSpan_WithoutTheUserId()
    {
        using var spans = new SpanCapture();
        using var provider = Build(new PortLog(), authorizer: new RecordingAuthorizer("o usuário u-1 não pode"));

        await ExecuteAsync<NoteOutput>(provider, "k-1");

        var reason = Assert.IsType<string>(spans.Single(ExecuteSpan).GetTagItem(RefusalTag));
        Assert.DoesNotContain("u-1", reason, StringComparison.Ordinal);
    }
}
