---
projeto: bks-motor-sdk
version: 1
baseado_em: docs/canonical/CONTEXT.md (v2)
status: rascunho
atualizado: 2026-09-09
---

# PRD — bks-motor-sdk

**Status:** Rascunho
**Versao:** 1
**Owner:** Fabio (autor)
**Criado:** 2026-09-09
**Atualizado:** 2026-09-09

> Todo requisito deste documento rastreia para uma secao do `docs/canonical/CONTEXT.md`. A coluna
> **Fonte** de cada tabela cita a secao de origem. Onde o contexto e omisso, o ponto aparece em
> **§12 Questoes em aberto** — nunca preenchido por inferencia.

---

## 1. Problema

Toda API e todo Worker que executa transacao sobre banco relacional reescreve, projeto a projeto, o
mesmo conjunto: um fluxo de etapas, um contrato de chamada ao banco, um controle de estado da
transacao, uma guarda de idempotencia e a instrumentacao de rastreio. Cada reescrita e uma chance
nova de divergir — no formato do erro, na ordem das etapas, no que e persistido, em o que acontece
quando o processo cai entre o commit e a resposta.

Quem paga o custo e o proprio time de desenvolvimento: nao ha um lugar unico onde a regra do fluxo
transacional esteja escrita e verificada, e cada solucao carrega sua propria variante. [CONTEXT
§Proposito do produto, §Usuarios]

## 2. Objetivo

**Objetivo primario:** entregar uma biblioteca .NET 10 que padroniza o fluxo transacional de APIs e
Workers sobre banco relacional, de forma reusavel e verificavel — falando com o banco somente por
stored procedure, sob um contrato unico. [CONTEXT §Proposito do produto]

**Objetivos secundarios:**

- fluxo em etapas de ordem fixa, com pontos de extensao declarados [CONTEXT §Pipeline]
- ciclo de vida explicito da transacao, com estado duravel, recuperacao e compensacao [CONTEXT
  §Actions e ciclo de vida, §Recuperacao e estorno]
- idempotencia orquestrada, com replay barato [CONTEXT §Replay]
- observabilidade embutida, sem a aplicacao montar `Activity` a mao [CONTEXT §Escopo/Dentro]

### Metrica de sucesso

O contexto canonico nao fixa metrica quantitativa de produto. A verificacao de sucesso desta versao
e binaria e esta em **§10 Criterios de aceite**: uma solucao consumidora executa uma transacao
completa — `Execute`, `Confirm`, replay, `Cancel` e `RecoverAsync` — usando so o pacote publicado e
os scripts entregues, nos dois dialetos. [CONTEXT §Escopo/Dentro]

## 3. Publico-alvo

O consumidor e o proprio time de desenvolvimento, nao um usuario final. Duas formas de uso, ambas
de primeira classe: [CONTEXT §Usuarios]

| Consumidor | Escopo de sessao | Origem da identidade |
|---|---|---|
| **API HTTP** (Minimal API, Controllers) | `Scoped` — uma sessao por requisicao | header da requisicao |
| **Worker / daemon** | `Singleton` — uma sessao na subida | `IConfiguration`; o `UserId` e o proprio servico |

O motor nao presume qual dos dois esta ativo: `IBksSessionAccessor` atende os dois com a mesma
assinatura.

Perfil tecnico: desenvolvedor .NET que escreve tanto o C# do consumidor quanto a `spt` do negocio —
o contrato do motor atravessa as duas pontas.

## 4. Escopo

### Dentro

- **SDK .NET 10** em tres pacotes: `Bks.Engine` (Core, sem driver), `Bks.Engine.SqlServer`,
  `Bks.Engine.PostgreSql` [CONTEXT §Escopo/Dentro]
- **Scripts de banco por dialeto**: schema do journal, tabela de log de negocio, `spx` auxiliares e
  o template de `spt` normativo. O entregavel e biblioteca **mais** scripts [CONTEXT §Acesso a dados]
