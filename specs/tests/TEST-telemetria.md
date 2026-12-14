# Test Spec — Telemetria

- **Feature:** marco `F3`, fechamento — os spans, as métricas, os nomes e a composição do OpenTelemetry
  pelo motor, a T-15 do plano de fechamento do release 1.0.0
- **Arquivo de feature:** `specs/features/FEAT-telemetria.md` (aprovada em 2026-12-14)
- **Projeto:** bks-motor-sdk
- **Status:** Concluído em 2026-12-14
- **Criado:** 2026-12-14

---

## 1. Objetivo

Provar que o cliente compõe a telemetria com uma chamada e recebe os spans dele e os do motor no mesmo
trace, com o tenant no recurso, e que sem a chamada nada é coletado. Provar que cada operação pública abre
o seu span, que a chamada à `spt` segue a convenção de banco do OpenTelemetry e que as seis métricas medem
o que a especificação de feature (FEAT) diz, com atributos de conjunto fechado. Provar que nada sensível
além da chave de idempotência entra em span e que a lista de nomes bate com `BksDiagnostics`. Os cenários
cobrem os critérios de aceite `CA-01` a `CA-21` da FEAT.

**Convenção dos cenários.** Vale a convenção do `TEST-validacao-posprocessamento-avaliacao.md`, § 1. A base
roda em contêiner, o tenant é `acme`, e a sessão tem canal `wallet`, usuário `u-1` e dispositivo `d-1`. "A
nota", "a pendente", "o pós de teste", "a nota com pós crítico" e "o estorno" seguem como lá. Acrescenta:

- "O ouvinte de spans" é o `ActivityListener` do kit de teste, que guarda os spans da fonte `Bks.Engine`
  numa fila concorrente.
- "O ouvinte de métricas" é um `MeterListener` do kit que guarda cada medição dos instrumentos do medidor
  `Bks.Engine`, com o valor e os atributos.
- "A composição de teste" é um contêiner com `AddBksEngine` e `AddBksEngineTelemetry`, com `ServiceName`
  `orders-api`, uma fonte `Cliente.Teste` e um medidor `Cliente.Teste` acrescentados pelo `Tracing` e pelo
  `Metrics`, e um processador de teste que guarda os spans exportados e o recurso do provider. O
  exportador pelo protocolo do OpenTelemetry (OTLP) fica ligado, sem coletor: a exportação que falha não pode chegar à transação.
- "Os nomes" são as constantes públicas de `BksDiagnostics`.

---

## 2. Cenários Principais

### Cenário 1 — O mesmo trace e o tenant no recurso — integração

```gherkin
Given a composição de teste, com o tenant "acme"
When  o cliente abre um span na fonte Cliente.Teste e, dentro dele, executa a nota
Then  o processador de teste recebe o span do cliente e o bks.transaction.execute com o mesmo TraceId
And   o span do motor é descendente do span do cliente
And   o recurso do provider de traces leva service.name "orders-api" e bks.tenant.id "acme"
And   o recurso do provider de métricas leva os mesmos dois atributos
```

**Critério de aceite coberto:** `CA-01`.

### Cenário 2 — Sem a chamada, nada é coletado — unidade

```gherkin
Given um contêiner só com AddBksEngine
When  o contêiner é construído
Then  nenhum TracerProvider nem MeterProvider está registrado
When  a nota é executada sem ouvinte nenhum
Then  nenhum span da fonte Bks.Engine é criado
```

**Critério de aceite coberto:** `CA-02`.

### Cenário 3 — A composição recusa — unidade

```gherkin
Given o caso da tabela
When  a composição roda
Then  ela lança BksCompositionException, e a mensagem nomeia o motivo
```

| Caso | Motivo na mensagem |
|---|---|
| `AddBksEngineTelemetry` sem `AddBksEngine` antes | o motor não foi composto |
| `AddBksEngineTelemetry` chamada duas vezes | a telemetria já foi composta |
| `ServiceName` vazio ou só espaço | `ServiceName` |

**Critério de aceite coberto:** `CA-03`.

### Cenário 4 — O Tracing e o Metrics do cliente — integração

```gherkin
Given a composição de teste
When  o cliente registra uma medição no medidor Cliente.Teste e a nota é executada
Then  o processador de teste recebe o span do cliente e o do motor, do mesmo provider
And   o MeterProvider coleta o instrumento do cliente e o bks.transaction.duration
```

**Critério de aceite coberto:** `CA-04`.

### Cenário 5 — A guarda de pureza — unidade

