---
projeto: bks-motor-sdk
version: 14
baseado_em: docs/canonical/CONTEXT.md (v22)
status: rascunho
atualizado: 2026-12-01
---

# PRD (documento de requisitos do produto) — bks-motor-sdk

**Status:** Rascunho
**Versão:** 14
**Owner:** Fabio (autor)
**Criado:** 2026-09-09
**Atualizado:** 2026-12-01

> **Documento único.** §5 traz o comportamento; §5b, a forma .NET. Todo requisito rastreia para uma
> seção do `docs/canonical/CONTEXT.md` (v22) ou para um ADR, citado nas tabelas de rastreio. Onde o contexto é omisso, o ponto aparece
> em §12 — nunca preenchido por inferência.
>
> **Numeração.** Os códigos são R (requisito funcional), RN (forma .NET), NF (não funcional), A
> (risco ou assunção) e F (marco de entrega). Nenhum número é reusado. Requisito que caiu fica na tabela com a marca **revogado**
> e o ADR que o derrubou; requisito novo recebe número novo.

---

## 0. O que mudou desde a v13

A v13 nasceu do CONTEXT v21. A v22 absorveu as duas decisões que o autor fechou ao aprovar o backlog de
melhoria até o 1.0.0 e registrou como aplicadas no kit as divergências com as skills. Nada muda o recorte
em FEATs. Os códigos como constantes e as duas correções de recurso entram na emenda da 4a, antes da 4b; a
decisão sobre a chave e a trilha só vai à documentação.
[CONTEXT §O que mudou desde v21; `docs/history/CONTEXT-v21-2026-12-01.md`]

<!-- bks-escrita: ignorar -->

| Eixo | v13 | v14 | Requisito | Fonte |
|---|---|---|---|---|
| Códigos de erro do motor | literais nas fábricas internas; a tabela só no `ARCHITECTURE.md` | **constantes públicas** num tipo estático, um nome por código, usadas pelas fábricas; fora os da `spt` e os do exemplo; código novo da 4b em diante nasce na constante | RN50, R133 | ADR-059 |
| Chave e trilha | sem chave estrangeira, sem o porquê escrito | sem chave estrangeira **por decisão**; quem limpa remove a chave e a trilha dela na mesma transação de banco | R63, A2 | ADR-060 |
| Recurso assíncrono | o `SchemaReader` bloqueia; nenhum `await` usa `ConfigureAwait(false)` | **sem bloqueio síncrono** e `ConfigureAwait(false)` em todo `await` do motor, antes da 4b | NF38 | CONTEXT §Divergências com skills; backlog C3 e C4 |
| Divergências com skills | dois aprendizados à espera do kit | aplicados no kit 1.3.0; resta a exceção do `IOptions<T>` | — | CONTEXT §Divergências com skills |

<!-- /bks-escrita -->

A v13 está em `docs/history/PRD-v13-2026-12-01.md`, com o que mudou desde a v12.

---

## 1. Problema

Toda API e todo serviço que executa transação sobre banco relacional reescreve, projeto a projeto, o
mesmo conjunto. São um fluxo de etapas, um contrato de chamada ao banco, um controle de estado da
transação, uma guarda de idempotência, a identidade de quem chama e a instrumentação de rastreio.
Cada reescrita é uma chance nova de divergir: no formato do erro, na ordem das etapas, no que é
persistido. Diverge também no que acontece quando o processo cai entre o commit e a resposta, e em
quem pode decidir uma transação já executada.

Quem paga o custo é o próprio time de desenvolvimento: não há um lugar único onde a regra do fluxo
transacional esteja escrita e verificada, e cada solução carrega sua própria variante.
[CONTEXT §Propósito do produto, §Usuários]

## 2. Objetivo

**Objetivo primário:** entregar um componente reusável que padroniza o fluxo transacional de APIs e
serviços sobre banco relacional — **PostgreSQL primeiro** —, falando com o banco somente por stored
procedure, sob um contrato único. [CONTEXT §Propósito do produto, §O banco]

**Objetivo estrutural:** o componente é **um só pacote .NET 10**, `Bks.Engine`, publicado como
**versão 1.0.0 completa**, e o banco é escolhido por configuração sem aparecer no resto da superfície
pública. [CONTEXT §A plataforma, §A escolha do banco, §A entrega 1.0.0]

**Objetivos secundários:**

- fluxo em etapas de ordem fixa, com pontos de extensão tipados [CONTEXT §Steps]
- **uma forma só de escrever transação**: o executor do motor conduz a cadeia de actions e a
  compensação; a aplicação escreve a regra [CONTEXT §O que o motor dá, §O executor]
- ciclo de vida explícito da transação, com estado durável, recuperação, decisão posterior e
  compensação [CONTEXT §Ciclo de vida, §Modos de execução, §Recuperação e estorno]
- idempotência ligada por código no catálogo, com replay barato [CONTEXT §A idempotência, §Replay]
- segurança injetável, à espera de uma API-ACL futura, sem prender o motor a um provedor
  [CONTEXT §Segurança]
- observabilidade embutida: o motor mede e rastreia sem a aplicação montar span à mão
  [CONTEXT §Steps, §Telemetria]
- **dedutibilidade**: um desenvolvedor pleno deduz onde cada coisa está e o que acontece em cada
  etapa [CONTEXT §O que o motor dá, §Usuários]

### Métrica de sucesso

Duas verificações, ambas no fechamento do release [CONTEXT §A entrega 1.0.0]:

1. **Funcional, binária:** uma solução consumidora executa uma transação completa — `Execute` com
   `Confirm`, replay, pendente decidida depois, decisão repetida, compensação, estorno e recuperação —
   usando só o **pacote publicado** e o **artefato de scripts** da mesma release, sobre PostgreSQL.
2. **Manutenibilidade:** o `/bks:maintainability` sobre o `Bks.Engine`, com a rubrica do parecer do
   NQuantic (NQ), dá **85 ou mais**.

## 3. Público-alvo

O consumidor é o próprio time de desenvolvimento, não um usuário final. Duas formas de uso, ambas de
primeira classe: [CONTEXT §Usuários]

| Consumidor | Sessão | Origem da identidade |
|---|---|---|
| **API HTTP** | uma por requisição | header da requisição, resolvido pela porta de identidade |
| **Worker / daemon** | uma por unidade de trabalho | o cabeçalho que o Worker monta; o usuário é o próprio serviço |

O motor não presume o modelo de hospedagem: o consumidor pode implementar aplicação síncrona ou
assíncrona, **inclusive baseada em SEDA (arquitetura em estágios guiada por eventos)**.
[CONTEXT §Usuários]

**Persona de leitura:** o desenvolvedor pleno (3 a 5 anos). É a régua do código, do README, do
treinamento e do parecer de fechamento. [CONTEXT §Usuários]

Perfil técnico: quem escreve tanto o código do consumidor quanto a `spt` do negócio — o contrato do
motor atravessa as duas pontas.

## 4. Escopo

### Dentro

- **O componente .NET 10: um assembly e um pacote, `Bks.Engine`, versão 1.0.0** [CONTEXT §A plataforma, §A entrega 1.0.0]
- **Banco escolhido por chave na configuração**, um por motor; PostgreSQL é o padrão e o único da
  1.0.0 [CONTEXT §A escolha do banco]
- **PostgreSQL como dialeto**, com Supabase como alvo de hospedagem e conexão direta [CONTEXT §O banco]
- **Scripts de banco em PostgreSQL**, no schema `bks`: log de negócio, chave de idempotência e trilha,
  catálogo, `spx` e `fcn` auxiliares, o template de `spt` normativo, as `spt` de demonstração, a
  verificação e as `migrations/`
  [CONTEXT §Layout do repositório, §A entrega 1.0.0]
- Pipeline de quatro etapas de ordem fixa, precedido da autorização [CONTEXT §Steps]
- Contrato fixo de `spt` [CONTEXT §O layout da spt]
- Registro tipado por código, catálogo de transações com tempo limite e as declarações de log,
  idempotência e regra na `spt`, e contrato permanente [CONTEXT §Registro, catálogo e contrato]
- **Executor obrigatório**, de base única, que conduz a cadeia de actions de toda transação, gravação ou
  consulta [CONTEXT §O executor]
- Modos completo, avaliação e pendente, com a decisão posterior da pendente [CONTEXT §Modos de execução]
- Portas de identidade, autorização, segredo, cifra, data de referência e cache de idempotência
  [CONTEXT §Portas outbound, §Segurança]
- Máquina de estados, com recuperação, decisão e estorno [CONTEXT §Ciclo de vida]
- Idempotência ligada por código no catálogo, no banco, com cache opcional só lido pelo motor
  [CONTEXT §A idempotência, §Catálogo de transações]
- Registro durável em log, chave e trilha, sem journal separado, com o log como fonte de verdade [CONTEXT §Registro: log, chave e trilha]
- Observabilidade por OpenTelemetry: spans, métricas e composição a pedido do cliente [CONTEXT §Telemetria]
- **Vocabulário normativo com dez guardas executáveis** [CONTEXT §Vocabulário normativo e guardas]
- **Pacote documental**: `README.md`, `ARCHITECTURE.md`, `DEBUG.md`, `CHANGELOG.md`, README da API de
  exemplo, treinamento e diagrama de arquitetura [CONTEXT §A entrega 1.0.0]
- **Publicação**: pacote no GitLab Package Registry, scripts num artefato da mesma release, pipeline de
  publicação [CONTEXT §A entrega 1.0.0]
- API de exemplo para teste manual, fora do pacote [CONTEXT §A API de exemplo]

### Fora

<!-- bks-escrita: ignorar -->

| O que | Por que | Fonte |
|---|---|---|
| Host, interface, ponto de entrada de produção | é componente, não aplicação. A API de exemplo é exceção nomeada, só para teste manual (RN40) | §Escopo/Fora, §A API de exemplo |
| **HTTP de negócio no núcleo** | quem expõe decide o status pela natureza do erro; o adaptador da API-ACL fica numa área própria, confinada pela guarda. O exportador de telemetria é exceção nomeada | §Escopo/Fora, §Telemetria |
| **Go** | revogado; o motor é só .NET 10 | §Escopo/Fora, ADR-034 |
| **SQL Server na 1.0.0** | fase própria, como minor, pela mesma chave | §A escolha do banco, §A entrega 1.0.0 |
| Banco por transação | um banco por motor | §A escolha do banco |
| ORM, SQL ad-hoc | procedure-only vale por construção: nenhuma porta pública leva a conexão | §Escopo/Fora |
| **Runner do consumidor** | o runner é interno | §Escopo/Fora, ADR-039 |
| **Opção de sessão ou de configuração que desligue a idempotência** | a idempotência é declarada por código no catálogo | §Escopo/Fora, ADR-054 |
| **Gravar ou aquecer o cache de idempotência** | o motor só lê; aquecer é do consumidor | §Escopo/Fora, ADR-040 |
| **Regra de negócio na base do executor** | a base conduz a cadeia; a regra é a do consumidor, na aplicação ou na `spt` | §Escopo/Fora, ADR-039, ADR-054 |
| **Governança da pendente** | quem decide e quando, prazo, pendência abandonada, alçada e consulta de pendentes em aberto | §Modos de execução, ADR-042 |
| RPC do Supabase via PostgREST | só expõe `FUNCTION`; a `spt` é `PROCEDURE` | §O banco |
| Adaptador de cofre de credencial, identity provider específico, validação de token própria | a porta existe; a fonte entregue é o host | §Escopo/Fora, §Segurança |
| Implementação de cifra | a porta entra no contrato; o algoritmo vem depois; nenhum marco da 4a a usa | §Portas outbound, ADR-053 |
| Licença, HSM, SQLCLR, objetos `spi` e `spc` | do NQuantic, sem papel aqui | §Escopo/Fora |
| Publicação de evento (broker) | o consumidor tem o log de negócio e publica no próprio host | §Escopo/Fora |
| Scheduler / varredura de transação órfã | o motor entrega a recuperação; a varredura é do host | §Escopo/Fora |
| Retenção e purga da chave e da trilha | serviço à parte, ainda a projetar | §A chave de idempotência e a trilha |
| Migração automática de schema | o consumidor aplica as `migrations/`; o motor não migra nem confere o schema | §Perguntas em aberto (fechadas), ADR-045 |
| Regra de negócio **do motor** | a do consumidor roda na aplicação e/ou na `spt` | §Escopo/Fora, §O papel da spt |
| **Política de exposição de erro** | liberdade total do cliente | §Escopo/Fora |
| Montagem do response | acontece no adapter, fora do pipeline | §Escopo/Fora |
| Modelos de domínio prontos, vocabulário bancário | quem tiver põe no contexto ou no payload | §Escopo/Fora |
| Implementação do provedor de data de referência | a porta é declarada, a implementação é do consumidor | §Escopo/Fora |

<!-- /bks-escrita -->

<!-- bks-escrita: ignorar -->

## 5. Requisitos funcionais

> **Regra de redação desta seção.** Cada requisito descreve **comportamento observável**. Nome de tipo,
> construção de linguagem ou biblioteca vai para §5b, que diz a forma .NET e a que requisito ela se
> liga.

### Sessão e configuração

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R1 | A configuração estática tem: identificador de tenant, timeout de execução, a mensagem/código padrão de falha, os segredos a registrar e a chave de banco. **A string de conexão não faz parte da configuração.** Não há identidade de usuário opcional na configuração: o Worker põe o próprio usuário no cabeçalho. | P0 | §Sessão e configuração, ADR-047 |
| R2 | A configuração estática é única no processo. **A sessão é uma por unidade de trabalho** — uma por requisição na API, uma por unidade de trabalho no Worker —, aberta e descartada pelo consumidor; o descarte fecha a conexão e o escopo. A sessão abre um escopo do contêiner, e o executor e as etapas vivem nele. **Uma conexão serve a sessão**, e o uso concorrente da mesma sessão é recusado com erro de contrato. | P0 | §Sessão e configuração, §Usuários, ADR-039, ADR-053 |
| R3 | ~~O escopo "único no processo" só é aceito quando a identidade de usuário vem da configuração.~~ **Revogado:** não há mais escopo de sessão configurável. | — | ADR-039 |
| R4 | Nem a composição nem a abertura da sessão fazem I/O: o processo sobe com o banco fora do ar. | P0 | §Sessão e configuração, §TXC e composição |
| R5 | A data de referência é resolvida por porta opcional, **uma vez, na abertura da sessão**; sem provedor registrado, fica ausente. | P1 | §Sessão e configuração, ADR-047 |
| R6 | ~~Toda transação carrega chave de idempotência obrigatória; ausente, o motor gera um fallback.~~ **Revogado:** a chave é opcional e o motor não a gera (R124). | — | ADR-053, ADR-054 |
| R124 | **A chave de idempotência é parâmetro opcional da execução** e pertence à transação, não à sessão. Só o código que usa idempotência a exige: nula ou vazia, recusa com erro de contrato, **depois da leitura do catálogo**. No código sem idempotência, a chave informada não é lida. O motor não gera chave. | P0 | §Sessão e configuração, §Registro por código, ADR-053, ADR-054 |
| R7 | O contexto da transação (identidade, rastreio e modo) viaja por parâmetro, nunca por estado ambiente; as portas o recebem inteiro. **É somente leitura para o consumidor e não carrega o retorno da `spt`.** O que não muda entre requisições é configuração; o resto viaja no contexto. | P0 | §TXC e composição |

