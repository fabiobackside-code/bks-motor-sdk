using System;
using System.Collections.Generic;

namespace Bks.Engine.Domain.Core.Contracts;

/// <summary>Os contratos registrados, pelo nome. Nome repetido, inclusive BKS, falha ao criar o motor.</summary>
internal sealed class ContractRegistry
{
    private readonly Dictionary<string, BksTransactionContract> contracts = new(StringComparer.Ordinal);

    public ContractRegistry(IEnumerable<BksTransactionContract> registered)
    {
        var bks = new BksContract();
        contracts.Add(bks.Name, bks);
        foreach (var contract in registered)
        {
            if (!contracts.TryAdd(contract.Name, contract))
            {
                throw new InvalidOperationException($"O contrato {contract.Name} foi registrado mais de uma vez.");
            }
        }
    }

    public BksTransactionContract? Find(string name) => contracts.GetValueOrDefault(name);
}
