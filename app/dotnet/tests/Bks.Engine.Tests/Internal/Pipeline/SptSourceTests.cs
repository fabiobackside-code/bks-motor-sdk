using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Tests.Sql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class SptSourceTests(PostgreSqlFixture fixture)
{
    private const string Translator = "SptReply.ErrorOf";

    private const string SourcedSchema = """
        {
          "$schema": "http://json-schema.org/draft-07/schema#",
          "type": "object",
          "properties": { "text": { "type": "string" }, "source": { "type": ["string", "null"] } },
          "required": ["text"],
          "additionalProperties": false
        }
        """;

    private readonly EndToEndTestKit _kit = new(fixture);

    [Theory]
    [InlineData("bks_test.spt_test_source", "bks_test.spt_test_source")]
    [InlineData(null, Translator)]
    [InlineData("", Translator)]
    [InlineData("   ", Translator)]
    public async Task ErrorDeclaredByTheSpt_CarriesItsSource(string? source, string expected)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteCatalogAsync(database, Source, "bks_test.spt_test_source", SourcedSchema, usesIdempotency: false);
        using var engine = _kit.Engine(database);
        using var spans = new SpanCapture();

        var result = await RunAsync<SourcedText, Created>(engine, Source, new SourcedText("olá", source), null);

        Assert.Equal((62930, expected), (result.Errors[0].Code, result.Errors[0].Source));
        var error = new Dictionary<string, object?>(spans.Single(BksDiagnostics.TransactionExecuteSpanName).Events
            .First(item => item.Name == BksDiagnostics.ErrorEventName).Tags);
        Assert.Equal(expected, error[BksDiagnostics.ErrorSourceTag]);
    }
}