### Segurança

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R8 | Na abertura da sessão, a porta de identidade converte credencial opaca e cabeçalhos numa identidade (sujeito, tenant, papéis, escopos, claims) e preenche usuário, canal e aprovador. | P0 | §Segurança, §Portas outbound |
| R9 | Por transação, **antes da leitura do catálogo e sem tocar no banco**, a porta de autorização decide se a identidade pode executar aquele código com a máscara de actions pedida. Recebe a identidade, o código e a máscara, não o contexto da transação, e responde sim ou não pelo resultado. É **pré-condição fixa**: o consumidor não a reordena nem a desliga, e a recusa encerra antes de qualquer etapa. | P0 | §A autorização precede o pipeline, ADR-053 |
| R10 | O adaptador padrão de identidade e de autorização é "host confiável": aceita a identidade já resolvida pelo host e autoriza tudo. | P0 | §Segurança |
| R11 | A string de conexão e os demais segredos vêm **só da porta de segredo**, pedida por sessão. O adaptador padrão é um repositório em memória, preenchido na composição com o que foi setado na configuração. O segredo não revela o valor na representação textual. | P0 | §Sessão e configuração, §Segurança |
| R12 | A porta de cifra (cifrar, decifrar, verificar) faz parte do contrato; a 1.0.0 não entrega implementação, e a 4a não a usa. | P1 | §Portas outbound, ADR-053 |
| R13 | Um adaptador externo consegue construir a identidade por conta própria. Nenhum registro de adaptador faz I/O. | P0 | §Segurança |
| R14 | Erro de montagem na composição dispara falha de composição própria, na subida, e **nunca vira resultado**. | P0 | §Segurança, §Registro por código |
| R15 | As portas de auditoria não aceitam valor sensível na assinatura. | P1 | §Segurança |
| R16 | A política de string de conexão é **a do banco escolhido**, registrada pela composição. Para PostgreSQL, **exige SSL**: recusa os modos que o dispensam, salvo com o host local. | P1 | §Segurança, §A escolha do banco, ADR-047 |

### Registro, catálogo e contrato

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R17 | O consumidor registra cada tipo de transação **por código**, num registro tipado que liga a entrada, o envelope, a saída, **a fábrica do envelope**, o executor e as etapas opcionais. **Não há mapeador.** Quem chama só vê "executar o código X com esta entrada"; o envelope fica escondido. | P0 | §Registro por código, ADR-039 |
| R101 | O executor e as etapas são registrados **por tipo** e resolvidos do escopo da sessão. Podem **depender de portas da própria aplicação**, recebidas na construção, com o tempo de vida que o host registrou — por requisição inclusive. O consumidor não escreve fábrica de dependência. | P0 | §Registro por código, ADR-039 |
| R111 | **A fábrica do envelope é obrigatória e pura**: monta o envelope a partir da semente do motor e da entrada. Uma segunda função, opcional, **reidrata** o envelope a partir do que foi gravado, quando o gravado difere do pedido; reidratação que devolve nulo recusa a decisão sem chamar a `spt`. Depois de qualquer das duas, o motor repõe a saída e o estado. Falta de envelope, falta de executor ou código repetido recusam a composição na subida, nomeando o código. | P0 | §Registro por código, ADR-039 |
| R18 | O catálogo de transações guarda código, versão, `spt`, contrato de entrada, contrato de resposta, ativo, **tempo limite da `spt`** e **as três declarações de R128**, com uma linha ativa por código. O nome da `spt` é conferido no formato antes da chamada. É lido **por transação, sem cache**, por consulta direta no adaptador — a única leitura fora de rotina; toda escrita do motor é por procedure. O tempo limite tem padrão de 30 segundos, `0` é sem limite, e o motor o aplica a toda action daquela transação, sem expô-lo na superfície pública. | P0 | §Catálogo de transações, ADR-049, ADR-053, ADR-054 |
| R19 | O contrato é fixo por código: contrato novo exige código novo. A versão só memoiza a conferência; não decide a reidratação de transação antiga. | P0 | §Contrato permanente |
| R20 | O JSON Schema confere **a mensagem, não o envelope**: o contrato de entrada confere o payload que vai à `spt`, e o de resposta, a saída da `spt`, no draft-07. A saída fora do contrato depois do executar compensa; depois do confirmar, devolve o erro com a identidade da transação, porque a confirmada não se desfaz. A conferência é memoizada por (código, versão, tipo). **O batimento usa o nome que o serializador do motor escreve** e é testado contra ele. | P0 | §Contrato permanente, ADR-053 |
| R21 | As actions são executadas por um **runner interno** sobre a `spt`; não há runner do consumidor. A mensagem de cada action é produzida pelo envelope num tipo selado, que recusa texto cru e o próprio envelope; o motor a serializa uma vez, e o mesmo JSON vai à `spt` e ao log. Identidade da transação, gravação do log e leitura do estado são sempre do motor. | P0 | §Ações no envelope e runner interno, ADR-039 |
| R22 | ~~Um executor-template **opcional** traz pronto o encadeamento.~~ **Revogado:** o executor é obrigatório (R107). | — | ADR-039 |
| R102 | **Depois que a `spt` do `Confirm` confirmou, nada muda o resultado.** O que a ação do executor faz depois da `spt` do `Confirm` vai ao span se falhar, e a resposta é sucesso; depois da `spt` do `Cancel`, a resposta é a falha que motivou a compensação. Exceção e cancelamento da chamada incluídos. Vale na execução e na decisão da pendente. Desfazer uma confirmada só por estorno. | P0 | §O executor, ADR-029, ADR-039 |
| R23 | Há três modos de execução — **completo**, **pendente** e **avaliação** — e as duas decisões da pendente (R112–R114). | P0 | §Modos de execução, ADR-042 |

### O executor

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R107 | ~~Todo tipo de transação tem um executor, derivado de uma de duas bases: o transacional e o direto.~~ **Revogado:** há uma base só (R127). | — | ADR-054 |
| R127 | **Todo tipo de transação tem um executor, derivado da base única do motor**, para gravação e consulta; o consumidor não estende a âncora comum. **Toda transação percorre validar → regra → executar → confirmar**, ou cancelar quando falha. Na consulta, a regra pode só devolver o que o validar trouxe, e o confirmar e o cancelar da `spt` não fazem nada além do que o log pedir. A falha depois do executar é compensada em toda transação, consulta inclusive. | P0 | §O executor, ADR-039, ADR-054 |
| R128 | **O catálogo decide, por código, três coisas que o tipo do executor decidia:** se a transação grava log, o que liga o bit de registro; se usa idempotência, o que liga a `[20]`; e se a regra mora na `spt`. As três são declaradas em toda linha, sem valor padrão, e esquecer uma é erro na carga do catálogo. **Sem log não há idempotência**, por restrição do banco. O modo pendente exige log. No código sem log, a identidade da transação volta vazia. | P0 | §O executor, §Catálogo de transações, ADR-054 |
| R129 | **Com a regra declarada na `spt`, o motor não chama a regra da aplicação** e informa a `spt` pelo contexto de domínio; a `spt` aplica a regra nos pontos de regra do validar e do executar. Ausente ou nulo, o modo vale "regra na aplicação". Quem chama a `spt` fora do motor decide o modo pelo mesmo campo. A transação que existe nos dois modos, dois códigos sobre a mesma `spt`, tem teste de paridade, com o mesmo desfecho. | P0 | §O papel da spt, §O executor, ADR-054 |
| R108 | **A base conduz** validar → regra → executar → confirmar e, quando algo falha depois do executar, **chama o cancelar**. Ordem, tratamento de falha e compensação são privados da base. A recuperação é do motor. | P0 | §Quem encadeia as actions, §O executor |
| R109 | Cada ação do executor — validar, executar, confirmar, cancelar — **recebe a chamada à `spt` amarrada à própria action**, e o corpo padrão é chamá-la. **Só a regra é obrigatória**; as ações são sobrescrevíveis, para chamar sistema externo antes ou depois da `spt`. O dado externo que a `spt` precisa gravar entra pelo envelope. | P0 | §O executor |
| R110 | A base guarda em tempo de execução: a chamada só aciona a `spt` da própria action; **a segunda chamada na mesma ação é recusada**; ação transicionadora que devolve sucesso **sem chamar a `spt`** vira erro tipado. | P0 | §O executor |
| R33 | ~~`[40]` chama uma action por vez; o motor não encadeia actions.~~ **Revogado:** quem encadeia é a base do executor (R108). | — | ADR-039 |

### Acesso a dados

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R24 | O código que executa transação **não depende de driver de banco, framework web nem transporte de negócio**. O driver fica confinado ao adaptador do seu banco, dentro do mesmo componente, e isso é conferido por guarda. | P0 | §Acesso a dados, §A plataforma |
| R103 | **O banco é escolhido por uma chave na configuração**, com PostgreSQL como padrão. A chave vale para o motor inteiro: log, chave, trilha e catálogo ficam num banco só. A composição registra a implementação daquele banco — runner, leitura do catálogo e do log, armazenamento da chave de idempotência, política de conexão —, e sessão, transação, envelope e resultado não mudam com ela. Nenhum outro ponto da superfície pública nomeia banco. | P0 | §A escolha do banco, ADR-035 |
| R25 | A `spt` é procedure chamada em **conexão direta**, fora de bloco transacional aberto, para poder controlar o próprio commit e rollback. | P0 | §O banco |
| R26 | Toda `spt` obedece à assinatura única: um parâmetro explícito por campo do contexto (identidade e origem, transação, identidade da transação, rastreio), um **contexto de domínio** em JSON, o payload em JSON e a saída (payload de saída, status, erro). | P0 | §O layout da spt |
| R27 | Os parâmetros são ligados **por nome** no adapter, nunca por posição. | P0 | §O layout da spt |
| R28 | O motor transporta o contexto de domínio e o payload **sem os abrir**. Ambos são JSON sem teto de tamanho. | P0 | §O layout da spt, §Dados |
| R29 | Os objetos de banco usam `snake_case` sem aspas e só os prefixos `spt` (transação), `spx` (auxiliar) e `fcn` (function). | P0 | §Acesso a dados |
| R126 | Nesta versão, **o contexto de domínio que o motor passa à `spt` leva só o modo da regra**, em toda chamada, e é gravado no log. | P0 | §TXC e composição, ADR-054 |

### Steps

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R30 | O pipeline tem **quatro etapas** de ordem fixa: `[10]` Validation, `[20]` Idempotency, `[40]` Processing, `[50]` PostProcessing. `[40]` é sempre obrigatória; `[20]` existe só no código que usa idempotência (R128). O consumidor não reordena; só decide se registra as opcionais. Os números se mantêm porque nomeiam os spans. | P0 | §Steps, ADR-043, ADR-054 |
| R31 | `[10]` é **validação pura da entrada** — as regras mínimas de acionamento. Não lê o banco nem chama sistema externo, porque roda também na avaliação. A transformação da entrada no envelope é da fábrica do envelope; o enriquecimento por leitura vai no validar do executor. | P0 | §Steps, ADR-039, ADR-043 |
| R32 | Cada etapa só pode acionar as actions permitidas a ela, **fixadas pela base da etapa**, não declaradas: `[10]`, nenhuma; `[20]`, validar, pelo motor; `[40]`, todas; `[50]`, confirmar e cancelar. **O tipo impede registrar a etapa no lugar errado.** | P0 | §Steps, ADR-044 |
| R34 | `[50]` serve à conclusão de perna em arquitetura baseada em eventos e à difusão do resultado. Roda também em falha e não monta resposta. A não crítica roda **desacoplada da resposta**; a crítica, **antes** dela (R94). | P0 | §Steps |
| R35 | A base de etapa provê posição, actions permitidas e o ponto que o consumidor implementa; abre o span, mede, captura erro e fecha. Quem escreve uma etapa de negócio **não escreve instrumentação**. | P0 | §Steps |
| R36 | A regra de negócio roda no **ponto de regra do executor** ou, em parte, na `spt`, quando a guarda precisa do dado sob lock; ou inteira na `spt`, quando o código a declara ali (R129). `[10]` só valida a entrada. | P0 | §O papel da spt, §Steps, ADR-054 |
| R37 | Requisição duplicada com a primeira execução ainda em curso recebe erro de execução em andamento. **O motor não espera.** Até a 4b, é recusa de contrato, que cobre também duas requisições simultâneas com a mesma chave. | P0 | §Por que `[20]` não é redundante, ADR-053 |

### Modos de execução

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R112 | **Completo:** contrato → `[10]` → `[20]` → executor (validar → regra → executar → confirmar) → `[50]`. **Pendente:** o mesmo, mas o executor para depois do executar, e a chave fica **aguardando decisão**, com a saída gravada; "aguardando" não vence por tempo. **Avaliação:** contrato → `[10]` → validar e regra; **nada persiste**, a chave não é consumida e a `[50]` não roda. A avaliação responde o que a execução responderia até a regra. | P0 | §Modos de execução, ADR-039, ADR-042 |
| R113 | **A pendente é achada pela identidade da transação mais o código**, no tenant da sessão — não pela chave de idempotência. Confirmar e cancelar a pendente percorrem recuperação → conferência do cabeçalho → aceitação → ação do executor → `[50]`, e **reidratam o envelope** pela fábrica do registro. O reenvio da chave de uma pendente devolve a saída e a identidade da transação, sem executar de novo. | P0 | §Modos de execução, ADR-042 |
| R114 | O modo viaja no contexto da transação. **O resultado não distingue "executou e aguarda" de "confirmou"**: quem distingue é a rota chamada. O pendente exige log no código (R128). Todos os modos devolvem a **coleção de erros inteira**, por um núcleo único de execução. | P0 | §Modos de execução |