```gherkin
Given o assembly Bks.Engine compilado
When  a guarda de pureza confere as referências por pasta e namespace
Then  OpenTelemetry (SDK), OpenTelemetry.Extensions.Hosting e OpenTelemetry.Exporter.OpenTelemetryProtocol
      só aparecem em Bks.Engine.Hosting
And   o código que executa transação referencia só a API de System.Diagnostics
And   o PACOTES.md lista os dois pacotes novos na 1.19.1
```

**Critério de aceite coberto:** `CA-05`.

### Cenário 6 — Um span por operação pública — integração

```gherkin
Given o ouvinte de spans e a operação da tabela, com o que ela precisa no banco
When  a operação é chamada com sucesso
Then  há exatamente um span com o nome da tabela, com bks.transaction.code e bks.channel "wallet"
And   ele leva bks.transaction.id com o número sequencial único (NSU), quando a operação acha ou gera a transação
When  a mesma operação recusa
Then  o span tem status Error e um evento bks.error por erro, com error.type, bks.error.code e bks.error.source
```

| Operação | Span | Recusa provocada |
|---|---|---|
| `ExecuteAsync` | `bks.transaction.execute` | a validação de teste com `"invalido"` |
| `ExecutePendingAsync` | `bks.transaction.execute_pending` | a validação de teste com `"invalido"` |
| `EvaluateAsync` | `bks.transaction.evaluate` | a validação de teste com `"invalido"` |
| `ConfirmPendingAsync` | `bks.transaction.confirm` | transação que não existe, `60701` |
| `CancelPendingAsync` | `bks.transaction.cancel` | transação que não existe, `60701` |
| `RecoverAsync` | `bks.transaction.recover` | transação que não existe, `60706` |
| `RecoverByKeyAsync` | `bks.transaction.recover` | chave que não existe, `60706` |
| `CloseUnknownAsync` | `bks.transaction.close` | chave que não está em execução desconhecida, `60707` |
| `ReverseAsync` | `bks.transaction.reverse` | original que não existe |

**Critério de aceite coberto:** `CA-06`.

### Cenário 7 — O span da spt pela convenção de banco — integração

```gherkin
Given o ouvinte de spans
When  a nota é executada com sucesso no modo completo
Then  há um span por chamada à spt, com o nome "CALL {spt da nota}"
And   cada um leva db.system.name "postgresql", db.operation.name "CALL",
      db.stored_procedure.name com o nome da spt e bks.transaction.action com a action
And   as actions são Validate, Execute e Confirm, nessa ordem
And   nenhum span leva bks.procedure, e nenhum se chama bks.spt.exec
When  o executor que falha depois do Execute roda
Then  há também o span "CALL {spt}" com bks.transaction.action Cancel
```

**Critério de aceite coberto:** `CA-07`.

### Cenário 8 — A leitura do log — integração

```gherkin
Given o ouvinte de spans e a operação da tabela
When  ela é chamada
Then  o span bks.transaction.read é filho do span da operação
And   nenhum span se chama bks.pending.recover nem bks.execution.record
```

| Operação |
|---|
| `ConfirmPendingAsync` |
| `CancelPendingAsync` |
| `RecoverAsync` |
| `CloseUnknownAsync` |
| `ReverseAsync`, na conferência da original |

**Critério de aceite coberto:** `CA-08`.

### Cenário 9 — As etapas e a criticidade — integração

```gherkin
Given a nota com a validação de teste e o pós de teste, registrado com o critical da tabela
When  a nota é executada com sucesso
Then  há os spans BksDiagnostics.Step10SpanName, Step40SpanName e Step50SpanName, com os valores
      "step.10", "step.40" e "step.50"
And   o step.50 leva bks.postprocessing.critical com o valor da tabela
And   o step.50 do não crítico é filho do span da operação, no mesmo trace, mesmo fechando depois dele
```

| `critical` | `bks.postprocessing.critical` |
|---|---|
| `true` | `true` |
| `false` | `false` |

**Critério de aceite coberto:** `CA-09`.

### Cenário 10 — O evento do estorno automático — integração

```gherkin
Given a nota com pós crítico, o pós de teste devolvendo 62902
When  a nota é executada no modo completo
Then  o span bks.transaction.execute tem o evento bks.reversal.automatic com bks.outcome "Success"
When  o desfazer também falha, pelo executor cujo Cancel recusa
Then  o evento leva bks.outcome "Failure"
When  o pós crítico devolve sucesso
Then  o span não tem o evento
```

**Critério de aceite coberto:** `CA-10`.

### Cenário 11 — Nada sensível nos spans — integração

