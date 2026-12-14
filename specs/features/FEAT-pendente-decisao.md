---
relacionada: [ADR-019, ADR-023, ADR-029, ADR-039, ADR-040, ADR-042, ADR-053, ADR-054, ADR-061]
---
# FEAT-pendente-decisao

- **Bounded Context:** Execução de transação em duas requisições: executar agora e decidir depois,
  confirmando ou cancelando a transação pendente
- **Status:** Concluída em 2026-12-03, pelas TASKs 118 a 129, com build sem cache com `0 Aviso(s) · 0 Erro(s)` e `total: 786 · falhou: 0 · concluído com êxito: 786 · ignorados: 0`. Aprovada em 2026-12-03
- **Projeto:** bks-motor-sdk
- **Marco do PRD (documento de requisitos do produto):** `F3`, primeira metade. É a parte 4c-1 da especificação
  de feature (FEAT) de transação: depois do reenvio e do cache, já entregues, e antes da 4c-2,
  que traz a recuperação pública, o estorno e a linha de log sem chave.
- **Baseado em:** `docs/canonical/PRD-bks-motor-sdk.md` (v14), `docs/canonical/CONTEXT.md` (v25) e as
  decisões do autor de 2026-12-03, tomadas na entrevista desta FEAT.
- **Padrão de implementação:** `[TXC]`. As rotas novas de `IBksSession` montam o contexto da transação
  (TXC) como o `ExecuteAsync` e passam pelo mesmo núcleo de execução, com o modo no contexto.
- **Depende de:** a FEAT de reenvio e cache, concluída em 2026-12-03
- **Criado:** 2026-12-03

---

## Objetivo

Hoje o motor resolve toda transação numa requisição só: valida, executa e confirma, ou compensa. Ao fim
desta FEAT, o consumidor pode executar agora e decidir depois. A primeira requisição para depois do
`Execute` e devolve o `TransactionSeqLogId`. A segunda, horas depois se for o caso, confirma ou cancela a
transação por esse número e pelo código.

O caso de uso é o pagamento que espera uma aprovação ou uma autorização que o canal confirma depois.
Quem usa é o time que escreve a API ou o Worker sobre o motor. O motor garante o protocolo da decisão:
acha a pendente, confere que quem decide trouxe o cabeçalho da execução, reidrata o envelope e chama a
action. Quem decide, quando decide e o que acontece com a pendente esquecida ficam com o consumidor.

Cobre do PRD:

- comportamento: o modo pendente, as duas decisões, a reidratação, a decisão repetida e a recusa sem
  pendente, com os códigos que ainda não tinham número (`R116` na parte do pendente e da reidratação);
- cenários: 8 e 18.

A recuperação pública que o worker do host usa (cenário 4), o estorno (cenários 5 e 13) e a linha de log
sem chave ficam para a 4c-2.

> *Decisão: o motor tem três modos, completo, avaliação e pendente; o pendente vale só para código que grava log, porque a decisão acha a transação pelo log (ADR-042, ADR-054).*

> *Decisão: a decisão traz o cabeçalho da execução e a decisão repetida devolve o desfecho da primeira vez, sem chamar a `spt` (ADR-019).*

---

## Regras de negócio

### O modo pendente

1. **`ExecutePendingAsync` roda o mesmo caminho do `ExecuteAsync` e para depois do `Execute`.** A
   ordem é registro, uso concorrente, autorização, catálogo, chave, contexto, contrato, etapa da chave e
   executor. O executor valida, aplica a regra e executa; não confirma.
2. A falha antes do `Execute` encerra como no modo completo. A falha depois do `Execute`, inclusive a
   saída fora do `output_schema` e a exceção, compensa com o `Cancel` como no modo completo.
3. **O `Execute` bem-sucedido devolve sucesso com a saída do `Execute` e o `TransactionSeqLogId`.** O
   resultado não diz que a transação está pendente: quem sabe é quem chamou a rota.
4. **O modo pendente exige `writes_log`.** O código sem log recusa com `40011`, `PendingModeRequiresLog`,
   antes da etapa da chave e sem chamar a `spt`. *(autor, 2026-12-03)*
