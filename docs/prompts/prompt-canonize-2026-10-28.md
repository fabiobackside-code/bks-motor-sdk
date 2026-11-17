# Critério do canonize de 2026-10-28 — CONTEXT v13 → v14

## Pedido

`/bks:canonize`, depois do `/bks:save` que aprovou a `FEAT-composicao-e-sessao` e gravou os ADR-046 e
047, e em seguida descrever os próximos passos de implementação ou de spec.

## Fontes lidas

- `docs/canonical/CONTEXT.md` v13, arquivada em `docs/history/CONTEXT-v13-2026-10-28.md`.
- O material mais novo que a v13: `decisions/ADR-046.md`, `decisions/ADR-047.md` e
  `specs/features/FEAT-composicao-e-sessao.md`. Os demais arquivos de `docs/input/`, `specs/` e
  `decisions/` mais novos que a v12 já tinham entrado na v13, de 2026-10-27, e não mudaram desde então.
- `docs/canonical/PRD-bks-motor-sdk.md` v10, § 12, para os três trechos de redação antiga.
- Skill `bks-dotnet-solutions`, `SKILL.md` e `references/worker-patterns.md`, no ponto de options.

## Critério

1. **Consolidação incremental.** Só os trechos tocados pelas duas decisões e pela FEAT mudam; o resto
   da v13 fica como estava.
2. **A decisão fechada vence o texto anterior.** Onde a v13 dizia "detalhe de API da FEAT", o ADR-047
   fecha, e o trecho passa a dizer a decisão, com a fonte.
3. **Os três trechos de redação antiga** apontados pelo PRD v10 são corrigidos como redação: a seção
   específica e o ADR já diziam o certo.
4. **Os códigos de erro da abertura** vêm da FEAT aprovada, não de inferência.
5. **Divergência com skill:** options prontas, sem `IOptions<T>`, contra a `worker-patterns.md` da
   `bks-dotnet-solutions`. É exceção, porque o ADR-047 a registra e a skill segue valendo para API e
   Worker.
6. Nenhuma pergunta nova: as duas decisões foram fechadas pelo autor na sessão do `/bks:spec`.

## Saída

- `docs/canonical/CONTEXT.md` v14, rascunho, sem pergunta em aberto
- `docs/history/CONTEXT-v13-2026-10-28.md`


---

# Segunda consolidação de 2026-10-28 — CONTEXT v14 → v15

## Pedido

`/bks:canonize` depois da entrega das FEATs de guardas e de composição e sessão, com o canônico
defasado por 37 arquivos de `specs/` e `decisions/`.

## Fontes lidas

- Este projeto: `docs/canonical/CONTEXT.md` v14; as duas FEATs, os dois `TEST` e as TASKs 001 a 039;
  `docs/canonical/PACOTES.md` e `VOCABULARIO.md`.
- NQuantic: `app/dotnet/nq-sdk`, branch `docs/v3` (motor 3.1.0, `7450123`) — `NqRequestHeader`,
  `NqResult<T>`, `NqActivitySource`, `NqMetrics`, `NqSessionFactory` e o `DebugNqSdkAPI`.

## Critério

1. Spec concluída e ADR fechado são fonte; o que a entrega fixou sem aval do autor não vira decisão
   fechada sem confirmação.
2. Cinco decisões da implementação foram levadas ao autor. Ele mandou seguir o que o motor NQuantic 3.x
   decidiu. Confrontado o código do NQ, o autor escolheu ponto a ponto: sai o `IsReplay`; a telemetria
   segue os nomes e valores do NQ; o escopo da sessão usa as abstrações de DI direto, ajustando o
   ADR-031; a API de exemplo devolve `422` com a coleção. O cabeçalho mantém o construtor explícito,
   porque o record posicional não cabe nas guardas de documentação e de comentário do BKS.
3. A decisão nova vira ADR antes de entrar no canônico: ADR-048. A FEAT, o `TEST` e três TASKs de ajuste
   (040 a 042) acompanham.
4. O que mudou na v15 cita a fonte de cada linha; as contradições com o fechado antes ficam em
   "Contradições resolvidas".

## Saída

- `decisions/ADR-048.md` e a marca de ajuste no ADR-031
- `specs/features/FEAT-composicao-e-sessao.md` (regras 22 e 27, `IsReplay`, ajustes depois da entrega),
  `specs/tests/TEST-composicao-e-sessao.md` (cenários 18, 19 e 20) e `specs/tasks/TASK-040` a `TASK-042`
- `docs/canonical/CONTEXT.md` v15, com a v14 em `docs/history/CONTEXT-v14-2026-10-28.md`


---

# Terceira consolidação de 2026-10-28 — CONTEXT v15 → v16

## Pedido

`/bks:canonize` depois das TASKs 040 a 042, que entregaram o alinhamento do ADR-048.

## Fontes lidas

`docs/canonical/CONTEXT.md` v15; `specs/features/FEAT-composicao-e-sessao.md`; `specs/tasks/TASK-040` a
`TASK-042`.

## Critério

1. Nenhuma decisão nova: a v16 só troca "decidido e pendente no código" por "entregue", com a evidência
   que cada TASK registrou.
2. A seção "O que mudou desde v14" vai com a v15 para `docs/history/`; a v16 traz só o que mudou desde
   a v15.

## Saída

`docs/canonical/CONTEXT.md` v16, com a v15 em `docs/history/CONTEXT-v15-2026-10-28.md`.
