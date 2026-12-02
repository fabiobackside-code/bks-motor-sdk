---
relacionada: [ADR-054, ADR-055, ADR-056, ADR-057, ADR-058, ADR-059, ADR-060]
---
# Índice — TASKs da emenda da 4a, correções antes da 4b

**Feature:** `specs/features/FEAT-transacao-executor.md`, § Emenda de 2026-12-01, regras 85 a 120
**Test Spec:** `specs/tests/TEST-transacao-executor.md`, cenários 67 a 96 e bordas `E21` a `E27`
**Backlog:** `outputs/maintainability/backlog-1.0.0.md`, coluna "antes da 4b"
**TASKs:** 088 a 105
**Status:** concluído em 2026-12-02; aprovado em 2026-12-01

<!-- bks-escrita: ignorar -->

**Siglas.**
- **Ações do backlog:** C1 a C17 são do componente, A1 a A15 da API de exemplo e S1 a S8 do SQL.
- **M11:** achado do parecer do componente de 2026-12-01 sobre os testes que faltam.
- **F5 (marco de fechamento do release):** a refatoração final e a especificação de publicação e documentação.


<!-- /bks-escrita -->

---

A emenda corrige o que a 4a entregou diferente das decisões fechadas e aplica as ações do backlog que a 4b,
a 4c e a 4d vão encontrar. Cada TASK (unidade de trabalho) anda em par: a de teste escreve o cenário em
vermelho, e a de implementação o faz passar. A ordem põe primeiro o que as outras usam. Os códigos de
teste saem da faixa do exemplo antes de qualquer teste novo, e as constantes de código vêm antes das
correções que criam o `50203`. A forma interna vem depois do comportamento, para refatorar sob a suíte
já verde.

Fora da emenda, pelo backlog: a extração da `[20]` do `CompleteExecution` (C11) e a `IInFlightMark`
(C13), na 4b; o `CHANGELOG.md`, os nomes de teste antigos, o `ARCHITECTURE.md` do exemplo e o deploy do
SQL, no marco de fechamento do release.

## Ordem e dependência

<!-- bks-escrita: ignorar -->

| Tarefa | Título | Tipo | Backlog | Regras | Depende de |
|---|---|---|---|---|---|
| TASK-088 | Mover os códigos de teste para `629xx` | Setup | A10 | 115 | nenhuma |
| TASK-089 | Testar as constantes de código e as fábricas | Teste | C8, C9 | 90 a 92 | TASK-088 |
| TASK-090 | Criar o `BksErrorCodes` e levar os códigos às fábricas | Implementação | C8, C9 | 90 a 92 | TASK-089 |
| TASK-091 | Testar a compensação da exceção e o `50203` | Teste | C1 | 85, 86 | TASK-090 |
| TASK-092 | Compensar a exceção e causar o cancelamento com `50203` | Implementação | C1 | 85, 86 | TASK-091 |
| TASK-093 | Testar a origem `Application`, a fonte da `spt` e o `From<T>` | Teste | C1, A1 | 87 a 89 | TASK-090 |
| TASK-094 | Implementar a origem, a fonte da `spt` e o `From<T>` | Implementação | C1, A1 | 87 a 89, 105 na superfície | TASK-093 e TASK-092 |
| TASK-095 | Testar o recurso assíncrono | Teste | C3, C4 | 93 a 95 | TASK-094 |
| TASK-096 | Tornar a leitura do schema assíncrona e pôr `ConfigureAwait(false)` | Implementação | C3, C4 | 93 a 95 | TASK-095 |
| TASK-097 | Testar a forma interna | Teste | C1 (M11), C2, C5, C6, C12 | 96 a 100 | TASK-096 |
| TASK-098 | Refatorar a forma interna | Implementação | C1 (M11), C2, C5, C6, C12 | 96 a 100 | TASK-097 |
| TASK-099 | Testar o SQL do motor | Teste | S1 a S5 | 116 a 120 | TASK-088 |
| TASK-100 | Corrigir o SQL do motor | Implementação | S1 a S5 | 116 a 120 | TASK-099 |
| TASK-101 | Testar a API de exemplo | Teste | A2 a A9 | 106 a 114 | TASK-094 e TASK-100 |
| TASK-102 | Corrigir a API de exemplo | Implementação | A1 a A9 | 106 a 114 | TASK-101 |
| TASK-103 | Traduzir os comentários da suíte | Implementação | C7 | 101 | TASK-098 e TASK-102 |
| TASK-104 | Documentar a emenda | Documentação | C10, S6 | 102 a 105 | TASK-103 |
| TASK-105 | Validar a emenda de ponta a ponta | Validação | — | todas | TASK-104 |

<!-- /bks-escrita -->

As TASKs 099 e 100, do SQL do motor, podem correr em paralelo com 089 a 098. Nenhuma TASK adiciona pacote
NuGet.

**Regressão antes da mudança.** Na TASK-100, a reorganização da `spx_log_transaction` e a tirada da
subconsulta da `spx_idempotency` só começam com o `LogRoutineTests` e o `IdempotencyRoutineTests` verdes,
e terminam com os dois verdes sem mudança de asserção. Na TASK-098, a refatoração começa com a suíte
inteira verde e termina com ela verde.

## Cobertura dos cenários