5. **O modo pendente não exige idempotência.** O código com log e sem `uses_idempotency` roda o pendente
   sem chave, e o reenvio do `ExecutePendingAsync` executa de novo, como no modo completo. A decisão
   acha a transação pelo `TransactionSeqLogId`, não pela chave. *(autor, 2026-12-03)*

### A chave na transação pendente

6. **Com idempotência, a chave termina "aguardando decisão" com a saída do `Execute`.** Depois do
   `Execute` bem-sucedido, o motor grava a chave no estado 4, com o `TransactionSeqLogId` e a saída como dados
   brutos. A gravação é uma chamada própria à `bks.spx_idempotency`, depois de a `spt` commitar.
7. Se essa gravação falhar, o resultado continua sendo o sucesso do `Execute`: a transação está
   gravada e pode ser decidida. A falha vai ao span como evento, sem a mensagem, e a chave fica "em
   andamento".
8. **O reenvio da chave "aguardando decisão" devolve a saída gravada e o `TransactionSeqLogId`**, sem
   executar de novo. Isso muda o comportamento da 4b, em que essa chave recusava com `40010`. A chave
   "em andamento" continua recusando com `40010`.
9. A `bks.spx_idempotency` passa a guardar os dados brutos também no estado 4. A chave que sai de 4
   para 2 ou 3 troca os dados brutos pelos do desfecho final, como já faz.
10. **O cache de idempotência não guarda a pendente.** A entrada do cache é o desfecho final da chave,
    e "aguardando decisão" não é final. O reenvio de uma pendente vai sempre ao banco. A API de exemplo
    aquece o cache só depois do `ExecuteAsync`, nunca depois do `ExecutePendingAsync`.

### As duas decisões

11. **`ConfirmPendingAsync` e `CancelPendingAsync` acham a transação por `BksPendingKey`**, o par
    `TransactionSeqLogId` e código, no tenant da sessão. Recebem também a chave de idempotência, que faz parte
    do cabeçalho conferido.
12. A ordem é registro, uso concorrente, autorização, catálogo, leitura do log, cabeçalho, aceitação,
    reidratação e action. O código sem `writes_log` recusa com `40011` antes de ler o log.
13. **A transação que não existe, a de outro código e a de outro tenant recusam com `60701`**,
    `NoPendingTransaction`, com a mensagem "não há transação {transaction_id} pendente a decidir". A
    recusa não diz qual dos três casos aconteceu.
14. **O cabeçalho da decisão é o da execução.** O motor compara, nesta ordem, o usuário, o dispositivo,
    o canal e a chave de idempotência da sessão com os gravados no log; o aprovador só é comparado
    quando a execução gravou um. A primeira diferença recusa com `60700`, `DecisionHeaderMismatch`,
    nomeando o campo e sem mostrar os valores.
15. A conferência do cabeçalho vem antes da tabela de aceitação: nem a transação já decidida devolve o
    desfecho a outro cabeçalho.

### A tabela de aceitação

O estado sai do log: `status` e a marca `reversed_at`.

| Estado no log | `ConfirmPendingAsync` | `CancelPendingAsync` |
|---|---|---|
| pendente: `P`, sem marca | confirma | cancela |
| confirmada: `C`, sem marca | reenvio do desfecho da confirmação | `60701` |
| cancelada: `P`, com marca | `60702`, `ConfirmOfCancelledTransaction` | reenvio do desfecho do cancelamento |
| estornada: `C`, com marca | `60701` | `60703`, `CancelOfReversedTransaction`, com o `reversal_transaction_id` na mensagem |

16. **A decisão repetida é reenvio.** Ela devolve o desfecho da primeira vez sem chamar a `spt` e sem
    gravar log, chave ou trilha. O desfecho da confirmação é a saída do `Confirm` gravada no log e, sem
    ela, a do `Execute`. O do cancelamento é a saída do `Cancel` e, sem ela, a do `Execute`. Sem
    nenhuma das duas, o cancelamento pedido pelo consumidor é sucesso com valor nulo, como na primeira vez;
    a linha cancelada por outro motivo, como a compensação, recusa com `60999`. *(emenda do autor, 2026-12-14,
    pela revisão do 1.0.0)*
