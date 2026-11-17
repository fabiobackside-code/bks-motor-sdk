# Critério do /bks:canonize — 2026-10-01 (CONTEXT v5 → v6)

## Entrada

- `docs/canonical/CONTEXT.md` v5, arquivado em `docs/history/CONTEXT-v5-2026-10-01.md`.
- `docs/input/notas/ADOCAO-NQUANTIC.md`, seção `## Estado em 2026-10-01`: a terceira colheita do
  NQuantic (ADR-049 a 053 NQ) e as decisões do autor da mesma data.
- `decisions/ADR-014.md` a `ADR-018.md`, escritos depois da v5, que registram o que ela consolidou.

As demais notas, a pesquisa e as specs não mudaram desde a v5 e não foram relidas.

## Critério

1. **Troca de citação sem mudança de conteúdo.** Cada `[ADOCAO-NQUANTIC.md]` da v5 passou a citar o
   ADR que registra aquele ponto:
   - ADR-014: colheita, registro, catálogo, contrato, runner, executor-template, modos e step base;
   - ADR-015: PostgreSQL, layout da `spt`, grafia e scripts;
   - ADR-016: log, `spx` e idempotência;
   - ADR-017: segurança, segredo e erro `Security`;
   - ADR-018: módulos, namespaces, guardas e conhecimento de Go.

   A nota segue citada só para o que é de 2026-10-01 e ainda não virou ADR.
2. **Decisão do autor vence a fechada.** As cinco contradições com os ADR-003, 014, 016 e 018 entram
   resolvidas, listadas em "O que mudou desde v5" como ADRs a registrar, e não como incerteza.
3. **O bancário fica fora.** Do ADR-052 NQ entra só a conclusão da chave pelo `Cancel`.
4. **Nada inventado vira canônico.** Os códigos de erro das recusas de decisão e os valores do
   `status` da chave não foram decididos e entram como artefato da F1, não como número escolhido.
   Os nomes `bks.*` das métricas são a tradução direta dos `nq.*` adotados "como no NQ".
5. **Pergunta surgida durante a consolidação é feita antes de fechar.** A exceção da guarda de
   transporte para o exportador OTLP foi perguntada e respondida: exceção nomeada.
6. A tabela "ADRs a atualizar" e a seção "O que mudou da v3 para a v4" saíram do documento vivo e
   ficam no arquivo da v5.

## Saída

`docs/canonical/CONTEXT.md` v6, `status: revisado`, com 3 perguntas em aberto, as mesmas da v5,
todas da fase final.
