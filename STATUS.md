# STATUS — bks-motor-sdk

> Ponto de entrada do projeto. Leia só este arquivo para saber onde as coisas estão e o que fazer
> a seguir. Atualizado pelo `/save` ao fim de cada sessão; lido pelo `/brain`.
>
> Última atualização: 2026-11-17, FEAT de esquema SQL concluída

---

## Em uma frase

**A FEAT de esquema SQL está concluída**: o schema `bks` no PostgreSQL tem as cinco tabelas, as seis
rotinas do motor, o template da `spt`, a versão `1.0.0`, o `verify.sql` e a demonstração em
`bks_sample`, provados por 283 testes sobre um PostgreSQL 18 em contêiner. Três das seis FEATs do 1.0.0
estão prontas: guardas, composição e sessão, e esquema. O motor ainda não executa transação: a FEAT de
transação, a próxima, é a que liga o `Bks.Engine` às `spt`.

---

## Fase atual

**FEAT de esquema SQL concluída: TASKs 043 a 058.** Verificação de 2026-11-17:

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 283 · falhou: 0 · concluído com êxito: 283 · ignorados: 0
writing_guard app/sql/README.md app/dotnet/ARCHITECTURE.md app/dotnet/README.md → 0 achado(s)
```

A borda `E12` foi conferida com o Docker encerrado. O template da `spt` foi aplicado também num
PostgreSQL 18 à parte. O `dotnet pack` e a API de exemplo não rodaram nesta sessão; a última verificação
deles é de 2026-10-28.

| Peça | Estado |
|---|---|
| CONTEXT | v17, rascunho; **defasado** em relação ao ADR-052 e às specs do esquema |
| PRD | v11, rascunho, sobre o CONTEXT v17 |
| FEAT das guardas | **concluída**: TASKs 001 a 028 |
| FEAT de composição e sessão | **concluída**: TASKs 029 a 042 |
| FEAT de esquema SQL | **concluída**: TASKs 043 a 058; os 25 critérios de aceite marcados |
| FEATs de transação, telemetria, publicação e documentação | a especificar |

---

## O que trava

### Canônico defasado

O `docs/canonical/CONTEXT.md` v17 é anterior ao ADR-052, com o item 8 do `50500`, à errata do ADR-050, ao ajuste da
`FEAT-esquema-sql.md`, ao `TEST-esquema-sql.md` aprovado e às TASKs 043 a 058. Quem destrava é o
`/bks:canonize`, que pode rodar entre TASKs, sem bloquear o `/bks:loop`.

### Hook de documentação do kit

O `dod_docs.py` do kit bks procura README e ARCHITECTURE pelo nome no `git status --porcelain`. Pasta
inteira fora do git aparece como uma linha só, e o hook bloqueia por engano. A correção no kit é
`git status --porcelain -uall`; fica para quem mantém o kit.

### Hook de escrita do repositório

O guarda de escrita toma o diretório atual da sessão como raiz do projeto. Com a sessão em
`app/dotnet/`, ele recusa a escrita em `docs/` e `specs/`. Rodar o `dotnet` com caminho absoluto ou
voltar à raiz antes de editar evita o bloqueio.

### Artefatos do release — sem decisão pendente

- códigos de erro: recusas de decisão, `[50]` crítica, cache crítico, procedure ausente, `rehydrate`
  nulo, ação que grava sem chamar a `spt`, segunda chamada à `spt`;
- nomes dos tipos do envelope, da semente e do contexto da transação, fora do `VOCABULARIO.md`;
- lista completa dos nomes de telemetria nas Semantic Conventions, com os da sessão, hoje internos;
- suíte de conformidade do cache e o cache em memória da API de exemplo;
- pipeline de publicação: tag, `pack`, registro e anexo dos scripts;
- versão de `JsonSchema.Net`.

---

## Próximo passo

1. **Commit** do trabalho desde o `fbf7f5f`: o ADR-052, a FEAT de esquema concluída e as TASKs 043 a 058,
   com `app/sql/` e os testes de `Sql/`.
2. **`/bks:canonize`**, para levar o ADR-052 e o esquema concluído ao CONTEXT. Convém rodar antes de
   especificar a transação, que lê o CONTEXT.
3. **Especificar a FEAT de transação**: o registro tipado, os executores, a autorização, a cifra e as
   nove transações dos três domínios da API de exemplo. O motor chama as `spt` com a assinatura do
   template e a `p_action` com a máscara inteira, e trata o `p_rows = 0` do desfazer como estorno que não
   era daquela original. Entram como meta as lições do parecer NQ de 08/11: contexto da transação sem
   estado mutável, teto de saltos da sessão ao driver e teto de tamanho do runner e do matcher.

**Depois do 1.0.0:** SQL Server, como minor [ADR-035, ADR-041].

**Fora do motor:** a skill `nqsdk` descreve a 2.x do NQ; o aprendizado do 3.0.0 está em
`docs/canonical/CONTEXT.md` § Divergências com skills, para quem mantém a skill.

**Git:** o último commit é o `fbf7f5f`, de 2026-11-17, com o trabalho até o ADR-051. Tudo desta FEAT está
fora de commit.

---

## Decisões desta sessão

| Decisão | Onde ficou |
|---|---|
| O `TEST` do esquema é aprovado, com a rastreabilidade no PRD v11 e no CONTEXT v17 | `specs/tests/TEST-esquema-sql.md` |
| `Testcontainers.PostgreSql` 4.16.0 e `Npgsql` 10.0.3 no `Bks.Engine.Tests`; contêiner `postgres:18-alpine` | `docs/canonical/PACOTES.md`, FEAT regra 25, TASK-043 e TASK-044 |
| A falha inesperada da `spt` volta como `Infrastructure` `50500`, com o `SQLSTATE` e sem a mensagem do banco | `decisions/ADR-052.md` item 8; FEAT regra 22 |
| O contrato das rotinas e da `spt` fechado: `raw_data` do `p_output`, máscara inteira em `p_action`, desfazer silencioso, `source` qualificado, `EXCEPTION` sobre o registro e o negócio, no-op da action `0` e do bit `16`, exceção `22023` na chave concluída | `decisions/ADR-052.md`; FEAT regras 13, 14, 16, 20 e 22 |
| A sequência nasce no arquivo do `business_log`; o template declara `spt_template`; os campos do `p_payload` da demonstração | FEAT regras 1, 18 e 23 |
| Errata da numeração das regras no ADR-050 | `decisions/ADR-050.md` |
| Do NQ 3.3.0 nada entra: a descrição do tipo de conta é do domínio bancário, e o estorno confirmado que recusa já está no ADR-039 e no `60604` | este `STATUS.md` |

---

## O que o motor é, em resumo

Componente reusável que padroniza fluxo transacional em APIs e serviços sobre banco relacional —
**PostgreSQL primeiro** —, falando com o banco **só por stored procedure**. **O motor conduz a
transação, a aplicação decide o negócio, a `spt` faz o ACID.** A régua da construção é a do NQuantic
3.0.0: um desenvolvedor pleno deduz onde cada coisa está.

| Peça | Como ficou |
|---|---|
| Plataforma | **.NET 10 só**; um assembly e um pacote, `Bks.Engine` [ADR-033, ADR-034] |
| Banco | **PostgreSQL / Supabase** por padrão, conexão direta, escolhido por chave nas options [ADR-015, ADR-035] |
| Entregável | pacote no GitLab Package Registry **mais** scripts SQL em artefato da mesma release [ADR-045] |
| Antes do pipeline | identidade na sessão e autorização por transação [ADR-017, ADR-038] |
| Pipeline | `[10]` validação pura · `[20]` idempotência (executor transacional) · `[40]` executor · `[50]` crítica ou não [ADR-039, 040, 043, 030] |
| Executor | transacional ou direto; cada ação envolve a `spt`; o efeito depois da `spt` não muda o resultado [ADR-039, ADR-029] |
| Modos | completo, avaliação, pendente com decisão posterior [ADR-039, ADR-042] |
| Actions | `Validate` · `Execute` · `Confirm` · `Cancel` — bitmask; `Register` interno, só no executor transacional [ADR-007, ADR-050] |
| Quem decide | quem executou, com o mesmo cabeçalho; a decisão repetida devolve o desfecho [ADR-019] |
| Registro | `bks.business_log`, fonte de verdade do desfecho, mais a chave e a trilha; sem journal [ADR-016, ADR-049] |
| Compensação | disparada pela base do executor; como compensar é da `spt` e do executor [ADR-039] |
| Erro | dois eixos, coleção, reportável em toda saída pública [ADR-009, ADR-023] |
| Telemetria | Semantic Conventions, `bks.tenant.id` no recurso, composta pelo motor a pedido do cliente [ADR-020, ADR-039] |

---

## Decisões fechadas

| ADR | O que fecha |
|---|---|
| ADR-001 | sessão, options, prefixo `Bks` — **parcialmente superseded pelos ADR-017 e 039** |
| ADR-002 | procedure-only, contrato fixo de `spt` — **parcialmente superseded pelos ADR-014, 015 e 033** |
| ADR-003 | etapas, idempotência, actions, máquina de estados, journal — **parcialmente superseded pelos ADR-005, 007, 014, 016, 019 e 043; ajustado pelos ADR-039, 040 e 051** |
| ADR-004 | modelos sem de-para, envelope, replay, NSU — **parcialmente superseded pelos ADR-009 e 015** |
| ADR-005 | escopo transacional no SQL — **parcialmente superseded pelo ADR-039** (quem chama o `Cancel`) |
| ADR-006 | envelope com `data` único |
| ADR-007 | `Register` implícito — **ajustado pelo ADR-050** |
| ADR-008 | duas plataformas — **substituído pelo ADR-034** |
| ADR-009 | erro — **parcialmente superseded pelo ADR-017** |
| ADR-010 | log em dois campos — **parcialmente superseded pelo ADR-016** |
| ADR-011 | o cliente encadeia — **superseded pelo ADR-039** |
| ADR-012 | três documentos — **substituído pelo ADR-034** |
| ADR-013 | detalhe de linguagem contra regra — **ajustado pelo ADR-022** |
| ADR-014 | segunda colheita — **parcialmente superseded pelos ADR-020, 039, 040, 042, 043 e 044** |
| ADR-015 | PostgreSQL e o layout da `spt` |
| ADR-016 | log como fonte de verdade — **parcialmente superseded pelo ADR-019** |
| ADR-017 | segurança dentro do motor — **ajustado pelo ADR-038** |
| ADR-018 | namespaces e guardas — **parcialmente superseded pelos ADR-020, 034 e 044** |
| ADR-019 | quem decide, decisão repetida |
| ADR-020 | telemetria composta — **ajustado pelo ADR-022** |
| ADR-021 | comentário sem ponteiro; README sem SDD |
| ADR-022 | fronteira API × SDK do OpenTelemetry por papel |
| ADR-023 | reportável em toda saída; exceção tipada |
| ADR-024 | `[50]` crítica ou não — **parcialmente superseded pelo ADR-030** |
| ADR-025 | spans internos |
| ADR-026 | estorno — ajustado pelo ADR-030 |
| ADR-027 | pânico no Go — sem efeito desde o ADR-034 |
| ADR-028 | registro por tipo ou fábrica — **superseded pelo ADR-039** |
| ADR-029 | efeito depois da `spt` não muda o resultado — **parcialmente superseded pelo ADR-039** (saem os ganchos) |
| ADR-030 | `[50]` crítica com estorno automático |
| ADR-031 | abstrações de DI e options só em `Hosting` |
| ADR-032 | Go publicado — **substituído pelo ADR-034** |
| ADR-033 | um assembly, um pacote — ajustado pelo ADR-035 |
| ADR-034 | só .NET 10 |
| ADR-035 | banco por chave — **parcialmente superseded pelo ADR-039** (runner) |
| ADR-036 | idempotência configurável — **superseded pelo ADR-040** |
| ADR-037 | API de exemplo — **ajustado pelo ADR-041** |
| ADR-038 | portas `IBks` |
| **ADR-039** | **terceira colheita: executor obrigatório e composição tipada** |
| **ADR-040** | **idempotência do motor, no banco, com cache só lido** |
| **ADR-041** | **release 1.0.0 com F1 a F5, pacote documental e critérios de construção** |
| **ADR-042** | **modo pendente** |
| **ADR-043** | **a `[30]` sai** |
| **ADR-044** | **uma base tipada por etapa** |
| **ADR-045** | **publicação, scripts em artefato separado e migrações** |
| **ADR-046** | **API de exemplo em três domínios** |
| **ADR-047** | **forma da composição e da sessão** |
| **ADR-048** | **a sessão alinhada ao NQuantic 3.x: replay, telemetria, escopo e exposição** |
| **ADR-049** | **o esquema SQL alinhado ao NQuantic 3.x: sem journal separado, schema `bks`, estorno no `Execute`** |
| **ADR-050** | **o bit `Register` segue o tipo do executor; a `spt` que persiste recusa a chamada sem ele** |
| ADR-051 | os passos da recuperação vêm da trilha da chave |
| **ADR-052** | **o contrato das rotinas e da `spt` fechado para as TASKs do esquema** |

---

## Onde estão as coisas

| O que | Onde |
|---|---|
| **Contexto consolidado** | `docs/canonical/CONTEXT.md` — **v17, rascunho**, defasado pelo ADR-052 |
| PRD | `docs/canonical/PRD-bks-motor-sdk.md` — **v11, rascunho** |
| Versões anteriores | `docs/history/` — CONTEXT v1 a v16, PRD v1 e v3 a v10, FEATs de guardas v1 |
| Specs | `specs/features/FEAT-guardas-de-arquitetura.md` e `specs/features/FEAT-composicao-e-sessao.md` — **concluídas**; os dois `TEST` aprovados. `specs/features/FEAT-esquema-sql.md` — **concluída**; o `TEST` aprovado, com 21 cenários e 14 bordas |
| Documentos normativos | `docs/canonical/PACOTES.md` (sem o cache distribuído; DI, `Npgsql` e `Testcontainers.PostgreSql` com versão) e `docs/canonical/VOCABULARIO.md` (32 tipos, 17 `entregue`) |
| Código | `app/dotnet/` — solution, API de exemplo em `samples/Bks.Engine.Sample.Api/`, `Bks.Engine` com a composição em `Hosting/` e `Diagnostics/`, o resultado em `Sessions/Results/`, a sessão em `Sessions/`, as portas em `Extensibility/`, a abertura em `Internal/Session/`, as portas internas em `Internal/Ports/` e a política do PostgreSQL em `Internal/Database/PostgreSql/`, e `Internal/` no layout do 3.0.0; `Bks.Engine.Tests` com o leitor de documentos, as guardas de pureza de domínio, fronteira de transporte, pureza de porta, superfície pública, baseline de pacotes, orçamento de comentário e vocabulário |
| Scripts SQL | `app/sql/postgresql/` — `tables/`, `functions/`, `procedures/`, `version/`, `verify/`, `templates/`, `samples/` e `migrations/` vazia; o roteiro em `app/sql/README.md` |
| Tasks | `specs/tasks/TASK-001` a `TASK-058` — todas concluídas; índice do esquema em `specs/tasks/INDEX-esquema-sql.md` |
| Decisões | `decisions/ADR-001.md` a `ADR-052.md` |
| Material bruto | `docs/input/notas/` — doze notas; `ADOCAO-NQUANTIC-V3-2.md` é a quarta colheita |
| Auditoria da consolidação | `docs/prompts/prompt-canonize-2026-11-16.md` |
| Motor de referência | `X:/2brains/repos/w3/nquantic` — colhido até o motor 3.3.0 (tag `v3.3.0`, `63f89e7`), as ADR-078 a 114 NQ e o parecer de 2026-11-08 |

---

## Nota sobre acentuação

Os ADRs de 001 a 007 e o `JOURNAL.md` até 2026-09-08 estão sem acentuação. O material de 2026-09-09
em diante segue a grafia correta. Converter o material antigo é decisão do autor.
