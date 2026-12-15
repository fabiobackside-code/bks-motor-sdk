using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Database.PostgreSql;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Internal.Database.PostgreSql;
using Bks.Engine.Tests.Sessions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests.Internal.Pipeline;

/// <summary>O motor sobre uma base de teste, com os códigos da convenção e um gravador em volta das portas reais.</summary>
internal sealed class EndToEndTestKit(PostgreSqlFixture fixture)
{
    public const string Note = "SAMPLE.NOTE";
    public const string Read = "SAMPLE.NOTE.READ";
    public const string NoKey = "SAMPLE.NOTE.NOKEY";
    public const string NoLog = "SAMPLE.NOTE.NOLOG";
    public const string RefusingRule = "SAMPLE.NOTE.REFUSING";
    public const string NoCall = "SAMPLE.NOTE.NOCALL";
    public const string ReadNoCall = "SAMPLE.NOTE.READ.NOCALL";
    public const string Counted = "SAMPLE.NOTE.COUNTED";
    public const string ExecuteFails = "TEST.EXECUTE.FAILS";
    public const string ReadsKey = "TEST.READS.KEY";
    public const string ParityApp = "SAMPLE.PARITY.APP";
    public const string ParitySpt = "SAMPLE.PARITY.SPT";
    public const string Undo = "SAMPLE.NOTE.UNDO";
    public const string ReadUndo = "SAMPLE.NOTE.READ.UNDO";
    public const string ConfirmRefuses = "TEST.CONFIRM.REFUSES";
    public const string CancelFails = "TEST.CANCEL.FAILS";
    public const string ConfirmOutput = "TEST.CONFIRM.OUTPUT";
    public const string SleepConfirm = "TEST.SLEEP.CONFIRM";
    public const string ThrowsAfterExecute = "TEST.EXECUTE.THROWS";
    public const string ThrowsBeforeConfirm = "TEST.CONFIRM.THROWS";
    public const string ReadThrows = "TEST.READ.THROWS";
    public const string CancelFailsThrows = "TEST.CANCEL.FAILS.THROWS";
    public const string Source = "TEST.SOURCE";
    public const string OtherCode = "SAMPLE.NOTE.OTHER";
    public const string MissingSpt = "TEST.SPT.MISSING";
    public const string Rehydrated = "TEST.NOTE.REHYDRATE";
    public const string Created_ = "TEST.NOTE.CREATE";
    public const string CancelsInConfirm = "TEST.CONFIRM.CANCELS";

    public const string NoteSchema = PipelineTestKit.NoteInputSchema;

    public const string ReadSchema = """
        {
          "$schema": "http://json-schema.org/draft-07/schema#",
          "type": "object",
          "properties": { "transaction_id": { "type": "integer" } },
          "required": ["transaction_id"],
          "additionalProperties": false
        }
        """;

    private readonly AdapterTestKit _adapter = new(fixture);

    public CallLog Calls { get; } = new();

    public ParityProbe Parity { get; } = new();

    public DecisionProbe Decision { get; } = new();