17. **Cancelar a confirmada e confirmar a estornada recusam com `60701`.** Nenhuma das duas está
    pendente, e desfazer uma confirmada é estorno, que é transação nova. *(autor, 2026-12-03)*
18. `Cancelled` e `Reversed` continuam terminais: a decisão repetida responde, mas não muda o estado.

### A reidratação

19. **A decisão reidrata o envelope pela fábrica do registro**, a partir do que o motor gravou no
    `Execute`. Com `rehydrate` registrado, chama `rehydrate(seed, gravado)`. Sem ele, chama
    `create(seed, gravado.ReadInput<TIn>())`.
20. A semente é a da sessão que decide, com o `TransactionSeqLogId` da pendente e o modo da decisão, no
    contexto. O NSU do log se chama `TransactionSeqLogId` em toda a superfície pública e viaja em
    `BksTransactionContext.TransactionSeqLogId`, nulo na execução. *(autor, 2026-12-03, ADR-061)*
21. **`rehydrate` que devolve nulo recusa com `60704`**, `RehydrationReturnedNull`, sem chamar a `spt`.
    A exceção dentro da fábrica, e a entrada gravada que não desserializa no `TIn`, recusam com `50002`.
22. A saída do `Execute` gravada no log é desserializada no `TOut` e entregue ao `ConfirmAsync`, como no
    modo completo. A saída que não desserializa recusa com `50106`, sem chamar a `spt`.
23. **`BksTransactionBuilder.Envelope(create, rehydrate)` entra na superfície.** As duas funções são
    puras. `rehydrate` recebe a semente e um `BksRecordedExecution`, que expõe `ReadInput<T>()` e
    `ReadOutput<T>()` sobre o que o log gravou.

### A confirmação e o cancelamento

24. **A decisão chama a action pelo mesmo gateway do modo completo**, com o cabeçalho da execução, a
    chave da execução e o `TransactionSeqLogId` da pendente. A `spt` conclui a chave na etapa 2 do log, como
    já faz.
25. A confirmação bem-sucedida devolve sucesso com a saída do `Confirm` e, vazia, a do `Execute`, mais o
    `TransactionSeqLogId`.
26. **O cancelamento pedido usa como causa o erro `60705`, `CancelledByDecision`**, do tipo `Business`,
    com a mensagem "cancelada por decisão". O `CancelAsync` do executor e o `ToCancelMessage` do envelope
    recebem essa causa, e a chave termina em 3 com ela. A assinatura pública não muda. *(autor,
    2026-12-03)*
27. **O cancelamento bem-sucedido devolve sucesso** com a saída do `Cancel` e, vazia, a do `Execute`,
    mais o `TransactionSeqLogId`. O reenvio da chave do `ExecutePendingAsync`, depois do cancelamento, devolve
    o erro `60705`. *(autor, 2026-12-03)*
28. **A falha da decisão não compensa.** Se a `spt` recusar o `Confirm` ou o `Cancel`, ou se o executor
    lançar exceção, o motor devolve o erro e a transação continua pendente, com a chave em "aguardando
    decisão". Quem decide pode tentar de novo ou decidir o contrário. Com o desfecho incerto, por tempo
    esgotado, a nova tentativa cai no reenvio se a primeira tiver gravado. *(autor, 2026-12-03)*
29. O cancelamento da chamada durante a decisão é relançado, como no modo completo, sem compensação.
30. **O efeito depois da `spt` não muda o resultado** também na decisão: o que a action faz depois de a
    `spt` confirmar ou cancelar vai ao span se falhar, e a resposta é a da `spt`.

### A decisão concorrente

31. **Duas decisões simultâneas sobre a mesma pendente gravam uma só.** A etapa 1 do log só acha a
    linha pendente; a segunda decisão não acha linha. O template da `spt` passa a recusar esse caso com
    `60701` na etapa 1 do `Confirm` e do `Cancel`, em vez de devolver sucesso vazio. As `spt` de exemplo
    acompanham o template.