- Pipeline de cinco etapas com obrigatoriedade declarada [CONTEXT §Pipeline]
- Contrato fixo de `spt`: 15 parametros de entrada + `@pPayload` + 4 de saida [CONTEXT §Acesso a dados]
- Maquina de estados da transacao, com recuperacao e estorno [CONTEXT §Actions e ciclo de vida]
- Idempotencia com guarda de replay [CONTEXT §Replay]
- Journal transacional em duas camadas [CONTEXT §Registro em duas camadas]
- Observabilidade por `ActivitySource` / OpenTelemetry, com `TraceId` e `SpanId` no contrato
  [CONTEXT §Escopo/Dentro]

### Fora

| O que | Por que | Fonte |
|---|---|---|
| Host, interface, `Program.cs` de producao | e biblioteca, nao aplicacao | §Escopo/Fora |
| EF Core, ORM, SQL ad-hoc | procedure-only e premissa do processo transacional | §Escopo/Fora |
| Cofre de credencial | configuracao vem de `IConfiguration` | §Escopo/Fora |
| Publicacao de evento (broker) | o consumidor tem o journal e publica no proprio host | §Escopo/Fora |
| Scheduler / varredura de transacao orfa | o motor entrega `RecoverAsync`; a varredura e do host | §Escopo/Fora |
| Regra de negocio | roda na aplicacao, entre `Validate` e `Execute` | §Escopo/Fora |
| Montagem do response | acontece no adapter, fora do pipeline | §Escopo/Fora |
| Modelos de dominio prontos (`Account`, `Ledger`, `Entry`) | nao ha estrutura bancaria aqui | §Escopo/Fora |
| Vocabulario e hierarquia de agencia bancaria | quem tiver poe no payload | §Escopo/Fora |
| Implementacao de `IBksReferenceDateProvider` | a porta e declarada, a implementacao e do consumidor | §Escopo/Fora |
| Orquestracao de compensacao pelo motor | a aplicacao chama `Cancel` no `catch` dela | §Escopo transacional e quem compensa |
| Purga de `bks_transaction_step` | adiado deliberadamente | §Registro em duas camadas |

## 5. Requisitos funcionais