    /// <summary>Uma base nova com as procedures de teste e todo código da convenção no catálogo.</summary>
    public async Task<NpgsqlConnection> CreateDatabaseAsync()
    {
        var database = await _adapter.CreateDatabaseAsync();
        await WriteCatalogAsync(database, Note);
        await WriteCatalogAsync(database, RefusingRule);
        await WriteCatalogAsync(database, NoCall);
        await WriteCatalogAsync(database, Counted);
        await WriteCatalogAsync(database, Read, "bks_sample.spt_sample_note_read", ReadSchema, false, false);
        await WriteCatalogAsync(database, ReadNoCall, "bks_sample.spt_sample_note_read", ReadSchema, false, false);
        await WriteCatalogAsync(database, NoKey, usesIdempotency: false);
        await WriteCatalogAsync(database, NoLog, writesLog: false, usesIdempotency: false);
        await WriteCatalogAsync(database, ExecuteFails, "bks_test.spt_test_execute_fails");
        await WriteCatalogAsync(database, ReadsKey, "bks_test.spt_test_reads_key");
        await WriteCatalogAsync(database, ParityApp, "bks_test.spt_test_rule_parity");
        await WriteCatalogAsync(database, ParitySpt, "bks_test.spt_test_rule_parity", ruleInSpt: true);
        await WriteCatalogAsync(database, Undo);
        await WriteCatalogAsync(database, ReadUndo, "bks_sample.spt_sample_note_read", ReadSchema, false, false);
        await WriteCatalogAsync(database, ConfirmRefuses, "bks_test.spt_test_confirm_refuses");
        await WriteCatalogAsync(database, CancelFails, "bks_test.spt_test_cancel_fails");
        await WriteCatalogAsync(database, ConfirmOutput, "bks_test.spt_test_confirm_output");
        await WriteCatalogAsync(database, SleepConfirm, "bks_test.spt_test_sleep_confirm", timeoutSeconds: 1);
        await WriteCatalogAsync(database, ThrowsAfterExecute);
        await WriteCatalogAsync(database, ThrowsBeforeConfirm);
        await WriteCatalogAsync(database, ReadThrows, "bks_sample.spt_sample_note_read", ReadSchema, false, false);
        await WriteCatalogAsync(database, CancelFailsThrows, "bks_test.spt_test_cancel_fails");
        await WriteCatalogAsync(database, OtherCode);
        await WriteCatalogAsync(database, MissingSpt, "bks_test.spt_test_missing");
        await WriteCatalogAsync(database, Rehydrated);
        await WriteCatalogAsync(database, Created_);
        await WriteCatalogAsync(database, CancelsInConfirm);
        return database;
    }

    /// <summary>O motor com todo código da convenção, sobre as portas reais envolvidas pelo gravador.</summary>
    public ServiceProvider Engine(
        NpgsqlConnection database,
        string? applicationName = null,
        int? defaultFailureCode = null,
        Action<IServiceCollection>? configure = null,
        string? tenantId = null)
    {
        var services = new ServiceCollection();
        var options = SessionTestKit.Options(new()
        {
            ["ConnectionString"] = _adapter.EngineConnectionString(database, applicationName),
        });
        options = defaultFailureCode is { } code ? options with { DefaultFailureCode = code } : options;
        services.AddBksEngine(tenantId is null ? options : options with { TenantId = tenantId });
        Register(services, Decision);
        configure?.Invoke(services);
        services.AddSingleton(Calls).AddSingleton(Parity).AddSingleton(Decision);
        services.AddScoped<PostgreSqlSptRunner>();
        services.AddScoped<PostgreSqlIdempotencyStore>();
        services.AddScoped<ISptRunner>(provider => new RecordingSptRunner(provider.GetRequiredService<PostgreSqlSptRunner>(), Calls));
        services.AddScoped<IIdempotencyStore>(provider => new CountingKeyStore(provider.GetRequiredService<PostgreSqlIdempotencyStore>(), Calls));
        return services.BuildServiceProvider();
    }

    /// <summary>Cancela o token da chamada logo depois que a spt do Execute volta.</summary>
    public void CancelAfterExecute(CancellationTokenSource call) =>
        Calls.AfterSpt = async spt =>
        {
            if ((spt.Action & (int)BksAction.Execute) != 0)
            {
                await call.CancelAsync();
            }
        };

    /// <summary>Abre uma sessão com o cabeçalho dado, ou o da convenção, e roda um código.</summary>
    public static async Task<BksResult<TOut>> RunAsync<TIn, TOut>(
        ServiceProvider engine, string code, TIn input, string? key, BksRequestHeader? header = null, CancellationToken? ct = null)
    {
        var opened = await SessionTestKit.OpenAsync(engine, header);
        Assert.True(opened.IsSuccess, string.Join("; ", opened.Errors.Select(error => $"{error.Code} {error.Message}")));
        await using var session = opened.Value!;
        return await session.ExecuteAsync<TIn, TOut>(code, input, key, ct ?? TestContext.Current.CancellationToken);
    }