### Idempotência

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R104 | **A idempotência é declarada por código no catálogo** (R128): o código que a usa recebe a `[20]`; o que não usa executa a cada chamada, sem ler nem gravar a chave. Não há opção de sessão ou de configuração que a ligue ou desligue. O armazenamento da chave é **interno**, no banco do motor. **Quem conclui a chave é a `spx` de log**, no confirmar e no cancelar, atômica com o negócio; o motor conduz as outras mudanças: pendente antes do executar, erro da falha antes do commit do executar e aguardando decisão. | P0 | §A idempotência, ADR-040, ADR-053, ADR-054 |
| R131 | **A chave entra em andamento uma vez.** A `[20]` grava a chave pendente antes do executar; pedir pendente numa chave que já existe não muda nada e devolve zero linhas, e o motor recusa a requisição repetida antes do log. Falha antes do commit do executar conclui a chave com erro, gravada pelo motor. **Tempo limite no executar ou no confirmar deixa a chave pendente, sem compensar**: o desfecho é desconhecido, e a recuperação o apura pelo log. | P0 | §A chave de idempotência e a trilha, ADR-053 |
| R105 | **Um cache opcional fica na frente do banco, e o motor só o lê**: consulta antes do banco, **nunca grava**. O cache responde só desfecho final — concluída com sucesso, concluída com erro; pendente, aguardando e ausência vão ao banco. O cache pode esquecer uma chave, nunca responder diferente do banco. Quem o aquece é um mecanismo do consumidor, fora do motor; o estorno automático da `[50]` crítica, que leva a chave a erro, também é dele acompanhar. | P0 | §A idempotência |
| R115 | O cache é **crítico ou não crítico**, declarado no registro; o padrão é não crítico. **Não crítico que falha:** segue pelo banco, e a falha vai à telemetria. **Crítico que falha:** recusa antes de executar, com erro tipado próprio. | P0 | §A idempotência, ADR-040 |
| R106 | ~~No modo sem replay, a `[20]` não roda.~~ **Revogado:** não há modo que desligue a idempotência. | — | ADR-040 |
| R94 | **A `[50]` é crítica ou não crítica**, declarado no registro da transação; o padrão é não crítica. Vale na execução e na decisão da pendente. **Não crítica:** fire-and-forget — a resposta sai no fim do `[40]`, e a falha da `[50]` fica no span. **Crítica:** síncrona — a resposta só sai depois dela. Se falha depois de o `[40]` confirmar, o motor **estorna automaticamente a própria transação**, pela action de cancelar da `spt` com o estado esperado "confirmada", sem abrir transação de estorno; a transação termina **estornada sem referência**, e o cliente recebe o erro da `[50]` mais o erro de infraestrutura do motor, "o pós-processamento crítico falhou e a transação não foi reportada como concluída". Se o próprio estorno falha, a transação vai a compensação falhada. Falha do `[40]` não tem o que estornar, e sucesso da `[50]` não a apaga. Registrar a crítica com execução desacoplada é falha de composição. | P0 | §Steps, §Recuperação e estorno, ADR-024, ADR-030 |

### Actions e ciclo de vida

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R38 | As actions públicas são **quatro**, combináveis por bitmask: validar (1), executar (2), confirmar (4) e cancelar (8). O registro (16) não é exposto; o motor o liga no executar, no confirmar e no cancelar **do código que grava log** (R128), e nunca no validar. Sem log, a `spt` recebe só a action. | P0 | §Valores e combinação, ADR-007, ADR-054 |
| R39 | O motor recusa **duas transicionadoras na mesma chamada**. Validar combina com uma transicionadora, ou vai sozinho. | P0 | §Valores e combinação |
| R40 | O motor é sempre two-phase: executar deixa em "executada", confirmar leva a "confirmada". **No modo completo, quem dispara a segunda fase é a base do executor; no pendente, o consumidor, pela decisão da pendente.** | P0 | §Valores e combinação, §Modos de execução, ADR-039 |
| R41 | Action não implementada na `spt` é no-op, não erro. | P0 | §O que o motor NÃO garante |
| R42 | A máquina de estados tem oito estados: pendente, em execução, executada, confirmada, estornada, cancelada, execução desconhecida e compensação falhada. | P0 | §Ciclo de vida |
| R43 | A transição é validada de forma **atômica na própria escrita**, com guarda de status. Um parâmetro de estado esperado força a guarda em retomada e estorno. | P0 | §Ciclo de vida |
| R44 | Passado o timeout de execução, uma transação "em execução" tem estado apurado como "execução desconhecida". O timeout de execução não toca a chave "aguardando decisão". | P0 | §Ciclo de vida, §Modos de execução |
| R45 | A compensação é **ação inversa**, não rollback. O mesmo mecanismo serve cancelamento e estorno. **Quem dispara é a base do executor**; como compensar é livre — no bloco de cancelar da `spt` ou na ação de cancelar do executor, antes ou depois da `spt`. | P0 | §Compensação é nova alteração, ADR-039 |
| R46 | **Quem decide é quem executou.** Confirmar e cancelar uma transação executada exigem o mesmo usuário, dispositivo, canal e chave de idempotência da execução, mais a identidade da transação. O aprovador só é conferido quando a execução gravou um. A divergência recusa com erro de negócio, nomeando o primeiro campo diferente. | P0 | §Quem decide, e a decisão repetida, ADR-019 |
| R47 | A conferência de R46 vem **antes** da decisão repetida (R48). | P0 | §Quem decide, ADR-019 |
| R48 | **A decisão repetida é replay**, sem chamar a `spt`: cancelar a cancelada devolve a saída do primeiro cancelamento (sem saída gravada, o erro "não executada"); confirmar a confirmada devolve o desfecho; confirmar a cancelada recusa; cancelar a estornada recusa e informa a transação de estorno. A decisão repetida não muda o estado. | P0 | §Quem decide, ADR-019 |
| R49 | A varredura de transação órfã do host decide com o **cabeçalho gravado** da execução, que a recuperação devolve. Não há exceção no motor para identidade de sistema. | P0 | §Quem decide, ADR-019 |
| R96 | Confirmar ou cancelar sem transação pendente a decidir recusa com mensagem que **cita a identidade da transação pedida**. Muda só o texto; código e natureza não mudam. | P1 | §Quem decide, ADR-023 |

### Registro durável

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R50 | ~~O journal do motor persiste em três tabelas — transação, passos e idempotência.~~ **Revogado:** não há journal; o registro durável é o de R122. | — | ADR-049 |
| R122 | **O estado durável fica em três tabelas do schema do motor**: o log de negócio, a chave de idempotência e a trilha da chave, uma linha por chamada que mudou o estado. Os estados operacionais — pendente, em execução, execução desconhecida e compensação falhada — são apurados pela chave, pela trilha e pelo log, e nenhum vira coluna. A chave é única por (tenant, canal, chave). | P0 | §Registro: log, chave e trilha, §Estados do motor × log e chave, ADR-049 |
| R132 | **O log admite transação sem chave**, para o código que grava log sem usar idempotência. Linhas sem chave no mesmo tenant e canal convivem. A recuperação e o estorno de linha sem chave entram na 4c. | P0 | §Colunas do log de negócio, ADR-054 |
| R51 | O payload da execução bem-sucedida é guardado no envelope da execução no log, e só ele; confirmar e cancelar não o sobrescrevem. O estorno guarda a referência à original no próprio log. | P0 | §Colunas do log de negócio, ADR-049 |
| R52 | **O motor entrega o log de negócio**, `bks.business_log`, com colunas fixas mais um contexto em JSON. O consumidor não altera colunas e pode criar índices, inclusive sobre o contexto. | P0 | §Colunas do log de negócio, ADR-016, ADR-049 |
| R53 | O log tem **dois campos de significado**: status "pendente" ou "confirmada", e a marca de estorno (momento e transação de estorno). **Não existe terceiro valor de status.** | P0 | §O log de negócio — dois campos, ADR-016 |
| R54 | A rotina de log escreve em duas etapas por action, antes e depois do negócio. Executar cria o log pendente; confirmar marca confirmado e conclui a chave com a saída do confirmar ou, vazia, com a do executar; cancelar marca o estorno **sem tocar no status** e conclui a chave com o erro. A guarda que não acha a linha não muda nada, e quem decide o erro é a `spt`. Com a chave nula, a rotina não conclui chave. | P0 | §O log de negócio — dois campos, §As spx e a fcn, ADR-049, ADR-053, ADR-054 |
| R55 | O log guarda o **cabeçalho da execução**: usuário, dispositivo, aprovador, canal e chave. | P0 | §Colunas do log de negócio, ADR-019 |
| R56 | **O log é a fonte de verdade do desfecho**: é escrito na mesma transação da `spt` e commita ou some junto com o negócio. "Execução desconhecida" se resolve lendo o log: com a linha pendente, a execução commitou; sem ela, nada commitou. O motor **apura**; quem decide é o consumidor. | P0 | §Estados do motor × log e chave, ADR-016 |
| R57 | Uma rotina por responsabilidade: escrita do log, leitura para recuperação, marca de estorno, estado da chave de idempotência, consulta da chave e leitura da trilha. Parâmetro fora do domínio é erro de programação, lançado pela rotina com o nome dela; recusa de regra nunca é exceção. | P0 | §As spx e a fcn, ADR-016, ADR-051 |
| R58 | A rotina de log é transparente para a `spt`: a `spt` só precisa saber se foi feita, a chave do que foi alterado e o retorno. | P0 | §As spx e a fcn |
| R59 | No template de `spt`, o bloco de registro roda antes da execução; a identidade da transação é gerada dentro da transação, na rotina de log, **só quando a action é executar**. Cada action é um bloco independente testado por bitmask. | P0 | §A chave de idempotência e a trilha |
| R60 | A auditoria entra na mesma transação de banco do negócio: não há transação autônoma. | P0 | §Registro: log, chave e trilha |
| R61 | Os blocos de validação da `spt` são apenas de consulta. Os de persistência abrem transação, alteram e commitam, com tratamento de erro que permita desfazer. | P0 | §Estrutura dos blocos |
| R123 | **A `spt` declara se persiste.** A que grava recusa, com erro de infraestrutura próprio e sem gravar nada, a chamada de executar, confirmar ou cancelar que chega sem o bit de registro; validar sozinho passa. A de consulta não registra. | P0 | §Valores e combinação, §Estrutura dos blocos, ADR-054 |
| R62 | **A chave de idempotência tem estado** e momento de conclusão; o estado inclui "aguardando decisão" para a pendente. Confirmar conclui a chave; cancelar, quando cancela de fato, grava o erro — o levado pela compensação no payload, ou o padrão "a transação não foi executada" — e conclui a chave, na mesma transação da `spt`. O estado tem quatro valores — pendente, concluída, erro e aguardando decisão —, e a consulta da chave devolve o desfecho: segue, sucesso, erro, em andamento ou aguardando. | P0 | §A chave de idempotência e a trilha, §A idempotência, ADR-019, ADR-042, ADR-049 |
| R63 | O motor não purga e não entrega rotina de purga. A documentação registra a regra que o serviço de retenção precisa respeitar: não apagar chave de transação não terminal nem chave aguardando; e remover a chave e a trilha dela na mesma transação de banco, nunca uma sem a outra, porque **a chave e a trilha não têm chave estrangeira**, por decisão, para a escrita na trilha não pagar a integridade referencial. O log é histórico permanente. | P1 | §A chave de idempotência e a trilha, ADR-016, ADR-060 |

### Dados e replay

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R64 | O envelope de saída padroniza sucesso, identidade da transação e erro. O payload de entrada e o dado de saída são negociados entre aplicação e `spt`. O envelope tem **um erro singular**. | P0 | §Dados |
| R65 | Uma action que retorna sucesso com dado vazio herda o dado da execução da transação corrente, lido do contexto em memória. | P0 | §Dados |
| R66 | A idempotência guarda **dados brutos** e o estado, não a resposta pronta. | P0 | §Replay |
| R67 | Encontrar a chave **não é erro**: `[20]` devolve o resultado da primeira execução, intacto, e encerra. Entra na 4b; até lá, desfecho diferente de "segue" recusa com erro de contrato. **O resultado não leva marca de replay**; o replay aparece na telemetria da idempotência. O adapter recebe o mesmo resultado de uma execução normal. | P0 | §Replay, ADR-048, ADR-053 |
| R68 | Reenviar a chave de uma transação cancelada devolve o **erro gravado no cancelamento**, não a identidade pendente. A decisão repetida não consulta a idempotência: a fonte dela é o log. | P0 | §Replay |
| R69 | A identidade da transação vai vazia na entrada da execução e volta preenchida; em confirmar e cancelar vai o valor obtido e ecoa igual. Só o motor a escreve, e só no retorno da execução. No código sem log, volta vazia. | P0 | §NSU, ADR-054 |

### Erros

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R70 | O erro carrega **dois eixos**: a natureza (contrato, infraestrutura, negócio, segurança) e a origem (motor, runtime SQL, transação SQL, negócio SQL, rede, aplicação), mais código, mensagem e fonte. A origem **aplicação** é a do erro que o código do consumidor produz, como a recusa da regra; **motor** fica para o que o próprio motor recusa. **Não há campo de exposição.** | P0 | §Os dois eixos, ADR-055 |
| R71 | As faixas são 40000–49999 contrato, 50000–59999 infraestrutura, 60000–69999 negócio, 70000–79999 segurança. O motor gera erro de negócio nas recusas de decisão. A faixa é **convenção, não árbitro**: a natureza declarada pela `spt` manda. | P0 | §Faixas de código |
| R72 | O resultado carrega **coleção** de erros, e **nenhum erro de negócio escapa como exceção**. O primeiro da coleção permanece acessível. | P0 | §Os dois eixos |
| R73 | Erro que chega **sem envelope** é sempre de infraestrutura. O motor nunca infere negócio de falha não declarada. | P0 | §Exceção sem envelope |
| R74 | Timeout na execução **não dispara cancelamento**: o estado vira "execução desconhecida" e só sai por recuperação, sob decisão explícita do consumidor. O timeout no confirmar segue a mesma regra. | P0 | §Exceção sem envelope, ADR-053 |
| R75 | O erro de sistema entra em par: o técnico, com dados reais, e um de negócio padrão reportável. **O par vale em toda saída pública** — abertura da sessão, execução, pendente, avaliação, confirmar e cancelar da pendente e decisão repetida —, salvo quando a falha já traz erro de negócio. Os erros da falha são registrados no span da operação pública. A mensagem padrão é fixa e sobrescrevível pela configuração. | P0 | §O par técnico + reportável, ADR-023 |
| R76 | O motor devolve sempre a **coleção neutra**: não há modo de erro configurável nem mapeamento de status HTTP. | P0 | §Formato de saída |
| R77 | A fonte do erro produzido pelo motor é preenchida pelo compilador ou runtime, vai como evento no span e **nunca ao cliente**. **O erro que a `spt` declara leva o `source` dela**; sem `source`, fica a fonte de quem traduz o retorno. O consumidor não fixa a fonte. | P0 | §Origem no código, ADR-056 |
| R78 | Há um só tipo de resultado: os erros de segurança entram na mesma coleção. | P0 | §Origem no código |
| R79 | Identidade recusada e autorização negada são de segurança, esta com o código `70002`; segredo indisponível e falha de cifra, de infraestrutura. **Um código por capacidade**: o motivo real vai só para a auditoria. | P0 | §Origem no código, ADR-017, FEAT-transacao-executor |
| R95 | **Falha inesperada nunca chega crua ao cliente.** Se a fábrica do envelope, o executor ou uma etapa — a `[50]` inclusive — lançam exceção, o motor captura e devolve falha de infraestrutura com o par de R75. Vale no pipeline e na decisão da pendente. O cancelamento da chamada continua propagando. **Exceção declarada:** o efeito posterior à `spt` do confirmar ou do cancelar não muda o resultado (R102). | P0 | §Exceção sem envelope, ADR-023, ADR-039 |
| R116 | Cada um destes tem **código próprio**: procedure declarada no catálogo que não existe no banco (`50103`); reidratação que devolve nulo; ação transicionadora que devolve sucesso sem chamar a `spt` (`50201`); segunda chamada à `spt` na mesma ação (`50202`); cache de idempotência crítico que falhou; modo pendente sem log. Os sem número nascem nas FEATs 4b e 4c. | P0 | §Faixas de código, §Perguntas em aberto/Artefatos pendentes, ADR-053, ADR-054 |
| R133 | **Os códigos da 4a** são os do CONTEXT §Faixas de código: `40002` a `40009` de contrato, entre eles a chave ausente no código com idempotência (`40007`), a chave já registrada (`40008`) e o uso concorrente da sessão (`40009`); `50002`, `50101` a `50107` e `50201` a `50204` de infraestrutura, entre eles a saída fora do contrato (`50107`), a chamada cancelada entre o executar e o confirmar (`50203`, pela emenda da 4a) e a compensação que falhou (`50204`); e `70002` de segurança. Cada um tem a sua constante pública (RN50). | P0 | §Faixas de código, FEAT-transacao-executor, ADR-057, ADR-059 |

