using Npgsql;

namespace Bks.Engine.Adapters.Outbound.Database.PostgreSql;

internal static class PostgreSqlCommands
{
    public static string? Text(this NpgsqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
}