| Cenário | Critérios de aceite | Escrito em | Passa em |
|---|---|---|---|
| 67 — Exceção depois do `Execute` compensa | `CA-83`, `CA-84` | TASK-091 | TASK-092 |
| 68 — Exceção depois do `Confirm` commitado não compensa | `CA-84` | TASK-091 | TASK-092; pode já passar |
| 69 — Cancelamento da chamada com `50203` | `CA-85` | TASK-091 | TASK-092 |
| 70 — Origem `Application` | `CA-86` | TASK-093 | TASK-094; o exemplo, na TASK-102 |
| 71 — Fonte declarada pela `spt` | `CA-87` | TASK-093 | TASK-094 |
| 72 — Construtor público de `BksError` intacto | `CA-87` | TASK-093 | já passa; guarda contra regressão |
| 73 — `From<T>` | `CA-88` | TASK-093 | TASK-094 |
| 74 — `BksErrorCodes` | `CA-89` | TASK-089 | TASK-090 |
| 75 — Constante e código produzido | `CA-90` | TASK-089 | TASK-090; o `50203`, na TASK-092 |
| 76 — Sem número solto de código | `CA-91` | TASK-089 | TASK-090 |
| 77 — `PostgreSqlConnection.Of` | `CA-92` | TASK-089 | TASK-090 |
| 78 — Schema lido sem bloqueio | `CA-93` | TASK-095 | TASK-096 |
| 79 — Guarda de `ConfigureAwait(false)` | `CA-94` | TASK-095 | TASK-096 |
| 80 — Sem variância no registro | `CA-95` | TASK-095 | TASK-096 |
| 81 — Máscara e tradução pela linha do catálogo | `CA-96` | TASK-097 | TASK-098 |
| 82 — Compensação sem função de ordem superior | `CA-97` | TASK-097 | TASK-098 |
| 83 — Métodos com nome de verbo | `CA-98` | TASK-097 | TASK-098 |
| 84 — Uma instância de `JsonSerializerOptions` | `CA-99` | TASK-097 | TASK-098 |
| 85 — Teto de 30 linhas na árvore | `CA-100` | TASK-097 | TASK-098; pode já passar |
| 86 — Comentários da suíte em português | `CA-101` | TASK-103 | TASK-103 |
| 87 — Documentação do motor e do SQL | `CA-102` a `CA-104` | TASK-104 | TASK-104 |
| 88 — Superfície e vocabulário depois da emenda | `CA-105` | TASK-093 | TASK-094; as notas dos ADR, na TASK-104 |
| 89 — Recusas da API de exemplo | `CA-106`, `CA-110` | TASK-101 | TASK-102 |
| 90 — Senha fora do `ToString` | `CA-107` | TASK-101 | TASK-102 |
| 91 — `crypt` nos dois caminhos | `CA-108` | TASK-101 | TASK-102 |
| 92 — `confirmed` sem padrão | `CA-109` | TASK-101 | TASK-102 |
| 93 — `spt` e chamadas do exemplo conformes | `CA-111` a `CA-114` | TASK-101 | TASK-102 |
| 94 — Códigos de teste fora da faixa do exemplo | `CA-115` | TASK-088 | TASK-088 |
| 95 — SQL do motor | `CA-116`, `CA-117` | TASK-099 | TASK-100 |
| 96 — `50500` com a rotina e guarda de comentário no SQL | `CA-118` | TASK-099 | TASK-100 |

O cenário 74 lista as 35 constantes, `50203` inclusive: a TASK-090 cria a constante, e a TASK-092 é a
primeira a produzir o código.

## Cobertura das bordas

| Borda | Situação | Escrita em | Passa em |
|---|---|---|---|
| `E21` | Exceção depois do `Execute` na consulta | TASK-091 | TASK-092 |
| `E22` | `Cancel` que falha depois da exceção | TASK-091 | TASK-092 |
| `E23` | Cancelamento sem idempotência | TASK-091 | TASK-092 |
| `E24` | `source` só com espaços | TASK-093 | TASK-094 |
| `E25` | `From<T>` com tipo de valor | TASK-093 | TASK-094 |
| `E26` | Código do consumidor igual ao do motor | TASK-093 | TASK-094; pode já passar |
| `E27` | Schema lido uma vez em paralelo | TASK-095 | TASK-096 |

## O que muda fora do motor

- **`bks_test`**: os códigos de `622xx` para `629xx` (TASK-088); a `spt_test_source` e o gancho do kit que
  cancela o token depois do `Execute` (TASK-091 e TASK-093).
- **SQL do motor**: as `spt` 920 e 930, o `50500` do template com `routine`, as constantes e a
  reorganização da `spx_idempotency` e da `spx_log_transaction` (TASK-100). O esquema não ganha coluna nem
  migração.
- **API de exemplo**: o C# e o `sql/` dela (TASK-102).
- **Documentos normativos**: a lista aprovada e o `VOCABULARIO.md` (TASK-094); as notas de redação nas
  decisões da fonte da `spt` e do código `50203` (TASK-104).

## Validação

A TASK-105 fecha com:

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → falhou: 0 · ignorados: 0
```

E confere por inspeção os cenários de documentação, a superfície aprovada com `Application`, `From<T>` e
`BksErrorCodes`, e o caminho salto a salto do `ARCHITECTURE.md` contra o código.
