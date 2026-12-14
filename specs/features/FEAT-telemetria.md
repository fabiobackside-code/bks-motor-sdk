---
relacionada: [ADR-014, ADR-020, ADR-022, ADR-025, ADR-039, ADR-040, ADR-048, ADR-054, ADR-063, ADR-064]
---
# FEAT-telemetria

- **Bounded Context:** A telemetria do motor: os spans que ele abre, as métricas que ele mede, os nomes que
  publica e a composição do OpenTelemetry que ele faz a pedido do cliente.
- **Status:** Concluída em 2026-12-14
- **Projeto:** bks-motor-sdk
- **Marco do PRD (documento de requisitos do produto):** `F3`, fechamento. É a T-15 do plano de fechamento,
  depois da 4d.
- **Baseado em:** `docs/canonical/PRD-bks-motor-sdk.md` (v14), os requisitos de telemetria, as regras de
  nomes e pacotes e o cenário 11; `docs/canonical/CONTEXT.md` (v28), § Telemetria; a especificação de feature
  da 4d, que deixou para esta os atributos e as métricas das etapas novas; e as decisões do autor de 2026-12-13, tomadas na entrevista
  desta especificação.
- **Padrão de implementação:** `[TXC]`. A telemetria fica nas classes internas de telemetria e na
  composição; o código que executa transação continua usando só a API de `System.Diagnostics`.
- **Depende de:** a especificação da validação, do pós-processamento e da avaliação, concluída em 2026-12-11
- **Criado:** 2026-12-13

---

## Objetivo

O canônico promete mais telemetria do que o código entrega. Hoje o motor abre os spans da sessão, da
execução, das etapas, do catálogo, da chave e da `spt`, e mede só a duração da abertura da sessão. Toda
operação pública abre o mesmo span de execução. A composição do OpenTelemetry, `AddBksEngineTelemetry`,
não existe, e o tenant não chega ao recurso.

Ao fim desta especificação de feature (FEAT):

- **O cliente compõe a telemetria pelo motor** com uma chamada, e os spans dele e os do motor saem no
  mesmo trace, com o tenant no recurso. Sem a chamada, nada é coletado.
- **Cada operação pública tem o seu span**, e a chamada à `spt` segue as convenções de banco do
  OpenTelemetry, para a ferramenta de monitoramento de aplicação (APM) a reconhecer como banco.
- **As cinco métricas do canônico existem**, mais o contador do estorno automático, com atributos de
  conjunto fechado.
- **A lista de nomes é um artefato conferido por teste**: todo nome público de `BksDiagnostics` está nela,
  e nada nela falta em `BksDiagnostics`.

Quem usa é a operação: o time que acompanha o motor em produção, monta painel e alarme e investiga uma
transação pelo trace.

Cobre do PRD:

- requisitos: os spans sem instrumentação do consumidor, a fonte e o medidor sem provider, a composição a
  pedido do cliente, os instrumentos, os atributos fechados, os spans internos e os nomes pelas convenções;
- cenário: 11, a telemetria composta.

> *Decisão: a chamada à `spt` segue as convenções de banco do OpenTelemetry; os conceitos do motor seguem
> com o prefixo `bks.`. (autor, 2026-12-13)*

> *Decisão: a chave de idempotência continua crua no span da chave. O acesso ao backend de traces passa a
> ser controle de segurança de quem opera o motor, e o README do motor diz isso. (autor, 2026-12-13)*

---

## Regras de negócio

### A composição

1. **`AddBksEngineTelemetry(Action<BksTelemetryOptions> configure)`** é extensão de `IServiceCollection`,
   encadeada depois do `AddBksEngine`. Ela liga o OpenTelemetry com a fonte e o medidor do motor, o que o
   cliente acrescenta em `Tracing` e `Metrics`, o log do OpenTelemetry e a exportação pelo protocolo do OpenTelemetry (OTLP) de traces,
   métricas e log.
2. **`BksTelemetryOptions`** tem `ServiceName`, obrigatório e não vazio, `Tracing`, um
   `Action<TracerProviderBuilder>` opcional, e `Metrics`, um `Action<MeterProviderBuilder>` opcional.
3. **O recurso dos providers** leva `service.name` com o `ServiceName` e `bks.tenant.id` com o `TenantId`
   das options do motor. Um processo serve um tenant.
