# Critério do /bks:canonize — 2026-10-12 (CONTEXT v9 → v10)

## Entrada

- `docs/canonical/CONTEXT.md` v9, arquivado em `docs/history/CONTEXT-v9-2026-10-08.md`.
- `decisions/ADR-031.md`, escrito no `/bks:spec` de 2026-10-09, depois da v9.
- `decisions/ADR-033.md` a `ADR-035.md`, escritos no `/bks:spec` de 2026-10-12, e as marcas de
  substituição nos ADR-002, 008, 012, 015, 018, 020 e 032.
- `specs/features/FEAT-guardas-de-arquitetura.md`, aprovada em 2026-10-12.
- `bks-dotnet-solutions/SKILL.md`, seção "SDK / Biblioteca", para o confronto com skills.

Nenhum arquivo de `docs/input/` ou `docs/design/` é mais novo que a v9; as notas e a pesquisa não
foram relidas.

## Critério

1. **Consolidação por diferença.** Só as seções tocadas pelas decisões novas foram reescritas; o resto
   da v9 segue como estava. A lista de fontes do frontmatter ganhou os ADR-031 a 035 e a FEAT, e
   perdeu a `FEAT-transacao-execute`, que está em `docs/history/` desde 2026-10-09.
2. **ADR que substitui vence sem marca de incerteza.** O ADR-034 revoga o ADR-008 e o ADR-012: as
   seções "As duas plataformas" e "Conhecimento de Go" saíram inteiras, e cada menção a Go no texto
   foi removida, não marcada como divergente.
3. **O que sobrevive à regra revogada fica.** A revisão de detalhe de linguagem contra regra (ADR-013)
   e o `BksResult<T>` não dependem de haver duas plataformas e foram reescritos para uma, em
   "§ A plataforma". O ADR-034 diz isso no item 4.
4. **Detalhe não decidido não vira canônico.** O nome da propriedade das options que leva a chave
   `BksDatabase` não está em ADR nem na FEAT; entrou como artefato pendente da F1, não como nome.
5. **A FEAT aprovada é fonte do que só ela fixa.** As colunas do `VOCABULARIO.md`, o conteúdo do
   `PACOTES.md`, os papéis de pasta e o layout de `app/dotnet/` vêm dela.
6. **Confronto com skill limitado ao que mudou.** Empacotamento e escolha de banco contra a
   `bks-dotnet-solutions`; sem divergência. O resto do canônico não foi reconfrontado, e o texto diz
   isso.
7. **`status: rascunho`** até o autor revisar a v10.

## Saída

- `docs/canonical/CONTEXT.md` v10.
- Perguntas em aberto: 3, as mesmas da v9, sem a parte Go.
- Divergências com skills: nenhuma.
- Derivados defasados: o PRD comum v6, o PRD .NET v4 e o PRD Go v4. Quem atualiza é o `/bks:prd`.

---

# Segunda rodada do mesmo dia — CONTEXT v10 → v11

## Entrada

- `docs/canonical/CONTEXT.md` v10, arquivado em `docs/history/CONTEXT-v10-2026-10-12.md`.
- `decisions/ADR-036.md`, decidido pelo autor depois da v10, e as marcas de ajuste nos ADR-002, 003
  e 033.

## Critério

1. **Mesmo critério da primeira rodada**: consolidação por diferença; o ADR vence sem marca de
   incerteza; detalhe não decidido entra como artefato pendente.
2. **Antes do ADR, as alternativas foram ao autor**: o que "desligada" significa, o papel do Redis,
   a dependência de cache e a fase. As quatro respostas viraram o ADR-036; a consolidação não
   decidiu nada.
3. **Inferência marcada.** A frase de que o cache dispensa regra de retenção própria sai das
   consequências do ADR-036 e está marcada `[INFERIDO]`.
4. A seção "O que mudou da v9 para a v10" foi reduzida a um parágrafo; o detalhe está no arquivo da
   v10 em `docs/history/`.

## Saída

- `docs/canonical/CONTEXT.md` v11, `status: rascunho`.
- Perguntas em aberto: 3, as mesmas. Divergências com skills: nenhuma.
- Derivado defasado: o PRD v7, atualizado no mesmo dia para a v8.

---

# Terceira rodada do mesmo dia — CONTEXT v11 → v12

- **Entrada:** CONTEXT v11, arquivado em `docs/history/CONTEXT-v11-2026-10-12.md`; `decisions/ADR-037.md`,
  com as duas respostas do autor (só teste manual; local `app/dotnet/samples/Bks.Engine.Sample.Api`).
- **Critério:** o mesmo das rodadas anteriores. O que o autor não respondeu — conexão do exemplo com
  o banco local — ficou como configuração do desenvolvedor, fora do repositório, sem decidir forma.
- **Saída:** CONTEXT v12, `status: rascunho`; nova seção "A API de exemplo" e o alcance das guardas.
  Perguntas em aberto: 3, as mesmas. Derivado atualizado no mesmo dia: PRD v9.
