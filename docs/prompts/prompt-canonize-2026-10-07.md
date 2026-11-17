# Critério do /bks:canonize — 2026-10-07 (CONTEXT v6 → v7)

## Entrada

- `docs/canonical/CONTEXT.md` v6, arquivado em `docs/history/CONTEXT-v6-2026-10-07.md`.
- `docs/input/notas/ADOCAO-NQUANTIC.md`, seção `## Estado em 2026-10-07`: a quarta colheita do
  NQuantic (ADR-054 a 067 NQ e os commits `b525fe9`, `939652f` e `1dd0865` do motor), com as decisões
  do autor da mesma data sobre oito pontos.
- `decisions/ADR-019.md` a `ADR-021.md`, que registram o que a v6 consolidou, e `decisions/ADR-022.md`,
  escrito no `/bks:prd` depois da v6.

As demais notas, a pesquisa e as specs não mudaram desde a v6 e não foram relidas.

## Critério

1. **Troca de citação sem mudança de conteúdo.** Cada `[ADOCAO-NQUANTIC.md, 2026-10-01]` da v6 passou
   a citar o ADR que registra aquele ponto:
   - ADR-019: cabeçalho da decisão, decisão repetida, estado da chave;
   - ADR-020: telemetria composta, métricas, pacotes e exceção da guarda de transporte;
   - ADR-021: guarda de comentário e README do componente.
2. **ADR posterior ao canônico entra como fonte.** O ADR-022 (fronteira API × SDK por papel) entrou
   na § Telemetria e na guarda de pureza.
3. **Só entra o que o autor aprovou.** Dos oito pontos, entram 1, 2, 4, 5, 6 e 8. O 3 (gravação
   condicional na `spt`) foi descartado, porque é técnica de quem escreve a `spt`. O 7 confirma a `[20]`
   obrigatória (R30). O bancário e a segurança do NQ ficam fora.
4. **Pergunta surgida durante a consolidação é feita antes de fechar.** Duas surgiram e foram
   respondidas pelo autor:
   - o momento da marca de estorno na original: no `Confirm` do estorno;
   - a `[50]` crítica em fire-and-forget: a crítica é sempre aguardada, e registrá-la fire-and-forget
     é falha de composição.
5. **Nada inventado vira canônico.** Os números dos erros de estorno e do erro de `[50]` crítica não
   foram decididos e entram como artefato da F1. Os nomes `bks.*` dos spans são a tradução direta dos
   `nq.*` adotados "como no NQ".
6. **Divergência com skills: confronto limitado ao delta.** Os pontos novos foram procurados nas
   skills `bks-dotnet-solutions`, `bks-standards` e `bks-go-solutions` (plugin `bks` 0.5.0). Nenhuma
   trata pós-processamento crítico, erro reportável padrão ou spans internos. O "registro imutável
   (insert-only)" do checklist de revisão crítica do `bks-standards` concorda com o estorno cancelado
   que não é apagado. Nenhuma divergência.
7. A seção "O que mudou da v4 para a v5" saiu do documento vivo e fica no arquivo da v6. A da v5 para
   a v6 ficou resumida, com o ADR de cada ponto.

## Saída

`docs/canonical/CONTEXT.md` v7, `status: revisado`, com 3 perguntas em aberto, as mesmas da v6,
todas da fase final, e nenhuma divergência com skills.

---

# Segunda rodada do mesmo dia (CONTEXT v7 → v8)

## Entrada

- `docs/canonical/CONTEXT.md` v7, arquivado em `docs/history/CONTEXT-v7-2026-10-07.md`.
- `decisions/ADR-023.md` a `ADR-026.md`, escritos no `/bks:save` depois da v7, e a marca de ajuste no
  `decisions/ADR-004.md`.

Nenhuma nota, pesquisa ou spec mudou desde a v7.

## Critério

1. **Só troca de citação.** Cada `[ADOCAO-NQUANTIC.md, Estado em 2026-10-07]` passou a citar o ADR
   que registra o ponto: ADR-023, 024, 025 ou 026. A nota segue citada só no histórico de mudanças.
2. **Nenhum conteúdo novo, nenhuma pergunta nova.** Os ADR-023 a 026 registram exatamente o que a v7
   consolidou; foram conferidos contra o texto antes da troca.
3. **Divergência com skills:** nada a confrontar além do que a rodada da v7 já confrontou.
4. A seção "O que mudou da v5 para a v6" saiu do documento vivo e fica no arquivo da v7.

## Saída

`docs/canonical/CONTEXT.md` v8, `status: revisado`, com 3 perguntas em aberto, as mesmas da v7,
todas da fase final, e nenhuma divergência com skills.
