# Backlog de correção — bks-sql (Scripts SQL), 2026-12-14

Parecer: `outputs/maintainability/bks-sql_sql_2026-12-14.html` (77,0, Bom). Versão `8e8931a`, árvore
`app/sql` `b61e68e`. Um bloco por achado aberto; a prioridade sai da severidade do parecer.

```fix-1
resumo: spx_idempotency troca de modo por três parâmetros boolean
severidade: P2
eixo: A2
arquivos: app/sql/postgresql/procedures/200-spx_idempotency.sql, app/sql/postgresql/procedures/210-spx_log_transaction.sql, app/sql/README.md
local: app/sql/postgresql/procedures/200-spx_idempotency.sql:22
descricao: |
  p_attempt_only, p_close_unlogged e p_fail_completed escolhem entre quatro modos numa rotina de 91 linhas
  e 17 decisões; as combinações proibidas só são recusadas em execução. Quem muda um modo lê os quatro.
correcao: |
  Um procedimento por modo, com nome de regra (spx_idempotency_attempt, spx_idempotency_close_unlogged,
  spx_idempotency_fail_completed), e a gravação da trilha numa rotina comum. Ajustar a chamada em
  spx_log_transaction e o README. Antes da tag, nenhuma assinatura publicada muda.
verificacao: sql-metrics.py mostra cada rotina da chave com corpo até 30 linhas; IdempotencyRoutineTests verde.
```

```fix-2
resumo: spx_log_transaction com 99 linhas e mescla do output repetida
severidade: P2
eixo: A2
arquivos: app/sql/postgresql/procedures/210-spx_log_transaction.sql
local: app/sql/postgresql/procedures/210-spx_log_transaction.sql:127
descricao: |
  A etapa 2 do Cancel decide duas vezes por l.status = 'C' dentro do SET, e a mescla
  coalesce(info_x, '{}') || jsonb_build_object('output', p_output) aparece em :77, :96 e :127.
correcao: |
  Extrair a mescla numa função IMMUTABLE e separar a etapa 2 do Cancel sobre a confirmada num ramo
  próprio, com o UPDATE sem CASE.
verificacao: sql-metrics.py mostra corpo até 60 linhas; LogRoutineTests e RoutineShapeTests verdes.
```

```fix-3
resumo: verify.sql confere rotina só pelo nome e parâmetros pontuais
severidade: P2
eixo: A9
arquivos: app/sql/postgresql/verify/verify.sql, app/dotnet/tests/Bks.Engine.Tests/Sql/VerifyTests.cs
local: app/sql/postgresql/verify/verify.sql:29
descricao: |
  Uma sobrecarga antiga passa sem aviso. As conferências de :39-55 cobrem só o que mudou no
  desenvolvimento, e por isso toda mudança de assinatura edita o verify.sql.
correcao: |
  Lista de assinaturas completas conferidas por to_regprocedure, e uma rotina por nome em bks.
  Tirar as conferências pontuais de coluna e parâmetro.
verificacao: VerifyTests com dois casos novos, sobrecarga antiga e coluna ausente, ambos lançando exceção que nomeia o objeto.
```

```fix-4
resumo: Formato da migração divergente e caminho da base nova incompleto
severidade: P2
eixo: A9
arquivos: app/sql/README.md
local: app/sql/README.md:85
descricao: |
  O README numera a migração pelo número seguinte; o ADR-045 §3, pela versão. A instalação nova
  (:24-26) não diz se migrations/ roda depois, nem que spx_grant_runtime roda de novo.
correcao: Um parágrafo com um formato só de nome e a ordem da base nova, migrations/ e o grant.
verificacao: README e ADR-045 dizem o mesmo formato; a seção Instalação cita migrations/ e o grant.
```

```fix-5
resumo: Ordem da instalação só em prosa e no kit de teste
severidade: P3
eixo: A9
arquivos: app/sql/README.md, app/dotnet/tests/Bks.Engine.Tests/Sql/SqlTestKit.cs
local: app/dotnet/tests/Bks.Engine.Tests/Sql/SqlTestKit.cs:15
correcao: Um postgresql/install.sql com \ir de cada script na ordem, citado no README e lido pelo SqlTestKit.
verificacao: InstallationTests verde aplicando a instalação pelo install.sql.
```