### Recuperação, estorno e escopo transacional

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R80 | A consulta de estado e a recuperação são operações do motor, não actions da `spt`, e **não decidem nada**. | P0 | §Recuperação e estorno |
| R81 | O estado devolvido traz identidade, status, tempos, identidade da transação, o payload da execução, a referência de estorno, os passos, as **actions permitidas** (derivadas pela máquina de estados) e o **cabeçalho da execução**. | P0 | §Recuperação e estorno |
| R82 | Os passos devolvidos trazem só metadados — ação, tempos e erro —, **nunca payload nem resultado**. Vêm da trilha da chave, em ordem; chamada que não mudou o estado não aparece. | P0 | §Recuperação e estorno, ADR-051 |
| R83 | Estorno de transação confirmada é **transação nova**, com identidade própria e `spt` própria, que executa referenciando a original e a marca estornada. O cancelar com o estado esperado forçado fica para o estorno automático (R94). | P0 | §Recuperação e estorno, ADR-049 |
| R84 | A `spt` controla o próprio escopo transacional; **o motor não controla transação de banco**. A base do executor dispara a compensação; a única ação do motor sobre uma transação já confirmada é o estorno automático da `[50]` crítica (R94). | P0 | §Escopo transacional, ADR-030, ADR-039 |
| R85 | O erro que motivou a compensação vai no cancelar, dentro do payload, sem parâmetro novo e com a marca de que é compensação. O bloco de cancelar passa esse erro à etapa 2 do registro, que o grava na chave. A base compensa também quando o executor lança exceção depois do executar commitado, antes do confirmar, e quando a execução é cancelada entre o executar e o confirmar, antes de propagar o cancelamento; no cancelamento, a causa é o erro de infraestrutura `50203`, com que a chave conclui e o log grava. | P0 | §Escopo transacional, §Estrutura dos blocos, ADR-053, ADR-054 item 3, ADR-055 item 1, ADR-057 |
| R86 | O template de `spt` e o README explicam o bloco de cancelar e a marca de compensação. **O envolver-e-cancelar deixou de ser contrato de uso da aplicação.** | P0 | §Escopo transacional, ADR-039 |
| R97 | **A marca de estorno na original entra no executar do estorno**, e o cancelar do estorno a desfaz. A marca só pega original confirmada e não estornada; o desfazer só pega a original marcada por aquele estorno. "Estornada" segue terminal. A regra de quando estornar é da `spt` de estorno; o motor fixa o contrato da rotina de marca. | P0 | §Recuperação e estorno, ADR-026, ADR-049 |
| R98 | **Estorno cancelado não é apagado** do log. A unicidade "um estorno por original" vale só para o estorno ativo, por índice único parcial; a original pode ser estornada de novo depois de um estorno cancelado. | P0 | §Recuperação e estorno, ADR-026 |
| R99 | As recusas de estorno têm família própria, de negócio, **um código por motivo**: original inexistente (`60600`); a original já é um estorno (`60601`); a original não está confirmada (`60602`); a original já foi estornada (`60603`); estorno confirmado não se cancela (`60604`). | P0 | §Recuperação e estorno, ADR-026, ADR-049 |

### Telemetria

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R87 | O motor emite spans sem que a aplicação os monte; os identificadores de rastreio fazem parte do contexto que vai à `spt`. | P0 | §Steps, §O layout da spt |
| R88 | O registro do motor declara a fonte de spans e o medidor **sem criar provider**: sem telemetria composta, nada é coletado. | P0 | §Telemetria, ADR-020 |
| R89 | **A pedido do cliente**, o motor compõe a telemetria: liga o OpenTelemetry, a fonte e o medidor dele, o que o cliente acrescenta de rastreio e de métrica, o log e a exportação OTLP. Um provider por processo; coletor, amostragem e fila vêm das variáveis `OTEL_*`. | P0 | §Telemetria, ADR-020 |
| R90 | O motor emite cinco instrumentos: duração da transação, duração da abertura de sessão, duração da `spt`, contador de desfechos de idempotência e **contador de falhas do cache**. A métrica mede a operação pública da sessão, recusa incluída. | P0 | §As métricas, ADR-040 |
| R91 | **Atributo de métrica é de conjunto fechado.** Identidade da transação, chave e usuário ficam no span, nunca na métrica. Os atributos de span não levam PII, e o motor não escreve log. | P0 | §As métricas, §Superfície pública |
| R100 | Além do span por etapa, o motor abre span, marcado em falha, na operação pública de execução, que recebe os erros, e nas operações internas: abertura da sessão, ida à fonte do segredo, leitura do catálogo, consulta e registro da chave (com o desfecho do cache, quando há cache), cada chamada de `spt`, gravação no log e recuperação de pendente. O span da `[20]` e o da chave só existem no código que usa idempotência. Payload, saída e senha não entram em span. | P0 | §Os spans, ADR-025, ADR-040, ADR-054 |
| R117 | **Os nomes seguem as OpenTelemetry Semantic Conventions**, um nome por conceito — um só para `spt` e `spx`. O tenant é **atributo de recurso** dos providers de traces e de métricas, registrado pela composição: um processo serve um tenant. A lista completa é artefato da FEAT de telemetria. | P0 | §Telemetria, ADR-039 |

### Entregável, publicação e documentação

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R92 | O entregável inclui os scripts SQL em PostgreSQL — tabelas, functions, procedures, o template normativo, a `spt` de demonstração, a verificação e as `migrations/` —, numerados pela ordem de execução, numa pasta por dialeto. Sem eles o pacote compila e falha em execução. | P0 | §Layout do repositório, §Objetos auxiliares |
| R93 | O template de `spt` fica separado da `spt` de demonstração: o template é normativo e não executa. | P0 | §Layout do repositório |
| R119 | **O pacote é publicado no GitLab Package Registry**, pela pipeline, na tag. A pipeline de publicação — tag, empacotamento, registro e anexo dos scripts — é artefato do release. | P0 | §A entrega 1.0.0, ADR-045 |
| R120 | **Os scripts saem num arquivo compactado anexado à mesma release**, com a mesma versão do pacote. | P0 | §A entrega 1.0.0, ADR-045 |
| R121 | **A migração de schema é por `migrations/`, só acrescentadas**, registradas numa tabela de versão de schema e aplicadas pelo consumidor no deploy. O motor não migra nem confere o schema. | P0 | §A entrega 1.0.0, §Perguntas em aberto (fechadas), ADR-045 |
| R118 | **O pacote documental é item de DoD do release**: guia de uso (cada tópico no roteiro situação → o que fazer → o que o motor faz → exemplo → limite, sem ADR, spec nem código SDD); documento de arquitetura (inventário de todos os tipos por namespace, caminho de execução salto a salto, máquina de estados, banco, razão de cada decisão); guia de debug (ler o trace, código de erro → causa → onde olhar, consultas ao journal e ao log, chave travada, compensação que falhou, procedure ausente); changelog; README da API de exemplo; treinamento enxuto, sem domínio bancário, com exercícios sobre a API de exemplo; diagrama de arquitetura em HTML autocontido. **Toda a documentação é conferida contra o código antes de fechar.** | P0 | §A entrega 1.0.0, ADR-041 |

## 5b. Forma .NET

Como o componente expressa os requisitos de §5. A coluna **Liga a** aponta o requisito de §5 ou de §6
que a forma realiza.

### Identidade do componente

| # | Requisito | Liga a | Fonte |
|---|---|---|---|
| RN1 | Alvo único `net10.0`, sem multi-targeting. A solution é `.slnx`. | — | CLAUDE.md |
| RN2 | **Um projeto publicável, um assembly, um pacote: `Bks.Engine`, versão 1.0.0.** O adaptador de banco vive em `Internal/Database/{Banco}/`; o da API-ACL, quando existir, numa área própria do mesmo assembly. O projeto de teste e a API de exemplo não são empacotados. | R24, NF25 | §A plataforma, ADR-033, ADR-035, ADR-041 |
| RN3 | Seis namespaces públicos, na ordem do consumidor: `Bks.Engine.Hosting`, `.Diagnostics`, `.Sessions`, `.Sessions.Results`, `.Sessions.Transactions`, `.Extensibility`. O resto fica em `Bks.Engine.Internal.*`, `internal`, **uma pergunta por pasta**: `Session/`, `Pipeline/`, `Contract/`, `Ports/`, `Domain/`, `Database/{Banco}/`. A raiz não tem código, e a pasta é o namespace. | NF5 | §Superfície pública, §Layout do repositório, ADR-018, ADR-039 |
| RN4 | Todo tipo público leva prefixo `Bks`; toda porta, prefixo `IBks`. | NF3 | §Vocabulário, ADR-038 |
| RN5 | **Pureza por papel de pasta**: o código que executa transação referencia só `System.*` (com a API de tracing e métricas de `System.Diagnostics`) e `Bks.Engine.*`, menos `Bks.Engine.Internal.Database.*`. O contrato (`Internal/Contract/`) acrescenta `NJsonSchema`. A composição (`Hosting/`) acrescenta `OpenTelemetry.*`, `Microsoft.Extensions.*` e `Bks.Engine.Internal.Database.*`. O adaptador PostgreSQL acrescenta `Npgsql`, `Dapper` e `System.Data.*`. **Não há papel de adaptador de cache.** A lista de cada papel vive em `PACOTES.md`. | NF1, NF2, R24 | §Vocabulário normativo e guardas, ADR-022, ADR-031, ADR-033, ADR-035, ADR-040, ADR-053 |

### Tipos e contratos

| # | Requisito | Liga a | Fonte |
|---|---|---|---|
| RN6 | A configuração estática é `BksEngineOptions`, `record` com `TenantId` (`required`), `Database` (padrão `PostgreSql`), `ExecutionTimeout`, `ConnectionSecretName` (padrão `"ConnectionString"`), `Secrets` (nome → valor), `DefaultFailureMessage` e `DefaultFailureCode` (padrão `60999`). `AddBksEngine(BksEngineOptions)` recebe as options prontas e as valida na hora. **Sem `ConnectionString`, sem `SessionScope`, sem modo de idempotência, sem `UserId?`, sem `IOptions<T>`.** | R1, R103 | §Sessão e configuração, ADR-039, ADR-040, ADR-047 |
| RN37 | A chave de banco é o enum público `BksDatabase`, em `Bks.Engine.Hosting`, com `PostgreSql` como valor zero e padrão. Na 1.0.0 o enum tem um valor; `SqlServer` entra na fase própria, e acrescentar valor sobe a minor. A propriedade das options é `Database`. | R103 | §A escolha do banco, ADR-035, ADR-047 |
| RN38 | ~~`BksIdempotencyMode`, com `Database`, `Cache` e `Disabled`.~~ **Revogado.** | — | ADR-040 |
| RN39 | O cache é a porta `IBksIdempotencyCache`, em `Bks.Engine.Extensibility`, com uma operação, `FindAsync`. Registro por `AddBksIdempotencyCache<TCache>(critical)`, com padrão não crítico. **O motor não referencia `IDistributedCache` nem driver de Redis.** | R105, R115 | §A idempotência, ADR-040 |
| RN7 | A sessão é `IBksSession : IAsyncDisposable`, aberta por `IBksSessionFactory.OpenAsync`, que devolve `BksResult<IBksSession>`; o consumidor a usa com `await using`. As rotas são `ExecuteAsync`, `ExecutePendingAsync`, `EvaluateAsync`, `ConfirmPendingAsync` e `CancelPendingAsync`. A execução é `ExecuteAsync<TIn, TOut>(string code, TIn input, string? idempotencyKey, CancellationToken ct)`. **`BksSessionScope` não existe.** | R2, R23, R112–R114, R124 | §Sessão e configuração, §Modos de execução, ADR-039, ADR-042, ADR-053 |
| RN42 | A pendente é identificada por `BksPendingKey(TransactionId, TransactionCode)`, em `Bks.Engine.Sessions`. O modo é `BksExecutionMode`, em `Bks.Engine.Sessions.Transactions`, com `Complete` como valor zero. | R113, R114 | §Modos de execução, ADR-042 |
| RN8 | O resultado é `BksResult<T>`, com `IReadOnlyList<BksError> Errors` e o indicador de sucesso. `Error` é o primeiro da lista. **Não há `IsReplay`.** | R72, R67 | §O transporte do resultado, §Replay, ADR-048 |
| RN9 | `BksError` é `record (BksErrorType Type, BksErrorOrigin Origin, int Code, string Message, string Source)`. `BksErrorType` tem `Contract`, `Infrastructure`, `Business` e `Security`. `BksErrorOrigin` fica em `Bks.Engine.Sessions.Results` e tem `Engine`, `SqlRuntime`, `SqlTransaction`, `SqlBusiness`, `Network` e `Application`. | R70, R71 | §Os dois eixos, ADR-038, ADR-055 |
| RN10 | `BksAction` é `[Flags] enum` com `Validate = 1`, `Execute = 2`, `Confirm = 4`, `Cancel = 8`. O bit `16` não existe no enum. | R38 | §Valores e combinação |
| RN11 | O estado é `BksStatus`, `enum` com os oito valores, em `Bks.Engine.Sessions.Transactions`. | R42 | §Ciclo de vida, ADR-038 |
| RN12 | O estado devolvido pela recuperação é um `record` com `AllowedActions` e `Steps` como `IReadOnlyList<>` e o cabeçalho da execução. Os passos vêm da função de leitura da trilha. | R80–R82 | §Recuperação e estorno, ADR-051 |
| RN13 | `BksIdentity` tem construtor público: um adaptador externo a constrói. | R13 | §Segurança |
| RN14 | O TXC é `BksTransactionContext`, `record` passado por parâmetro, somente leitura para o consumidor e sem retorno da `spt`. **Sem `AsyncLocal`.** | R7 | §TXC e composição, ADR-053 |
| RN48 | O envelope deriva de `BksTransactionEnvelope<TOut>`, que expõe o contexto em `Context`, e nasce de `BksEnvelopeSeed(Context, Code)`; a chamada à `spt` que cada ação recebe é o `delegate` `BksSptCall<T>`. | R109, R111 | §Ações no envelope e runner interno, §TXC e composição, ADR-053, ADR-058 |
| RN15 | Objetos imutáveis são `record`. Sem `dynamic` e sem `object` sem justificativa. | NF30 | CLAUDE.md, ADR-041 |
| RN43 | `ToInputMessage`, `ToConfirmMessage` e `ToCancelMessage` do envelope devolvem **`BksActionMessage`**, selado, criado por `BksActionMessage.From<T>(T body)`, com `T : notnull`; `From` recusa `string` e o próprio envelope. O corpo fica guardado como `object` só num membro `internal`, para o batimento contra o contrato. | R21, NF30 | §Ações no envelope e runner interno, ADR-039, ADR-058 |