| # | Requisito | Prio | Fonte no CONTEXT |
|---|---|---|---|
| R1 | O motor expoe `BksEngineOptions` com exatamente cinco campos: `ConnectionString`, `TenantId`, `SessionScope`, `ExecutionTimeout`, `UserId?`. | P0 | §Sessao e configuracao |
| R2 | A sessao e partida em `BksEngineOptions` (estatico, singleton) e `BksSession` (por requisicao), com escopo `Scoped` (default) ou `Singleton`. | P0 | §Sessao e configuracao |
| R3 | `SessionScope = Singleton` so e aceito com `UserId` vindo de `IConfiguration`; a recusa acontece no startup, nao em runtime. | P0 | §Sessao e configuracao |
| R4 | Abrir a sessao nao dispara I/O proprio. | P0 | §Sessao e configuracao |
| R5 | `ReferenceDate?` e resolvido por `IBksReferenceDateProvider`; sem provider registrado, fica nulo. | P1 | §Sessao e configuracao |
| R6 | Toda transacao carrega chave de idempotencia obrigatoria; ausente, o motor gera um `Guid` como fallback. A chave vive na transacao, nao na sessao. | P0 | §Sessao e configuracao |
| R7 | O Core declara `IBksProcedureExecutor` e nao referencia Dapper nem driver de banco. | P0 | §Acesso a dados |
| R8 | Toda `spt` obedece a assinatura unica: 15 parametros de entrada, `@pPayload` e 4 de saida — `OUTPUT` no SQL Server, `INOUT` no PostgreSQL, entrada identica nos dois. | P0 | §Acesso a dados |
| R9 | O payload de negocio trafega como JSON unico em `@pPayload`; nao ha parametro proprio por negocio. | P0 | §Acesso a dados |
| R10 | O pipeline tem cinco etapas de ordem fixa: `[10]` Validation, `[20]` Idempotency, `[30]` PreProcessing, `[40]` Processing, `[50]` PostProcessing. `[20]` e `[40]` sao obrigatorias; o consumidor nao reordena. | P0 | §Pipeline |
| R11 | `[50]` roda tambem em falha e nao monta resposta; a montagem do response acontece no adapter. Fire-and-forget e suportado. | P0 | §Pipeline |
| R12 | As actions sao `[Flags]`: `Validate=1`, `Execute=2`, `Confirm=4`, `Cancel=8`, `Register=16`. | P0 | §Actions e ciclo de vida |
| R13 | O motor recusa combinacao invalida de action: transicionadoras (`Execute`, `Confirm`, `Cancel`) vao sempre com `Register`, nunca duas transicionadoras na mesma chamada; `Validate` combina com uma transicionadora herdando o `Register` dela, ou vai sozinho. | P0 | §Actions e ciclo de vida |
| R14 | O motor e sempre two-phase: `Execute` deixa a transacao em `Executed`, `Confirm` leva a `Confirmed`. As duas fases correm dentro do mesmo `[40] Processing`. | P0 | §Actions e ciclo de vida, §Dados |
| R15 | A maquina de estados cobre `Pending`, `Executing`, `Executed`, `Confirmed`, `Reversed`, `Cancelled`, `ExecutionUnknown`, `CompensationFailed`. | P0 | §Actions e ciclo de vida |
| R16 | A transicao de estado e validada de forma atomica no proprio `UPDATE`, com guarda de status — nunca num `IF` anterior. `@pExpectedStatus` permite forcar a guarda em retomada e estorno. | P0 | §Actions e ciclo de vida |
| R17 | Passado o `ExecutionTimeout`, uma transacao em `Executing` tem estado apurado como `ExecutionUnknown`. | P0 | §Actions e ciclo de vida |
| R18 | O journal do motor persiste em `bks_transaction`, `bks_transaction_step` e `bks_idempotency`, conforme o DDL fixado; escrito pelas `spx` do motor. | P0 | §Registro em duas camadas |
| R19 | `TenantId` compoe a chave de idempotencia — indice unico em `(TenantId, IdempotencyKey)`; a PK de `bks_transaction` e `CorrelationId`. | P0 | §Registro em duas camadas, §Recuperacao e estorno |
| R20 | `ExecutePayload` guarda o payload do `Execute` bem-sucedido e so ele; `Confirm` e `Cancel` nao a sobrescrevem. | P0 | §Registro em duas camadas |
| R21 | O log de negocio e escrito por `spxLogTransaction` na action `Register`, com NSU sequencial e status `P`/`C` e `StatusEstorno` `E`. `spxLogTransaction` tambem alimenta a idempotencia. | P0 | §Registro em duas camadas |
| R22 | Dentro do template de `spt`, `Register` roda antes do `Execute`; o NSU e gerado dentro da transacao, dentro de `spxLogTransaction`, e so quando a action e `Execute`. | P0 | §Registro em duas camadas |
| R23 | Cada action e testada por bitmask em bloco independente na `spt`; a ausencia de um bloco nao produz erro. | P0 | §Registro em duas camadas, §O que o motor NAO garante |
| R24 | A auditoria entra no mesmo `BEGIN TRAN` do negocio: nao ha transacao autonoma nem par `AuditIn`/`AuditOut`. | P0 | §Registro em duas camadas |
| R25 | O envelope de saida padroniza `success`, `nsu` e `error`; `@pPayload` de entrada e o `data` de saida sao negociados entre aplicacao e `spt` — o motor nao os abre. | P0 | §Dados |
| R26 | Uma action que retorna sucesso com `data` vazio herda o `data` do `Execute` da transacao corrente, lido do contexto em memoria — nem `bks_transaction_step` nem `bks_idempotency` sao consultadas para isso. | P0 | §Dados |
| R27 | `bks_idempotency` guarda dados brutos e o status de sucesso, nao a resposta pronta. | P0 | §Replay |
| R28 | Encontrar a chave de idempotencia nao e erro: `[20]` devolve os mesmos dados brutos com `IsReplay` ligado e encerra o pipeline. Nao ha handler de replay — o adapter recebe o mesmo `BksResult` de uma execucao normal. | P0 | §Replay |
| R29 | `@pNsu` vai `0` na entrada do `Execute` e volta preenchido; em `Confirm` e `Cancel` vai o valor obtido e ecoa igual. So o motor o escreve, e so no retorno do `Execute`. | P0 | §NSU |
| R30 | Os erros sao tipados em tres faixas: `Contract` 40000-49999, `Infrastructure` 50000-59999, `Business` 60000-69999. `BksError` e `record (BksErrorType Type, int Code, string Message, string Source)`. | P0 | §Erros |
| R31 | O motor devolve `BksResult<T>` — Result Pattern com sucesso, `BksError` e `IsReplay`. Nao ha excecao de negocio escapando. | P0 | §Arquitetura e identidade, §Glossario |
| R32 | As portas outbound publicas sao `IBksProcedureExecutor` (obrigatoria) e `IBksReferenceDateProvider` (opcional). `IBksJournalReader` e interna ao adapter. Nao ha porta de idempotencia nem de publicacao de evento. | P0 | §Portas outbound |
| R33 | `GetStateAsync` e `RecoverAsync` sao operacoes do motor, nao actions da `spt`, e devolvem `BksTransactionState` — nao decidem nada. | P0 | §Recuperacao e estorno |
| R34 | `BksTransactionState.AllowedActions` vem preenchido pelo motor, derivado do `Status` pela maquina de estados. | P0 | §Recuperacao e estorno |
| R35 | `BksTransactionState.Steps` traz so metadados — acao, tempos e erro; nao carrega `Payload` nem `Result`. | P0 | §Recuperacao e estorno |
| R36 | Estorno de transacao confirmada e transacao nova, com `CorrelationId` proprio, referenciando a original em `ReversalOf` e marcando-a `Reversed`. Reusa a action `Cancel` da propria `spt` com `@pExpectedStatus = Confirmed` — nao ha procedure separada de estorno. | P0 | §Recuperacao e estorno |
| R37 | A `spt` controla o proprio escopo transacional: abre `BEGIN TRAN`, persiste, grava log e auditoria, e sai por `COMMIT` ou `ROLLBACK`. O motor nao controla transacao de banco. | P0 | §Escopo transacional e quem compensa |
| R38 | A aplicacao informa o erro no `Cancel` dentro do `@pPayload`, em formato `{ "error": { ... } }` — sem parametro novo. A `spt` grava esse erro com a compensacao, para que um replay devolva o mesmo erro. | P0 | §Escopo transacional e quem compensa |
| R39 | O motor emite Activity/spans por `ActivitySource` sem que a aplicacao monte `Activity` a mao; `TraceId` e `SpanId` estao no contrato de 15 parametros. | P0 | §Escopo/Dentro, §Glossario (TXC) |
| R40 | O entregavel inclui os scripts SQL por dialeto: schema do journal, tabela de log de negocio, `spx` auxiliares e o template de `spt` normativo — sem eles o pacote compila e falha em execucao. | P0 | §Acesso a dados |
| R41 | O template de `spt` e normativo e documenta o contrato de uso do `try`/`catch` com `Cancel`; o mesmo contrato consta do `README.md`. | P0 | §Escopo transacional e quem compensa |