```gherkin
Given o ouvinte de spans e uma entrada com texto marcador "SEGREDO-PAYLOAD"
And   uma spt de teste que devolve saída com "SEGREDO-SAIDA" e recusa com a mensagem "SEGREDO-MENSAGEM"
And   o executor que lança uma exceção com a mensagem "SEGREDO-EXCECAO"
When  a nota roda o sucesso, a recusa e a exceção, e a validação de senha do exemplo roda com "SEGREDO-SENHA"
Then  nenhum atributo nem evento de nenhum span contém nenhum dos marcadores
And   o bks.idempotency.check leva a chave crua em bks.idempotency.key
```

**Critério de aceite coberto:** `CA-11`.

### Cenário 12 — A duração das operações públicas — integração

```gherkin
Given o ouvinte de métricas e a operação do cenário 6
When  a operação é chamada uma vez com sucesso e uma vez com recusa
Then  bks.transaction.duration tem duas medições em segundos
And   cada uma leva bks.operation com o valor da tabela, bks.transaction.code, bks.channel e bks.outcome
And   só a da recusa leva error.type, com a natureza do primeiro erro
```

| Operação | `bks.operation` |
|---|---|
| `ExecuteAsync` | `execute` |
| `ExecutePendingAsync` | `execute_pending` |
| `EvaluateAsync` | `evaluate` |
| `ConfirmPendingAsync` | `confirm` |
| `CancelPendingAsync` | `cancel` |
| `RecoverAsync` e `RecoverByKeyAsync` | `recover` |
| `CloseUnknownAsync` | `close` |
| `ReverseAsync` | `reverse` |

**Critério de aceite coberto:** `CA-12`.

### Cenário 13 — A duração de cada chamada à spt — integração

```gherkin
Given o ouvinte de métricas
When  a nota é executada no modo completo
Then  db.client.operation.duration tem três medições, uma por action
And   cada uma leva db.system.name, db.operation.name, db.stored_procedure.name e bks.transaction.action
When  o executor que falha depois do Execute roda
Then  há também a medição do Cancel
When  a spt recusa
Then  a medição da chamada que recusou leva error.type
And   nenhum instrumento se chama bks.spt.duration
```

**Critério de aceite coberto:** `CA-13`.

### Cenário 14 — O desfecho da chave — integração

```gherkin
Given o ouvinte de spans e o de métricas, e a nota com idempotência
When  o caso da tabela acontece
Then  bks.idempotency.outcomes conta 1 com o bks.idempotency.outcome da tabela
And   o bks.idempotency.check leva o mesmo texto em bks.idempotency.outcome
```

| Caso | `bks.idempotency.outcome` |
|---|---|
| chave nova | `registered` |
| reenvio da chave concluída, pelo banco | `replayed` |
| reenvio da chave concluída, pelo cache em memória | `replayed` |
| chave em andamento | `in_progress` |
| chave usada por outro código | `key_conflict` |

**Critério de aceite coberto:** `CA-14`.

### Cenário 15 — A falha do cache — integração

```gherkin
Given o ouvinte de métricas e um cache de teste que lança, registrado com o critical da tabela
When  a nota com idempotência é executada
Then  bks.idempotency.cache.failures conta 1, sem atributo nenhum
```

| `critical` |
|---|
| `true` |
| `false` |

**Critério de aceite coberto:** `CA-15`.

### Cenário 16 — O contador do estorno automático — integração

```gherkin
Given o ouvinte de métricas e a nota com pós crítico, o pós de teste devolvendo 62902
When  a nota é executada, e depois executada de novo com o desfazer que falha
Then  bks.postprocessing.reversals conta duas vezes, com bks.transaction.code
And   a primeira leva bks.outcome "Success", e a segunda "Failure"
When  o pós crítico falha com o executor em falha
Then  o contador não muda
```

**Critério de aceite coberto:** `CA-16`.

### Cenário 17 — Nada de identidade nas métricas — integração

```gherkin
Given o ouvinte de métricas
When  os cenários 12 a 16 rodam
Then  nenhuma medição leva bks.transaction.id, bks.idempotency.key, usuário nem dispositivo
And   todo error.type de métrica é um nome de BksErrorType, nunca um código
```

**Critério de aceite coberto:** `CA-17`.

### Cenário 18 — A lista de nomes — unidade

```gherkin
Given a seção de telemetria do app/dotnet/ARCHITECTURE.md e as constantes públicas de BksDiagnostics
When  o teste da lista compara os dois
Then  toda constante está na lista, e todo nome da lista é uma constante
When  o teste de texto solto varre o código do motor fora de BksDiagnostics
Then  nenhum literal de texto é nome de span, instrumento, atributo ou evento da lista
And   o prefixo "CALL " do span da spt é a única exceção
```