    /// <summary>Roda a nota com o texto.</summary>
    public static Task<BksResult<Created>> NoteAsync(
        ServiceProvider engine, string text, string? key, string code = Note, CancellationToken? ct = null) =>
        RunAsync<NoteText, Created>(engine, code, new NoteText(text), key, ct: ct);

    /// <summary>Roda a leitura da nota da transação.</summary>
    public static Task<BksResult<ReadNote>> ReadAsync(ServiceProvider engine, long transactionId, string? key, string code = Read) =>
        RunAsync<NoteId, ReadNote>(engine, code, new NoteId(transactionId), key);

    /// <summary>Grava a linha ativa do código; as colunas, por padrão, são as da nota.</summary>
    public static Task WriteCatalogAsync(
        NpgsqlConnection database,
        string code,
        string sptName = AdapterTestKit.SampleNote,
        string inputSchema = NoteSchema,
        bool writesLog = true,
        bool usesIdempotency = true,
        bool ruleInSpt = false,
        int timeoutSeconds = 30) =>
        SqlTestKit.ExecuteAsync(database, $"""
            INSERT INTO bks.transaction_catalog
                (transaction_code, version, spt_name, input_schema, output_schema, active, timeout_seconds,
                 writes_log, uses_idempotency, rule_in_spt)
            VALUES
                ('{code}', 1, '{sptName}', '{inputSchema.Replace("'", "''", StringComparison.Ordinal)}'::jsonb, '{"{}"}'::jsonb,
                 true, {timeoutSeconds}, {Bool(writesLog)}, {Bool(usesIdempotency)}, {Bool(ruleInSpt)})
            """);

    /// <summary>Troca o schema de entrada do código.</summary>
    public static Task ReplaceSchemaAsync(NpgsqlConnection database, string code, string inputSchema) =>
        SqlTestKit.ExecuteAsync(database, $"""
            UPDATE bks.transaction_catalog SET input_schema = '{inputSchema.Replace("'", "''", StringComparison.Ordinal)}'::jsonb
             WHERE transaction_code = '{code}'
            """);

    /// <summary>Troca o schema de saída do código.</summary>
    public static Task ReplaceOutputSchemaAsync(NpgsqlConnection database, string code, string outputSchema) =>
        SqlTestKit.ExecuteAsync(database, $"""
            UPDATE bks.transaction_catalog SET output_schema = '{outputSchema.Replace("'", "''", StringComparison.Ordinal)}'::jsonb
             WHERE transaction_code = '{code}'
            """);

    public static Task<long> CountAsync(NpgsqlConnection database, string table, string where = "true") =>
        SqlTestKit.ScalarAsync<long>(database, $"SELECT count(*) FROM {table} WHERE {where}");

    /// <summary>A linha do log como estado e marca de estorno: <c>P,R</c>, <c>C,-</c>, ou <c>none</c> sem linha.</summary>
    public static Task<string> LogStateAsync(NpgsqlConnection database, long? transactionId) =>
        SqlTestKit.ScalarAsync<string>(database, $"""
            SELECT coalesce((SELECT status || CASE WHEN reversed_at IS NULL THEN ',-' ELSE ',R' END
                               FROM bks.business_log WHERE transaction_id = {transactionId?.ToString() ?? "NULL"}), 'none')
            """);

    /// <summary>A chave como estado e código de erro: <c>2,</c>, <c>3,62903</c>, ou <c>none</c> sem linha.</summary>
    public static Task<string> KeyStateAsync(NpgsqlConnection database, string key) =>
        SqlTestKit.ScalarAsync<string>(database, $"""
            SELECT coalesce((SELECT status || ',' || coalesce(error ->> 'code', '')
                               FROM bks.idempotency WHERE idempotency_key = '{key}'), 'none')
            """);

