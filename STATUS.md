# STATUS (estado do projeto) — bks-motor-sdk

> Ponto de entrada do projeto. Leia só este arquivo para saber onde as coisas estão e o que fazer
> a seguir. Atualizado pelo `/save` ao fim de cada sessão; lido pelo `/brain`.
>
> Última atualização: 2026-12-14, no branch `dev-1.0.0`: T-16 a T-21 commitadas (T-21 em `d6e0b4b`); aguardando decisão do autor sobre o que corrigir antes da tag

---

## Em uma frase

**O motor conduz a transação inteira no PostgreSQL e está completo para o 1.0.0.** Cobre compensação, reenvio,
a pendente com decisão posterior, a recuperação, a chave presa, o estorno, a validação da entrada, o
pós-processamento com estorno automático, a avaliação e a própria telemetria. A revisão independente
do 1.0.0 foi feita e os achados aprovados estão corrigidos. A publicação local, o pacote documental e a
arquitetura estão prontos. A avaliação final deu 82,0, 74,5 e 77,0, abaixo da meta de 85; falta o autor decidir
o que corrigir antes da tag.

---

## Fase atual

**Fechamento do 1.0.0: as T-15 a T-20 estão concluídas; a T-21 rodou e aguarda decisão.** O autor pediu, em 2026-12-13, para concluir o
motor até a tag `v1.0.0` preparada localmente (T-15 a T-22), parando em cada aprovação. O push da tag e a
publicação no registry ficam para aval posterior.

A T-16 rodou dois revisores separados, só de leitura, e juntou os achados em `outputs/run/revisao-1.0.0.md`:
2 bloqueantes, 9 importantes e 16 sugestões. O autor aprovou os bloqueantes, os importantes, quatro sugestões
de documentação e o item `A13` do backlog. A T-17 corrigiu todos, com teste de regressão para cada achado de
código. A verificação final, com o Docker no ar:

- `dotnet build --no-incremental`: `0 Aviso(s)` · `0 Erro(s)`
- `dotnet test`: `total: 1086` · `falhou: 0` · `ignorados: 0`

O que mudou no comportamento:
- só o cancelamento do token da chamada sobe como exceção; o resto, o tempo limite de um cliente HTTP
  incluído, vira `50002`, e antes do commit do `Execute` conclui a chave em 3;
- a decisão grava na trilha o desfazer que falhou;
- a saída de tipo valor herda a do `Execute`;
- o reenvio do cancelamento pedido é sucesso;
- a métrica da abertura leva o canal resolvido;
- o `ToString` do cabeçalho esconde a credencial;
- a procedure nova `bks.spx_grant_runtime` separa o dono do papel de runtime.

| Peça | Estado |
|---|---|
| CONTEXT | **v29**, rascunho, de 2026-12-14; **defasado pela emenda da regra 16 da decisão** |
| Revisão do 1.0.0 | `outputs/run/revisao-1.0.0.md`, com o resultado da T-17 |
| Plano de fechamento | `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md`; T-00 a T-20 concluídas, T-21 aguardando decisão |
| Avaliação final (T-21) | `outputs/maintainability/*_2026-12-14.html`, com os backlogs ao lado; motor 82,0, API de exemplo 74,5, SQL 77,0, todos em Bom e sem premissa violada; fundamentação v3 em `outputs/references/`; build e testes não rodaram de novo, a evidência é a suíte de `7c65fb2` (`total: 1093` · `falhou: 0`), com código igual |
| Arquitetura (T-20) | `outputs/ARCH-bks-motor-sdk.md`, com os diagramas `outputs/arquitetura/motor.html` e `execucao.html`; padrão de construção em `brain/engineering/padrao-de-construcao.md` |
| Publicação (T-18) | `Version` 1.0.0 no `.csproj`; `.gitlab-ci.yml` na raiz; `pack` e arquivo de scripts ensaiados localmente, nada publicado; suíte `total: 1090` · `falhou: 0` |
| Pacote documental (T-19) | README no roteiro de uso, `DEBUG.md`, `CHANGELOG.md`, README da API de exemplo e `outputs/treinamento/`, com 9 módulos de até 1 h; a API de exemplo enriquece o trace sem pacote novo; suíte `total: 1093` · `falhou: 0` |
| PRD (documento de requisitos do produto) | **v14**, rascunho, de 2026-12-01, sobre o CONTEXT v22 |
| FEATs das guardas, composição, esquema SQL, 4a, reenvio e cache, 4c-1, 4c-2, 4d e telemetria | **concluídas**: TASKs 001 a 171 |
| FEATs da publicação e da documentação | a especificar |

---