## 6. Requisitos nao-funcionais

| # | Restricao | Categoria | Limiar de aceite | Fonte |
|---|---|---|---|---|
| NF1 | Os tres pacotes tem alvo unico `net10.0`. Nao ha multi-targeting nem compatibilidade com framework anterior — o projeto e green field, sem versao publicada a manter. | Plataforma | `<TargetFramework>net10.0</TargetFramework>` nos tres `.csproj`; a solution e `.slnx` | §Proposito do produto, §Escopo/Dentro; CLAUDE.md do repo |
| NF2 | O Core (`Bks.Engine`) referencia apenas `System.*` — sem Dapper, sem driver, sem framework web. | Arquitetura | teste de arquitetura recusa referencia proibida no Core | §Arquitetura e identidade, §Acesso a dados |
| NF3 | Todo tipo publico leva prefixo `Bks`. | Contrato | inspecao dos tipos publicos dos tres pacotes | §Arquitetura e identidade |
| NF4 | Namespace raiz `Bks.Engine`; os pacotes sao `Bks.Engine`, `Bks.Engine.SqlServer`, `Bks.Engine.PostgreSql`. O nome do repositorio nao entra no contrato publico. | Contrato | metadados do pacote publicado | §Arquitetura e identidade |
| NF5 | Codigo, nomes de tipo e objetos de banco em ingles; documentacao em PT-BR. | Convencao | revisao de codigo e de scripts | §Arquitetura e identidade, §Acesso a dados |
| NF6 | Nomenclatura de procedure sem underscore: `sptCreateUser`, `spxLogTransaction`. | Convencao | revisao dos scripts entregues | §Acesso a dados |
| NF7 | O contrato de entrada da `spt` e identico nos dois dialetos; so a forma de saida difere (`OUTPUT` vs `INOUT`). | Portabilidade | a mesma chamada C# atende os dois adapters | §Acesso a dados |
| NF8 | Configuracao vem de `IConfiguration`, restrita a camada Infrastructure. Sem cofre de credencial. | Seguranca | inspecao das dependencias do Core | §Sessao e configuracao |
| NF9 | `Steps` de `BksTransactionState` nao expoe `Payload` nem `Result` — podem ser grandes e conter dado sensivel. | Seguranca | contrato do record | §Recuperacao e estorno |
| NF10 | A guarda de transicao resolve concorrencia sem lock explicito, pela atomicidade do `UPDATE`. | Concorrencia | teste de transicao concorrente sobre a mesma transacao | §Actions e ciclo de vida |
| NF11 | `ExecutionTimeout` tem default de 5 minutos e e configuravel. | Operacao | valor default de `BksEngineOptions` | §Sessao e configuracao |
| NF12 | Testes em xUnit com `Assert` nativo; integracao com Testcontainers. Sem FluentAssertions. | Qualidade | referencias do projeto de teste | CLAUDE.md do repo |
| NF13 | `README.md` e `ARCHITECTURE.md` sao item de DoD, junto com build e testes. | Entrega | ausente ou desatualizado bloqueia o fechamento da task | CLAUDE.md do repo |
| NF14 | Mudanca de contrato publico depois de publicado sobe a major, sem excecao. | Versionamento | politica de release | CLAUDE.md do repo |

