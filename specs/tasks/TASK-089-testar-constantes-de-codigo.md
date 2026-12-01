---
relacionada: [ADR-009, ADR-059]
---
# Task — TASK-089: Testar as constantes de código e as fábricas

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — `BksErrorCodes`
**Agente:** implementador
**Dependências:** TASK-088
**Status:** Concluída em 2026-12-01, na primeira tentativa do LOOP-4. Escritos `BksErrorCodesTests`,
`ErrorCodeLiteralDetector` com `ErrorCodeLiteralTests` e `PostgreSqlConnectionTests`; o inventário de guardas
passou a 11 detectores. Os testes leem `BksErrorCodes` e `PostgreSqlConnection.Of` por reflexão, e a suíte
compila sem a casca do tipo. Build com `0 Aviso(s) · 0 Erro(s)`; testes com
`total: 545 · falhou: 75 · ignorados: 0`, todos os 75 novos:
- 72 de `BksErrorCodesTests`: o tipo não existe;
- 2 de `PostgreSqlConnectionTests`: o `Of` não existe, e três arquivos fazem o cast direto;
- 1 de `ErrorCodeLiteralTests`, o `NoViolation`: as fábricas e o `ActionGateway` têm literais.

O detector ignora os limites de faixa, como o `60000` e o `69999` da validação de `DefaultFailureCode`:
são faixa, não código. Os outros testes do detector já passam.

---

## Contexto

Os códigos do motor viram constantes públicas de `BksErrorCodes`, em `Bks.Engine.Sessions.Results`, um nome por código, do C# e do SQL do motor. Todo código nasce numa fábrica interna, e a conexão PostgreSQL ganha um `Of` com guarda de tipo. Regras 90 a 92 da especificação de feature (FEAT).

## Instrução

- **Cenário 74:** reflexão sobre `BksErrorCodes`: `public static`, no namespace certo, exatamente as 35 constantes da tabela da regra 90.
- **Cenário 75:** um caso por método de fábrica interna (`TransactionErrors`, `SessionErrors`, `ContractErrors`, `PostgreSqlErrors` e as novas que a TASK-090 criar), conferindo o código contra a constante; e os códigos do SQL do motor contra o que a rotina grava. O `50203` entra como constante; quem o produz é a TASK-092. O padrão de `DefaultFailureCode`.
- **Cenário 76:** um detector de literal de código em `Architecture/`, com os três testes de `NF18`, e o registro no `GuardInventoryTests` se a guarda entrar no inventário.
- **Cenário 77:** `PostgreSqlConnection.Of` com conexão de outro tipo, e a inspeção de que não sobra cast direto.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Sessions/Results/BksErrorCodesTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Architecture/ErrorCodeLiteralDetector.cs e ErrorCodeLiteralTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Database/PostgreSql/PostgreSqlConnectionTests.cs — criar

## Critério de aceite

Os testes novos falham porque `BksErrorCodes` e `PostgreSqlConnection.Of` não existem. Se a falta do tipo impedir a compilação, a task cria só a casca vazia do tipo, sem constantes, e registra isso no Status.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes: 74, 75, 76 e 77
- [x] Os testes que já existiam seguem verdes; os novos falham pelo motivo previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