## O que trava

### Sem push

Tudo até a T-21 está commitado no `dev-1.0.0`; a T-21 é o `d6e0b4b`. O push espera o pedido do autor.

### Comportamentos que o guia de debug achou

Ao conferir o guia contra o código, apareceram cinco pontos de comportamento. Nenhum foi mudado na T-19, que é
de documentação; o guia descreve cada um como fato do código. O autor decide se algum vira correção antes da
tag:
- o `CancelPendingAsync` aceita a pendente cuja compensação falhou e chama o `Cancel` de novo, enquanto a
  recuperação diz que ela não tem ação permitida;
- quando o desfazer automático falha depois do `Confirm`, a chave fica em 2 e o reenvio devolve sucesso,
  embora o cliente tenha recebido a falha;
- com `timeout_seconds` zero, a chave presa em 1 nunca vira `ExecutionUnknown` e não há rota para encerrá-la;
- o `50500` perde o `sqlstate` e o `routine` que a `spt` devolve no `p_error`;
- reaplicar os scripts desfaz parte do que a `bks.spx_grant_runtime` fez, e ela precisa rodar de novo.

### Canônico defasado pela emenda da decisão

O CONTEXT v29 é anterior à emenda da regra 16 da `FEAT-pendente-decisao.md`, que tornou sucesso o reenvio
do cancelamento pedido. As mudanças de comportamento da T-17 também não estão nele: o cancelamento que não é
da chamada, a procedure de papéis e o canal resolvido na métrica. Destrava com o `/bks:canonize`.

### Desvio da especificação da transação

A regra 65 da especificação de feature da transação, a 4a, manda propagar toda `OperationCanceledException`.
Desde a T-17, só propaga a do token da chamada, como a 4d já fazia no pós-processamento. A especificação não
foi emendada; o desvio está no resultado da T-17.

### Decisão do autor em aberto

Medir ou não o caminho do desfazer, doze métodos entre a sessão e o runner, fora do teto de sete saltos, como a
compensação.

### Desalinhamentos conhecidos

O PRD está na v14, sobre o
CONTEXT v22. O `VOCABULARIO.md` tem duas linhas antigas que a guarda de escrita acusa, com siglas sem
definição; não foram tocadas. A `bks-dotnet-solutions` acumula cinco aprendizados sem aplicar, o da telemetria
incluído.

### Avaliação final abaixo da meta de 85

O `/bks:maintainability` de 2026-12-14, sobre o `8e8931a`, deu o motor 82,0 (era 58,5), a API de exemplo
74,5 (era 65,0) e o SQL 77,0 (era 64,5). Os três estão em Bom, sem P0 nem P1, e a régua não mudou.
O autor decide o que corrigir antes da tag:
- **Motor, para 85,0:** renomear os resíduos de nome (+2,0) e unificar fonte e medidor da telemetria,
  fechando com erro o span da chamada ao banco quando o runner lança (+1,0).
- **Recomendado antes da tag:** a abertura da sessão relança toda `OperationCanceledException`, contra o
  que o `CHANGELOG.md` promete, e um teste fixa isso. Depois de publicado, corrigir muda comportamento.
- **API de exemplo, para 86,0:** cache como parâmetro do handler e com expiração; conferência do template
  por varredura das `spt`; tipo de validação nas três transações do pagamento; regra do valor positivo
  numa função; porquês no ARCHITECTURE e README completo.
- **SQL, para 88,0:** README sem a lista de mudanças e ADR do modelo de papéis; deploy fechado (assinatura
  completa no `verify.sql`, nome de migração, instalação, rollback, sem os 8 `DROP` mortos); um
  procedimento por modo da chave; `spt` de leitura do exemplo no template.

O mapa do kit lê `CREATE TABLE IF NOT EXISTS` como tabela `if`; o defeito é do `app_map.py`, a reportar no kit.

### Fora do repositório, com o autor

- **`prj-bks-kit`:** o merge de `feat/repertorio-bks` e `feat/txc-motor` na `main` e o push; o eval
  `claude plugin eval . --case 'dotnet-*'` roda pelo terminal do autor.
- **Limpeza:** apagar `X:\pip-tmp2\claude-eval-scH8Wl` e
  `prj-bks-kit\evals\results\2026-12-01T13-23-29-496Z`.
- **`bks-harness`:** o commit `24dafd9` está em `dev-v1`, na versão 3.1.0; o push é do autor.
- **NQuantic:** o `app/dotnet/nq-sdk/ARCHITECTURE.md` corrigido ficou sem commit, ao lado de mudanças do
  autor no `STATUS.md` e no `JOURNAL.md` dele.