```fix-6
resumo: Sem rollback nem o motivo de não haver
severidade: P3
eixo: A9
arquivos: app/sql/README.md
local: app/sql/README.md:83
correcao: Registrar que o caminho é só para frente; a correção é migração nova e a volta é restaurar o backup.
verificacao: A seção Versão e migrações diz como voltar.
```

```fix-7
resumo: DROP de assinaturas nunca publicadas
severidade: P3
eixo: A9
arquivos: app/sql/postgresql/procedures/200-spx_idempotency.sql, app/sql/postgresql/procedures/210-spx_log_transaction.sql, app/sql/postgresql/procedures/220-spx_recover_transaction.sql, app/sql/README.md
local: app/sql/postgresql/procedures/200-spx_idempotency.sql:3
descricao: |
  Oito DROP apagam assinaturas do desenvolvimento, e o README os documenta (:187-189).
  Não há versão anterior a manter.
correcao: Tirar os oito DROP, o comentário que os anuncia e o parágrafo do README antes da tag 1.0.0.
verificacao: Busca por DROP PROCEDURE em procedures/ volta vazia; Install_RunTwice_FailsNothing_AndKeepsOneVersionRow verde.
```

```fix-8
resumo: Erro de recusa montado à mão cinco vezes no estorno
severidade: P3
eixo: A11
arquivos: app/sql/postgresql/procedures/230-spx_reverse_transaction.sql, app/dotnet/ARCHITECTURE.md
local: app/sql/postgresql/procedures/230-spx_reverse_transaction.sql:53
correcao: Uma bks.fcn_error IMMUTABLE usada pelas spx, ou a decisão de não extrair no ARCHITECTURE.md §10.
verificacao: Ou a busca por jsonb_build_object('type' nas spx volta só a função, ou o ARCHITECTURE.md §10 traz o porquê.
```

```fix-9
resumo: README com lista de mudanças do desenvolvimento
severidade: P2
eixo: A10
arquivos: app/sql/README.md
local: app/sql/README.md:162
descricao: |
  A seção "O que o esquema da versão 1.0.0 traz para a transação" tem 17 linhas de mudança, 13 com
  "nada muda" ou "nenhum efeito", que repetem as seções do próprio README. Mais "como antes" em :76.
correcao: Tirar a tabela e a frase; levar à seção do assunto o que só a tabela diz.
verificacao: Busca por "nada muda", "nenhum efeito" e "como antes" no README volta vazia.
```

```fix-10
resumo: Modelo de papéis do banco sem ADR
severidade: P3
eixo: A10
arquivos: app/dotnet/ARCHITECTURE.md
local: app/sql/postgresql/procedures/240-spx_grant_runtime.sql:17
descricao: |
  Toda rotina do motor vira SECURITY DEFINER com search_path fixo. É caro de reverter, e o porquê
  vive só no README.
correcao: Um ADR com as alternativas e um parágrafo no ARCHITECTURE.md §10.
verificacao: decisions/ tem o ADR do modelo de papéis, e o ARCHITECTURE.md §10 cita SECURITY DEFINER.
```

```fix-11
resumo: spt de leitura de exemplo fora do template na etapa 1
severidade: P3
eixo: A11
arquivos: app/sql/postgresql/samples/930-spt_sample_note_read.sql, app/sql/postgresql/samples/920-spt_sample_note_reversal.sql, app/dotnet/tests/Bks.Engine.Tests/Sql/SptTemplateTests.cs
local: app/sql/postgresql/samples/930-spt_sample_note_read.sql:65
descricao: |
  A etapa 1 não repassa p_expected_status e sai com p_status 0 quando v_rows = 0, sem a recusa
  60701/60708. Em 920:111-112, o recuo do ramo Confirmed está quebrado.
correcao: Copiar a etapa 1 do template na 930, incluí-la na guarda Decided e corrigir o recuo da 920.
verificacao: SptTemplateTests.Spt_PassesTheExpectedStatus_ToStageOne_AndBranchesTheCancelOnIt verde com a 930.
```