## 7. Cenarios de uso

**Cenario 1 — Transacao bem-sucedida numa API**
> Uma Minimal API recebe a requisicao, o adapter abre a `BksSession` `Scoped` e monta a transacao
> com a chave de idempotencia do cliente. `[20]` nao encontra a chave; `[30]` chama a `spt` com
> `Validate` e a aplicacao aplica a regra de negocio sobre os objetos trazidos — nada foi persistido
> ate aqui. `[40]` chama a `spt` com `Execute | Register`: a `spt` abre `BEGIN TRAN`, persiste,
> grava log e auditoria, gera o NSU e commita. A aplicacao segue seu fluxo, conclui, e chama
> `Confirm`. `[50]` publica o evento. O adapter monta o response. [CONTEXT §Escopo transacional]

**Cenario 2 — Falha na aplicacao apos `Execute` bem-sucedido**
> O `Execute` commitou e a transacao ficou `Executed`. A aplicacao encontra problema proprio que a
> impede de confirmar, cai no `catch` e chama `Cancel` com `{ "error": { ... } }` no `@pPayload`.
> A `spt` compensa por acao inversa, grava o erro junto com a compensacao e commita. O cliente
> recebe o erro; um replay futuro devolve o mesmo erro. [CONTEXT §Escopo transacional]