### Forma interna

32. **O núcleo de execução é um só para os modos.** O `CompleteExecution` passa a receber o modo e
    decide parar depois do `Execute`. A decisão é um tipo interno próprio em `Internal/Pipeline/`, que
    lê o log, confere o cabeçalho, aplica a tabela, reidrata e chama o gateway. O caminho de cada rota
    tem sete saltos ou menos, e a tabela de saltos do `ARCHITECTURE.md` é atualizada.
33. A leitura do log usa a `bks.spx_recover_transaction`, que passa a devolver também a saída gravada
    no `Confirm` e no `Cancel` e a entrada gravada no `Execute`. O script remove a procedure e a cria de
    novo, porque os parâmetros de saída mudam. A procedure continua só lendo.
34. O SQL muda nos próprios scripts, não por migração: `migrations/` segue vazia no 1.0.0, porque
    nenhum schema foi publicado. Os testes do esquema SQL que conferem as rotinas são atualizados.

### Erros

| Código | Natureza | Constante em `BksErrorCodes` | Quando |
|---|---|---|---|
| `40011` | `Contract` | `PendingModeRequiresLog` | modo pendente ou decisão em código sem `writes_log` |
| `60700` | `Business` | `DecisionHeaderMismatch` | cabeçalho da decisão diferente do da execução |
| `60701` | `Business` | `NoPendingTransaction` | não há pendente a decidir com esse número e código, inclusive na decisão concorrente |
| `60702` | `Business` | `ConfirmOfCancelledTransaction` | confirmar a transação cancelada |
| `60703` | `Business` | `CancelOfReversedTransaction` | cancelar a transação estornada |
| `60704` | `Business` | `RehydrationReturnedNull` | `rehydrate` devolveu nulo |
| `60705` | `Business` | `CancelledByDecision` | causa do cancelamento pedido |

35. Os códigos nascem como constantes em `BksErrorCodes`, com origem `Engine`, entram na tabela de
    códigos do `ARCHITECTURE.md` e no `VOCABULARIO.md`. A guarda de número solto continua valendo.
    *(autor, 2026-12-03)*

### API de exemplo

36. A carteira ganha o pagamento, `WALLET.PAYMENT`, com `spt` própria: o `Execute` reserva o valor, o
    `Confirm` debita e o `Cancel` libera a reserva. O código grava log e usa idempotência.
37. O pagamento é registrado com `rehydrate`, porque a entrada gravada no log é a mensagem da `spt`, e
    não o request.
38. Os endpoints do exemplo ganham a execução pendente e as duas decisões. O `.http` mostra o
    pagamento pendente, o reenvio da mesma chave, a confirmação, a confirmação repetida, o cancelamento de
    outro pagamento e a decisão com outro usuário recusada com `60700`. O README do exemplo explica o
    fluxo.

### O que já está implementado continua valendo

39. **A suíte atual continua verde.** Os 711 testes passam, exceto os que fixam o comportamento que esta
    FEAT muda, reescritos:
    - `ReplayTests.AwaitingDecision_Returns40010_AndChangesNothing` passa a provar o reenvio da saída
      gravada;
    - os testes do esquema SQL da `bks.spx_recover_transaction` e da `bks.spx_idempotency` passam a
      conferir os parâmetros e o estado 4 novos;
    - os testes do template da `spt` passam a conferir a recusa `60701` da regra 31.
40. Nada muda no `ExecuteAsync`, no catálogo, nas tabelas, no contrato, na autorização ou no cache, além
    do que as regras 8 a 10 dizem. O código sem log nem idempotência segue exatamente como hoje.

---

## Entidades e tipos