4. **A composição recusa na subida**, com `BksCompositionException` nomeando o motivo: a chamada sem o
   `AddBksEngine` antes, a segunda chamada e o `ServiceName` vazio.
5. **Endereço do coletor, amostragem e fila vêm das variáveis `OTEL_*`**, que o SDK lê. O motor não as
   duplica em option.
6. **Sem a chamada, nada é coletado.** O `AddBksEngine` segue só declarando a fonte e o medidor, sem criar
   provider, como hoje.
7. **Os pacotes** `OpenTelemetry.Extensions.Hosting` e `OpenTelemetry.Exporter.OpenTelemetryProtocol`, na
   `1.19.1`, entram no `Bks.Engine`, aprovados pelo autor em 2026-12-13, ao lado do
   `OpenTelemetry.Api.ProviderBuilderExtensions` que já está lá. Só a composição, em `Bks.Engine.Hosting`,
   toca o SDK e o exportador; a guarda de pureza confere.

### Os spans das operações públicas

8. **Cada operação pública da sessão abre um span próprio**, que recebe os erros da falha como eventos
   `bks.error`, como o de execução recebe hoje. *(autor, 2026-12-13)*

   | Operação | Span |
   |---|---|
   | `ExecuteAsync` | `bks.transaction.execute` |
   | `ExecutePendingAsync` | `bks.transaction.execute_pending` |
   | `EvaluateAsync` | `bks.transaction.evaluate` |
   | `ConfirmPendingAsync` | `bks.transaction.confirm` |
   | `CancelPendingAsync` | `bks.transaction.cancel` |
   | `RecoverAsync` e `RecoverByKeyAsync` | `bks.transaction.recover` |
   | `CloseUnknownAsync` | `bks.transaction.close` |
   | `ReverseAsync` | `bks.transaction.reverse` |

9. **Todo span de operação pública** leva `bks.transaction.code`, `bks.channel` e, quando a operação acha
   ou gera a transação, `bks.transaction.id` com o número sequencial único (NSU) da transação.

### Os spans internos

10. **A chamada à `spt` segue a convenção de banco.** O nome do span é `CALL {spt}`, e ele leva
    `db.system.name` igual a `postgresql`, `db.operation.name` igual a `CALL`, `db.stored_procedure.name`
    com o nome da `spt` e `bks.transaction.action` com a action. `bks.procedure` e o nome fixo
    `bks.spt.exec` saem. *(autor, 2026-12-13)*
11. **A leitura do log pela recuperação**, que serve às decisões, à recuperação, ao encerramento e à
    conferência do estorno, abre o span `bks.transaction.read`. Ele substitui o `bks.pending.recover` do
    canônico.
12. **O `bks.execution.record` do canônico sai da lista.** Desde que o log passou a ser gravado pela própria
    `spt`, o motor não faz chamada separada de gravação, e o span não teria o que medir.
13. **Os spans que já existem ficam**: `bks.session.open`, `bks.session.secret`, `bks.catalog.resolve`,
    `bks.idempotency.check` e os das etapas.
14. **Os spans das etapas** são `step.10`, `step.20`, `step.40` e `step.50`, todos constantes públicas de
    `BksDiagnostics`. O `step.10` e o `step.50` deixam de ser constantes internas.
15. **O `step.50` leva `bks.postprocessing.critical`**, verdadeiro ou falso. O da não crítica continua filho
    do span da operação, no mesmo trace, mesmo fechando depois dele.

### O estorno automático no trace

16. **O span da operação pública ganha o evento `bks.reversal.automatic`** quando o motor desfaz a
    transação pela falha da `[50]` crítica. O evento leva `bks.outcome`, `Success` quando desfez e `Failure`
    quando o desfazer falhou e a transação ficou `CompensationFailed`.

### As métricas

17. **Seis instrumentos**, todos no medidor do motor:

    | Instrumento | Tipo | Atributos |
    |---|---|---|
    | `bks.transaction.duration` | histograma, segundos | `bks.operation`, `bks.transaction.code`, `bks.channel`, `bks.outcome`, `error.type` na falha |
    | `bks.session.open.duration` | histograma, segundos | `bks.channel`, `bks.outcome`, `error.type` na falha |
    | `db.client.operation.duration` | histograma, segundos | `db.system.name`, `db.operation.name`, `db.stored_procedure.name`, `bks.transaction.action`, `error.type` na falha |
    | `bks.idempotency.outcomes` | contador | `bks.idempotency.outcome` |
    | `bks.idempotency.cache.failures` | contador | nenhum |
    | `bks.postprocessing.reversals` | contador | `bks.transaction.code`, `bks.outcome` |

