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
**Status:** Concluída em 2026-12-11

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 15, 28 e 10, na parte do SQL
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na terceira tentativa, sem mudança de código depois da primeira. Build sem cache com
`0 Aviso(s) · 0 Erro(s)`; duas rodadas seguidas da suíte com `DOCKER_HOST` no pipe do Docker Desktop em
`total: 933 · falhou: 0 · concluído com êxito: 933 · ignorados: 0`. Os 20 vermelhos da TASK-147 passaram já na
primeira tentativa; as duas primeiras rodadas tiveram um vermelho intermitente cada, em testes diferentes e fora
do que a TASK mudou: o teste de span do leitor de schema e a corrida de cem rodadas na mesma chave. As rodadas
estão em `sessions/2026-12-11-loop.md`.

- A etapa 1 do `Cancel` filtra pela linha `P` ou `C` sem marca conforme o `p_expected_status`, e a etapa 2 sobre a
  `C` guarda os erros em `info_cancel`, mantém o `completed_at` e pede à rotina da chave a conclusão explícita.
- A `bks.spx_idempotency` ganha `p_fail_completed`; a trilha leva o código e a mensagem do último item quando o
  erro é uma lista. Os dois scripts removem a assinatura anterior.
- O template e as `spt` seguem um padrão só no bloco `Cancel`: o ramo `Confirmed` desfaz o que o `Confirm`
  efetivou, o `Executed` não tem confirmação a desfazer, e depois dos dois a `spt` desfaz o que o `Execute` gravou.
  Assim nenhum corpo se repete. A nota, o aluno e o médico desmarcam a confirmação; o pagamento devolve o débito à
  reserva, que o desfazer da execução libera; os dois estornos não têm o que desfazer no `Confirm`.
- Desvio: a `bks.spx_reverse_transaction` também mudou, fora da lista de arquivos. O desfazer da marca recusava o
  estorno confirmado com `60604`, e o estorno automático de um estorno confirmado precisa desfazê-la. Agora ele
  aceita o confirmado que a etapa 1 do `Cancel` já marcou como desfeito, e segue recusando o resto.
- A leitura da chave devolve a lista de erros na ordem, e o erro único como antes; três testes de unidade novos em
  `KeyReplayTests`. O `PostgreSqlIdempotencyStore` não precisou mudar, porque já devolve o texto da coluna.
- O `verify.sql` confere os dois parâmetros novos, e o README do SQL descreve o parâmetro, a conclusão explícita e
  os dois ramos.