**Critério de aceite coberto:** `CA-18`.

### Cenário 19 — Build e suíte — verificação

```gherkin
Given a solução com esta FEAT
When  dotnet build --no-incremental e dotnet test rodam
Then  o build termina com 0 avisos e 0 erros, e a suíte termina com falhou: 0
And   os testes mudados são só os da regra 27 da FEAT: o nome e os atributos do span da spt,
      o nome do span das operações que não são a execução e o valor do desfecho da chave
```

**Critério de aceite coberto:** `CA-19`.

### Cenário 20 — Superfície e documentação — inspeção e unidade

```gherkin
Given a lista aprovada da superfície pública, o VOCABULARIO.md, o PACOTES.md, o README e o ARCHITECTURE do motor
When  a guarda da superfície e a de vocabulário rodam
Then  as duas passam, com BksTelemetryOptions, AddBksEngineTelemetry e as constantes novas e removidas
When  o README é lido
Then  ele mostra a composição com AddBksEngineTelemetry e as variáveis OTEL_*
And   diz que a chave de idempotência vai crua ao trace e que o acesso ao backend de traces é controle de segurança
```

**Critério de aceite coberto:** `CA-20`.

### Cenário 21 — Saltos e tamanho — unidade

```gherkin
Given as guardas de tamanho de método e de saltos
When  elas rodam
Then  nenhum método passa de 30 linhas e nenhuma rota pública passa de sete saltos
```

**Critério de aceite coberto:** `CA-21`.

---

## 3. Casos de Borda

| # | Caso | Esperado |
|---|---|---|
| `B1` | o exportador OTLP sem coletor, com a composição de teste | a transação devolve o mesmo resultado de sem exportador; nenhuma exceção chega ao cliente |
| `B2` | operação recusada antes da sessão achar a transação, como o código sem registro | o span da operação existe, sem `bks.transaction.id`, e a métrica conta a recusa |
| `B3` | reenvio respondido pelo cache, sem chamada ao banco | `replayed` na métrica e no span; nenhum span `CALL` |
| `B4` | avaliação, que não grava | span `bks.transaction.evaluate` com o `CALL` só do `Validate`; nenhum `bks.idempotency.check` |
| `B5` | `ServiceName` com espaços nas pontas | o recurso leva o valor como o cliente escreveu; só o vazio recusa |
| `B6` | o token da chamada cancelado durante a operação | o span fica com status `Error`, e a duração é medida com `bks.outcome` `Failure` |
| `B7` | o cliente chama `AddOpenTelemetry` por fora além do `AddBksEngineTelemetry` | fora do escopo de garantia; o README desaconselha, como hoje |

---

## 4. Cenários Fora de Escopo

- A instrumentação de HTTP e de banco do cliente.
- Amostragem, fila e endereço do coletor.
- O exportador e o provider na API de exemplo: T-19.
- Métrica da falha do pós não crítico.
- Hash da chave de idempotência.

---

## 5. Pré-condições de Ambiente

As do `TEST-validacao-posprocessamento-avaliacao.md`, § 5. Acrescenta, no kit de teste:

- o ouvinte de métricas sobre o medidor `Bks.Engine`;
- a composição de teste, com o processador de teste que guarda os spans e o recurso do provider;
- a fonte e o medidor `Cliente.Teste`.

Os dois pacotes aprovados para o motor trazem o SDK do OpenTelemetry por transitividade, e o processador de
teste é uma classe do próprio teste. Nenhum pacote novo no projeto de testes.

---

## 6. Rastreabilidade

| Critério | Cenários |
|---|---|
| `CA-01` | 1 |
| `CA-02` | 2 |
| `CA-03` | 3 e a borda `B5` |
| `CA-04` | 4 |
| `CA-05` | 5 |
| `CA-06` | 6 e a borda `B2` |
| `CA-07` | 7 e a borda `B4` |
| `CA-08` | 8 |
| `CA-09` | 9 |
| `CA-10` | 10 |
| `CA-11` | 11 |
| `CA-12` | 12 e as bordas `B2` e `B6` |
| `CA-13` | 13 e a borda `B3` |
| `CA-14` | 14 e a borda `B3` |
| `CA-15` | 15 |
| `CA-16` | 16 |
| `CA-17` | 17 |
| `CA-18` | 18 |
| `CA-19` | 19 e a borda `B1` |
| `CA-20` | 20 e a borda `B7` |
| `CA-21` | 21 |