- **claude.ai:** a cópia sincronizada da `bks-dotnet-solutions` foi movida para
  `X:/Claude/skills-archive/2026-12-01/synced/`; volta se continuar nas configurações do claude.ai.

### Docker para a suíte SQL

Os testes de `Sql/`, do adaptador e de ponta a ponta sobem `postgres:18-alpine` pelo Testcontainers. Sem o
Docker Desktop no ar, eles caem com `DockerUnavailableException`. O Docker Desktop não sobe sozinho com o
Windows; o executável fica em `%LOCALAPPDATA%\Programs\DockerDesktop\Docker Desktop.exe`. Em 2026-12-10, com o Docker no ar, o pipe padrão `docker_engine` respondeu com erro 500; a suíte
rodou com `DOCKER_HOST=npipe://./pipe/dockerDesktopLinuxEngine`, o pipe do contexto `desktop-linux`.

### Hooks do kit

- O `dod_docs.py` procura README e ARCHITECTURE pelo nome no `git status --porcelain`, e uma pasta inteira
  fora do git aparece como uma linha só. A correção no kit é `git status --porcelain -uall`.
- O guarda de escrita recusa tipo público novo enquanto o README e o ARCHITECTURE não forem tocados na
  mesma entrega; documente antes de criar o arquivo.
- O guarda de segredo recusa comando de shell que contém um ponto seguido de `Key` ou `key`; passe código
  assim por script num arquivo.
- O guarda de escrita PT-BR não tem script no repositório; a TASK-142 usou o `writing_guard.py` do plugin
  `bks`, sem `.bks/siglas-conhecidas.txt`.

### Harvest pendente

O projeto tem ADR ou caso mais novo que o último `/bkhar:harvest`, de 2026-11-17. Não bloqueia nada.

## Próximo passo

Em ordem, para retomar daqui:

1. **Decidir o que corrigir antes da tag.** Três caminhos, a partir dos backlogs de 2026-12-14 em
   `outputs/maintainability/`:
   - mínimo recomendado: o cancelamento na abertura da sessão, que hoje contradiz o `CHANGELOG.md`;
   - motor a 85: o mínimo mais os resíduos de nome e a telemetria numa fonte e num medidor só;
   - lista completa das três aplicações, até 85 ou mais em todas;
   - ou fechar o 1.0.0 com as notas como estão.
2. **Decidir os cinco comportamentos do guia de debug** (seção acima): quais viram correção antes da tag.
   Convém decidir junto com o passo 1, porque as correções entram no mesmo lote.
3. **Corrigir o que foi aprovado** nos passos 1 e 2, pelo `/bks:loop`, com teste de regressão em cada item;
   verificar com `dotnet build --no-incremental` e `dotnet test` com o Docker no ar; commit.
4. **Reavaliar só as aplicações tocadas** com o `/bks:maintainability`, se a meta de 85 for mantida.
5. **Decidir o destino da publicação:** o `origin` é o GitHub e a pipeline é do GitLab.
6. **`/bks:canonize`**, para levar a emenda da regra 16 e as T-17 em diante ao CONTEXT.
7. **T-22:** `/bks:save` e a tag `v1.0.0` preparada localmente, sem push.
8. **Push e publicação**, só com o aval do autor.

## Decisões desta sessão

| Decisão | Onde ficou |
|---|---|
| Na métrica, o código de transação sem registro entra como `unregistered` | ARCHITECTURE, seção 9 |
| A T-17 corrige os bloqueantes, os importantes e quatro sugestões de documentação da revisão, mais o `A13`; o `C15` fica como dívida | `outputs/run/revisao-1.0.0.md` |
| Só o cancelamento do token da chamada sobe como exceção, em todo o motor | ARCHITECTURE, seções 8 e a da compensação; resultado da T-17 |
| Cancelar a pendente é sucesso também no reenvio sem saída; a cancelada pela compensação segue com `60999` | `FEAT-pendente-decisao.md`, regra 16 |
| O dono roda `bks.spx_grant_runtime` no deploy, e a aplicação conecta com o papel de runtime | `app/sql/README.md` |
| A T-21 manteve a divisão em três aplicações e o limiar do A4 de 2026-12-01; a fundamentação saiu como v3 | `docs/prompts/prompt-maintainability-2026-12-14.md` |


## O que o motor é, em resumo

Componente reusável que padroniza fluxo transacional em APIs e serviços sobre banco relacional —
**PostgreSQL primeiro** —, falando com o banco **só por stored procedure**. **O motor conduz a
transação, a aplicação ou a `spt` decide o negócio, conforme o código, e a `spt` faz o ACID.** A régua da construção é a do NQuantic
3.0.0: um desenvolvedor pleno deduz onde cada coisa está.

