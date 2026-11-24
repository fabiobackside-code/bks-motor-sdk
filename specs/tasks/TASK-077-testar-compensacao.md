---
relacionada: [ADR-005, ADR-039, ADR-052, ADR-053, ADR-054]
---
# Task — TASK-077: Testar a compensação e o desfecho incerto

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — `CancelAsync` e a recusa da corrida
**Agente:** implementador
**Dependências:** TASK-076
**Status:** Concluída em 2026-11-24, na primeira tentativa do LOOP-4. Escritos `CompensationTests.cs`,
`UncertainOutcomeTests.cs` e `KeyRaceTests.cs`, e o `EndToEndTestKit.cs` ganhou os códigos da compensação,
os ganchos depois da `spt` e depois da leitura da chave, e o nome de aplicação da conexão. Build com
`0 Aviso(s) · 0 Erro(s)`; testes com `total: 444 · falhou: 13 · ignorados: 0`: os 2 do cenário 58 e 11
dos 12 novos. Os testes que já existiam seguem verdes. O que cada vermelho aponta para a TASK-078:
- cenários 29, 30, 31 e 62, e o 58: a base não chama o `Cancel`; nenhuma máscara `24` ou `8` depois do
  `Execute`;
- cenário 22: a saída fora do `output_schema` sai como sucesso; o `50107` não existe ainda;
- cenário 32: o cancelamento entre `Execute` e `Confirm` não propaga `OperationCanceledException`;
- cenário 56: o `50104` do `Confirm` sai sem `TransactionId`;
- `E7`: sai `50105` seguido do `60999`, sem o `50204` do `Cancel`;
- cenário 55 e `E4`: quem perde a corrida recebe `50105` "SQLSTATE 23505", e não `40008`.

A borda `E9` já passa: o reenvio depois do tempo esgotado no `Confirm` acha a chave em 1 e recusa com
`40008`. Uma divergência do TEST: no segundo caso do cenário 22, o `output_schema` declara `confirmed`
do tipo `string`, e não `receipt` obrigatório. A `spt_test_confirm_output` não traz `receipt` nem no
`Execute`, e o `required` faria o `Execute` violar primeiro; assim só o `Confirm` viola.

---

## Contexto

A base chama `CancelAsync` quando algo falha depois do `Execute` bem-sucedido, em toda transação,
consulta inclusive. O `Cancel` leva o bit 16 só no código com `writes_log`. Tempo esgotado no `Execute`
ou no `Confirm` não compensa; o cancelamento da chamada compensa antes de propagar. A corrida na mesma
chave recusa com `40008`. São as regras 20, 25, 26, 37 a 44 e 79 da FEAT (especificação de feature).

## Instrução

- **Cenário 22:** saída fora do `output_schema` no `Execute` e no `Confirm`, integração.
- **Cenários 29, 30 e 31:** compensação pela ação do `Execute`, pela recusa do `Confirm` e o `Cancel` que
  falha, integração. O executor do cenário 29 não tem `try` nem `catch`.
- **Cenário 32:** cancelamento entre `Execute` e `Confirm`, unitário, com o runner dublê.
- **Cenário 55:** a corrida, integração, com a porta da chave envolvida por um dublê que segura as duas
  sessões depois da consulta.
- **Cenário 56:** tempo esgotado no `Confirm`, integração.
- **Cenário 62:** compensação na leitura da nota, sem log e sem idempotência, integração, com a máscara
  `8`.
- **Bordas `E4`, `E7` e `E9`**, com o resultado da tabela de bordas. A `E4` repete a corrida cem vezes, sem
  sincronização forçada. A `E7` derruba a conexão por `pg_terminate_backend` entre o `Execute` e o
  `Confirm`.

O segundo bloco do cenário 58, escrito na TASK-071, também depende desta compensação.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/CompensationTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/UncertainOutcomeTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/KeyRaceTests.cs` — criar

## Critério de aceite

Os testes de compensação falham porque a base ainda não chama o `Cancel`. Os da corrida e do tempo
esgotado podem já passar: o Status desta task registra quais, e por quê.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes escritos como teste: 22, 29, 30, 31, 32,
      55, 56 e 62; bordas `E4`, `E7` e `E9`
- [x] Os testes que já existiam seguem verdes
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
