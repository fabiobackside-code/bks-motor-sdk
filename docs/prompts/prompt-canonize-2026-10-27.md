# Critério do canonize de 2026-10-27 — CONTEXT v12 → v13

## Pedido

"Analise o resultado final do motor no NQuantic na versão 3.0.0 e ajuste o contexto do motor BKS,
assuma todas as melhorias e suas justificativas, e prepare para gerar a versão final do motor BKS,
material de uso, de debug e de treinamento e o documento de arquitetura."

## Fontes lidas

- NQuantic: `decisions/ADR-078` a `ADR-086`; `app/dotnet/nq-sdk-v3/nq-sdk/CHANGELOG.md`;
  `outputs/maintainability/nq-sdk-v3_componente_2026-10-26.html`; a lista aprovada
  `NQuantic.SDK.publicapi.txt`; a estrutura de `outputs/treinamento/`.
- Este projeto: `docs/canonical/CONTEXT.md` v12, `VOCABULARIO.md`, `PACOTES.md`, PRD v9 § 9,
  `decisions/ADR-001` a `ADR-038`, `docs/input/notas/ADOCAO-NQUANTIC.md`.

## Critério

1. **Assumir toda melhoria do 3.0.0 com a justificativa registrada no NQ**, sem trazer o que é
   bancário (conta, resolução de conta, instituição, NSU de grupo, licença).
2. Onde a melhoria contradiz decisão fechada daqui, perguntar ao autor só quando a decisão fechada é
   frase do autor que define o produto. Foram três: executor obrigatório (ADR-011), idempotência
   (ADR-036) e entrega em fases (PRD § 9). O autor escolheu o NQ nas três, e o formato do NQ, enxuto,
   para o treinamento.
3. As demais contradições — runner, sessão, `[10]`, registro — seguem o "assuma todas as melhorias"
   sem nova pergunta, declaradas em "Contradições resolvidas".
4. Os achados do parecer NQ (G01 a G18) entram como critérios de construção, para o BKS nascer sem
   eles; não como cópia do que o NQ ainda tem.
5. Onde a regra do BKS já resolve melhor que o 3.0.0 (ADR-029, o efeito depois da `spt`), a regra do
   BKS fica e é aplicada à forma nova.
6. O que a colheita deixa sem resposta vira pergunta: o modo pendente e o papel da `[30]`.

## Saída

- `docs/input/notas/ADOCAO-NQUANTIC-V3.md`
- `decisions/ADR-039.md`, `ADR-040.md`, `ADR-041.md`, e as marcas de supersede nos ADR-001, 003, 005,
  011, 014, 028, 029, 035, 036 e 037
- `docs/canonical/CONTEXT.md` v13, com a v12 em `docs/history/CONTEXT-v12-2026-10-27.md`
- `docs/canonical/VOCABULARIO.md` (24 tipos) e `docs/canonical/PACOTES.md` (sem o cache distribuído)

## Segunda rodada, no mesmo dia

O autor pediu as perguntas em aberto uma a uma e respondeu: adotar o modo pendente do NQ (ADR-042); a
`[30]` sai do pipeline (ADR-043); bases tipadas por etapa (ADR-044); GitLab Package Registry, scripts em
artefato separado e `migrations/` com `bks_schema_version` (ADR-045). O CONTEXT v13 fecha sem pergunta
em aberto; o VOCABULARIO fica com 27 tipos.