**Cenario 3 — Replay**
> O cliente reenvia a mesma intencao com a mesma chave de idempotencia. A requisicao ganha
> `CorrelationId` novo, mas `[20]` encontra a chave em `bks_idempotency`, devolve os dados brutos da
> execucao original com `IsReplay` ligado e encerra o pipeline. O adapter recebe o mesmo
> `BksResult` de uma execucao normal e monta o mesmo response. [CONTEXT §Replay]

**Cenario 4 — Transacao orfa e recuperacao**
> Um Worker do host varre `bks_transaction` por `(Status, UpdatedAt)` e encontra transacoes em
> `Executing` alem do `ExecutionTimeout`. Chama `RecoverAsync`, recebe `BksTransactionState` com
> `Status = ExecutionUnknown` e `AllowedActions` preenchido, e **decide** — o motor nao decide. Se a
> decisao for compensar, o host chama `Cancel` com o `ExecutePayload` devolvido. [CONTEXT
> §Recuperacao e estorno]

**Cenario 5 — Estorno de transacao confirmada**
> Uma transacao ja `Confirmed` precisa ser estornada. Nasce transacao nova, com `CorrelationId`
> proprio e `ReversalOf` apontando a original. Chama a action `Cancel` da propria `spt` com
> `@pExpectedStatus = Confirmed`; a original passa a `Reversed`. Nao ha procedure separada de
> estorno. [CONTEXT §Recuperacao e estorno]

## 8. Arquitetura e fronteiras de integracao

> O motor **nao aplica** o template TXC-aware de §8a–§8d como padrao de implementacao proprio: ele
> nao tem Bounded Context de negocio nem Aggregate — nao ha dominio bancario aqui. O que ele faz e
> **fornecer** o TXC ao consumidor, no sentido do glossario do CONTEXT: o conjunto de identidade e
> rastreio serializado nos 15 parametros fixos. Esta secao descreve o desenho do motor em forma
> livre, como o proprio template prevê para o caso nao-TXC. [CONTEXT §Glossario, §Escopo/Fora]

### Camadas

Hexagonal, com Core de dominio puro (`System.*` apenas) e Infrastructure nos adapters de dialeto.
A dependencia aponta de Infrastructure para Core, nunca o contrario. [CONTEXT §Arquitetura e
identidade]

```
Consumidor (API Minimal / Worker)
  │ abre BksSession, monta a transacao com IdempotencyKey e TenantId
  ▼
Bks.Engine (Core)
  ├── pipeline [10] Validation → [20] Idempotency → [30] PreProcessing
  │              → [40] Processing → [50] PostProcessing
  ├── maquina de estados + AllowedActions
  ├── porta IBksProcedureExecutor
  └── BksResult<T> / BksError
  ▼
Bks.Engine.SqlServer | Bks.Engine.PostgreSql (Infrastructure)
  ├── implementa IBksProcedureExecutor com Dapper
  ├── IBksJournalReader (interno ao adapter)
  └── scripts do dialeto: journal, spx, template de spt
  ▼
Banco relacional — a spt controla BEGIN TRAN / COMMIT / ROLLBACK
```

### Portas

| Porta | Papel | Obrigatoria | Visibilidade |
|---|---|---|---|
| `IBksProcedureExecutor` | executar a `spt` | sim — e o eixo do motor | publica |
| `IBksReferenceDateProvider` | resolver `ReferenceDate` | nao | publica |
| `IBksJournalReader` | consultar o journal | — | interna ao adapter |

Nao ha porta de idempotencia (vive em `bks_idempotency`, orquestrada pela `spt`) nem de publicacao
de evento. [CONTEXT §Portas outbound]

### Fronteira com o banco

A unica forma de conversa e a stored procedure, sob assinatura unica: 15 parametros de entrada,
`@pPayload` e 4 de saida. O que trafega dentro de `@pPayload` e do `data` do envelope e negociado
entre aplicacao e `spt` — o motor le apenas `success`, `nsu` e `error`. [CONTEXT §Acesso a dados,
§Dados]