### Infraestrutura e ciclo de vida

| # | Requisito | Liga a | Fonte |
|---|---|---|---|
| RN16 | O registro é `AddBksEngine` no `IServiceCollection`, encadeado em `AddBksTransaction<TIn, TEnvelope, TOut>(code, builder)`, que recebe um `BksTransactionBuilder<TIn, TEnvelope, TOut>` com `.Envelope(create)` ou `.Envelope(create, rehydrate)`, `.Executor<T>()`, `.Validation<T>()` e `.PostProcessing<T>(critical)`. Executor e etapas são resolvidos por tipo, do escopo da sessão; o executor é `Scoped`. A autorização é trocada por `AddBksAuthorizer<T>()`. **Não há `Func<IServiceProvider, T>` na superfície.** | R17, R101, R111, R9 | §Registro por código, ADR-039, ADR-053 |
| RN44 | A composição errada — falta envelope, falta executor, código repetido, `[50]` crítica desacoplada — lança `BksCompositionException`, em `Bks.Engine.Hosting`, na subida, com o código. É erro de programação; não fere o Result Pattern. | R14, R111, R94 | §Registro por código, ADR-039 |
| RN17 | As portas ficam em `Bks.Engine.Extensibility`: `IBksIdentityResolver`, `IBksAuthorizer`, `IBksSecretProvider`, `IBksCipher`, `IBksReferenceDateProvider` e `IBksIdempotencyCache`. `IBksSecretProvider` tem `GetSecretAsync(name)` e `GetConnectionStringAsync()` e devolve `BksResult<BksSecret>`; `BksSecret` não revela o valor no `ToString()`. As portas da sessão recebem o cabeçalho ou a identidade. `IBksAuthorizer.AuthorizeAsync(identity, transactionCode, action, ct)` devolve `BksResult<bool>`; `IBksCipher` segue planejada, fora da 4a. O runner, a leitura do catálogo, a leitura do log e o armazenamento da chave são **portas internas**, em `Internal/Ports/`. | R8–R12, R5, R105 | §Portas outbound, ADR-038, ADR-039, ADR-047, ADR-053 |
| RN47 | A sessão abre a partir de `BksRequestHeader`, em `Bks.Engine.Sessions`: `DeviceId`, `Channel?`, `UserId?`, `ApproverId?`, `Credential?` e `Headers?`, com construtor explícito e propriedades `init`. A credencial e os cabeçalhos ficam para um resolver do consumidor; o host confiável usa os valores já resolvidos. | R8, R10 | §Sessão e configuração, ADR-047, ADR-048 |
| RN18 | O runner PostgreSQL vive em `Internal/Database/PostgreSql/`, sobre **Dapper (2.1.89) e `Npgsql`**, com `CALL` e parâmetros ligados por nome, aplicando o tempo limite do catálogo ao comando. **O runner devolve o estado da `spt` junto com o resultado.** O bit de registro é montado num ponto único, pela declaração de log do catálogo. `AddBksEngine` o registra quando a chave é `PostgreSql`. | R18, R21, R25, R27, R38, R103, NF29 | §O banco, §A escolha do banco, ADR-002, ADR-015, ADR-035, ADR-039, ADR-054 |
| RN19 | A conferência de contrato usa `NJsonSchema` 11.6.1, confinado a `Internal/Contract/`, com os schemas em draft-07 e o batimento testado contra o serializador do motor. O pacote traz o `Newtonsoft.Json` por transitividade. | R20, NF32 | §Contrato permanente, ADR-053 |
| RN20 | Uma base de executor: `BksTransactionalExecutor<TEnvelope, TValidation, TOut>`, sobre a âncora `BksExecutor<TEnvelope, TOut>`, com construtor `private protected`. **`BksDirectExecutor` não existe.** `ValidateAsync`, `ExecuteAsync`, `ConfirmAsync` e `CancelAsync` são `virtual` e recebem um `BksSptCall<T>` amarrado à action; **só `ApplyRuleAsync` é `abstract`**, e o motor não o chama no código com a regra na `spt`. `OnConfirmedAsync` e `OnCancelledAsync` **não existem**. | R102, R108–R110, R127, R129 | §O executor, ADR-039, ADR-054 |
| RN21 | As bases públicas de etapa são `BksValidationStep<TIn>` (`[10]`) e `BksPostProcessingStep<TEnvelope, TOut>` (`[50]`), com ordem e actions fixas nelas. A base genérica `BksStep<TSubject>`, que abre o span `step.{Order}`, mede e marca o erro, é **interna**. | R30, R32, R35 | §Steps, ADR-044 |
| RN22 | A fonte do erro é preenchida por `CallerMemberName` e `CallerFilePath` no construtor público de `BksError`, que não muda. Um construtor `internal` recebe a fonte pronta; só o tradutor do retorno da `spt` o usa, com o `source` declarado. | R77 | §Origem no código, ADR-056 |
| RN50 | **Os códigos que o motor produz são constantes públicas** de um tipo estático do motor, um nome por código, usadas também pelas fábricas internas de erro. Ficam fora os códigos que a `spt` declara e os do exemplo. O código novo da 4b em diante nasce na constante, na task que o cria. Mudar o valor de uma constante depois do 1.0.0 sobe a major; acrescentar uma sobe a minor. Nome, namespace e padrão de nome do tipo são fixados pela emenda da 4a. | R71, R116, R133 | §Faixas de código, ADR-059 |
| RN23 | Tracing por `ActivitySource`, e métricas por `System.Diagnostics.Metrics`. `Bks.Engine.Diagnostics` expõe, como constantes públicas de `BksDiagnostics`, o nome da fonte, do medidor, dos spans, dos instrumentos e dos atributos. O erro vai ao span como evento com `error.type`, `bks.error.code` e `bks.error.source`; o desfecho da métrica é `Success` ou `Failure`. | R87, R90, R100, R117 | §Telemetria, ADR-048 |
| RN24 | `AddBksEngine` declara a fonte e o medidor pelo registro do OpenTelemetry, sem criar provider. `AddBksEngineTelemetry`, encadeado nele, compõe a telemetria com `ServiceName`, `Tracing` e `Metrics` acrescentados pelo cliente, e registra `bks.tenant.id` como atributo de recurso. | R88, R89, R117 | §Telemetria, ADR-020, ADR-039 |
| RN25 | Pacotes do OpenTelemetry no `Bks.Engine`: `OpenTelemetry.Api.ProviderBuilderExtensions`, `OpenTelemetry.Extensions.Hosting` e `OpenTelemetry.Exporter.OpenTelemetryProtocol`, `1.19.1`. As instrumentações de HTTP e SQL são do cliente. | R89, NF11 | §Pacotes, ADR-020 |
| RN26 | Configuração do host por `IConfiguration`. `Microsoft.Extensions.DependencyInjection.Abstractions` (10.0.14) e `Microsoft.Extensions.Options` (versão a fixar) são referência direta do `Bks.Engine`, usadas em `Hosting/`; a abertura da sessão, em `Internal/Session/`, usa as abstrações de DI direto. O resto do código que executa transação recebe valor primitivo. | R1, NF6 | §Sessão e configuração, ADR-001, ADR-031, ADR-048 |
| RN27 | `CancellationToken` em toda operação assíncrona; sufixo `Async`. | — | convenção |
| RN28 | O Worker usa `IHostedService` e abre uma sessão por unidade de trabalho, com `await using`. | R2 | §Usuários, ADR-039 |
| RN35 | A `[50]` crítica é declarada em `.PostProcessing<T>(critical: true)` e é aguardada antes da resposta. A não crítica roda fora da chamada, sem ser aguardada. | R94 | §Steps, ADR-030, ADR-044 |
| RN36 | Exceção lançada pela fábrica do envelope, pelo executor ou por etapa é capturada pelo motor e vira `BksError` de `Infrastructure`. `OperationCanceledException` propaga. Exceção — `OperationCanceledException` inclusive — lançada **depois da `spt`** no `ConfirmAsync` ou no `CancelAsync` vai ao span e não muda o resultado. | R95, R102 | §Exceção sem envelope, §O executor, ADR-039 |

### Testes e guardas

| # | Requisito | Liga a | Fonte |
|---|---|---|---|
| RN29 | xUnit com `Assert` nativo. **Proibido FluentAssertions.** | — | CLAUDE.md |
| RN30 | Integração com Testcontainers sobre PostgreSQL real, **para todo adaptador e toda `spx`**. | NF33 | CLAUDE.md, ADR-041 |
| RN31 | As guardas ficam na pasta `Architecture/` do projeto de teste. Inspecionam o assembly por reflexão e o código-fonte C#. | NF17, NF36 | §Vocabulário normativo e guardas, ADR-018 |
| RN32 | A guarda de vocabulário lê `VOCABULARIO.md` — tipo e namespace — e confronta com os tipos públicos por reflexão. | NF16, NF19 | §Vocabulário normativo e guardas |
| RN33 | A guarda de orçamento de comentário recusa bloco acima de 5 linhas, marca de severidade, ponteiro para documento e código de spec. | NF20 | ADR-021 |
| RN34 | Cada guarda tem os três testes de NF18. | NF18 | §Vocabulário normativo e guardas |
| RN41 | As guardas de código inspecionam só `src/Bks.Engine/`; a baseline de pacotes inspeciona todo `.csproj`. | NF17, NF21 | §Vocabulário normativo e guardas, ADR-037 |
| RN45 | A lista aprovada da superfície pública fica em `tests/Bks.Engine.Tests/PublicApi/` e é conferida por teste; todo membro público tem documentação XML. A árvore de `tests/` espelha a de `src/`. | NF34, NF36 | §Layout do repositório, ADR-041 |
| RN46 | A suíte de conformidade do cache é **código-fonte**, uma classe base abstrata em `tests/Bks.Engine.Tests/Contracts/`; quem escreve o adapter copia e roda. | R105 | §A idempotência, ADR-040 |

### API de exemplo

| # | Requisito | Liga a | Fonte |
|---|---|---|---|
| RN40 | `app/dotnet/samples/Bks.Engine.Sample.Api`, Minimal API na solution, **só para teste manual**, com as chamadas num `.http` versionado. Usa só a superfície pública, por referência de projeto e sem `InternalsVisibleTo`; `IsPackable` falso; nenhum `PackageReference`. **Mostra o uso ideal**, sem comentário, nome ou rota que diga que algo mudou. Traz no mínimo: uma transação que grava só com os corpos padrão e a regra; uma com efeito depois da `spt` no confirmar; uma com reidratação; uma consulta sem log nem idempotência; uma com a regra na `spt`; o reenvio da mesma chave; a avaliação recusando entrada inválida; um cache em memória, desligado por padrão. **Três domínios** — carteira, academia e clínica —, com o SQL de domínio próprio em `sql/`. **Toda recusa devolve `422`** com a coleção inteira de erros — código, natureza e mensagem, na ordem do motor —, e a fonte do erro vai só ao log. É item de DoD de toda FEAT que toca a superfície de uso. | NF25, R118 | §A API de exemplo, ADR-037, ADR-041, ADR-046, ADR-048, ADR-054 |
| RN49 | **A 4a entrega seis das nove transações**, um `POST` por transação: `/wallet/password/validate`, `/wallet/balance`, `/gym/students`, `/gym/workout`, `/clinic/doctors` e `/clinic/schedule`. Só as duas que gravam leem o `Idempotency-Key`. As recusas são da faixa de negócio do exemplo: `62101` para senha inválida ou conta inexistente, sem dizer qual; `62102`, `62201` (aluno abaixo de 14 anos, na regra da aplicação), `62202`, `62203`, `62301` (médico já cadastrado, na regra da `spt`) e `62302`. O `sql/` traz schemas, `spt`, catálogo e carga no tenant `demo`. | RN40 | §A API de exemplo |

## 6. Requisitos não-funcionais

