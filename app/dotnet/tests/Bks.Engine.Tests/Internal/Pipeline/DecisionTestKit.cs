using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Sessions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

/// <summary>As duas decisões chamadas por reflexão, para a suíte compilar antes de as rotas existirem.</summary>
internal static class DecisionTestKit
{
    public const string Confirm = "ConfirmPendingAsync";
    public const string Cancel = "CancelPendingAsync";

    public static readonly BksRequestHeader ApprovedHeader = new("dev-1", "wallet", "u-1", "a-1", null, null);

    /// <summary>Roda a nota pela rota pendente, com o cabeçalho dado ou o da convenção.</summary>
    public static async Task<BksResult<Created>> PendingAsync(
        ServiceProvider engine, string text, string? key, string code = Note, BksRequestHeader? header = null)
    {
        await using var session = await OpenAsync(engine, header);
        return await session.ExecutePendingAsync<NoteText, Created>(code, new NoteText(text), key, TestContext.Current.CancellationToken);
    }

    /// <summary>Abre uma sessão e decide a pendente pela rota dada.</summary>
    public static async Task<BksResult<TOut>> DecideAsync<TOut>(
        ServiceProvider engine, string route, BksTransactionKey pending, string? key, BksRequestHeader? header = null, CancellationToken? ct = null)
    {
        await using var session = await OpenAsync(engine, header);
        return await DecideAsync<TOut>(session, route, pending, key, ct ?? TestContext.Current.CancellationToken);
    }

    /// <summary>Decide a pendente da nota pela rota dada.</summary>
    public static Task<BksResult<Created>> DecideAsync(
        ServiceProvider engine, string route, long id, string? key, string code = Note, BksRequestHeader? header = null, CancellationToken? ct = null) =>
        DecideAsync<Created>(engine, route, new BksTransactionKey(id, code), key, header, ct);

    /// <summary>Chama a rota de decisão na sessão; sem a rota, o teste falha nomeando-a.</summary>
    public static Task<BksResult<TOut>> DecideAsync<TOut>(
        IBksSession session, string route, BksTransactionKey pending, string? key, CancellationToken ct)
    {
        var method = typeof(IBksSession).GetMethod(route);
        Assert.True(method is not null, $"IBksSession não tem {route}");
        return (Task<BksResult<TOut>>)method!.MakeGenericMethod(typeof(TOut)).Invoke(session, [pending, key, ct])!;
    }

    private static async Task<IBksSession> OpenAsync(ServiceProvider engine, BksRequestHeader? header)
    {
        var opened = await SessionTestKit.OpenAsync(engine, header);
        Assert.True(opened.IsSuccess, string.Join("; ", opened.Errors.Select(error => $"{error.Code} {error.Message}")));
        return opened.Value!;
    }
}