### Fronteira transacional

O escopo transacional e todo do banco. O motor fica com controle de estado, orquestracao do
pipeline e a interface para APIs e Workers — nao com o controle transacional. [CONTEXT §Escopo
transacional e quem compensa]

## 9. Plano de entrega

Cada fase e verificavel de ponta a ponta. As fases sao fatias verticais: a F1 ja executa uma
transacao real contra o banco.

| Fase | Descricao | Entregavel | Dependencias |
|---|---|---|---|
| **F1** | **Contrato e caminho feliz.** Core com `BksEngineOptions`, `BksSession`, `BksResult<T>`, `BksError`, `IBksProcedureExecutor`; pipeline `[20]`+`[40]`; actions e maquina de estados; adapter SQL Server; DDL do journal; `spxLogTransaction`; template de `spt`. | `Execute` + `Confirm` funcionando de ponta a ponta no SQL Server, com NSU e journal gravados | nenhuma |
| **F2** | **Idempotencia e replay.** Etapa `[20]` completa, `bks_idempotency`, `IsReplay`, heranca de `data` entre actions. | replay devolve os dados brutos da execucao original sem reprocessar | F1 |
| **F3** | **Compensacao e recuperacao.** Action `Cancel` com erro no payload, `@pExpectedStatus`, `ExecutionUnknown` por timeout, `GetStateAsync`, `RecoverAsync`, `BksTransactionState` com `AllowedActions`, estorno via `ReversalOf`. | os cenarios 2, 4 e 5 de §7 executam | F1, F2 |
| **F4** | **Etapas opcionais e observabilidade.** `[10]` Validation, `[30]` PreProcessing, `[50]` PostProcessing (roda tambem em falha, fire-and-forget); `ActivitySource` e spans por etapa. | pipeline completo com trace ponta a ponta | F1 |
| **F5** | **Segundo dialeto.** `Bks.Engine.PostgreSql` com `INOUT`, scripts e template proprios. | a mesma suite de testes de F1-F4 verde no PostgreSQL | F1-F4 |
| **F6** | **Empacotamento e publicacao.** Pacotes NuGet, distribuicao dos scripts, `README.md` e `ARCHITECTURE.md`. | consumidor instala pelo registro e roda o cenario 1 | F5, e as questoes Q1, Q3 e Q4 de §12 |

## 10. Criterios de aceite

- [ ] Uma solucao consumidora executa o cenario 1 de §7 usando somente o pacote publicado e os
      scripts entregues, no SQL Server e no PostgreSQL.
- [ ] O cenario 2 (falha apos `Execute`) deixa o banco consistente e o replay devolve o mesmo erro.
- [ ] O cenario 3 (replay) nao reprocessa e devolve `IsReplay` ligado.
- [ ] O cenario 4 (recuperacao) devolve `BksTransactionState` com `AllowedActions` correto para cada
      estado da maquina.
- [ ] O cenario 5 (estorno) cria transacao nova com `ReversalOf` e marca a original `Reversed`.
- [ ] Uma `spt` sem o bloco de uma action retorna sucesso e o motor segue — a action ausente e no-op,
      nao erro.
- [ ] Uma combinacao invalida de action (duas transicionadoras, transicionadora sem `Register`) e
      recusada com erro da faixa `Contract`.
- [ ] `SessionScope = Singleton` sem `UserId` em `IConfiguration` falha no startup.
- [ ] Teste de arquitetura recusa referencia a Dapper ou driver dentro de `Bks.Engine`.
- [ ] Transicao concorrente sobre a mesma transacao e resolvida pela guarda no `UPDATE`, sem lock
      explicito.
- [ ] `README.md` e `ARCHITECTURE.md` presentes e atualizados; o contrato de uso do `try`/`catch`
      com `Cancel` consta dos dois e do template de `spt`.

## 11. Riscos e assuncoes

