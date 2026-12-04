using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sessions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

/// <summary>As duas rotas de recuperação chamadas por reflexão, para a suíte compilar antes de elas existirem, e o preparo dos estados.</summary>
internal static class RecoveryTestKit
{
    public const string Recover = "RecoverAsync";
    public const string RecoverByKey = "RecoverByKeyAsync";
    public const string Reversal = "SAMPLE.NOTE.REVERSAL";

    private const string ReversalSpt = "bks_sample.spt_sample_note_reversal";

    /// <summary>Recupera a transação do NSU e do código, numa sessão com o cabeçalho dado ou o da convenção.</summary>
    public static async Task<BksResult<BksTransactionState>> RecoverAsync(
        ServiceProvider engine, long id, string code = Note, BksRequestHeader? header = null)
    {
        await using var session = await OpenAsync(engine, header);
        return await RecoverAsync(session, new BksTransactionKey(id, code), TestContext.Current.CancellationToken);
    }

    /// <summary>Recupera a transação pela chave e pelo código, numa sessão com o cabeçalho dado ou o da convenção.</summary>
    public static async Task<BksResult<BksTransactionState>> RecoverByKeyAsync(
        ServiceProvider engine, string code, string key, BksRequestHeader? header = null)
    {
        await using var session = await OpenAsync(engine, header);
        return await RecoverByKeyAsync(session, code, key, TestContext.Current.CancellationToken);
    }

    /// <summary>Chama <c>RecoverAsync</c> na sessão; sem a rota, o teste falha nomeando-a.</summary>
    public static Task<BksResult<BksTransactionState>> RecoverAsync(IBksSession session, BksTransactionKey transaction, CancellationToken ct) =>
        Call(session, Recover, [transaction, ct]);

    /// <summary>Chama <c>RecoverByKeyAsync</c> na sessão; sem a rota, o teste falha nomeando-a.</summary>
    public static Task<BksResult<BksTransactionState>> RecoverByKeyAsync(IBksSession session, string code, string key, CancellationToken ct) =>
        Call(session, RecoverByKey, [code, key, ct]);

    /// <summary>O estado de um sucesso; a falha derruba o teste com os erros.</summary>
    public static BksTransactionState Succeeded(BksResult<BksTransactionState> result)
    {
        Assert.True(result.IsSuccess, Errors(result));
        return result.Value!;
    }

    /// <summary>O estado reduzido a um texto, para comparar a recuperação pelo NSU com a pela chave.</summary>
    public static string Shape(BksTransactionState state) => string.Join(
        " | ",
        state.TransactionSeqLogId, state.TransactionCode, state.Status,
        $"{state.Header.UserId},{state.Header.DeviceId},{state.Header.ApproverId},{state.Header.Channel},{state.Header.IdempotencyKey}",
        state.CreatedAt.ToUnixTimeMilliseconds(), state.CompletedAt?.ToUnixTimeMilliseconds(),
        string.Join(",", state.AllowedActions),
        string.Join(",", state.Steps.Select(StepOf)));

    /// <summary>O passo como <c>action:estado:código</c>, o mesmo formato de <see cref="TrailAsync"/>.</summary>
    public static string StepOf(BksTransactionStep step) => $"{(int)step.Action}:{step.KeyStatus}:{step.Code}";

    /// <summary>A trilha da chave no banco, em ordem, como <c>action:estado:código</c>; a máscara de registro fica de fora.</summary>
    public static async Task<List<string>> TrailAsync(NpgsqlConnection database, string key)
    {
        await using var command = new NpgsqlCommand($"""
            SELECT (action & 15) || ':' || status || ':' || coalesce(code::text, '')
              FROM bks.fcn_idempotency_attempt(p_tenant_id => 'acme', p_channel => 'wallet', p_idempotency_key => '{key}')
            """, database);
        await using var reader = await command.ExecuteReaderAsync();
        var trail = new List<string>();
        while (await reader.ReadAsync())
        {
            trail.Add(reader.GetString(0));
        }

        return trail;
    }

    /// <summary>A chave órfã: em andamento, aberta por <c>u-1</c> e <c>dev-1</c>, sem linha no log.</summary>
    public static Task OpenKeyAsync(NpgsqlConnection database, string key, string code = Note) =>
        SqlTestKit.ExecuteAsync(database, $"""
            CALL bks.spx_idempotency(
                p_tenant_id => 'acme', p_channel => 'wallet', p_idempotency_key => '{key}', p_transaction_code => '{code}',
                p_action => 2::smallint, p_status => 1::smallint, p_user_id => 'u-1', p_device_id => 'dev-1', p_rows => NULL)
            """);

    /// <summary>Conclui a chave com erro, como a execução que falhou antes de gravar o log.</summary>
    public static Task FailKeyAsync(NpgsqlConnection database, string key, string code = Note) =>
        SqlTestKit.ExecuteAsync(database, $"""
            CALL bks.spx_idempotency(
                p_tenant_id => 'acme', p_channel => 'wallet', p_idempotency_key => '{key}', p_transaction_code => '{code}',
                p_action => 2::smallint, p_status => 3::smallint,
                p_error => jsonb_build_object('type', 'Business', 'code', 62901, 'message', 'recusa da regra'), p_rows => NULL)
            """);