    /// <summary>O <c>info_cancel -> 'input' -> 'error' ->> 'code'</c> do log, ou <c>none</c> sem linha.</summary>
    public static Task<string> CancelCauseCodeAsync(NpgsqlConnection database, long? transactionId) =>
        SqlTestKit.ScalarAsync<string>(database, $"""
            SELECT coalesce((SELECT info_cancel -> 'input' -> 'error' ->> 'code'
                               FROM bks.business_log WHERE transaction_id = {transactionId?.ToString() ?? "NULL"}), 'none')
            """);

    /// <summary>Grava a chave à mão, no tenant e no canal da convenção.</summary>
    public static Task WriteKeyAsync(
        NpgsqlConnection database, string key, short status, string code = Note, long? transactionId = null, string? rawData = null, string? error = null) =>
        SqlTestKit.ExecuteAsync(database, $"""
            INSERT INTO bks.idempotency (tenant_id, channel, idempotency_key, transaction_code, status, transaction_id, raw_data, error)
            VALUES ('acme', 'wallet', '{key}', '{code}', {status}, {transactionId?.ToString() ?? "NULL"},
                    {Json(rawData)}, {Json(error)})
            """);

    /// <summary>A chave, a trilha, o log e a nota, como texto, para conferir que nada mudou.</summary>
    public static Task<string> SnapshotAsync(NpgsqlConnection database) =>
        SqlTestKit.ScalarAsync<string>(database, """
            SELECT concat_ws(' | ',
                (SELECT coalesce(jsonb_agg(to_jsonb(i) ORDER BY i.idempotency_key), '[]')::text FROM bks.idempotency AS i),
                (SELECT coalesce(jsonb_agg(to_jsonb(a) ORDER BY a.idempotency_key, a.sequence), '[]')::text FROM bks.idempotency_attempt AS a),
                (SELECT coalesce(jsonb_agg(to_jsonb(l) ORDER BY l.transaction_id), '[]')::text FROM bks.business_log AS l),
                (SELECT count(*)::text FROM bks_sample.note))
            """);

    /// <summary>A máscara do Cancel vem depois da máscara do Execute nas chamadas gravadas.</summary>
    public static void AssertCancelAfterExecute(IReadOnlyList<int> masks, int execute, int cancel)
    {
        var index = masks.ToList().IndexOf(execute);
        Assert.True(index >= 0, string.Join(",", masks));
        Assert.Contains(cancel, masks.Skip(index + 1));
    }

    public static string Errors<T>(BksResult<T> result) => string.Join("; ", result.Errors.Select(error => $"{error.Code} {error.Message}"));

    private static string Bool(bool value) => value ? "true" : "false";

    private static string Json(string? value) => value is null ? "NULL" : $"'{value.Replace("'", "''", StringComparison.Ordinal)}'::jsonb";