18. **`bks.transaction.duration` mede as oito operações públicas**, recusa incluída. `bks.operation` tem
    conjunto fechado: `execute`, `execute_pending`, `evaluate`, `confirm`, `cancel`, `recover`, `close` e
    `reverse`. Substitui o atributo de modo do canônico. *(autor, 2026-12-13)*
19. **`db.client.operation.duration` substitui o `bks.spt.duration` do canônico** e mede cada chamada à
    `spt`, a do `Cancel` inclusive. *(autor, 2026-12-13)*
20. **`bks.idempotency.outcome` passa a texto de conjunto fechado**, no span e na métrica: `registered`, a
    chave nova registrada; `replayed`, a resposta de uma chamada anterior, pelo banco ou pelo cache;
    `in_progress`, a chave em andamento; e `key_conflict`, a chave de outro código. Hoje o span leva o
    número do estado.
21. **`bks.postprocessing.reversals` conta cada estorno automático**, com o desfecho do desfazer.
    *(autor, 2026-12-13)*
22. **Atributo de métrica é de conjunto fechado.** NSU, chave, usuário e dispositivo ficam no span, nunca na
    métrica. `error.type` é a natureza do erro, `BksErrorType`, nunca o código.

### O que não entra em span

23. **Payload, saída, senha, mensagem de erro e mensagem de exceção** não entram em span nem em métrica,
    como hoje. O motor não escreve log.
24. **A chave de idempotência entra crua** no `bks.idempotency.check`, como hoje. O README do motor diz que
    quem lê os traces pode reenviar a chave e receber a primeira resposta, e que o acesso ao backend de
    traces é controle de segurança.

### A lista de nomes

25. **A lista completa de nomes** — spans, eventos, instrumentos e atributos, com o tipo, onde aparece e o
    conjunto de valores quando fechado — fica numa seção de telemetria do `app/dotnet/ARCHITECTURE.md`.
26. **Um teste de arquitetura confere a lista** contra as constantes públicas de `BksDiagnostics`, nos dois
    sentidos. Nome de telemetria escrito como texto solto fora de `BksDiagnostics`, no código do motor,
    recusa; o prefixo `CALL ` do span da `spt` é a exceção nomeada.

### O que já está implementado continua valendo

27. **A suíte atual continua verde**, exceto os testes que fixam o que esta FEAT muda, reescritos: o nome do
    span da `spt` e os atributos dele, o nome do span das operações que não são a execução e o valor do
    desfecho da chave.
28. Nada muda no comportamento das transações: a telemetria não muda resultado, e a falha de um exportador
    não chega à transação.

---

## Entidades e tipos

| Tipo | Onde | Forma |
|---|---|---|
| `BksTelemetryOptions` | `Bks.Engine.Hosting` | `sealed class`; `ServiceName`, `Tracing` e `Metrics` |
| `BksEngineServiceCollectionExtensions.AddBksEngineTelemetry` | `Bks.Engine.Hosting` | método novo |
| `BksDiagnostics` | `Bks.Engine.Diagnostics` | constantes novas e removidas, pela lista de nomes |

Toda mudança de superfície pública entra na lista aprovada em `PublicApi/` e no `VOCABULARIO.md`. A remoção
de constantes não sobe a major, porque o pacote não foi publicado.

---

## Operações e pipeline

```
AddBksEngine(options)                         declara fonte e medidor, sem provider
  └── AddBksEngineTelemetry(t => ...)         provider único: recurso com service.name e bks.tenant.id;
                                              fonte e medidor do motor + Tracing/Metrics do cliente;
                                              log do OpenTelemetry; exportação OTLP pelas OTEL_*

operação pública                              span bks.transaction.{operação}; bks.transaction.duration
  ├── bks.catalog.resolve
  ├── step.10                                 só com a validação registrada
  ├── step.20 → bks.idempotency.check         só com idempotência; bks.idempotency.outcomes
  ├── step.40 → CALL {spt}                    db.*; db.client.operation.duration, por chamada
  ├── step.50                                 bks.postprocessing.critical
  └── evento bks.reversal.automatic           só no estorno automático; bks.postprocessing.reversals

decisão, recuperação, encerramento, estorno
  └── bks.transaction.read                    a leitura do log
```

