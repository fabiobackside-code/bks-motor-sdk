using System.Threading.Tasks;
using Xunit;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class CommentCoverageTests(PostgreSqlFixture fixture)
{
    private readonly SqlTestKit _kit = new(fixture);

    [Fact]
    public async Task EveryTableColumnAndRoutine_OfBks_HasAComment()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var missing = await SqlTestKit.ScalarAsync<string>(connection, """
            SELECT coalesce(string_agg(name, ', ' ORDER BY name), '')
            FROM (
                SELECT 'table ' || c.relname AS name
                FROM pg_class AS c JOIN pg_namespace AS n ON n.oid = c.relnamespace
                WHERE n.nspname = 'bks' AND c.relkind = 'r'
                  AND coalesce(trim(obj_description(c.oid, 'pg_class')), '') = ''
                UNION ALL
                SELECT 'column ' || c.relname || '.' || a.attname
                FROM pg_attribute AS a
                JOIN pg_class AS c ON c.oid = a.attrelid
                JOIN pg_namespace AS n ON n.oid = c.relnamespace
                WHERE n.nspname = 'bks' AND c.relkind = 'r' AND a.attnum > 0 AND NOT a.attisdropped
                  AND coalesce(trim(col_description(c.oid, a.attnum)), '') = ''
                UNION ALL
                SELECT 'routine ' || p.proname
                FROM pg_proc AS p JOIN pg_namespace AS n ON n.oid = p.pronamespace
                WHERE n.nspname = 'bks'
                  AND coalesce(trim(obj_description(p.oid, 'pg_proc')), '') = ''
            ) AS uncommented
            """);

        Assert.Equal(string.Empty, missing);
    }
}
