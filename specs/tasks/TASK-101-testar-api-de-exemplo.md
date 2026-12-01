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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes: 70 (exemplo), 89, 90, 91, 92 e 93
- [ ] Os testes que já existiam seguem verdes; os novos falham pelo motivo previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
