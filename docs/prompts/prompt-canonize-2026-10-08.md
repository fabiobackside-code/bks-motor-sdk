# Critério do /bks:canonize — 2026-10-08 (CONTEXT v8 → v9)

## Entrada

- `docs/canonical/CONTEXT.md` v8, arquivado em `docs/history/CONTEXT-v8-2026-10-08.md`.
- `docs/input/notas/ADOCAO-NQUANTIC.md`, seção `## Estado em 2026-10-08`: a quinta colheita do
  NQuantic (ADR-069 e 070 NQ; commits `977df9f` e `79a71bf` da demonstração). O motor do NQ não mudou
  desde o `1dd0865`.
- `decisions/ADR-027.md`, escrito no `/bks:prd` depois da v8.
- `decisions/ADR-028.md` a `ADR-030.md`, escritos nesta consolidação com as decisões do autor da mesma
  data, e as marcas de ajuste nos ADR-004, 024 e 026.

As demais notas, a pesquisa e as specs não mudaram desde a v8 e não foram relidas.

## Critério

1. **Lacuna da nota vira pergunta antes de virar canônico.** Os dois itens da nota (forma do registro
   e efeito posterior ao `Confirm`/`Cancel`) foram levados ao autor antes de escrever.
2. **Para responder, a referência é o código do NQ, não a demonstração.** O comportamento do
   `NqTransactionalExecutor` (`PersistAsync`, `CompensateAsync`) foi lido e mostrado ao autor: no NQ,
   a exceção depois do `Confirm` sobrescrito dispara compensação de transação confirmada.
3. **A regra do autor foi confrontada com o que já estava fechado.** "Nenhum erro depois de responder
   um `Confirm`" colidia com o ADR-024 (a `[50]` crítica devolve falha sem compensar). A colisão foi
   levada ao autor, não absorvida. Ele decidiu: crítica síncrona, não crítica fire-and-forget, e
   estorno automático pela ação `Cancel` da própria `spt`, sem transação de estorno, terminando em
   `Reversed` sem referência. Isso gerou o ADR-030, que supersede parcialmente o ADR-024.
4. **Decisão fechada nesta sessão vai direto a ADR.** Os ADR-028 a 030 foram escritos antes do
   CONTEXT, para que a v9 já os cite e não precise de outra rodada só de citação, como a v8.
5. **Consequência de regra existente não é pergunta nova.** A falha do próprio estorno automático cai
   na regra do ciclo de vida que já existia: "qualquer compensação que falhe → `CompensationFailed`".
6. **Divergência com skills: confronto limitado ao delta.** O registro por tipo ou fábrica, os ganchos
   `OnConfirmed`/`OnCancelled` e a `[50]` síncrona ou fire-and-forget foram procurados nas skills
   `bks-dotnet-solutions`, `bks-standards` e `bks-go-solutions` (plugin `bks` 0.5.0). Nenhuma trata
   esses pontos. Nenhuma divergência.
7. A seção "O que mudou da v6 para a v7" saiu do documento vivo e fica no arquivo da v8.

## Saída

`docs/canonical/CONTEXT.md` v9, `status: revisado`, com 3 perguntas em aberto, as mesmas da v8,
todas da fase final, e nenhuma divergência com skills.
