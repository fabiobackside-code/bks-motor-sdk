# STATUS — bks-motor-sdk

> Ponto de entrada do projeto. Leia só este arquivo para saber onde as coisas estão e o que fazer
> a seguir. Atualizado pelo `/save` ao fim de cada sessão; lido pelo `/brain`.
>
> Última atualização: 2026-09-10

---

## Em uma frase

O contexto canônico foi reconsolidado na **v3**, que passa a especificar o motor **separando a
essência da plataforma** — porque o componente será gerado em **.NET e em Go** — e as três questões
de erro que travavam a `FEAT-transacao-execute` foram fechadas em ADR.

---

## Fase atual

**Contexto canônico consolidado; PRD e FEAT desatualizados em relação a ele.**

A sessão começou pelas três questões de erro em aberto e terminou reescrevendo o `CONTEXT.md`. No
caminho fechou **quatro ADRs novos** (008 a 011), produziu **três notas novas** e rodou o
`/canonize`.

A mudança estrutural é o ADR-008: o motor será construído nas duas plataformas, a especificação
neutra é a lei, e cada plataforma implementa de forma idiomática. O `CONTEXT.md` v3 já está escrito
nesse registro — deixou de descrever a essência em C#.

O que **não** acompanhou: o `PRD` e a `FEAT-transacao-execute` seguem na redação anterior, agora
divergente do canônico em vários pontos.

---

## O que trava

**Nada trava por decisão em aberto.** As três questões de erro que bloqueavam a aprovação da FEAT
estão fechadas no ADR-009. O que existe agora é **trabalho de atualização acumulado**, não bloqueio.

### O PRD está desatualizado em quatro frentes

| O que | Por quê |
|---|---|
| R12 e R13 | ADR-007 — `Register` saiu da API pública |
| NF1 (`net10.0`) e NF12 (xUnit) | ADR-008 — viram requisitos **de plataforma**, não de produto |
| descrição de `[40] Processing` | ADR-011 — chama uma action por vez |
| requisitos de erro | ADR-009 — `Origin`, coleção, exceção sem envelope, par técnico + reportável |

Falta também **uma fase de entrega para o Go** — as seis fases atuais foram derivadas supondo uma
plataforma só.

### A FEAT-transacao-execute precisa de ajuste antes de aprovação

Continua em **Rascunho**. Além da regra 7 e dos critérios que citam `Execute | Register`, agora
depende de uma decisão de forma: **FEAT e TEST são neutras, com critérios de aceite em
comportamento, ou por plataforma?** A FEAT está escrita em C#.

### Nove lacunas no canônico, nenhuma bloqueando o `/prd`

| Grupo | Quais |
|---|---|
| **Empacotamento** — bloqueiam só a fase final | registro interno de publicação · distribuição dos scripts SQL · migração de schema entre versões · retenção de `bks_transaction_step` |
| **Contrato** — fechar antes da implementação | correspondência log × máquina de estados · guarda de `@@TRANCOUNT` no template · nome e superfície do tipo base de step · o arquivo do template de `spt` |
| **Forma** | granularidade das specs entre plataformas, e com ela `app/sql/`, o nome do documento de Go e onde as guardas vivem |

---

## Próximo passo

Rodar o `/prd` para reconciliar o PRD com o `CONTEXT.md` v3. Depois, decidir a lacuna de
granularidade de spec e ajustar a `FEAT-transacao-execute` — só então ela é aprovada e o `/spec`
gera o `TEST-transacao-execute.md`.

---

## Decisões desta sessão

| Decisão | Onde ficou |
|---|---|
| O motor será gerado em **.NET e Go**; spec neutra é a lei, cada plataforma idiomática, .NET primeiro, um repositório | **ADR-008** |
| Regra de paridade nos dois sentidos: Go não recebe forma de .NET, **e o .NET não recebe forma de Go** | **ADR-008** |
| Go devolve `(T, error)` com erro agregador; `BksResult<T>` fica no .NET | **ADR-008** |
| O motor não classifica o negócio de quem o usa; a `spt` classifica e o motor repassa sem questionar | **ADR-009** |
| Exceção sem envelope é sempre `Infrastructure`; timeout no `Execute` não chama `Cancel` às cegas | **ADR-009** |
| `IsExposable` **não existe**; `Origin` é o segundo eixo, preenchido pelo motor | **ADR-009** |
| A faixa numérica não arbitra — o `type` da `spt` manda | **ADR-009** |
| Coleção neutra sempre; **nada de HTTP no componente** | **ADR-009** |
| Log de negócio com **dois campos**: status `P`/`C` mais estorno `null`. O `E` não existe | **ADR-010** |
| **Duas `spx`** por SRP: log encapsulando idempotência, idempotência chamável por fora | **ADR-010** |
| `[40] Processing` chama **uma action por vez**; quem encadeia é o cliente | **ADR-011** |
| `[10] Validation` é também ponto de mapeamento e transformação de contrato | `STEPS-E-ACTIONS.md` §2 — sem ADR, é detalhamento |
| "Transação" designa o **handler de um tipo de transação** | `STEPS-E-ACTIONS.md` §2 |
| Compensação é **nova alteração**, não desfazimento; o mesmo mecanismo serve estorno | `STEPS-E-ACTIONS.md` §3 |
| Vocabulário normativo com guardas de **caso positivo e negativo**; mecanismo do NQuantic, léxico próprio | `VOCABULARIO-E-GUARDAS.md` |
| Documento incremental de conhecimento de Go em `brain/engineering/` | `MOTOR-EM-DUAS-PLATAFORMAS.md` §7 |

---

## O que o motor é, em resumo