    private static void Register(IServiceCollection services, DecisionProbe decision)
    {
        services
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(Rehydrated, note => note
                .Envelope(decision.Create, decision.Rehydrate).Executor<ApprovingNote>())
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(Created_, note => note
                .Envelope(decision.Create).Executor<ApprovingNote>())
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(CancelsInConfirm, NoteOf<CancellingInConfirm>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(Note, NoteOf<ApprovingNote>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(NoKey, NoteOf<ApprovingNote>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(OtherCode, NoteOf<ApprovingNote>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(MissingSpt, NoteOf<ApprovingNote>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(NoLog, NoteOf<ApprovingNote>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(RefusingRule, NoteOf<RefusingNote>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(NoCall, NoteOf<NoCallNote>)
            .AddBksTransaction<NoteText, CountedEnvelope, Created>(Counted, counted => counted
                .Envelope((seed, input) => new CountedEnvelope(seed, input)).Executor<CountedNote>())
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(ExecuteFails, NoteOf<ApprovingNote>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(ParityApp, NoteOf<ParityAppNote>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(ParitySpt, NoteOf<ParitySptNote>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(Undo, NoteOf<UndoingNote>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(ConfirmRefuses, NoteOf<ApprovingNote>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(CancelFails, NoteOf<ApprovingNote>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(ConfirmOutput, NoteOf<ApprovingNote>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(SleepConfirm, NoteOf<ApprovingNote>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(ThrowsAfterExecute, NoteOf<ThrowingAfterExecute>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(ThrowsBeforeConfirm, NoteOf<ThrowingBeforeConfirm>)
            .AddBksTransaction<NoteText, NoteEnvelope, Created>(CancelFailsThrows, NoteOf<ThrowingBeforeConfirm>)
            .AddBksTransaction<SourcedText, SourcedEnvelope, Created>(Source, sourced => sourced
                .Envelope((seed, input) => new SourcedEnvelope(seed, input)).Executor<SourcedNote>())
            .AddBksTransaction<NoteId, ReadEnvelope, ReadNote>(ReadThrows, read => read
                .Envelope((seed, input) => new ReadEnvelope(seed, input)).Executor<ThrowingRead>())
            .AddBksTransaction<NoteId, ReadEnvelope, ReadNote>(ReadUndo, read => read
                .Envelope((seed, input) => new ReadEnvelope(seed, input)).Executor<UndoingRead>())
            .AddBksTransaction<NoteText, KeyEnvelope, KeyStatus>(ReadsKey, key => key
                .Envelope((seed, input) => new KeyEnvelope(seed, input)).Executor<KeyExecutor>())
            .AddBksTransaction<NoteId, ReadEnvelope, ReadNote>(Read, read => read
                .Envelope((seed, input) => new ReadEnvelope(seed, input)).Executor<ReadExecutor>())
            .AddBksTransaction<NoteId, ReadEnvelope, ReadNote>(ReadNoCall, read => read
                .Envelope((seed, input) => new ReadEnvelope(seed, input)).Executor<NoCallRead>());
    }

    private static void NoteOf<TExecutor>(BksTransactionBuilder<NoteText, NoteEnvelope, Created> note)
        where TExecutor : BksExecutor<NoteEnvelope, Created> =>
        note.Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<TExecutor>();

    public sealed record NoteText(string Text);

    public sealed record NoteId(long TransactionSeqLogId);

    public sealed record SourcedText(string Text, string? Source);

    public sealed class SourcedEnvelope(BksEnvelopeSeed seed, SourcedText input) : BksTransactionEnvelope<Created>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(input);
    }

    public sealed class SourcedNote : BksTransactionalExecutor<SourcedEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(SourcedEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Success(validation));
    }

    public sealed record Created([property: JsonPropertyName("transaction_id")] long TransactionSeqLogId);

    public sealed record ReadNote(
        [property: JsonPropertyName("transaction_id")] long TransactionSeqLogId,
        [property: JsonPropertyName("text")] string? Text,
        [property: JsonPropertyName("confirmed")] bool Confirmed);

    public sealed record KeyStatus(
        [property: JsonPropertyName("transaction_id")] long TransactionSeqLogId,
        [property: JsonPropertyName("key_status")] int Status);

    public sealed class NoteEnvelope(BksEnvelopeSeed seed, NoteText input) : BksTransactionEnvelope<Created>(seed)
    {
        public string Text { get; } = input.Text;

        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { text = Text });
    }

    public sealed class CountedEnvelope(BksEnvelopeSeed seed, NoteText input) : BksTransactionEnvelope<Created>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { text = input.Text, count = -1 });
    }

    public sealed class KeyEnvelope(BksEnvelopeSeed seed, NoteText input) : BksTransactionEnvelope<KeyStatus>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { text = input.Text });
    }

    public sealed class ReadEnvelope(BksEnvelopeSeed seed, NoteId input) : BksTransactionEnvelope<ReadNote>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new NoteKey(input.TransactionSeqLogId));
    }

    public sealed record NoteKey([property: JsonPropertyName("transaction_id")] long TransactionSeqLogId);

    public sealed class ApprovingNote : BksTransactionalExecutor<NoteEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(NoteEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Success(validation));
    }

    public sealed class RefusingNote : BksTransactionalExecutor<NoteEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(NoteEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Failure(new BksError(BksErrorType.Business, BksErrorOrigin.Application, 62901, "recusa da regra")));
    }

    public sealed class NoCallNote : BksTransactionalExecutor<NoteEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(NoteEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Success(validation));

        protected override Task<BksResult<Created>> ExecuteAsync(NoteEnvelope envelope, BksSptCall<Created> persist, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Success(new Created(0)));
    }

    public sealed class UndoingNote : BksTransactionalExecutor<NoteEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(NoteEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Success(validation));

        protected override async Task<BksResult<Created>> ExecuteAsync(NoteEnvelope envelope, BksSptCall<Created> persist, CancellationToken ct)
        {
            await persist(ct);
            return BksResult<Created>.Failure(new BksError(BksErrorType.Business, BksErrorOrigin.Application, 62903, "recusa depois da spt"));
        }
    }

    public sealed class UndoingRead : BksTransactionalExecutor<ReadEnvelope, ReadNote, ReadNote>
    {
        protected override Task<BksResult<ReadNote>> ApplyRuleAsync(ReadEnvelope envelope, ReadNote validation, CancellationToken ct) =>
            Task.FromResult(BksResult<ReadNote>.Success(validation));

        protected override async Task<BksResult<ReadNote>> ExecuteAsync(ReadEnvelope envelope, BksSptCall<ReadNote> persist, CancellationToken ct)
        {
            await persist(ct);
            return BksResult<ReadNote>.Failure(new BksError(BksErrorType.Business, BksErrorOrigin.Application, 62903, "recusa depois da spt"));
        }
    }

    public sealed class ThrowingAfterExecute : BksTransactionalExecutor<NoteEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(NoteEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Success(validation));

        protected override async Task<BksResult<Created>> ExecuteAsync(NoteEnvelope envelope, BksSptCall<Created> persist, CancellationToken ct)
        {
            await persist(ct);
            throw new InvalidOperationException("falha do executor depois da spt do Execute");
        }
    }

    public sealed class ThrowingBeforeConfirm : BksTransactionalExecutor<NoteEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(NoteEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Success(validation));

        protected override Task<BksResult<Created>> ConfirmAsync(
            NoteEnvelope envelope, Created output, BksSptCall<Created> persist, CancellationToken ct) =>
            throw new InvalidOperationException("falha do executor antes da spt do Confirm");
    }

    public sealed class CancellingInConfirm(DecisionProbe probe) : BksTransactionalExecutor<NoteEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(NoteEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Success(validation));

        protected override async Task<BksResult<Created>> ConfirmAsync(
            NoteEnvelope envelope, Created output, BksSptCall<Created> persist, CancellationToken ct)
        {
            await probe.Cancellation.CancelAsync();
            ct.ThrowIfCancellationRequested();
            return await persist(ct);
        }
    }