    /// <summary>Envelhece a chave além do tempo limite da nota no catálogo.</summary>
    public static Task AgeAsync(NpgsqlConnection database, string key) => SqlRoutines.AgeKeyAsync(database, key, 3600);

    /// <summary>A linha do estorno da nota, que desfaz <c>SAMPLE.NOTE</c>, no catálogo.</summary>
    public static Task WriteReversalCatalogAsync(NpgsqlConnection database) => WriteCatalogAsync(database, Reversal, ReversalSpt);

    /// <summary>Registra o estorno da nota, ligado a <c>SAMPLE.NOTE</c>.</summary>
    public static void RegisterReversal(IServiceCollection services) =>
        services.AddBksTransaction<NoteText, NoteEnvelope, Created>(Reversal, note => note
            .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<ApprovingNote>().Reverses(Note));

    /// <summary>Uma transação de estorno da original no log, confirmada, e a original marcada com ela; devolve o NSU do estorno.</summary>
    public static async Task<long> ReverseByHandAsync(NpgsqlConnection database, long original, string reversalCode)
    {
        var row = await SqlRoutines.LogAsync(database, new LogCall(1, SqlRoutines.ExecuteRegister, null, Input: "{}", ReversalOf: original));
        var reversal = (long)row["p_transaction_id"]!;
        await SqlRoutines.LogAsync(database, new LogCall(1, SqlRoutines.ConfirmRegister, null, TransactionSeqLogId: reversal, Input: "{}"));
        await SqlTestKit.ExecuteAsync(database, $"UPDATE bks.business_log SET transaction_code = '{reversalCode}' WHERE transaction_id = {reversal}");
        await SqlRoutines.ReverseAsync(database, original, reversal);
        return reversal;
    }

    /// <summary>Marca a transação como estornada sem estorno por transação.</summary>
    public static Task MarkReversedAsync(NpgsqlConnection database, long id) =>
        SqlTestKit.ExecuteAsync(database, $"UPDATE bks.business_log SET reversed_at = now() WHERE transaction_id = {id}");

    /// <summary>O passo de um <c>Cancel</c> que falhou na trilha da chave, como a compensação falhada o deixaria.</summary>
    public static Task AddFailedCancelStepAsync(NpgsqlConnection database, string key, long id) =>
        SqlTestKit.ExecuteAsync(database, $"""
            INSERT INTO bks.idempotency_attempt
                (tenant_id, channel, idempotency_key, sequence, action, status, transaction_id, code, message)
            SELECT 'acme', 'wallet', '{key}', coalesce(max(sequence), 0) + 1, 24, 1, {id}, {BksErrorCodes.CompensationFailed}, 'A compensação falhou.'
              FROM bks.idempotency_attempt
             WHERE tenant_id = 'acme' AND channel = 'wallet' AND idempotency_key = '{key}'
            """);

    private static async Task<IBksSession> OpenAsync(ServiceProvider engine, BksRequestHeader? header)
    {
        var opened = await SessionTestKit.OpenAsync(engine, header);
        Assert.True(opened.IsSuccess, string.Join("; ", opened.Errors.Select(error => $"{error.Code} {error.Message}")));
        return opened.Value!;
    }

    private static Task<BksResult<BksTransactionState>> Call(IBksSession session, string route, object[] arguments)
    {
        var method = typeof(IBksSession).GetMethod(route);
        Assert.True(method is not null, $"IBksSession não tem {route}");
        return (Task<BksResult<BksTransactionState>>)method!.Invoke(session, arguments)!;
    }
}

/// <summary>Os spans do motor de um só teste: os que nascem sob o span raiz que ele abre, sem os de outros testes em paralelo.</summary>
internal sealed class RecoverySpans : IDisposable
{
    private static readonly ActivitySource Source = new("Bks.Engine.Tests.Recovery");

    private readonly ConcurrentQueue<Activity> _stopped = new();
    private readonly ActivityListener _listener;
    private readonly Activity _root;

    public RecoverySpans()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == BksDiagnostics.SourceName || source.Name == Source.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = _stopped.Enqueue,
        };
        ActivitySource.AddActivityListener(_listener);
        _root = Source.StartActivity("recovery-test")!;
    }

    /// <summary>Os spans encerrados do motor que pertencem a este teste.</summary>
    public IReadOnlyList<Activity> Own => [.. _stopped.Where(span => span.TraceId == _root.TraceId && span.Source.Name == BksDiagnostics.SourceName)];

    /// <summary>Todo texto que os spans do teste carregam: nome, descrição, atributos e atributos dos eventos.</summary>
    public IReadOnlyList<string> Texts() => [.. Own.SelectMany(span =>
        new[] { span.DisplayName, span.StatusDescription ?? string.Empty }
            .Concat(span.TagObjects.Select(tag => $"{tag.Key}={tag.Value}"))
            .Concat(span.Events.SelectMany(item => item.Tags.Select(tag => $"{item.Name}:{tag.Key}={tag.Value}"))))];

    public void Dispose()
    {
        _root.Stop();
        _listener.Dispose();
    }
}