| Risco / assuncao | Impacto | Mitigacao |
|---|---|---|
| **A2** — `bks_transaction_step` retem payload e result indefinidamente: cresce rapido e guarda dado potencialmente sensivel. Adiado deliberadamente. | Alto (operacional, apos adocao) | forma provavel: `spx` de purga por idade entregue pelo motor, agendada pelo host — mesmo padrao do `RecoverAsync`. Nao entra nesta versao. [CONTEXT §Registro em duas camadas] |
| **A3** — A distribuicao e o versionamento dos scripts SQL nao estao decididos (Q3, Q4 de §12); a F6 depende disso. | Alto (bloqueia publicacao) | fechar antes da F6; nao bloqueia F1-F5 |
| **A4** — O contrato de 15 parametros e fixo para todo o sistema. Se um caso real exigir um 16o, a mudanca e breaking. | Alto (se acontecer apos publicar) | validar o contrato contra pelo menos duas `spt` reais antes de fechar a F1; depois de publicado, sobe major (NF14) |
| **A5** — Assumido que compensacao por acao inversa cobre os casos de negocio dos consumidores. O CONTEXT registra que a compensacao nao restaura o estado anterior se outra transacao alterou o dado no intervalo. | Medio | e decisao registrada, nao limitacao a corrigir; documentar no `README.md` como contrato de uso [CONTEXT §O que o motor NAO garante] |
| **A6** — `CompensationFailed` exige intervencao humana, sem saida automatica. | Medio | decisao registrada; o host precisa de alerta proprio sobre esse estado |
| **A7** — Assumido que os dois dialetos aceitam a mesma assinatura de entrada, divergindo so na saida. Nao ha validacao empirica registrada. | Medio | a F5 valida; se divergir, o contrato de entrada e revisto antes da publicacao |
| **A8** — O `nq-sdk` e referencia consultavel e nao normativa, e so `Core/Domain` e `Core/Enums` estavam implementados la. O que se herdou foi desenho, nao codigo testado. | Baixo | ja tratado: a consolidacao divergiu dele deliberadamente em quase todos os eixos |

## 12. Questoes em aberto

Herdadas do CONTEXT.md v2. Nenhuma bloqueia as fases F1-F5.

- [ ] **Q1 — Registro interno de publicacao.** Nexus, GitLab Package Registry ou outro? Nenhuma
      fonte decide. Bloqueia a F6. [CONTEXT §Lacunas]
- [ ] **Q2 — Arquivo do template de `spt`.** Decidido normativo; o arquivo em si ainda nao existe.
      Vira artefato da F1. [CONTEXT §Lacunas]
- [ ] **Q3 — Distribuicao dos scripts SQL.** Embutidos no pacote como recurso, artefato separado, ou
      versionados so no repositorio? Bloqueia a F6. [CONTEXT §Lacunas]
- [ ] **Q4 — Migracao de schema entre versoes do motor.** Como o consumidor atualiza o banco quando
      o journal mudar? Bloqueia a F6. [CONTEXT §Lacunas]
- [ ] **Q5 — Retencao de `bks_transaction_step`.** Adiado deliberadamente em 2026-09-08. Nao bloqueia
      esta versao; registrado como risco A2. [CONTEXT §Registro em duas camadas]

## 13. Fontes

- `docs/canonical/CONTEXT.md` (v2): fonte unica de todos os requisitos, decisoes e lacunas deste PRD
- `CLAUDE.md` do repositorio: NF11 (documentacao como DoD) e NF12 (major em mudanca de contrato)
- `docs/canonical/PRD-bks-motor-sdk.md`: nao havia versao anterior — este e o v1

> As fontes primarias (`docs/input/notas/`, `decisions/ADR-001..006`, `docs/input/research/`) estao
> consolidadas no CONTEXT.md e sao citadas por meio dele. A partir deste ponto, o `/spec` cita
> apenas `docs/canonical/` — nunca `docs/input/` ou `docs/design/` direto.