    public sealed class ThrowingRead : BksTransactionalExecutor<ReadEnvelope, ReadNote, ReadNote>
    {
        protected override Task<BksResult<ReadNote>> ApplyRuleAsync(ReadEnvelope envelope, ReadNote validation, CancellationToken ct) =>
            Task.FromResult(BksResult<ReadNote>.Success(validation));

        protected override async Task<BksResult<ReadNote>> ExecuteAsync(ReadEnvelope envelope, BksSptCall<ReadNote> persist, CancellationToken ct)
        {
            await persist(ct);
            throw new InvalidOperationException("falha do executor depois da spt da consulta");
        }
    }

    public sealed class CountedNote : BksTransactionalExecutor<CountedEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(CountedEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Success(validation));
    }

    public sealed class ParityAppNote : BksTransactionalExecutor<NoteEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(NoteEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(envelope.Text switch
            {
                "recusar" => BksResult<Created>.Failure(new BksError(BksErrorType.Business, BksErrorOrigin.Application, 62907, "recusa da regra")),
                "recusar-no-execute" => BksResult<Created>.Failure(new BksError(BksErrorType.Business, BksErrorOrigin.Application, 62908, "recusa da regra")),
                _ => BksResult<Created>.Success(validation),
            });
    }

    public sealed class ParitySptNote(ParityProbe probe) : BksTransactionalExecutor<NoteEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(NoteEnvelope envelope, Created validation, CancellationToken ct)
        {
            probe.RuleCalls++;
            return Task.FromResult(BksResult<Created>.Success(validation));
        }
    }

    public sealed class KeyExecutor : BksTransactionalExecutor<KeyEnvelope, KeyStatus, KeyStatus>
    {
        protected override Task<BksResult<KeyStatus>> ApplyRuleAsync(KeyEnvelope envelope, KeyStatus validation, CancellationToken ct) =>
            Task.FromResult(BksResult<KeyStatus>.Success(validation));
    }

    public sealed class ReadExecutor : BksTransactionalExecutor<ReadEnvelope, ReadNote, ReadNote>
    {
        protected override Task<BksResult<ReadNote>> ApplyRuleAsync(ReadEnvelope envelope, ReadNote validation, CancellationToken ct) =>
            Task.FromResult(BksResult<ReadNote>.Success(validation));
    }

    public sealed class NoCallRead : BksTransactionalExecutor<ReadEnvelope, ReadNote, ReadNote>
    {
        protected override Task<BksResult<ReadNote>> ApplyRuleAsync(ReadEnvelope envelope, ReadNote validation, CancellationToken ct) =>
            Task.FromResult(BksResult<ReadNote>.Success(validation));

        protected override Task<BksResult<ReadNote>> ExecuteAsync(ReadEnvelope envelope, BksSptCall<ReadNote> persist, CancellationToken ct) =>
            Task.FromResult(BksResult<ReadNote>.Success(new ReadNote(0, null, false)));
    }
}

