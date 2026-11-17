# Canonize — 2026-09-29 (CONTEXT v3 → v4)

## Entrada

- `docs/canonical/CONTEXT.md` v3, arquivada em `docs/history/CONTEXT-v3-2026-09-10.md`
- `docs/input/notas/ADOCAO-NQUANTIC.md` — nota nova, com quatro rodadas de decisão do autor em
  2026-09-29
- `docs/input/notas/MOTOR-EM-DUAS-PLATAFORMAS.md` — segunda rodada de 2026-09-10 (referência de
  idioma de Go, OpenTelemetry API × SDK, `go 1.26`), já refletida na v3 via ADR-013
- `decisions/ADR-001` a `ADR-013`
- `specs/features/FEAT-transacao-execute.md` — só como fonte citável; não aprovada

## Critério

1. **A v3 é a base.** Ela já consolidava as notas anteriores e os ADRs até o 013. As notas que não
   mudaram depois da v3 não foram reinterpretadas.
2. **A delta é a nota `ADOCAO-NQUANTIC.md`.** Entrou o que ela marca como `[AUTOR]`. Os `[INFERIDO]`
   só entraram quando o autor os aprovou numa rodada seguinte (layout, Q9, auth, cifra, módulo Go).
3. **O que contradiz ADR fechado não foi absorvido em silêncio.** A decisão do autor vence pela
   hierarquia de fontes, e cada ADR afetado está listado em "ADRs a atualizar", com o motivo.
4. **Inferência técnica foi marcada `[INFERIDO]`.** São deduções do PostgreSQL (`PROCEDURE` e
   `@@TRANCOUNT`) e a adaptação da tabela de restrição de ação por etapa; esta última também ficou
   como pergunta aberta.
5. **O que é do NQuantic e não foi pedido ficou fora**, registrado como tal. Exemplo: o modo Pending.
6. **Três perguntas foram feitas ao autor antes de fechar:** o desenho de auth, o item 4 da Q9 e o
   momento da porta de cifra. As três respostas estão na nota, na quarta rodada.

## Saída

- `docs/canonical/CONTEXT.md` v4, `status: revisado`
- 13 perguntas em aberto; nenhuma bloqueia o `/prd`
- seis ADRs a atualizar: 001, 002, 003, 004, 010 e 011

---

# Canonize — 2026-09-29, segunda execução (CONTEXT v4 → v5)

## Entrada

- `docs/canonical/CONTEXT.md` v4, arquivada em `docs/history/CONTEXT-v4-2026-09-29.md`
- `docs/input/notas/ADOCAO-NQUANTIC.md`, quinta rodada: as 13 perguntas em aberto da v4, decididas
  pelo autor uma por vez

## Critério

1. **A v4 é a base.** A v5 não traz conceito novo: aplica ao corpo as decisões da quinta rodada e
   remove as incertezas que elas fecham.
2. **Cada `[!uncertain]` da v4 teve um destino explícito.** Foi fechado com decisão do autor,
   convertido em artefato da F1 (o template da `spt`, o DDL e a forma de declarar segredos) ou mantido
   como pergunta: só as 3 que o autor adiou para a fase final.
3. **Três incertezas saíram do corpo sem decisão do autor.** Viraram afirmação marcada `[INFERIDO]`:
   - o modo Pending, fora até haver pedido;
   - o `ConfiguracaoSnapshot`, que não entra;
   - a guarda do SQL Server, adiada junto com o dialeto.
4. **Os ADRs afetados foram acrescentados à tabela "ADRs a atualizar":** 001, 002, 003 e 010, com o
   que a v5 muda em cada um, mais o ADR-009, novo por causa do `Type` `Security`.

## Saída

- `docs/canonical/CONTEXT.md` v5, `status: revisado`
- 3 perguntas em aberto, todas da fase final
- sete ADRs a atualizar: 001, 002, 003, 004, 009, 010 e 011