| Peça | Como ficou |
|---|---|
| Plataforma | **.NET 10 só**; um assembly e um pacote, `Bks.Engine` [ADR-033, ADR-034] |
| Banco | **PostgreSQL / Supabase** por padrão, conexão direta, escolhido por chave nas options [ADR-015, ADR-035] |
| Entregável | pacote no GitLab Package Registry **mais** scripts SQL em artefato da mesma release [ADR-045] |
| Antes do pipeline | identidade na sessão e autorização por transação [ADR-017, ADR-038] |
| Pipeline | `[10]` validação pura · `[20]` idempotência, ligada no catálogo · `[40]` executor · `[50]` crítica ou não, pelos `ADR-039`, `ADR-040`, `ADR-043`, `ADR-030` e `ADR-054` |
| Executor | uma base só, `Validate`, regra, `Execute` e `Confirm`, ou `Cancel` na falha; o catálogo diz se a regra é da aplicação ou da `spt`; o efeito depois da `spt` não muda o resultado, pelos `ADR-039`, `ADR-029` e `ADR-054` |
| Modos | completo, avaliação, pendente com decisão posterior [ADR-039, ADR-042] |
| Actions | `Validate` · `Execute` · `Confirm` · `Cancel` — bitmask; `Register` interno, ligado pela coluna `writes_log` do catálogo, pelos `ADR-007` e `ADR-054` |
| Quem decide | quem executou, com o mesmo cabeçalho; a decisão repetida devolve o desfecho [ADR-019] |
| Registro | `bks.business_log`, fonte de verdade do desfecho, mais a chave e a trilha; sem journal [ADR-016, ADR-049] |
| Compensação | disparada pela base do executor; como compensar é da `spt` e do executor [ADR-039] |
| Erro | dois eixos, coleção, reportável em toda saída pública [ADR-009, ADR-023] |
| Telemetria | Semantic Conventions, `bks.tenant.id` no recurso, composta pelo motor por `AddBksEngineTelemetry`; um span por operação e seis instrumentos [ADR-020, ADR-039] |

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
| ADR-009 | erro — **parcialmente superseded pelo ADR-017; ajustado pelos ADR-055 e 056; completado pelo ADR-059** |
| ADR-010 | log em dois campos — **parcialmente superseded pelo ADR-016** |
| ADR-011 | o cliente encadeia — **superseded pelo ADR-039** |
| ADR-012 | três documentos — **substituído pelo ADR-034** |
| ADR-013 | detalhe de linguagem contra regra — **ajustado pelo ADR-022** |
| ADR-014 | segunda colheita — **parcialmente superseded pelos ADR-020, 039, 040, 042, 043 e 044** |
| ADR-015 | PostgreSQL e o layout da `spt` |
| ADR-016 | log como fonte de verdade — **parcialmente superseded pelo ADR-019; completado pelo ADR-060** |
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
| `ADR-050` | o bit `Register` segue o tipo do executor — **superseded pelo `ADR-054`** |
| ADR-051 | os passos da recuperação vêm da trilha da chave |
| ADR-052 | o contrato das rotinas e da `spt` fechado para as TASKs do esquema |
| **ADR-053** | **a transação em quatro FEATs e o contrato do executor** — parcialmente superseded pelo `ADR-054` |
| **`ADR-054`** | **um executor só, e o catálogo decide log, idempotência e onde mora a regra** |
| **`ADR-055`** | **a causa do cancelamento é `Infrastructure`, e o erro da aplicação tem origem `Application`** — completado pelo `ADR-057` |
| `ADR-056` | o erro da `spt` leva a fonte que ela declarou, por um construtor interno |
| `ADR-057` | o cancelamento da chamada tem o código `50203` |
| `ADR-058` | os nomes públicos da mensagem e da semente ficam; o `From` passa a ser genérico |
| `ADR-059` | os códigos de erro do motor viram constantes públicas antes do 1.0.0 |
| `ADR-060` | a chave e a trilha não têm chave estrangeira; quem limpa remove as duas juntas |
| `ADR-061` | o NSU do log se chama `TransactionSeqLogId` e viaja no contexto na decisão; completa o ADR-053 — o `BksPendingKey` renomeado pelo `ADR-062` |
| **`ADR-062`** | **recuperação, encerramento da chave presa e estorno como operações do motor** |
| **`ADR-063`** | **o estorno automático pelo `Cancel` com o estado esperado, e a chave que passa a falha** |
| **`ADR-064`** | **a forma do pós-processamento, da validação e da avaliação na 4d** |

