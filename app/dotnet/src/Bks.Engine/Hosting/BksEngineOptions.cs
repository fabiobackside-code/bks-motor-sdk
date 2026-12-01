using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Hosting;

/// <summary>Configuração estática do motor, entregue pronta ao <c>AddBksEngine</c>.</summary>
public sealed record BksEngineOptions
{
    /// <summary>Cria as options com os padrões; <see cref="TenantId"/> é obrigatório.</summary>
    public BksEngineOptions()
    {
    }

    /// <summary>Tenant das sessões; a identidade resolvida tem de ser deste tenant.</summary>
    public required string TenantId { get; init; }

    /// <summary>Banco do motor.</summary>
    public BksDatabase Database { get; init; } = BksDatabase.PostgreSql;

    /// <summary>Tempo máximo de uma execução.</summary>
    public TimeSpan ExecutionTimeout { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>Nome do segredo que guarda a string de conexão.</summary>
    public string ConnectionSecretName { get; init; } = "ConnectionString";

    /// <summary>Segredos do repositório em memória, a porta de segredo padrão.</summary>
    public IReadOnlyDictionary<string, string> Secrets { get; init; } = ReadOnlyDictionary<string, string>.Empty;

    /// <summary>Mensagem do erro reportável que acompanha toda falha.</summary>
    public string DefaultFailureMessage { get; init; } = "Transação não concluída";

    /// <summary>Código do erro reportável que acompanha toda falha, entre 60000 e 69999.</summary>
    public int DefaultFailureCode { get; init; } = BksErrorCodes.TransactionNotCompleted;
}