/// <summary>Toda chamada que o motor fez à spt e à porta da chave, nas sessões de um teste.</summary>
internal sealed class CallLog
{
    private readonly List<SptCall> _calls = [];
    private int _keyCalls;

    public IReadOnlyList<SptCall> Spt
    {
        get
        {
            lock (_calls)
            {
                return [.. _calls];
            }
        }
    }

    public IReadOnlyList<int> Masks => Spt.Select(call => call.Action).ToList();

    public int KeyCalls => Volatile.Read(ref _keyCalls);

    /// <summary>Roda antes de cada chamada à spt, ainda sem tocar o banco.</summary>
    public Func<SptCall, Task>? BeforeSpt { get; set; }

    /// <summary>Roda depois que cada chamada à spt volta, antes de o motor ver o desfecho.</summary>
    public Func<SptCall, Task>? AfterSpt { get; set; }

    /// <summary>Roda depois de cada leitura do desfecho da chave, antes de o motor vê-lo.</summary>
    public Func<Task>? AfterKeyRead { get; set; }

    public void Add(SptCall call)
    {
        lock (_calls)
        {
            _calls.Add(call);
        }
    }

    public void AddKeyCall() => Interlocked.Increment(ref _keyCalls);

    public void Clear()
    {
        lock (_calls)
        {
            _calls.Clear();
        }

        Interlocked.Exchange(ref _keyCalls, 0);
    }
}

/// <summary>O que as fábricas do envelope receberam na decisão, e como a reidratação de teste responde.</summary>
internal sealed class DecisionProbe
{
    public RehydrationAnswer Answer { get; set; } = RehydrationAnswer.Envelope;

    public CancellationTokenSource Cancellation { get; set; } = new();

    public int CreateCalls { get; private set; }