| # | Restrição | Categoria | Limiar de aceite | Fonte |
|---|---|---|---|---|
| NF1 | O código que executa transação não depende de framework, driver de banco nem transporte de negócio; o driver só existe na pasta do adaptador do seu banco. | Arquitetura | a guarda de fronteira de transporte recusa a dependência fora do papel da pasta; o exportador OTLP é exceção nomeada | §Vocabulário normativo e guardas, §Telemetria, ADR-033 |
| NF2 | **A fronteira com o OpenTelemetry é por papel:** o código que executa transação usa só a API; o SDK e o exportador só são tocados pela composição da telemetria. | Arquitetura | a guarda de pureza confere por pasta e namespace | ADR-022 |
| NF3 | Todo tipo público leva o prefixo do produto; toda porta, o prefixo de porta do produto. | Contrato | inspeção dos tipos públicos | §Vocabulário, ADR-038 |
| NF4 | Código, nomes de tipo e objetos de banco em inglês; documentação em PT-BR. | Convenção | revisão de código e de scripts | §Acesso a dados |
| NF5 | O que não é público fica numa área interna, fora do contrato. A raiz do projeto não tem código. | Arquitetura | guarda de superfície pública | §Superfície pública |
| NF6 | Configuração vem do host; segredo vem da porta. Sem cofre na entrega. | Segurança | inspeção das dependências do núcleo | §Sessão e configuração |
| NF7 | Os passos devolvidos não expõem payload nem resultado. | Segurança | contrato do tipo devolvido | §Recuperação e estorno |
| NF8 | A resposta de segurança não vira oráculo: o mesmo código qualquer que seja o motivo da recusa. | Segurança | teste das recusas por motivos diferentes | §Origem no código |
| NF9 | A guarda de transição resolve concorrência sem lock explícito, pela atomicidade da escrita. | Concorrência | teste de transição concorrente sobre a mesma transação | §Ciclo de vida |
| NF10 | O timeout de execução tem default de 5 minutos e é configurável; o tempo limite da `spt`, default de 30 segundos por transação no catálogo. | Operação | valores default | §Sessão e configuração, §Catálogo de transações |
| NF11 | A versão do SDK do OpenTelemetry é a do motor: atualizá-la é release do motor. | Operação | política de release | §Telemetria |
| NF12 | **O pacote documental de R118 é item de DoD do release**, junto com build e testes; README e ARCHITECTURE são item de DoD de toda task que toca tipo público. O README do componente não cita ADR, spec nem código SDD; o ARCHITECTURE cita ADR. | Entrega | ausente, desatualizado ou com afirmação divergente do código bloqueia o fechamento | CLAUDE.md do repo, ADR-021, ADR-041 |
| NF13 | Mudança de contrato público depois de publicado sobe a major, sem exceção. | Versionamento | política de release | CLAUDE.md do repo |
| NF16 | **O vocabulário normativo é `docs/canonical/VOCABULARIO.md`**, uma linha por tipo público, com papel, tipo, namespace e estado (`planejado` ou `entregue`). | Contrato | o documento acompanha o tipo público, na mesma entrega | §Vocabulário normativo e guardas |
| NF17 | **As sete guardas da FEAT das guardas**: pureza de domínio, fronteira de transporte, pureza de porta, superfície pública, baseline de pacotes, orçamento de comentário e vocabulário. | Qualidade | inventário das sete | §Vocabulário normativo e guardas, ADR-018 |
| NF36 | **As três guardas do release**: superfície aprovada (membro fora da lista aprovada ou sem documentação XML), tipo interno no lugar (tipo `internal` de topo fora de `Internal/`) e espelho da suíte (pasta de teste sem par em `src/`). Entram no 1.0.0; a FEAT que as recebe é decidida no `/spec`. | Qualidade | inventário das três, com os testes de NF18 | §Vocabulário normativo e guardas, ADR-041 |
| NF18 | **Cada guarda tem caso positivo e negativo**: nenhuma violação existe; a guarda detecta a violação plantada; a guarda aceita o legítimo. | Qualidade | os três testes por guarda | §Vocabulário |
| NF19 | **A fonte da verdade das guardas é o documento normativo**, não o teste. | Qualidade | a guarda falha se documento e código divergirem | §Vocabulário |
| NF20 | O comentário de código tem no máximo 5 linhas por bloco, sem marca de severidade, sem ponteiro para documento e sem código de spec. | Qualidade | guarda de orçamento de comentário | §Superfície pública, ADR-021 |
| NF21 | Só entra pacote da lista aprovada, por projeto. | Dependência | guarda de baseline de pacotes | §Superfície pública |
| NF23 | **Toda revisão valida se um detalhe de linguagem quebra uma regra definida** — e, antes de mudá-la, se o que quebrou foi a regra ou a leitura dela. Forma em risco: cede a forma. Comportamento em risco: a regra vence. | Processo | revisão de FEAT e de código | §Quando um detalhe de linguagem parece bater numa regra, ADR-013 |
| NF25 | **O componente é um pacote só.** A compilação gera um assembly, e o empacotamento, um pacote, `Bks.Engine`. | Entrega | `dotnet pack` da solution gera exatamente um pacote, com um único assembly | §A plataforma, ADR-033 |
| NF26 | O caminho da sessão ao driver tem **no máximo sete saltos**, nenhum só repassando. | Construção | o caminho salto a salto no `ARCHITECTURE.md`, conferido no código | §A entrega 1.0.0 (G01 NQ) |
| NF27 | Método do motor com **no máximo 30 linhas**; acima, justificativa no `ARCHITECTURE.md`. | Construção | inspeção na revisão e no parecer | §A entrega 1.0.0 (G02, G08, G10 NQ) |
| NF28 | Nenhum `bool` de modo atravessando assinaturas: valor nomeado. | Construção | revisão de código | §A entrega 1.0.0 (G11 NQ) |
| NF29 | O runner devolve o estado da `spt` com o resultado; o TXC não carrega retorno. | Construção | revisão de código | §A entrega 1.0.0 (G07, G11 NQ) |
| NF30 | Conversão por `object` só num método nomeado, com guarda de tipo. | Construção | revisão de código | §A entrega 1.0.0 (G05 NQ) |
| NF31 | Nenhum ramo de produção só para teste. | Construção | revisão de código | §A entrega 1.0.0 (G03 NQ) |
| NF32 | O batimento de contrato é testado contra o serializador do motor. | Construção | teste de contrato com `[JsonPropertyName]` | §A entrega 1.0.0 (G13 NQ) |
| NF33 | Integração com PostgreSQL real por Testcontainers para todo adaptador e toda `spx`. | Construção | inventário dos testes de integração | §A entrega 1.0.0 (P14, G14 NQ) |
| NF34 | Lista aprovada da superfície pública conferida por teste; documentação XML em todo membro público. | Construção | guarda de superfície aprovada | §A entrega 1.0.0 |
| NF37 | O runner e o batimento de contrato têm **no máximo 30 linhas por método**, sem a exceção por justificativa de NF27. | Construção | teste próprio da 4a | §Contrato permanente, ADR-053 |
| NF38 | **O motor não bloqueia de forma síncrona** sobre operação assíncrona, e **todo `await` do motor usa `ConfigureAwait(false)`**. Hoje o `SchemaReader` bloqueia e nenhum `await` usa a chamada; a correção entra antes da 4b. | Construção | inspeção do código-fonte do motor, sem `.Result`, `.Wait()` nem `GetAwaiter().GetResult()`, e sem `await` sem `ConfigureAwait(false)` | §Divergências com skills (regras 21 e 23 da `bks-dotnet-solutions`); backlog C3 e C4 |
| NF35 | **O release fecha com o `/bks:maintainability`** sobre o `Bks.Engine`, mesma rubrica do parecer NQ. **Meta: 85 ou mais.** | Qualidade | nota do parecer | §A entrega 1.0.0, ADR-041 |

<!-- /bks-escrita -->

## 7. Cenários de uso

**Cenário 1 — Transação bem-sucedida numa API**
> A API recebe a requisição e abre a sessão; a porta de identidade preenche usuário e canal. O cliente
> pede "executar o código X" com a chave. O motor pergunta à porta de autorização — sim —, lê o
> catálogo, que diz que o código grava log, usa idempotência e tem a regra na aplicação, monta o
> envelope pela fábrica e confere a entrada pelo contrato. `[10]` valida a entrada. `[20]` não encontra
> a chave e a grava pendente. **A base do executor** chama o validar, que traz os dados da `spt`, e a
> regra da aplicação roda. O executar chama a `spt`, que abre transação, persiste e grava o log pendente
> com o cabeçalho. A `spt` gera a identidade da transação e commita. O confirmar chama a `spt`, e a chave
> é concluída. `[50]` difunde o resultado. O cliente fez uma chamada só. [CONTEXT §Steps, §A autorização
> precede o pipeline, §O executor, §Registro, §Escopo transacional]

**Cenário 2 — Falha da aplicação depois de uma execução bem-sucedida**
> A execução commitou. A ação de executar do executor chama um sistema externo depois da `spt`, e ele
> falha. **A base do executor chama o cancelar**, com o erro no payload. A `spt` compensa por ação
> inversa, marca o estorno no log sem tocar no status, grava o erro e conclui a chave — tudo na mesma
> transação. Um reenvio da chave devolve o mesmo erro. [CONTEXT §Escopo transacional, §A chave de idempotência e a trilha, §Replay]

**Cenário 3 — Replay**
> O cliente reenvia a mesma intenção com a mesma chave. `[20]` encontra a chave pela consulta própria,
> devolve o resultado da primeira execução, intacto e sem marca, e encerra; o replay aparece na
> telemetria da idempotência. [CONTEXT §Replay]

**Cenário 4 — Transação órfã e recuperação**
> Um worker do host acha uma transação "em execução" além do timeout. Pede a recuperação: o motor lê
> o log — a linha pendente existe, logo a execução commitou — e devolve o estado "executada", as
> actions permitidas e o cabeçalho da execução. O worker decide cancelar e o faz **com o cabeçalho
> gravado**. O timeout não cancelou nada por conta própria. [CONTEXT §Estados do motor × log e chave, §Quem decide]

**Cenário 5 — Estorno de transação confirmada**
> Nasce transação nova, pela `spt` de estorno, com referência à original; ao executar, ela marca a
> original. O log da original fica confirmado com a marca de estorno apontando a transação de estorno —
> distinguível do cenário 2. [CONTEXT §Recuperação e estorno]

**Cenário 6 — Erro de sistema reportado ao cliente**
> A `spt` falha por infraestrutura. O motor devolve a coleção com o erro técnico e o reportável
> padrão. **O motor não decidiu qual expor.** O mesmo vale quando a falha é na abertura da sessão ou
> numa decisão. [CONTEXT §O par técnico + reportável]

**Cenário 8 — Decisão repetida e decisão de outro cabeçalho**
> O cliente cancela uma pendente e, sem receber a resposta, cancela de novo: recebe a mesma saída da
> primeira vez, e a `spt` não é chamada. Depois tenta confirmá-la: recusa. Um terceiro, com outro
> usuário, tenta cancelar uma pendente executada por outro: recusa de negócio nomeando o usuário.
> [CONTEXT §Quem decide, e a decisão repetida]

**Cenário 9 — Autorização negada**
> A porta de autorização nega o código para aquele canal. O motor devolve erro de segurança antes de
> qualquer etapa; nada foi lido nem gravado. O código é o mesmo qualquer que seja o motivo.
> [CONTEXT §A autorização precede o pipeline, §Origem no código]

**Cenário 10 — Avaliação**
> O cliente avalia a transação: o contrato é conferido, `[10]` roda, o validar traz os dados e a regra
> responde. Nada é persistido, a `[50]` não roda e a chave não é consumida — a mesma chave executa de
> verdade depois. Uma entrada inválida é recusada com a mesma resposta que a execução daria.
> [CONTEXT §Modos de execução]

**Cenário 11 — Telemetria composta**
> O cliente pede a telemetria pelo motor e acrescenta a instrumentação dele. Os spans do cliente e do
> motor saem no mesmo trace, com o tenant no recurso, e as métricas aparecem por código e canal. Outro
> cliente não pede: nada é coletado. [CONTEXT §Telemetria]

**Cenário 12 — `[50]` crítica que falha**
> A transação confirma, e a `[50]` crítica, que publica o evento da perna seguinte, falha. A resposta
> ainda não saiu, porque a crítica é síncrona. O motor estorna a própria transação pela action de
> cancelar da `spt`, e ela termina estornada sem referência. O cliente recebe o erro da `[50]` e o
> erro de infraestrutura do motor: a transação não foi reportada como concluída. Com a `[50]` não
> crítica, o cliente já teria recebido o desfecho no fim do `[40]`, e a falha ficaria só no span.
> [CONTEXT §Steps, §Recuperação e estorno]

**Cenário 13 — Estorno cancelado e novo estorno**
> Um estorno é executado — a original fica marcada — e, antes de confirmar, cancelado: o cancelar
> desfaz a marca, e a original volta a confirmada sem marca. O estorno cancelado continua no log. Um
> novo estorno da mesma original é aceito e a marca de novo. Um terceiro estorno recusa: a original já
> foi estornada. [CONTEXT §Recuperação e estorno]

**Cenário 14 — Efeito depois da confirmação que falha**
> A ação de confirmar do executor chama a `spt`, que confirma, e depois registra a operação num sistema
> externo, que estoura o tempo. O cliente recebe sucesso: a transação está confirmada, e a falha do
> efeito fica no span. Se o consumidor precisar desfazer, o caminho é um estorno. [CONTEXT §O executor]

**Cenário 15 — Banco pela configuração**
> O consumidor compõe o motor sem informar o banco: o motor usa PostgreSQL. Outro consumidor informa
> PostgreSQL explicitamente e escreve o mesmo código de sessão, registro e transação. Nenhum tipo que o
> consumidor usa nomeia o banco. [CONTEXT §A escolha do banco]

**Cenário 16 — Replay pelo cache**
> O host registra um cache e um mecanismo próprio que o aquece. Uma transação confirma; o reenvio da
> chave é respondido pelo cache, com o mesmo resultado, sem marca e sem ir ao banco. O
> motor não gravou no cache. O cache não crítico cai: o próximo reenvio lê do banco e devolve o mesmo
> resultado, e a falha vai à telemetria. Com o cache declarado crítico, a queda recusa antes de
> executar. Uma chave ainda pendente, reenviada, vai sempre ao banco. [CONTEXT §A idempotência]

> **Cenário 17 — Replay desligado: revogado** com o modo sem replay [CONTEXT §A idempotência]; o número
> não é reusado.

**Cenário 18 — Executar agora, decidir depois**
> Uma API executa um pagamento em modo pendente: o executor para depois do executar, a chave fica
> aguardando decisão e o cliente recebe a identidade da transação. Um reenvio da mesma chave devolve a
> mesma saída, sem executar de novo. Horas depois, o mesmo usuário, do mesmo canal, confirma pela
> identidade e pelo código: o motor recupera, confere o cabeçalho, reidrata o envelope pela fábrica e
> chama o confirmar do executor. Outro usuário, tentando decidir, é recusado. [CONTEXT §Modos de
> execução, §Quem decide]

> **Cenário 19 — Consulta por executor direto: revogado** com o executor direto [CONTEXT §O executor,
> ADR-054]; o número não é reusado. O caso passou ao cenário 22.

**Cenário 20 — Composição errada**
> Um consumidor registra um código sem fábrica de envelope; outro registra o mesmo código duas vezes;
> outro declara a `[50]` crítica como desacoplada. Os três processos não sobem: a composição recusa
> nomeando o código, sem I/O e sem virar resultado. [CONTEXT §Registro por código]

**Cenário 21 — Procedure ausente e ação que não chama a `spt`**
> O catálogo aponta uma `spt` que não foi criada no banco: a execução devolve o erro próprio de
> procedure ausente, e o `DEBUG.md` diz onde olhar. Um executor sobrescreve o executar e devolve sucesso
> sem chamar a `spt`: erro tipado. Outro chama a `spt` duas vezes na mesma ação: a segunda é recusada.
> [CONTEXT §O executor, §Perguntas em aberto/Artefatos pendentes]

**Cenário 22 — Consulta como transação completa**
> Um código de consulta é declarado no catálogo sem log e sem idempotência. A execução não passa pela
> `[20]`, e a chave informada não é lida. A base percorre validar, regra, executar e confirmar; a `spt`
> recebe as actions sem o bit de registro, nada grava no log nem na chave, e a identidade da transação
> volta vazia. Uma `spt` que grava, ligada por engano a um código sem log, recusa antes de gravar.
> [CONTEXT §O executor, §Catálogo de transações, §Valores e combinação]

