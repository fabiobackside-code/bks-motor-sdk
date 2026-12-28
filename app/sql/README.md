# Scripts SQL do Bks.Engine 2.0

O esquema `bks` do motor, para PostgreSQL 16 ou mais novo. A instalação é repetível: rodar de novo não
apaga dado.

## Instalar

Rode os arquivos de `postgresql/` em ordem de nome, com um usuário que possa criar esquema:

| Arquivo | O que cria |
|---|---|
| `010-tables.sql` | o catálogo, o log com a chave e o gatilho que recusa commit com a transação em andamento |
| `100-fcnLayout.sql` | o atalho que transforma `conta text(20), valor decimal` em JSON Schema |
| `200-spxCatalog.sql` | o registro e a ativação de versões do catálogo |
| `210-spxTransaction.sql` | o registro e a conclusão da transação no log, e a decisão sobre a preparada |

## Registrar uma transação

```sql
CALL bks.spxCatalogRegister('WALLET.DEPOSIT', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'),
    bks.fcnLayout('balance decimal'));
```

A versão 1 já entra ativa. Da 2 em diante, a nova só atende depois de `CALL bks.spxCatalogActivate(código, versão)`.

A linha de estorno leva o código que ela estorna (`pReverses => 'WALLET.DEPOSIT'`). O log chama de
`authorizationCode` o número sequencial que dá a cada transação gravada, e guarda o contexto dela em `context`.