Componente reusável que padroniza fluxo transacional em APIs e serviços, sobre banco relacional,
falando com o banco **só por stored procedure**. Dá autonomia ao consumidor e estabelece um padrão
de estruturação através dos steps — **não orquestra** a cadeia de actions.

| Peça | Como ficou |
|---|---|
| Plataformas | **.NET e Go**, especificação neutra como lei. .NET primeiro [ADR-008] |
| Pacotes .NET | `Bks.Engine` (Core, sem driver), `Bks.Engine.SqlServer`, `Bks.Engine.PostgreSql` |
| Entregável | componente **mais** scripts SQL — journal, duas `spx` e template de `spt` normativo. Os scripts são **os mesmos** para as duas plataformas |
| Options | seis campos: `ConnectionString`, `TenantId`, `SessionScope`, `ExecutionTimeout`, `UserId?` e a mensagem padrão de falha |
| Pipeline | `[10]` Validation · `[20]` Idempotency · `[30]` PreProcessing · `[40]` Processing · `[50]` PostProcessing — `[20]` e `[40]` obrigatórias |
| Steps | padronizam a construção do fluxo; é onde a regra de negócio do consumidor roda, e ela não mora num step só |
| Contrato da `spt` | assinatura única: 15 entrada + `@pPayload` + 4 saída |
| Actions | `Validate` · `Execute` · `Confirm` · `Cancel` — bitmask. `Register` é interno ao motor [ADR-007]. Action ausente é no-op |
| Quem encadeia | **o cliente**, não o motor [ADR-011] |
| Papel da `spt` | ACID de persistência. Pode manter regra e reportá-la — o motor aceita e repassa [ADR-009] |
| Estados | `Pending` → `Executing` → `Executed` → `Confirmed` → `Reversed`, mais `Cancelled`, `ExecutionUnknown`, `CompensationFailed` |
| Log de negócio | status `P`/`C` mais campo de estorno [ADR-010] |
| Escopo transacional | **dentro do SQL** — a `spt` controla `BEGIN TRAN`/`COMMIT`/`ROLLBACK`; auditoria vai dentro |
| Compensação | **da aplicação**, no `catch` dela. É ação inversa, não rollback |
| Erro | dois eixos (`Type`, `Origin`), coleção, sem campo de exposição, coleção neutra sempre [ADR-009] |

---

## Decisões fechadas

| ADR | O que fecha |
|---|---|
| ADR-001 | vocabulário de sessão genérico, options vs sessão com escopo configurável, configuração sem cofre, data de referência por porta, prefixo `Bks` |
| ADR-002 | procedure-only, contrato fixo de `spt`, payload JSON, nomenclatura `spt`/`spx`, portas outbound, entregável como componente mais scripts |
| ADR-003 | cinco etapas de pipeline, idempotência como guarda de replay, actions e combinação, two-phase, máquina de estados, journal em duas camadas, recuperação e estorno |
| ADR-004 | modelos sem camada de de-para, envelope de saída, replay com dados brutos, papel de `[50]`, ciclo do NSU, domínio puro, pacotes, hierarquia de fontes |
| ADR-005 | escopo transacional dentro do SQL, auditoria dentro do `BEGIN TRAN`, compensação como responsabilidade da aplicação — **supersede dois pontos do ADR-003** |
| ADR-006 | envelope com `data` único, herança do `data` do `Execute` por action no-op, fonte em memória da transação corrente |
| ADR-007 | `Register` implícito na action transicionadora — **supersede parcialmente o ADR-003** |
| **ADR-008** | **o motor em duas plataformas**: spec neutra como lei, regra de paridade, `(T, error)` em Go, .NET primeiro, um repositório |
| **ADR-009** | **classificação e transporte de erro** — **supersede parcialmente o ADR-004** |
| **ADR-010** | **log de negócio em dois campos e as duas `spx`** — **supersede parcialmente o ADR-003** |
| **ADR-011** | **o cliente encadeia as actions**; `[40]` chama uma por vez |

---

## Onde estão as coisas

| O que | Onde |
|---|---|
| **Contexto consolidado** | `docs/canonical/CONTEXT.md` — **v3**, status rascunho |
| Versões anteriores | `docs/history/CONTEXT-v1-2026-09-08.md`, `CONTEXT-v2-2026-09-10.md` |
| **PRD** | `docs/canonical/PRD-bks-motor-sdk.md` — v1, **desatualizado em relação ao v3** |
| **Primeira feature** | `specs/features/FEAT-transacao-execute.md` — Rascunho, precisa de ajuste |
| Testes e tasks | `specs/tests/`, `specs/tasks/` — ainda vazias |
| Decisões | `decisions/ADR-001.md` a `ADR-011.md` |
| Material bruto | `docs/input/notas/` — nove notas; `LEIA-ME.md` é o índice |
| Material comparativo | `docs/input/research/` — o desenho e as `spa` reais do SPA |
| Auditoria da consolidação | `docs/prompts/prompt-canonize-2026-09-08.md`, `-09.md`, `-10.md` |
| Fluxo de comandos | `WORKFLOW.md` |
| Marcos e sessões | `JOURNAL.md` |
| Domínio do produto | `brain/domain/` — vazia |
| Padrões técnicos deste projeto | `brain/engineering/` — vazia; receberá o documento de Go |
| Motor de referência (`nq-sdk`) | `X:/2brains/repos/w3/nquantic` |

---

## Nota sobre acentuação

Os arquivos anteriores a 2026-09-09 — os ADRs de 001 a 007, o `JOURNAL.md` até a entrada de
2026-09-08 — estão escritos sem acentuação. O `CONTEXT.md` v3, os ADRs 008 a 011, este `STATUS.md`,
o PRD e as notas de 2026-09-09 em diante seguem a grafia correta. Converter o material antigo é
decisão do autor; não foi feito automaticamente.