**Cenário 23 — Regra na `spt`**
> Cadastrar médico é declarado com a regra na `spt`. O motor não chama a regra da aplicação e informa a
> `spt` pelo contexto de domínio. O validar da `spt` recusa um médico já cadastrado com erro de negócio.
> Duas requisições simultâneas passam pelo validar, e o executar da segunda recusa pelo índice único. A
> mesma `spt`, chamada por um código com a regra na aplicação, dá o mesmo desfecho. [CONTEXT §O papel da
> spt, §O executor]

**Cenário 24 — Corrida na mesma chave**
> Duas requisições chegam com a mesma chave. A primeira grava a chave pendente e executa. A segunda pede
> pendente, a chave já existe, nada muda, e o motor a recusa com erro de contrato antes de chegar ao log.
> [CONTEXT §A chave de idempotência e a trilha, §Por que `[20]` não é redundante]

> O cenário 7 da v6 ("a mesma especificação nas duas plataformas") foi revogado com o Go
> [CONTEXT §A plataforma]; o número não é reusado.

## 8. Arquitetura e fronteiras de integração

> O motor **fornece** o TXC (contexto da transação) ao consumidor — identidade e rastreio que viram os parâmetros explícitos
> da `spt`. Não tem domínio de negócio. [CONTEXT §Glossário, §TXC e composição]

### Camadas

Hexagonal, com núcleo puro e adaptadores de banco e de segurança na infraestrutura, **no mesmo
assembly**: a separação é por pasta e papel, conferida por guarda. [CONTEXT §A plataforma,
§Vocabulário normativo e guardas]

```
Consumidor (API / serviço / worker — .NET)
  │ compõe o motor (banco pela chave; se quiser, cache e telemetria)
  │ registra transações por código: fábrica do envelope + executor + etapas
  │ abre a sessão; chama executar | executar pendente | avaliar | decidir a pendente
  ▼
Núcleo do motor
  ├── identidade na sessão · autorização antes do catálogo
  ├── catálogo (tempo limite; log, idempotência e regra por código) + contrato permanente (JSON Schema)
  ├── pipeline [10] → [20] → [40] → [50]
  │     [40] = executor de base única: validar → regra → executar → confirmar | cancelar
  ├── máquina de estados · decisão (cabeçalho, decisão repetida) · actions permitidas
  ├── portas públicas: identidade, autorização, segredo, cifra, data de referência, cache
  ├── portas internas: runner, catálogo, log, armazenamento da chave
  └── resultado e coleção de erros · spans e métricas (API OTel)
  ▼
Adaptador do banco da chave        Composição da telemetria (SDK OTel + OTLP)
  (interno; 1.0.0: PostgreSQL)
  ├── runner sobre a spt (CALL, por nome, com tempo limite)
  ├── leitura do catálogo e do log · armazenamento da chave · leitura da trilha
  └── scripts no schema bks: tabelas, spx, fcn, template, demonstração, verificação, migrations
  ▼
PostgreSQL — a spt controla a transação, o commit e o rollback
```

### Layout do repositório

```
bks-motor-sdk/
  docs/canonical/     este PRD, o CONTEXT, VOCABULARIO e PACOTES
  specs/              FEAT/TEST/TASK
  app/
    dotnet/           Bks.Engine, Bks.Engine.Tests, a API de exemplo e o pacote documental
    sql/postgresql/   tables · functions · procedures · version · templates · samples · verify · migrations
  outputs/            o diagrama de arquitetura e o treinamento
```

[CONTEXT §Layout do repositório, §A entrega 1.0.0]

### Fronteira com o banco

A única forma de conversa é a `spt`, chamada por `CALL` em conexão direta, com os parâmetros ligados
por nome. O que trafega no payload, no contexto de domínio e no dado do envelope é negociado entre
aplicação e `spt`; o motor lê apenas sucesso, identidade da transação e erro. [CONTEXT §O banco,
§O layout da spt, §Dados]

### Fronteira transacional

O escopo transacional é todo do banco. **O motor conduz a transação; a aplicação decide o negócio; a
`spt` faz o ACID (atomicidade, consistência, isolamento e durabilidade).** O motor fica com controle
de estado, pipeline, encadeamento das actions, compensação disparada, segurança e a interface para os
consumidores. **Não fica com o controle transacional do banco, nem com a regra de negócio, nem com a
decisão sobre uma transação recuperada.** [CONTEXT §O que o motor dá, §Escopo transacional]

## 9. Plano de entrega

**Um release: `Bks.Engine` 1.0.0**, com o conteúdo dos marcos `F1` a `F5`, só com PostgreSQL. Nenhuma parte é
publicada sozinha. O SQL Server segue depois, como minor. [CONTEXT §A entrega 1.0.0]

```
1.0.0 = [F1 → F2 → F3 → F4 → F5]  →  SQL Server (minor)
```

As fases deixam de ser publicações e passam a ser **marcos internos de conteúdo**, cada um verificado
pelos seus cenários:

<!-- bks-escrita: ignorar -->

| Marco | Conteúdo | Verificado por | Depende de |
|---|---|---|---|
| **F1** | **Contrato e caminho feliz.** As sete guardas; configuração com a chave de banco, sessão descartável, segredo, identidade e autorização com os adaptadores padrão; resultado e erros, com o par reportável e a falha inesperada tipada; registro tipado com fábrica de envelope e recusa de composição; catálogo com tempo limite, as declarações de log, idempotência e regra na `spt`, e contrato; runner interno e adaptador PostgreSQL; executor de base única; pipeline `[20]` + `[40]`, com a chave gravada pendente antes do executar; **compensação pela base, com o erro da causa na chave**; herança de dado entre actions; actions e máquina de estados; DDL do log, da chave, da trilha e do catálogo; as rotinas auxiliares; template e `spt` de demonstração. | cenários 1 (sem as etapas opcionais), 2, 15, 20, 21, 22, 23 e 24 | — |
| **F2** | **Idempotência e replay.** `[20]` completa, estado da chave, replay, erro de execução em andamento; o cache só lido, crítico e não crítico, e a suíte de conformidade. | cenários 3 e 16 | F1 |
| **F3** | **Recuperação e decisão.** Estado esperado forçado, execução desconhecida apurada pelo log, recuperação com cabeçalho; **modo pendente e as duas decisões**, com reidratação; conferência do cabeçalho, decisão repetida, estorno com a marca no executar, desfeita no cancelar, estorno cancelado preservado e as recusas por motivo. | cenários 4, 5, 8, 13 e 18 | F1, F2 |
| **F4** | **Etapas opcionais, avaliação e observabilidade.** `[10]` e `[50]` crítica e não crítica, com as bases tipadas; avaliação; efeito depois da `spt`; spans internos; métricas nas Semantic Conventions; composição da telemetria com o tenant no recurso. | cenários 1 completo, 10, 11, 12 e 14 | F1 |
| **F5** | **Fechamento do release.** As três guardas do release; o pacote `Bks.Engine` 1.0.0; o artefato de scripts com `migrations/`; a pipeline de publicação; o pacote documental conferido contra o código; o parecer de manutenibilidade. | consumidor instala pelo registro, aplica os scripts e roda o cenário 1; parecer ≥ 85 | F1–F4 |
| **SQL Server** | O valor `SqlServer` na chave, o adaptador interno, DDL, `spx`, template de `spt`, política de conexão e teste de integração; os pacotes do driver e do contêiner de teste, a aprovar. **Minor.** | o cenário 1 sobre SQL Server, com o mesmo código de consumidor do PostgreSQL | 1.0.0 |

<!-- /bks-escrita -->

**O recorte em FEATs** [`STATUS.md`, CONTEXT §A entrega 1.0.0]:

<!-- bks-escrita: ignorar -->

| Ordem | FEAT | Cobre | Estado |
|---|---|---|---|
| 1 | guardas de arquitetura | as sete guardas | **concluída**: TASKs 001 a 028 |
| 2 | composição e sessão | options, chave de banco, recusa de composição, sessão, cabeçalho, segredo e política de conexão, identidade, data de referência, telemetria da sessão, API de exemplo com os três domínios | **concluída**: TASKs 029 a 042 |
| 3 | esquema SQL | DDL, `spx`, `fcn`, template, demonstração, verificação, `migrations/` | **concluída**: TASKs 043 a 058 |
| 4a | executor, caminho feliz e compensação | registro tipado, autorização, catálogo com as três declarações, contrato, `[20]` que só consulta e registra, executor de base única, compensação, adaptador PostgreSQL, spans da execução, seis transações da API de exemplo | **concluída** em 2026-11-24: TASKs 059 a 087; **emenda** antes da 4b, com a compensação da exceção depois do executar, a causa `50203`, a origem `Application`, a fonte da `spt`, o `From<T>`, as constantes de código e as correções de recurso assíncrono |
| 4b | idempotência, replay e cache | replay pela `[20]`, cache só lido, crítico e não crítico, suíte de conformidade | a especificar |
| 4c | recuperação, pendente, decisão e estorno | modo pendente, as duas decisões, reidratação, decisão repetida, estorno, recuperação e estorno de linha sem chave | a especificar |
| 4d | etapas opcionais e avaliação | `[10]`, `[50]` crítica e não crítica, avaliação | a especificar |
| 5 | telemetria | spans de métrica, métricas, composição, nomes | a especificar |
| 6 | publicação e documentação | as três guardas do release (se não entrarem antes), pacote, artefato de scripts, pipeline, pacote documental, treinamento | a especificar |

<!-- /bks-escrita -->

**A transação sai em quatro FEATs**, na ordem 4a, 4b, 4c e 4d, decidida pelo autor ao especificar a
primeira. A 4a cobre o marco `F1` com a compensação que era do `F3`; a 4b, o `F2`; a 4c, o resto do `F3`;
a 4d, parte do `F4`. [ADR-053, CONTEXT §O que mudou desde v18]

**A emenda da 4a** corrige, antes da 4b, o que a 4a entregou diferente das decisões fechadas: a exceção do
executor depois do executar commitado, que não compensa; a causa do cancelamento, que sai como o negócio
padrão; a origem da recusa da aplicação, que sai como motor. Leva também as decisões que vieram
depois: a fonte declarada pela `spt`, o `From` genérico e os códigos como constantes públicas. Leva ainda as
duas correções de recurso do backlog, o bloqueio síncrono e o `ConfigureAwait(false)`. É emenda da FEAT da 4a, com o `TEST` e as TASKs
dela, e não uma FEAT nova. [CONTEXT §Escopo transacional e quem compensa, §Os dois eixos, §Origem no
código, §Ações no envelope, §Faixas de código, §Divergências com skills; ADR-054 item 3, ADR-055 a 059]

## 10. Critérios de aceite

Critérios de comportamento, seguidos dos de forma .NET e dos de release.

- [ ] Uma solução consumidora executa o cenário 1 usando somente o **pacote publicado** e o **artefato
      de scripts** da mesma release, sobre PostgreSQL.
- [ ] O processo sobe com o banco fora do ar: composição e abertura de sessão não fazem I/O.
- [ ] A string de conexão não está na configuração e chega pela porta de segredo; o segredo não
      aparece na representação textual.
- [ ] O cenário 9 recusa antes de qualquer etapa, sem tocar no banco, com o mesmo código para motivos
      diferentes.
- [ ] Uma entrada fora do contrato é recusada com erro de contrato antes de chamar a `spt`; um código
      inativo no catálogo não executa.
- [ ] O tempo limite do catálogo é aplicado ao comando da `spt`; `0` executa sem limite.
- [ ] O cenário 1 chega ao confirmar com **uma chamada do cliente**; o executor que só implementa a
      regra grava e confirma.
- [ ] O cenário 2 deixa o banco consistente, o log pendente com a marca de estorno, a chave concluída
      com erro, e o reenvio da chave devolve o mesmo erro; **o consumidor não escreveu `try`/`catch`**.
- [ ] O cenário 3 não reprocessa e devolve o resultado da primeira execução, sem marca no resultado.
- [ ] O cenário 16 vale: replay pelo cache igual ao do banco, e o motor nunca grava no cache. Cache não
      crítico fora do ar segue pelo banco; cache crítico fora do ar recusa antes de executar. Chave
      pendente ou aguardando nunca é respondida pelo cache.
- [ ] O cenário 18 vale: a pendente é decidida pela identidade e pelo código; o reenvio da chave não
      executa de novo; "aguardando" não vence por tempo; a decisão com outro cabeçalho recusa.
- [ ] O cenário 4 apura o estado pelo log, devolve as actions permitidas e o cabeçalho da execução, e
      **o timeout não disparou cancelamento**.
- [ ] O cenário 5 é distinguível do cenário 2 pelo status do log e pela transação de estorno.
- [ ] O cenário 6 devolve o par técnico + reportável, e **o motor não decidiu qual expor**.
- [ ] O cenário 8 vale nos três casos: repetição devolve o desfecho sem chamar a `spt`; confirmar a
      cancelada recusa; outro cabeçalho recusa nomeando o primeiro campo diferente.
- [ ] O cenário 10 não deixa linha no log, na chave nem na trilha, e recusa a entrada inválida como a
      execução recusaria.
- [ ] O cenário 11 vale, e **sem a composição nenhum provider é criado**.
- [ ] O cenário 22 não passa pela `[20]`, não lê a chave, não liga o bit de registro e não grava; a
      `spt` que grava, chamada sem o bit, recusa com o código próprio e não grava nada.
- [ ] O cenário 23 vale: com a regra na `spt`, a regra da aplicação não é chamada; a recusa vem do
      validar e, na corrida, do executar; os dois modos dão o mesmo desfecho.
- [ ] O cenário 24 recusa a segunda requisição antes do log, sem mudar a chave.
- [ ] Uma linha do catálogo sem uma das três declarações é recusada pelo banco, e a que declara
      idempotência sem log também.
- [ ] A chave ausente recusa só no código com idempotência, depois da leitura do catálogo.
- [ ] O cenário 20 vale nos três casos, na subida, sem I/O.
- [ ] O cenário 21 vale nos três casos, cada um com o seu código.
- [ ] Uma etapa não pode ser registrada no lugar de outra, e a `[10]` não aciona action.
- [ ] Duas transicionadoras na mesma chamada são recusadas com erro da faixa de contrato.
- [ ] Uma `spt` sem o bloco de uma action retorna sucesso e o motor segue.
- [ ] Uma `spt` que declara erro de negócio tem a classificação **respeitada**, ainda que o código
      esteja fora da faixa.
- [ ] Erro sem envelope é infraestrutura em todos os casos testados — driver, timeout, socket, deadlock.
- [ ] Transição concorrente sobre a mesma transação é resolvida pela guarda na escrita, sem lock.
- [ ] As dez guardas existem, cada uma com os três testes de `NF18`.
- [ ] Nenhum atributo de métrica carrega identidade da transação, chave ou usuário.
- [ ] Toda saída pública que falha por motivo técnico devolve o par técnico + reportável; a falha que
      já traz erro de negócio não ganha o padrão.
- [ ] Uma etapa, o executor ou a fábrica do envelope que lança exceção produz falha de infraestrutura
      tipada, no pipeline e na decisão da pendente; o cancelamento da chamada propaga.
