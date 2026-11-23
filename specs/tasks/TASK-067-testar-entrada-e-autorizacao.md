---
relacionada: [ADR-017, ADR-023, ADR-053, ADR-054]
---
# Task — TASK-067: Testar a entrada de ExecuteAsync, a autorização e a chave

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Authorize, Resolve e Hydrate
**Agente:** implementador
**Dependências:** TASK-065 e TASK-066
**Status:** Concluída em 2026-11-23, em vermelho pelo motivo certo, na primeira tentativa do LOOP-4. Sem os
arquivos novos, `total: 336 · falhou: 1`: só a guarda de superfície, pelo `ExecuteAsync`. Com eles, o build
para em dois erros: `CS1061`, sem `IBksSession.ExecuteAsync`, e `CS1729`, sem as três colunas em
`CatalogEntry`. Para a TASK-068: o kit cria a linha com `WritesLog`, `UsesIdempotency` e `RuleInSpt`, nessa
ordem, depois do tempo limite; o motivo da recusa é a `Message` do erro que o autorizador devolve, e a
borda `E18` exige que o atributo do span não traga o `UserId` da sessão

---

## Contexto

`IBksSession.ExecuteAsync<TIn, TOut>(code, input, idempotencyKey, ct)` chama o autorizador antes de ler
o catálogo. A chave é opcional e só é conferida depois do catálogo, no código com `uses_idempotency`. O
contexto é montado depois disso. A ordem é a da regra 23 da FEAT (especificação de feature): registro,
uso concorrente, autorização, catálogo, chave, contexto.

Os códigos desta fase são `40002`, `40003`, `40007`, `70002` e `50002`, com o par reportável da regra 66.
Os testes são unitários, com as portas internas dubladas no contêiner do teste. O catálogo dublado devolve
a linha com as três colunas que o teste declara.

## Instrução

- Acrescentar `ExecuteAsync` de `IBksSession` à lista aprovada. É o vermelho da guarda de superfície.
- **Cenário 11:** autorizador que recusa por dois motivos diferentes; o mesmo `70002` e o `Business`
  padrão, nessa ordem; catálogo, chave e runner não chamados; o motivo como atributo do span
  `bks.transaction.execute`.
- **Cenário 12:** o autorizador recebe a identidade com `Subject` `u-1` e `Channel` `wallet`, o código
  `SAMPLE.NOTE` e a máscara 7.
- **Cenário 14:** chave nula e vazia na nota, com `uses_idempotency`; `40007` depois de o autorizador e o
  catálogo serem chamados; a fábrica do envelope, a porta da chave e o runner não chamados.
- **Bordas `E10`, `E11`, `E13`, `E14` e `E18`**, cada uma com o resultado da tabela de bordas da
  especificação de teste.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PipelineTestKit.cs` — criar: os dublês das portas
  internas, a linha do catálogo com as três colunas e a nota registrada
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/EntryAndAuthorizationTests.cs` — criar

## Critério de aceite

Os testes novos não compilam por falta de `ExecuteAsync`, ou falham por ele não existir; a guarda de
superfície aprovada falha nomeando o membro.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes escritos como teste, em vermelho: 11, 12 e
      14; bordas `E10`, `E11`, `E13`, `E14` e `E18`
- [x] A pasta de teste `Internal/Pipeline/` tem par em `src/`, ou o par nasce na TASK-068
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
