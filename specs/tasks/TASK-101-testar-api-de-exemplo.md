---
relacionada: [ADR-037, ADR-046, ADR-054, ADR-055]
---
# Task — TASK-101: Testar a API de exemplo

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-094 e TASK-100
**Status:** Concluída em 2026-12-02, na primeira tentativa do LOOP-4, com três decisões do autor nesta
sessão: o `Bks.Engine.Tests` referencia o projeto `Bks.Engine.Sample.Api`, sem pacote novo, e os testes
exercitam os tipos reais do exemplo; a guarda da faixa `622xx` isenta os arquivos `SampleApi*`, que
conferem os códigos do próprio exemplo; e o `CHECK` do `confirmed` fica só no médico,
`confirmed OR transaction_id IS NOT NULL`, porque no aluno o `transaction_id` já é `NOT NULL` e não há
linha a proibir. Criados `SampleApiRefusalTests` e `SampleApiShapeTests`; o `SptTemplateTests` ganhou a
conformidade das seis `spt` do exemplo e o `RAISE` das três consultas, 120, 220 e 320. O aluno sem nome
usa `"   "`, porque o `minLength` do `input_schema` recusa o texto vazio com `40005` antes da `spt`.
Build com `0 Aviso(s) · 0 Erro(s)`; testes com `total: 644 · falhou: 20 · ignorados: 0`, todos previstos:
- cenário 89: o `StudentExecutor` ainda recorre ao `DateTime.UtcNow`, e o `Program.cs` não registra
  provedor de data; as sete recusas sobre a base e o `62201` com o dublê de data já passam;
- cenário 90: o `ToString` do `PasswordInput`, um `record`, imprime a senha;
- cenário 91: a conta inexistente não passa pelo `crypt` contra um hash `bf` fixo;
- cenário 92: o `confirmed` tem `DEFAULT` nas duas tabelas, o `INSERT` sem ele passa, e o médico não tem
  `CHECK`;
- cenário 93: as seis `spt` sem a linha do template no handler; as três consultas recusam com `RETURN`;
  `TValidation` igual a `TOut` no aluno e no médico; o `KeyOf` repete a regra do cabeçalho opcional; os
  corpos do `.http` já passam no `input_schema`;
- cenário 70, parte do exemplo: já passa, nenhum executor cria erro com origem `Engine`.

---

## Contexto

A API de exemplo é o padrão que a 4c vai copiar para as três transações que faltam. Na parte de C#, a emenda corrige a origem da recusa da idade, a senha no `ToString`, a data de referência, o tipo de validação e o `KeyOf`. No `sql/`, corrige o tempo da conta inexistente, o `DEFAULT` de `confirmed`, a linha do template nas `spt`, o `RAISE` das consultas e a conformidade das cópias. Regras 106 a 114 da especificação de feature (FEAT).

## Instrução

- **Cenário 89:** as oito linhas, com o caso `62201` sem host e com o provedor de data dublê; os demais sobre a base com o `sql/` do exemplo.
- **Cenário 90:** o `ToString` de `PasswordInput`.
- **Cenário 91:** o corpo de `wallet.spt_password_validate` em `pg_proc`.
- **Cenário 92:** `information_schema.columns` e os dois `INSERT` recusados por tabela.
- **Cenário 93:** a conformidade do template em `[Theory]` sobre as seis `spt`; os corpos do `.http` contra o `input_schema`; o `TValidation` das duas que gravam; o `KeyOf`.
- **Cenário 70:** a parte do exemplo.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Sql/SampleApiSqlTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/SptTemplateTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/SampleApiRefusalTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Sql/SampleApiShapeTests.cs — criar

## Critério de aceite

Os testes novos falham pelo estado de hoje. As recusas que já se comportam como pedido podem já passar; o Status registra quais.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes: 70 (exemplo), 89, 90, 91, 92 e 93
- [x] Os testes que já existiam seguem verdes; os novos falham pelo motivo previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