- [ ] O cenário 12 vale nas duas variantes: com a crítica, a transação termina estornada sem
      referência e a resposta só sai depois da `[50]`; com a não crítica, a resposta sai antes.
- [ ] O cenário 14 vale: efeito que falha depois da `spt` do confirmar devolve sucesso; efeito que
      falha depois da `spt` do cancelar devolve a falha original, não falha de compensação.
- [ ] Um executor com dependência de porta da aplicação, de tempo de vida por requisição, é registrado
      por tipo e resolvido do escopo da sessão.
- [ ] O cenário 13 vale: a original recebe a marca no executar do estorno, o cancelar do estorno a
      desfaz, e nenhuma linha de estorno é apagada.
- [ ] Cada motivo de recusa de estorno tem o seu código, de `60600` a `60604`.
- [ ] O estado recuperado traz os passos da trilha da chave, em ordem, sem payload nem resultado.
- [ ] As operações internas de `R100` aparecem como spans no mesmo trace da operação pública.
- [ ] O cenário 15 vale: sem a chave, o motor usa PostgreSQL, e nenhum tipo público fora de
      `Bks.Engine.Hosting` nomeia banco.

### Forma .NET

- [ ] `dotnet build` limpo, sem warning; `dotnet test` verde, com xUnit e `Assert` nativo.
- [ ] `net10.0` em todos os `.csproj`; a solution é `.slnx`.
- [ ] `dotnet pack` gera exatamente um pacote, `Bks.Engine` 1.0.0, com um único assembly (NF25); a API
      de exemplo não gera pacote.
- [ ] Nenhum `InternalsVisibleTo` do `Bks.Engine` inclui a API de exemplo (RN40).
- [ ] Nenhum arquivo de código na raiz do `Bks.Engine`; nenhum tipo de `Internal` público; nenhum tipo
      `internal` de topo fora de `Internal/`.
- [ ] A guarda de pureza recusa uma referência ao SDK do OpenTelemetry plantada fora de
      `Bks.Engine.Hosting`; a de fronteira recusa `Npgsql` ou `Dapper` plantado fora de
      `Internal/Database/PostgreSql/`, e `Bks.Engine.Internal.Database.*` referenciado fora dele e de
      `Hosting/`.
- [ ] A guarda de baseline recusa um pacote fora da lista aprovada; nenhum `.csproj` referencia
      `Microsoft.Extensions.Caching.*` nem driver de Redis.
- [ ] `BksAction` não tem valor `16`.
- [ ] `BksEngineOptions` não tem `ConnectionString`, `SessionScope`, modo de idempotência nem `UserId`.
- [ ] `BksResult<T>` não tem `IsReplay`.
- [ ] O valor padrão da chave de banco é `BksDatabase.PostgreSql`.
- [ ] `BksExecutor<TEnvelope, TOut>` não pode ser estendido fora do assembly; no
      `BksTransactionalExecutor`, só `ApplyRuleAsync` é `abstract`; `BksDirectExecutor` não existe.
- [ ] Sem `AddBksEngineTelemetry`, nenhum `TracerProvider` nem `MeterProvider` é criado.
- [ ] Uma etapa que lança `InvalidOperationException` produz `BksResult` com falha de `Infrastructure`;
      com `OperationCanceledException`, a exceção propaga.
- [ ] Um `ConfirmAsync` que lança depois da `spt` devolve `BksResult` de sucesso, e a exceção aparece no
      span.
- [ ] `BksActionMessage.From<T>` recusa `string` e o próprio envelope, e nenhum membro público da mensagem recebe `object`.
- [ ] O erro que a `spt` declara chega com o `source` dela em `BksError.Source` e no span.
- [ ] A chamada cancelada entre o executar e o confirmar chama o cancelar com a causa `50203`, conclui a
      chave com ele e propaga o cancelamento.
- [ ] A recusa da regra da aplicação sai com a origem `Application`.
- [ ] Todo código que o motor produz tem constante pública no tipo das constantes de código, e nenhuma fábrica interna
      de erro usa literal numérico.
- [ ] O motor não tem `.Result`, `.Wait()` nem `GetAwaiter().GetResult()` sobre tarefa, e todo `await`
      dele usa `ConfigureAwait(false)`.
- [ ] A lista aprovada em `PublicApi/` bate com a superfície, e todo membro público tem documentação XML.
- [ ] A árvore de `tests/` espelha a de `src/`.
- [ ] Todo adaptador, toda `spx` e toda `fcn` têm teste de integração com PostgreSQL por Testcontainers.

### Release

- [ ] O pacote está no GitLab Package Registry, publicado pela pipeline na tag `1.0.0`.
- [ ] O artefato de scripts está anexado à mesma release, com a mesma versão, e traz `migrations/` e a
      tabela de versão de schema.
- [ ] `README.md`, `ARCHITECTURE.md`, `DEBUG.md`, `CHANGELOG.md`, README da API de exemplo, treinamento e diagrama presentes
      e **conferidos contra o código**; o README sem ADR nem código de spec.
- [ ] O `ARCHITECTURE.md` e o README de `app/sql/` dizem por que a chave e a trilha não têm chave
      estrangeira e que quem limpa remove as duas na mesma transação de banco.
- [ ] A API de exemplo traz os sete usos mínimos de RN40, nos três domínios, e devolve `422` com a
      coleção em toda recusa.
- [ ] Os critérios de construção `NF26` a `NF34` conferidos.
- [ ] `/bks:maintainability` sobre o `Bks.Engine` com nota **85 ou mais**.

## 11. Riscos e assunções

<!-- bks-escrita: ignorar -->

| Risco / assunção | Impacto | Mitigação |
|---|---|---|
| **A18** — O release único concentra o risco: nada sai até tudo estar pronto, e o primeiro consumidor real só aparece na 1.0.0. | Alto | marcos internos verificados por cenário (§9); a API de exemplo exercita a superfície pública desde a FEAT de composição e sessão |
| **A19** — O executor obrigatório tira do consumidor o encadeamento livre; um caso que não caiba em validar → regra → executar → confirmar fica sem forma. | Médio | as quatro ações são sobrescrevíveis; o modo pendente cobre o "decidir depois"; a consulta deriva da mesma base. Caso novo é decisão do autor, não exceção no código |
| **A20** — A meta de 85 depende de uma rubrica externa; o NQ 3.0.0 teve 84. | Médio | os critérios NF26–NF34 são exatamente os achados que puxaram o NQ para baixo; conferidos na revisão de cada FEAT, não só no fim |
| **A21** — A documentação diverge do código: no NQ, cerca de 110 afirmações. | Médio | conferência contra o código como item da FEAT de documentação (R118) |
| **A22** — Com o cache aquecido pelo consumidor, um mecanismo de aquecimento errado responde diferente do banco. | Médio | a regra do contrato (esquecer, nunca divergir) e a suíte de conformidade em código-fonte (RN46) |
| **A11** — Afrouxar uma regra certa por um detalhe de linguagem mal lido. | Médio | NF23 |
| **A15** — Com um pacote só, `Npgsql` e `Dapper` — e, no SQL Server, o driver dele — entram no grafo de todo consumidor. | Médio | custo aceito no ADR-033; se pesar, separar pacote sobe a major |
| **A16** — Com um assembly só, a direção núcleo → adaptador deixa de ser garantida pelo compilador. | Médio | a guarda de fronteira confere por pasta, com teste de violação plantada (NF1, NF18) |
| **A2** — A chave e a trilha crescem sem purga até o serviço de retenção existir; a chave aguardando nunca vence. | Alto (operacional, após adoção) | as regras que o serviço respeita estão na documentação (R63), inclusive remover a chave e a trilha juntas; a governança da pendente é do host |
| **A4** — O núcleo de parâmetros da `spt` é fixo para todo o sistema; mudar um parâmetro do núcleo é breaking. | Médio | o contexto de domínio em JSON absorve o que é de cada negócio; validar o núcleo contra a `spt` de demonstração e uma real antes de fechar o esquema SQL |
| **A5** — Compensação por ação inversa não restaura o estado se outra transação alterou o dado no intervalo. | Médio | decisão registrada; documentar como contrato de uso |
| **A6** — Compensação falhada exige intervenção humana. | Médio | o host precisa de alerta próprio sobre esse estado; o `DEBUG.md` cobre o caso |
| **A12** — A versão do SDK do OpenTelemetry é a do motor: o cliente fica preso a instrumentações compatíveis, e compor a telemetria também por fora conflita. | Médio | NF11; a documentação diz que a telemetria se compõe num lugar só |
| **A13** — O log registra como autor da decisão o cabeçalho original: numa varredura, quem de fato decidiu não aparece no log. | Baixo | decisão aceita pelo autor (ADR-019); o host registra na trilha dele que a varredura agiu |
| **A14** — A forma SQL Server da v3 pode não portar direto. | Baixo | a fase do SQL Server decide a forma; a v3 é referência, não norma |
| **A8** — O NQuantic é referência consultável, não normativa. | Baixo | o que entrou vale pelos ADR-014 a 054, não por vir de lá |
| ~~**A23** — Uma consulta ligada por engano a um executor transacional grava log.~~ **Revogado** com o executor direto. | — | ADR-054 |
| **A24** — Uma consulta de dado sensível declarada com log grava o dado no log; o motor não tem guarda para isso. | Médio | as declarações não têm padrão e obrigam a escolher; a revisão do catálogo é de quem o preenche; a `spt` que grava sem log continua recusada (R123) |
| **A25** — A consulta passa de uma ida ao banco para três: validar, executar e confirmar. | Baixo | custo aceito no ADR-054 para ter um fluxo só |
| **A26** — O `NJsonSchema` traz o `Newtonsoft.Json` para todo consumidor, por transitividade. | Baixo | custo aceito no ADR-053; o `JsonSchema.Net` exige taxa no binário |

<!-- /bks-escrita -->

O risco `A3` da v9 (empacotamento em aberto) fechou com a publicação decidida no CONTEXT v13. O `A17`
(Redis fora do ar no modo cache) deu lugar ao cache crítico (R115) e ao risco do aquecimento (A22).

## 12. Questões em aberto

**Nenhuma pergunta em aberto.** O CONTEXT v22 não tem nenhuma. A última, da v20, sobre a fonte do erro
que a `spt` declara, o autor respondeu em 2026-12-01 pelo ADR-056. [CONTEXT §Perguntas em aberto]

Os ajustes que a v10 listava aqui fecharam: as TASKs 006 e 007 saíram ajustadas na FEAT das guardas,
concluída, e os três trechos de redação antiga do CONTEXT foram corrigidos até a v17.

### Artefatos do release — sem decisão pendente

Não são perguntas: as decisões que os governam estão fechadas. [CONTEXT §Perguntas em aberto/Artefatos pendentes]

- códigos: recusas de decisão, `[50]` crítica, cache crítico, reidratação nula, modo pendente sem log;
- recuperação e estorno da linha de log sem chave, na 4c;
- lista completa dos nomes de telemetria nas Semantic Conventions, com os da sessão, hoje internos, e
  os atributos do acerto no cache;
- suíte de conformidade do cache e o cache em memória da API de exemplo;
- pipeline de publicação: tag, `pack`, registro e anexo dos scripts;
- versão de `Microsoft.Extensions.Options`;
- número de dias e divisão do treinamento, na FEAT de documentação;
- na emenda da 4a: o `50203` no código, no `ARCHITECTURE.md` e no `VOCABULARIO.md`; o valor `Application`
  na lista aprovada e no `VOCABULARIO.md`; o construtor interno do `BksError`; o `From<T>` na lista aprovada;
  os nomes da semente e do contexto do envelope na FEAT e no `VOCABULARIO.md`;
- na emenda da 4a, o tipo das constantes de código: nome, namespace, padrão de nome, lista aprovada e
  `VOCABULARIO.md`;
- na documentação: o porquê da chave e da trilha sem chave estrangeira, e os dois porquês da TASK-053, no
  `ARCHITECTURE.md` e no README de `app/sql/`.

Saíram da lista, porque a composição e a sessão os fixaram: a forma dos segredos nas options, o nome da
propriedade de `BksDatabase`, o destino de `UserId?` e o nome da porta de segredo. Saíram também, fixados
pelo esquema, os valores do estado da chave, os códigos de estorno, o índice do estorno ativo, o template
e o DDL. Saíram, fixados pela 4a, os códigos da procedure ausente e das duas recusas do executor, os
nomes do envelope e da semente e a versão do pacote de JSON Schema.
[CONTEXT §Sessão e configuração, §A chave de idempotência e a trilha, §Recuperação e estorno]

## 13. Fontes

- `docs/canonical/CONTEXT.md` (**v22**): fonte de todos os requisitos
- `docs/canonical/VOCABULARIO.md` e `docs/canonical/PACOTES.md`: os documentos normativos
- `decisions/ADR-001` a `ADR-060`. Em especial:
  - 038: prefixo `IBks`
  - 039: executor obrigatório, registro tipado, sessão e runner interno
  - 040: idempotência no banco e cache só lido; parcialmente superseded pelo 054
  - 041: release 1.0.0, pacote documental e critérios de construção
  - 042: modo pendente
  - 043: a saída da `[30]`
  - 044: bases tipadas por etapa
  - 045: publicação
  - 046: API de exemplo em três domínios
  - 047: forma da composição e da sessão
  - 048: a sessão alinhada ao NQ 3.x: sem marca de replay, nomes de telemetria públicos, `422` no exemplo
  - 049: o esquema alinhado ao NQ 3.x: sem journal, schema `bks`, marca de estorno no executar
  - 050: o bit de registro pelo tipo do executor; superseded pelo 054
  - 051: os passos da recuperação pela trilha
  - 052: o contrato das rotinas e da `spt`
  - 053: a transação em quatro FEATs e o contrato do executor
  - 054: executor único; o catálogo decide log, idempotência e onde mora a regra
  - 055: a causa do cancelamento é de infraestrutura, e o erro da aplicação tem origem `Application`
  - 056: o erro da `spt` leva a fonte que ela declarou, por construtor interno
  - 057: o cancelamento da chamada tem o código `50203`
  - 058: os nomes da mensagem e da semente ficam; o `From` passa a genérico
  - 059: os códigos do motor viram constantes públicas
  - 060: a chave e a trilha ficam sem chave estrangeira; a limpeza remove as duas juntas
- `outputs/maintainability/backlog-1.0.0.md`, coluna "antes da 4b": as correções de recurso assíncrono
- `specs/features/FEAT-guardas-de-arquitetura.md`, `FEAT-composicao-e-sessao.md` e `FEAT-esquema-sql.md`
  (concluídas) e `FEAT-transacao-executor.md` (concluída, com emenda a especificar)
- `CLAUDE.md` do repositório e o perfil global: `NF12`, `NF13`, `RN1`, `RN15`, `RN27`, `RN29`, `RN30`
- `docs/history/PRD-v13-2026-12-01.md` e as anteriores: o que esta versão substitui

> O `/spec` cita apenas `docs/canonical/` e `decisions/`.
