---
relacionada: [ADR-049, ADR-050, ADR-051, ADR-052]
---
# Índice — TASKs do esquema SQL

**Feature:** `specs/features/FEAT-esquema-sql.md`
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**TASKs:** 043 a 058

---

Cada TASK (unidade de trabalho) do esquema anda em par: a de teste escreve o cenário em vermelho, e a de implementação o faz passar. A última consolida a documentação.

## Ordem e dependência

| Tarefa | Título | Tipo | Depende de |
|---|---|---|---|
| TASK-043 | Fixar os pacotes do esquema SQL | Configuração | nenhuma |
| TASK-044 | Testar as tabelas do esquema | Teste | TASK-043 |
| TASK-045 | Implementar as tabelas do esquema | Implementação | TASK-044 |
| TASK-046 | Testar as rotinas da chave de idempotência | Teste | TASK-045 |
| TASK-047 | Implementar as rotinas da chave de idempotência | Implementação | TASK-046 |
| TASK-048 | Testar o registro e a recuperação da transação | Teste | TASK-047 |
| TASK-049 | Implementar o registro e a recuperação da transação | Implementação | TASK-048 |
| TASK-050 | Testar a marca e o desfazer do estorno | Teste | TASK-049 |
| TASK-051 | Implementar a marca e o desfazer do estorno | Implementação | TASK-050 |
| TASK-052 | Testar o template da spt | Teste | TASK-043; paralelizável com 044 a 051 |
| TASK-053 | Escrever o template da spt | Implementação | TASK-052 |
| TASK-054 | Testar a instalação e a verificação do esquema | Teste | TASK-051 e TASK-053 |
| TASK-055 | Implementar a versão e a verificação do esquema | Implementação | TASK-054 |
| TASK-056 | Testar a spt de demonstração | Teste | TASK-051 e TASK-053; paralelizável com 054 e 055 |
| TASK-057 | Implementar a spt de demonstração | Implementação | TASK-056 |
| TASK-058 | Documentar o esquema SQL | Documentação | TASK-055 e TASK-057 |

## Cobertura dos cenários

Cada cenário do `TEST` é escrito numa tarefa de teste só e passa na tarefa que a segue. O cenário 20 é de documentação e não tem teste automatizado: fica na TASK-058, conferido pelo `writing_guard`.

| Cenário | Critérios de aceite | Escrito em | Passa em |
|---|---|---|---|
| 1 — Build, pacote e suíte | `CA-01`, `CA-02` | TASK-044 | TASK-045; a suíte inteira na TASK-058 |
| 2 — Instalação numa base nova | `CA-03`, `CA-22` | TASK-054 | TASK-055 |
| 3 — Instalação repetida | `CA-04` | TASK-054 | TASK-055 |
| 4 — Verificação | `CA-05` | TASK-054 | TASK-055 |
| 5 — Comentários | `CA-06` | TASK-054 | TASK-055 |
| 6 — Restrições das tabelas | `CA-07`, `CA-09`, `CA-10` | TASK-044 | TASK-045 |
| 7 — Um estorno ativo por original | `CA-08` | TASK-044 | TASK-045 |
| 8 — Consulta da chave | `CA-11` | TASK-046 | TASK-047 |
| 9 — Estado e trilha da chave | `CA-12` | TASK-046 | TASK-047 |
| 10 — Registro do Execute | `CA-13` | TASK-048 | TASK-049 |
| 11 — Registro do Confirm | `CA-14` | TASK-048 | TASK-049 |
| 12 — Registro do Cancel | `CA-15` | TASK-048 | TASK-049 |
| 13 — Recuperação | `CA-16` | TASK-048 | TASK-049 |
| 14 — Recusas do estorno | `CA-17` | TASK-050 | TASK-051 |
| 15 — Parâmetro fora do domínio | `CA-18` | TASK-048 | TASK-049 |
| 16 — A spt de demonstração, ponta a ponta | `CA-19` | TASK-056 | TASK-057 |
| 17 — Validate sozinho | `CA-20` | TASK-056 | TASK-057 |
| 18 — Estorno de demonstração | `CA-21` | TASK-056 | TASK-057 |
| 19 — O template | `CA-22` | TASK-052 | TASK-053 |
| 20 — Documentação | `CA-23`, `CA-24` | TASK-058 | TASK-058 |
| 21 — O registro segue o tipo do executor | `CA-25` | TASK-056 | TASK-057 |

## Cobertura das bordas

| Borda | Situação | Escrita em | Passa em |
|---|---|---|---|
| `E1` | Canal ausente | TASK-048 | TASK-049 |
| `E2` | `Validate` com `Execute` | TASK-056 | TASK-057 |
| `E3` | Action sem bloco: `0` e o bit `16` sozinho | TASK-056 | TASK-057 |
| `E4` | `Confirm` de transação já cancelada | TASK-048 | TASK-049 |
| `E5` | `Cancel` de transação já marcada | TASK-048 | TASK-049 |
| `E6` | Estorno automático | TASK-048 | TASK-049 |
| `E7` | Desfazer de outro estorno, silencioso | TASK-050 | TASK-051 |
| `E8` | Dois tenants, mesma chave | TASK-046 | TASK-047 |
| `E9` | `timeout_seconds = 0` | TASK-044 | TASK-045 |
| `E10` | Payload grande | TASK-048 | TASK-049 |
| `E11` | Data de referência ausente | TASK-048 | TASK-049 |
| `E12` | Sem Docker | TASK-044 | TASK-045, conferido à mão com o Docker parado |
| `E13` | `Validate` sozinho na `spt` que persiste | TASK-056 | TASK-057 |
| `E14` | `Confirm` e `Cancel` sem o bit | TASK-056 | TASK-057 |

## Decisões do autor de 2026-11-17

| Onde | O que ficou decidido |
|---|---|
| TASK-043 | `Npgsql` 10.0.3 como referência direta no `Bks.Engine.Tests`, com linha própria no `PACOTES.md` |
| TASK-044 | imagem do contêiner `postgres:18-alpine`, tag fixa |
| TASK-045 | `bks.transaction_id_seq` nasce em `030-business_log.sql` |
| TASK-048, TASK-049 | o `raw_data` do `Confirm` recebe o `p_output`; `p_action` com a máscara inteira e exatamente um bit de transição; `source` do `60999` é `bks.spx_log_transaction` |
| TASK-050, TASK-051 | desfazer por outro estorno é silencioso, com `p_rows = 0`; `source` das recusas é `bks.spx_reverse_transaction` |
| TASK-053 | o bloco com `EXCEPTION` cobre a etapa 1, o negócio e a etapa 2; o template declara `spt_template` |
| TASK-054 | a instalação não cria rotina `spt_template` em nenhum schema |
| TASK-056, TASK-057 | falha do `Execute` por `p_payload` sem `text`; `E3` com a action `0` e o bit `16` sozinho; campos `original_transaction_id` e `transaction_id` |

A especificação de feature do esquema traz essas decisões desde 2026-11-17, nas regras 1, 13, 14, 16, 18, 20, 22, 23 e 25.

Nota de decisão: as decisões desta tabela que mudam o contrato das rotinas e da `spt` estão registradas na decisão de 2026-11-17 que fecha esse contrato.