---

## Onde estão as coisas

| O que | Onde |
|---|---|
| **Contexto consolidado** | `docs/canonical/CONTEXT.md` — **v29, rascunho**, defasado pela emenda da regra 16 e pelas T-17 a T-21; critério em `docs/prompts/prompt-canonize-2026-12-14.md` |
| Plano de fechamento | `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md` |
| PRD | `docs/canonical/PRD-bks-motor-sdk.md` — **v14, rascunho**, sobre o CONTEXT v22 |
| Versões anteriores | `docs/history/` — CONTEXT v1 a v21, PRD v1 e v3 a v12, FEATs de guardas v1 |
| Specs | `specs/features/FEAT-guardas-de-arquitetura.md` e `specs/features/FEAT-composicao-e-sessao.md` — **concluídas**; os dois `TEST` aprovados. `specs/features/FEAT-esquema-sql.md` — **concluída**; o `TEST` aprovado, com 21 cenários e 14 bordas. `specs/features/FEAT-idempotencia-replay-cache.md` e o `TEST` dela — **concluídos** em 2026-12-03. `specs/features/FEAT-pendente-decisao.md` e `specs/features/FEAT-recuperacao-estorno.md`, com os `TEST` delas — **concluídos**. `specs/features/FEAT-validacao-posprocessamento-avaliacao.md` e o `TEST` dela — **aprovados** em 2026-12-10 |
| Documentos normativos | `docs/canonical/PACOTES.md` (sem o cache distribuído; DI, `Npgsql` e `Testcontainers.PostgreSql` com versão) e `docs/canonical/VOCABULARIO.md` (34 tipos, 28 `entregue`) |
| Código | `app/dotnet/` — solution, API de exemplo em `samples/Bks.Engine.Sample.Api/`, `Bks.Engine` com a composição em `Hosting/` e `Diagnostics/`, o resultado em `Sessions/Results/`, a sessão em `Sessions/`, as portas em `Extensibility/`, a abertura em `Internal/Session/`, as portas internas em `Internal/Ports/` e a política do PostgreSQL em `Internal/Database/PostgreSql/`, e `Internal/` no layout do 3.0.0; `Bks.Engine.Tests` com o leitor de documentos, as guardas de pureza de domínio, fronteira de transporte, pureza de porta, superfície pública, baseline de pacotes, orçamento de comentário e vocabulário |
| Scripts SQL | `app/sql/postgresql/` — `tables/`, `functions/`, `procedures/`, `version/`, `verify/`, `templates/`, `samples/` e `migrations/` vazia; o roteiro em `app/sql/README.md` |
| Tasks | `specs/tasks/TASK-001` a `TASK-171`, todas concluídas; a telemetria no `INDEX-telemetria.md`, a 4d no `INDEX-validacao-posprocessamento-avaliacao.md`; índices da 4a em `INDEX-transacao-executor.md` e `INDEX-correcoes-4a.md`, do reenvio e cache em `INDEX-idempotencia-replay-cache.md`, da 4c-1 em `INDEX-pendente-decisao.md` e da 4c-2 em `INDEX-recuperacao-estorno.md` |
| Decisões | `decisions/ADR-001.md` a `ADR-064.md` |
| Material bruto | `docs/input/notas/` — doze notas; `ADOCAO-NQUANTIC-V3-2.md` é a quarta colheita |
| Auditoria da consolidação | `docs/prompts/prompt-canonize-2026-12-02.md` |
| Pareceres de manutenibilidade | `outputs/maintainability/`, de 2026-11-24, 2026-12-01 e 2026-12-14, os backlogs de 2026-12-14, o `backlog-1.0.0.md` e os mapas em `map/`; critério em `docs/prompts/prompt-maintainability-2026-12-14.md`, e os scripts de medição em `docs/prompts/maintainability-tools/` |
| Fundamentação | `outputs/references/bks-motor-sdk_fundamentacao_v3_2026-12-14.html` e o catálogo JSON ao lado; a v1 e a v2 seguem na mesma pasta |
| Divergências entre o kit e o motor | `outputs/run/divergencias-kit.md`, aplicadas |
| Motor de referência | `X:/2brains/repos/w3/nquantic` — colhido até o motor 4.0.0 (tag `v4.0.0`, `3177b08`), as decisões 078 a 114, 122 e 123 do NQuantic e o parecer de 2026-11-08 |

---

## Nota sobre acentuação

Os ADRs de 001 a 007 e o `JOURNAL.md` até 2026-09-08 estão sem acentuação. O material de 2026-09-09
em diante segue a grafia correta. Converter o material antigo é decisão do autor.