| Tipo | Onde | Forma |
|---|---|---|
| `IBksSession.ExecutePendingAsync<TIn, TOut>(code, input, idempotencyKey, ct)` | `Bks.Engine.Sessions` | método novo |
| `IBksSession.ConfirmPendingAsync<TOut>(pending, idempotencyKey, ct)` | `Bks.Engine.Sessions` | método novo |
| `IBksSession.CancelPendingAsync<TOut>(pending, idempotencyKey, ct)` | `Bks.Engine.Sessions` | método novo |
| `BksPendingKey` | `Bks.Engine.Sessions` | `readonly record struct` com `TransactionSeqLogId` e `TransactionCode`; recusa código vazio |
| `BksExecutionMode` | `Bks.Engine.Sessions.Transactions` | ganha `Pending`, `ConfirmPending` e `CancelPending` |
| `BksRecordedExecution` | `Bks.Engine.Sessions.Transactions` | `sealed class` com `ReadInput<T>()` e `ReadOutput<T>()` |
| `BksTransactionBuilder.Envelope(create, rehydrate)` | `Bks.Engine.Hosting` | sobrecarga nova |
| `BksErrorCodes`: os sete códigos da tabela de erros | `Bks.Engine.Sessions.Results` | constantes |
| a decisão | `Internal/Pipeline/` | `internal sealed class` |
| `BksTransactionContext.TransactionSeqLogId` | `Bks.Engine.Sessions.Transactions` | `long?` novo; nulo na execução, o NSU da pendente na decisão (ADR-061) |
| `BksResult.TransactionSeqLogId`, `BksPendingKey.TransactionSeqLogId`, `BksIdempotencyEntry.TransactionSeqLogId` | | renomeados de `TransactionId` (ADR-061) |

Toda mudança de superfície pública entra na lista aprovada em `PublicApi/` e no `VOCABULARIO.md`, que
muda o `BksPendingKey` de "planejado" para "entregue". O `BksStatus` segue planejado para a 4c-2.

---

## Operações e pipeline

```
ExecutePendingAsync
  ├── registro, uso concorrente, autorização, catálogo         sem writes_log: 40011
  ├── chave, contexto (modo Pending), contrato
  ├── [20] etapa da chave                                      aguardando: reenvio da saída
  ├── [40] executor: Validate → regra → Execute                para aqui; falha depois compensa
  └── chave em 4 com a saída                                   falha: evento no span, resultado mantido

ConfirmPendingAsync / CancelPendingAsync (BksPendingKey, chave)
  ├── registro, uso concorrente, autorização, catálogo         sem writes_log: 40011
  ├── log pela spx_recover_transaction                         ausente ou outro código: 60701
  ├── cabeçalho                                                diferente: 60700
  ├── aceitação                                                reenvio, 60701, 60702 ou 60703
  ├── reidratação                                              nulo: 60704
  └── gateway: Confirm, ou Cancel com a causa 60705            falha: erro, segue pendente
```

As etapas `[10]` e `[50]` entram na 4d, nas cinco rotas.

---

## Integrações

Nenhuma integração nova e nenhum pacote NuGet novo. O SQL muda na `bks.spx_idempotency`, na
`bks.spx_recover_transaction`, no template da `spt` e nas `spt` de exemplo.

---

## Fora de escopo

- Recuperação pública, com o estado, as actions permitidas e o cabeçalho, para o worker do host: 4c-2.
- `BksStatus` na superfície: 4c-2.
- Estorno e as recusas `60600` a `60604` vistas pelo motor: 4c-2.
- Recuperação e estorno da linha de log sem chave: 4c-2.
- `EvaluateAsync` e as etapas `[10]` e `[50]`: 4d.
- Prazo de pendência, pendência abandonada, alçada e consulta de pendentes em aberto: são do consumidor.
- Atributos de telemetria próprios dos modos novos: FEAT de telemetria.

---

## Critérios de aceite (verificáveis — viram goals do LOOP-4)

**Modo pendente**

- **CA-01** `ExecutePendingAsync` num código que grava devolve sucesso com a saída do `Execute` e o
  `TransactionSeqLogId`; o log fica em `P` sem marca, e nenhum `Confirm` é chamado.
- **CA-02** Com idempotência, a chave termina em 4 com o `TransactionSeqLogId` e a saída; o reenvio devolve a
  mesma saída e o mesmo `TransactionSeqLogId`, sem chamar a `spt` e sem gravar nada.
