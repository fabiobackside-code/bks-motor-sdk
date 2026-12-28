using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Transactions;
using Npgsql;
using NpgsqlTypes;

namespace Bks.Engine.Adapters.Outbound.Database.PostgreSql;

internal static partial class PostgreSqlCommands
{
    public static NpgsqlBatchCommand With(this NpgsqlBatchCommand command, NpgsqlDbType type, object? value)
    {
        command.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = type, Value = value ?? DBNull.Value });
        return command;
    }

    /// <summary>A chamada por nome. O nome da procedure tem o formato garantido pelo catálogo; o do parâmetro é conferido aqui.</summary>
    public static NpgsqlBatchCommand ToCommand(ProcedureCall call)
    {
        var parameters = call.Contract.Write(call.Request);
        var command = new NpgsqlBatchCommand(
            $"CALL {call.ProcedureName}({string.Join(", ", parameters.Select(static (parameter, index) => $"{Checked(parameter.Name)} => ${index + 1}"))})");
        foreach (var parameter in parameters)
        {
            command.With(ToDbType(parameter.Type), parameter.Value);
        }

        return command;
    }

    /// <summary>A procedure sem parâmetro de saída não devolve linha; o contrato recebe a lista vazia.</summary>
    public static async Task<BksProcedureReply> ReadReplyAsync(this NpgsqlDataReader reader, ProcedureCall call, CancellationToken ct)
    {
        var outputs = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        if (reader.FieldCount > 0 && await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            for (var index = 0; index < reader.FieldCount; index++)
            {
                outputs[reader.GetName(index)] = reader.IsDBNull(index) ? null : reader.GetValue(index);
            }
        }

        return call.Contract.Read(outputs);
    }

    public static string? Text(this NpgsqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static string Checked(string name) => ParameterName().IsMatch(name)
        ? name
        : throw new InvalidOperationException($"O nome de parâmetro {name} não é válido.");

    private static NpgsqlDbType ToDbType(BksParameterType type) => type switch
    {
        BksParameterType.Text => NpgsqlDbType.Text,
        BksParameterType.SmallInt => NpgsqlDbType.Smallint,
        BksParameterType.Integer => NpgsqlDbType.Integer,
        BksParameterType.BigInt => NpgsqlDbType.Bigint,
        BksParameterType.Decimal => NpgsqlDbType.Numeric,
        BksParameterType.Boolean => NpgsqlDbType.Boolean,
        BksParameterType.Date => NpgsqlDbType.Date,
        BksParameterType.Timestamp => NpgsqlDbType.Timestamp,
        BksParameterType.TimestampWithZone => NpgsqlDbType.TimestampTz,
        BksParameterType.Uuid => NpgsqlDbType.Uuid,
        BksParameterType.Json => NpgsqlDbType.Jsonb,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de parâmetro desconhecido."),
    };

    [GeneratedRegex(@"\A[A-Za-z_][A-Za-z0-9_]*\z")]
    private static partial Regex ParameterName();
}