---

## Integrações

O exportador OTLP é a única integração nova, e só existe quando o cliente chama `AddBksEngineTelemetry`. O
transporte é do SDK; o motor nunca o chama direto, e a guarda de fronteira de transporte o mantém como
exceção nomeada. Nenhuma mudança de SQL.

---

## Fora de escopo

- Instrumentação de HTTP, de banco do cliente e de qualquer outra biblioteca: é do cliente, pelo `Tracing` e
  pelo `Metrics`.
- Amostragem, fila e endereço do coletor como options do motor.
- Log escrito pelo motor.
- Hash ou mascaramento da chave de idempotência no span.
- O exportador de trace e o provider na API de exemplo: T-19 do plano de fechamento, o pacote documental.
- Métrica da falha da `[50]` não crítica: ela fica no span.

---

## Critérios de aceite (verificáveis — viram goals do LOOP-4)

**Composição**

- **CA-01** Com `AddBksEngineTelemetry`, um span do cliente e o span da execução do motor saem no mesmo
  trace, e o recurso dos providers de traces e de métricas leva `service.name` e `bks.tenant.id`.
- **CA-02** Sem `AddBksEngineTelemetry`, nenhum provider é criado e nenhum span do motor é coletado.
- **CA-03** A composição recusa, com `BksCompositionException`, a chamada sem `AddBksEngine`, a segunda
  chamada e o `ServiceName` vazio.
- **CA-04** O `Tracing` e o `Metrics` do cliente são aplicados ao mesmo provider: uma fonte e um medidor do
  cliente aparecem ao lado dos do motor.
- **CA-05** A guarda de pureza passa: o SDK e o exportador só são referenciados em `Bks.Engine.Hosting`.

**Spans**

- **CA-06** Cada uma das oito operações públicas abre o span da tabela da regra 8, com o código e o canal, e
  recebe os eventos `bks.error` da falha.
- **CA-07** A chamada à `spt` abre o span `CALL {spt}` com `db.system.name`, `db.operation.name`,
  `db.stored_procedure.name` e `bks.transaction.action`, e sem `bks.procedure`.
- **CA-08** A leitura do log abre `bks.transaction.read` na decisão, na recuperação, no encerramento e na
  conferência do estorno.
- **CA-09** O `step.10` e o `step.50` usam as constantes públicas, e o `step.50` leva
  `bks.postprocessing.critical` com o valor do registro.
- **CA-10** O estorno automático acrescenta ao span da operação o evento `bks.reversal.automatic`, com
  `Success` quando desfez e `Failure` quando o desfazer falhou.
- **CA-11** Nenhum span leva payload, saída, senha nem mensagem de erro ou de exceção.

**Métricas**

- **CA-12** `bks.transaction.duration` registra uma medição por operação pública, recusa incluída, com
  `bks.operation` do conjunto fechado, código, canal, desfecho e `error.type` só na falha.
- **CA-13** `db.client.operation.duration` registra uma medição por chamada à `spt`, a do `Cancel` inclusive.
- **CA-14** `bks.idempotency.outcomes` conta `registered`, `replayed`, `in_progress` e `key_conflict`, e o
  span da chave leva o mesmo texto.
- **CA-15** `bks.idempotency.cache.failures` conta a falha do cache, crítico ou não, sem atributo.
- **CA-16** `bks.postprocessing.reversals` conta o estorno automático com o código e o desfecho.
- **CA-17** Nenhuma métrica leva NSU, chave, usuário nem dispositivo.

**Nomes, guardas e entrega**

- **CA-18** O teste da lista de nomes passa nos dois sentidos, e o teste de texto solto recusa nome de
  telemetria fora de `BksDiagnostics`.
- **CA-19** Build sem aviso e suíte verde, com os testes da regra 27 reescritos e nenhum outro mudado.
- **CA-20** Lista aprovada da superfície pública, `VOCABULARIO.md`, `PACOTES.md`, README e ARCHITECTURE do
  motor atualizados; o README diz como compor a telemetria e o risco da chave crua no trace.
- **CA-21** Nenhum método acima de 30 linhas e nenhuma rota acima de sete saltos.