- **CA-03** Sem idempotência, o pendente roda sem chave, e a linha do log tem a chave nula.
- **CA-04** O código sem `writes_log` recusa com `40011` no pendente e nas duas decisões, sem chamar a
  `spt`.
- **CA-05** A falha depois do `Execute` no pendente compensa com o `Cancel`, como no modo completo.
- **CA-06** A falha ao gravar a chave em 4 mantém o sucesso, deixa a chave em 1 e põe um evento no span
  sem a mensagem.
- **CA-07** Com o cache registrado e aquecido só pelo exemplo, o reenvio de uma pendente vai ao banco.

**Decisão**

- **CA-08** O mesmo cabeçalho confirma a pendente: sucesso com a saída do `Confirm`, log em `C`, chave
  em 2 com os dados brutos da confirmação.
- **CA-09** O mesmo cabeçalho cancela a pendente: sucesso com a saída do `Cancel` ou do `Execute`, log
  com a marca, chave em 3 com o erro `60705`; o reenvio da chave do pendente devolve `60705`.
- **CA-10** Cada campo diferente no cabeçalho, usuário, dispositivo, canal, chave e aprovador gravado,
  recusa com `60700` nomeando o campo, sem chamar a `spt`; o aprovador não é comparado quando a execução
  não gravou um.
- **CA-11** Transação inexistente, de outro código e de outro tenant recusam com `60701`, com a mesma
  mensagem, que cita o `transaction_id`.
- **CA-12** Confirmar de novo a confirmada devolve o mesmo desfecho sem chamar a `spt`; cancelar de novo
  a cancelada idem; log, chave e trilha ficam como estavam.
- **CA-13** Confirmar a cancelada recusa com `60702`; cancelar a confirmada e confirmar a estornada
  recusam com `60701`; cancelar a estornada recusa com `60703` citando o `reversal_transaction_id`.
- **CA-14** A recusa do `Confirm` pela `spt` devolve o erro e deixa o log em `P` e a chave em 4; uma
  segunda decisão, de cancelar, é aceita.
- **CA-15** A exceção do executor na decisão devolve `50002` e não compensa; o cancelamento da chamada é
  relançado.
- **CA-16** Duas decisões simultâneas sobre a mesma pendente: uma grava, a outra recebe `60701` ou o
  reenvio, e o log tem uma decisão só.

**Reidratação**

- **CA-17** Sem `rehydrate`, a decisão monta o envelope com `create` e a entrada gravada.
- **CA-18** Com `rehydrate`, a decisão chama a função com a semente e o gravado; `ReadInput<T>()` e
  `ReadOutput<T>()` devolvem o que o log gravou.
- **CA-19** `rehydrate` nulo recusa com `60704` sem chamar a `spt`; a entrada gravada que não
  desserializa recusa com `50002`; a saída gravada que não desserializa recusa com `50106`.

**SQL, forma, exemplo e regressão**

- **CA-20** A `bks.spx_idempotency` grava os dados brutos no estado 4; a `bks.spx_recover_transaction`
  devolve a entrada do `Execute` e as saídas do `Confirm` e do `Cancel`; a instalação limpa roda.
- **CA-21** O template e as `spt` de exemplo recusam com `60701` a etapa 1 do `Confirm` e do `Cancel`
  que não acha a linha.
- **CA-22** As rotas novas têm sete saltos ou menos, conferidos pelo teste de saltos.
- **CA-23** A lista aprovada da superfície pública tem os tipos e métodos novos e nada além deles.
- **CA-24** A API de exemplo sobe; o `.http` do pagamento pendente roda de ponta a ponta contra o banco
  do exemplo, com a confirmação, o reenvio e a recusa `60700`.
- **CA-25** `dotnet build` com `0 Aviso(s) · 0 Erro(s)`; `dotnet test` verde, com os 711 testes
  anteriores passando, menos os reescritos pela regra 39.
- **CA-26** `README.md` e `ARCHITECTURE.md` do motor, o README do SQL e o README do exemplo descrevem o
  modo pendente, as decisões, a reidratação e os códigos novos.
