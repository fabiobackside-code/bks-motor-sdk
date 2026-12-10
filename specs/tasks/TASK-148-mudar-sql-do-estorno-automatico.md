---
relacionada: [ADR-030, ADR-049, ADR-053]
---
# Task — TASK-148: Mudar o cancelamento, a chave, o template e as `spt` de exemplo e de teste

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — esquema SQL
**Agente:** implementador
**Dependências:** TASK-147
**Status:** Pendente

---

## Contexto

O SQL da TASK-147, nos próprios scripts: a pasta `migrations/` segue vazia no 1.0.0. Regras 21 a 28.

## Instrução

- `bks.spx_log_transaction` recebe `p_expected_status`, com padrão nulo; a etapa 1 do `Cancel` filtra `P` ou `C` sem marca conforme o valor, e lança `22023` fora de `Executed`, `Confirmed` e nulo. O script remove a assinatura antiga.
- A etapa 2 do `Cancel` mantém o `completed_at` da linha já confirmada e conclui a chave pelo pedido explícito.
- `bks.spx_idempotency` ganha o pedido explícito de reconclusão em erro, aceito só sobre a chave concluída com sucesso; a chave guarda os dois erros.
- O template e as `spt` de exemplo e de teste repassam `p_expected_status` à etapa 1 e têm os dois ramos no bloco `Cancel`; o comentário de contrato do template diz que quem escreve a `spt` implementa os dois.
- O adapter da leitura da chave devolve a coleção de erros gravada, mantendo a leitura de um erro só.
- O README do SQL descreve o parâmetro, a reconclusão explícita e os dois ramos.

## Arquivos a criar ou modificar

- app/sql/postgresql/procedures/210-spx_log_transaction.sql — modificar
- app/sql/postgresql/procedures/200-spx_idempotency.sql — modificar
- app/sql/postgresql/templates/spt_template.sql — modificar
- app/sql/postgresql/samples/910-spt_sample_note.sql — modificar
- app/sql/postgresql/samples/920-spt_sample_note_reversal.sql — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/sql/ — as `spt` do exemplo
- app/dotnet/tests/Bks.Engine.Tests/Sql/Scripts/bks_test.sql — modificar
- app/sql/postgresql/verify/verify.sql — modificar
- app/dotnet/src/Bks.Engine/Internal/Database/PostgreSql/PostgreSqlIdempotencyStore.cs e `Internal/Pipeline/KeyReplay.cs` — modificar
- app/sql/README.md — modificar

## Critério de aceite

Os testes da TASK-147 passam; a suíte inteira fica verde, e a instalação limpa roda.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 15, 28 e 10, na parte do SQL
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
