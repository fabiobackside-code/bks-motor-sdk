using System;
using System.Collections.Generic;

namespace Bks.Engine.Internal.Contract;

/// <summary>Os códigos registrados na composição, consultados por código na execução.</summary>
internal sealed class TransactionRegistry
{
    private readonly Dictionary<string, ITransactionRegistration> _registrations = new(StringComparer.Ordinal);

    /// <summary>Acrescenta o registro; falso quando o código já existe.</summary>
    public bool TryAdd(ITransactionRegistration registration) => _registrations.TryAdd(registration.Code, registration);

    /// <summary>O motivo de recusar a ligação do estorno, ou nulo quando ela compõe: a si mesmo, a código não registrado ou a outro estorno.</summary>
    public string? LinkRefusal(string code, string? reverses)
    {
        if (reverses is null)
        {
            return null;
        }

        if (string.Equals(reverses, code, StringComparison.Ordinal))
        {
            return "não pode desfazer a si mesma";
        }

        return Find(reverses) switch
        {
            null => $"desfaz {reverses}, que não está registrada",
            { ReversesCode: not null } => $"desfaz {reverses}, que já é código de estorno",
            _ => null,
        };
    }

    /// <summary>O registro do código, ou nulo sem registro.</summary>
    public ITransactionRegistration? Find(string code) => _registrations.GetValueOrDefault(code);
}
