# WORKFLOW — bks-motor-sdk

> O fluxo de comandos deste projeto. Para saber **onde o projeto esta**, leia `STATUS.md`.
>
> Todos os comandos rodam com a sessao aberta na **raiz deste repositorio**. Nao ha comando que
> precise do vault: o projeto e autossuficiente.

---

## Perfil

**component** — biblioteca reusavel. Codigo consumido por outros projetos, nao executado sozinho.
Nao ha aplicacao, interface nem infraestrutura de execucao; uma biblioteca nao tem `Program.cs`
de producao.

Eixos, em `.bks-profile.json`: `output: md` · `architecture_renderer: archify` · `rigor: producao`.

Stack: .NET 10 / C#. Publicacao em registro interno, sem versao anterior a manter.

**O contrato vem antes de tudo.** Uma biblioteca cujo contrato muda depois de publicada quebra
quem a usa.

---

## Ciclo

### 1 · Entrada de material

`/note <assunto>` — material bruto vai para `docs/input/notas/`. Nota viva: cresce ao longo dos
dias, com secao `## Estado em AAAA-MM-DD`. Nunca decisao fechada.

Material de terceiros (artigo, norma, contrato de API existente) vai para `docs/input/research/`
a mao.

### 2 · Consolidacao

`/canonize` — le `docs/input/` e `docs/design/` e escreve `docs/canonical/CONTEXT.md`. E a fonte
unica a partir daqui; o material bruto deixa de ser lido pelos comandos seguintes.

Rode quando as notas pararem de mudar, nao antes.

### 3 · Contrato

`/spec` — a API publica antes da implementacao. Entrevista por bounded context e gera
`specs/features/FEAT-*.md`. Depois de aprovado, `specs/tests/TEST-*.md` — o consumidor depende do
contrato, entao o contrato precisa de prova. Depois de aprovado, `specs/tasks/TASK-*.md`.

Nao pule a aprovacao entre os tres.

### 4 · Arquitetura

`/arch` — gera `outputs/ARCH-bks-motor-sdk.md` e atualiza o `README.md`. O renderer e `archify`:
diagrama sai como HTML autocontido explorável, nao como bloco Mermaid.

### 5 · Implementacao

`/loop` — implementa uma task sob LOOP-4: no maximo quatro tentativas contra goals verificaveis
(build limpo, testes verdes, cenarios da `TEST` cobertos).

Verificacao: `dotnet build` e `dotnet test`.

### 6 · Empacotamento

Versionamento semantico, publicacao no registro interno e changelog. Mudanca de contrato publico
sobe a major — nao ha excecao.

### 7 · Revisao

`/review` — revisao independente, read-only, em invocacao separada. Quem escreveu nao revisa a
propria seguranca.

### 8 · Fechamento

`/save` — roteia o resultado da sessao:

| O que | Para onde |
|---|---|
| Decisao de arquitetura ou stack | `decisions/ADR-NNN.md` |
| Spec nova ou alterada | `specs/` |
| Onde o projeto parou | `STATUS.md` |
| Marco da sessao | `JOURNAL.md` |
| Entregavel | `outputs/` |

---

## Onde o conhecimento vive

| Pasta | O que entra |
|---|---|
| `brain/domain/` | o que a biblioteca **e** — capacidade que ela entrega, regra que ela encapsula |
| `brain/engineering/` | como se constroi **aqui** — padrao tecnico, skill local |

Skill em `brain/engineering/` sobrescreve a equivalente do kit para este projeto.

---

## Retomando

Abra a sessao na raiz deste repositorio e rode `/brain`. Ele le o `STATUS.md` e diz onde voce
parou, o que trava e qual o proximo passo.