    public BksEnvelopeSeed? CreateSeed { get; private set; }

    public EndToEndTestKit.NoteText? CreateInput { get; private set; }

    public BksEnvelopeSeed? RehydrateSeed { get; private set; }

    public EndToEndTestKit.NoteText? RecordedInput { get; private set; }

    public EndToEndTestKit.Created? RecordedOutput { get; private set; }

    public EndToEndTestKit.NoteEnvelope Create(BksEnvelopeSeed seed, EndToEndTestKit.NoteText input)
    {
        CreateCalls++;
        (CreateSeed, CreateInput) = (seed, input);
        return new EndToEndTestKit.NoteEnvelope(seed, input);
    }

    public EndToEndTestKit.NoteEnvelope? Rehydrate(BksEnvelopeSeed seed, BksRecordedExecution recorded)
    {
        RehydrateSeed = seed;
        RecordedInput = recorded.ReadInput<EndToEndTestKit.NoteText>();
        RecordedOutput = recorded.ReadOutput<EndToEndTestKit.Created>();
        return Answer switch
        {
            RehydrationAnswer.Null => null,
            RehydrationAnswer.Throws => throw new InvalidOperationException("falha da reidratação de teste"),
            _ => new EndToEndTestKit.NoteEnvelope(seed, RecordedInput!),
        };
    }

    public void Reset() => (CreateCalls, CreateSeed, CreateInput, RehydrateSeed, RecordedInput, RecordedOutput) = (0, null, null, null, null, null);
}

/// <summary>Como a reidratação de teste responde.</summary>
internal enum RehydrationAnswer
{
    Envelope,
    Null,
    Throws,
}

/// <summary>Quantas vezes o código de paridade que deixa a regra na spt chamou o ApplyRuleAsync dele.</summary>
internal sealed class ParityProbe
{
    public int RuleCalls { get; set; }
}

internal sealed class RecordingSptRunner(ISptRunner inner, CallLog log) : ISptRunner
{
    public async Task<BksResult<SptOutcome>> RunAsync(SptCall call, CancellationToken ct)
    {
        log.Add(call);
        if (log.BeforeSpt is { } before)
        {
            await before(call);
        }

        var outcome = await inner.RunAsync(call, ct);
        if (log.AfterSpt is { } after)
        {
            await after(call);
        }

        return outcome;
    }
}

internal sealed class CountingKeyStore(IIdempotencyStore inner, CallLog log) : IIdempotencyStore
{
    public async Task<BksResult<KeyOutcome>> ReadAsync(BksTransactionContext context, CancellationToken ct)
    {
        log.AddKeyCall();
        var outcome = await inner.ReadAsync(context, ct);
        if (log.AfterKeyRead is { } after)
        {
            await after();
        }

        return outcome;
    }

    public Task<BksResult<int>> RequestAsync(BksTransactionContext context, CancellationToken ct)
    {
        log.AddKeyCall();
        return inner.RequestAsync(context, ct);
    }

    public Task<BksResult<int>> AwaitDecisionAsync(BksTransactionContext context, long transactionId, string? rawData, CancellationToken ct)
    {
        log.AddKeyCall();
        return inner.AwaitDecisionAsync(context, transactionId, rawData, ct);
    }

    public Task<BksResult<int>> FailAsync(BksTransactionContext context, BksError error, CancellationToken ct)
    {
        log.AddKeyCall();
        return inner.FailAsync(context, error, ct);
    }

    public Task<BksResult<int>> CloseUnloggedAsync(BksTransactionContext context, BksError error, CancellationToken ct)
    {
        log.AddKeyCall();
        return inner.CloseUnloggedAsync(context, error, ct);
    }

    public Task<BksResult<int>> RecordAttemptAsync(BksTransactionContext context, BksAction action, BksError error, CancellationToken ct)
    {
        log.AddKeyCall();
        return inner.RecordAttemptAsync(context, action, error, ct);
    }
}
