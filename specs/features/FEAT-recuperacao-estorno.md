---
relacionada: [ADR-003, ADR-004, ADR-019, ADR-026, ADR-030, ADR-049, ADR-051, ADR-053, ADR-054, ADR-061]
---
# FEAT-recuperacao-estorno

- **Bounded Context:** Ciclo de vida da transação depois da execução: apurar o estado de qualquer
  transação, encerrar a chave presa de uma execução que nunca gravou e estornar a transação confirmada
- **Status:** Concluída em 2026-12-07, pelas TASKs 130 a 143, com build sem cache com `0 Aviso(s) · 0 Erro(s)` e `total: 897 · falhou: 0 · concluído com êxito: 897 · ignorados: 0`. Aprovada em 2026-12-04
- **Projeto:** bks-motor-sdk
- **Marco do PRD (documento de requisitos do produto):** `F3`, segunda metade. É a parte 4c-2 da
  especificação de feature (FEAT) de transação, depois da 4c-1, que entregou o modo pendente e as duas decisões.
- **Baseado em:** `docs/canonical/PRD-bks-motor-sdk.md` (v14), `docs/canonical/CONTEXT.md` (v26), a
  `FEAT-pendente-decisao` concluída e as decisões do autor de 2026-12-04, tomadas na entrevista desta FEAT.
- **Padrão de implementação:** `[TXC]` no estorno, que monta o contexto da transação e passa pelo núcleo
  de execução. A recuperação e o encerramento só leem e gravam pelas `spx`, sem `spt`.
- **Depende de:** a FEAT de pendente e decisão, concluída em 2026-12-03
- **Criado:** 2026-12-04

---

## Objetivo

Hoje o motor executa, confirma, cancela e decide a pendente, mas não responde "em que estado está esta
transação?". Também não tem saída para a chave que ficou presa em andamento, e só estorna quando o
consumidor escreve um código comum e põe o NSU (número sequencial único, o `TransactionSeqLogId`) da original no payload. Ao fim desta FEAT:

- **A recuperação** devolve o estado de uma transação, achada pelo `TransactionSeqLogId` e pelo código
  ou pela chave de idempotência. O estado traz as actions permitidas, o cabeçalho da execução, os passos
  e o que o log gravou. Ela não decide nada.
- **O encerramento** fecha como "não executada" a chave presa de uma execução que caiu antes de gravar o
  log. Sem ele, o reenvio dessa chave recebe `40010` para sempre.
- **O estorno** vira operação do motor, `ReverseAsync`. O motor confere a original antes de chamar a
  `spt` de estorno e entrega o NSU dela pelo contexto.

Quem usa é o worker do host, que varre as órfãs e decide, e o time que escreve a API de backoffice ou de
atendimento que estorna. Quando varrer, quando decidir e quem pode estornar ficam com o consumidor.

Cobre do PRD:

- comportamento: recuperação com estado, actions permitidas, cabeçalho e passos; estorno como transação
  nova, com a marca no `Execute` e desfeita no `Cancel`; estorno cancelado preservado; recuperação e
  estorno da linha de log sem chave;
- cenários: o da órfã recuperada, o do estorno da confirmada e o do estorno cancelado seguido de novo
  estorno.

> *Decisão: a recuperação e a consulta de estado são do motor, não actions da `spt`, e não decidem nada.*

> *Decisão: estorno é transação nova, com identidade e `spt` próprias, que marca a original; o motor não
> controla transação de banco.*

---

## Regras de negócio

### A recuperação

1. **`RecoverAsync` acha a transação por `BksTransactionKey`**, o par `TransactionSeqLogId` e código, no
   tenant da sessão. **`RecoverByKeyAsync` acha pela chave de idempotência e pelo código**, no tenant e
   no canal da sessão. *(autor, 2026-12-04)*
2. A ordem é registro, uso concorrente, autorização, catálogo e leitura. **A autorização é a do código**:
   a recuperação recusa onde a execução recusaria aquele código para a sessão. O código sem
   `writes_log` recusa com `40011` antes de ler. *(autor, 2026-12-04)*
3. **A transação que não existe, a de outro código e a de outro tenant recusam com `60706`**,
   `TransactionNotFound`, com a mensagem "não há transação {identificador} com esse código". A recusa
   não diz qual dos três casos aconteceu. Na busca pela chave, o identificador da mensagem é a palavra
   "chave", nunca o valor da chave.
4. **A recuperação só lê.** Não grava log, chave nem trilha, e não chama a `spt`.
5. **A identidade é o `TransactionSeqLogId` no tenant.** Data contábil, agência e posto não entram na
   busca. Quem os usa guarda no `Context` e traduz para o NSU antes de chamar. *(autor, 2026-12-04)*

### O estado devolvido

6. **O estado é um `BksTransactionState`** com o `TransactionSeqLogId`, que é nulo quando não há linha no
   log, o código, o `BksStatus`, o cabeçalho da execução, os tempos de criação e de conclusão, a data de
   referência, o `ReversalTransactionId`, o `ReversalOf`, o gravado, os passos e as actions permitidas.
7. **O cabeçalho da execução** traz usuário, dispositivo, aprovador, canal e chave. Com linha no log, vem
   do log. Sem ela, vem da chave (regra 18), e o aprovador é nulo. É com ele que o worker do host decide
   uma órfã.
8. **O gravado é um `BksRecordedExecution`**, o mesmo tipo da reidratação. Ele expõe `ReadInput<T>()` e
   `ReadOutput<T>()` sobre o `Execute` gravado e só desserializa quando chamado. Sem linha no log, é nulo.
   Nada do gravado vai a span ou log. *(autor, 2026-12-04)*
9. **Os passos vêm da trilha da chave, em ordem**, um `BksTransactionStep` por chamada que mudou o
   estado da chave: action, estado da chave depois da chamada, código, mensagem e quando. Não trazem
   payload nem resultado.
10. **A linha de log sem chave tem passos vazios** e é apurada só pelo log (regra 13). A lista vem
    vazia, nunca nula.

### A apuração do estado

11. **Com linha no log, o estado sai do log e da trilha:**

    | Log (status, marca) | Trilha | `BksStatus` |
    |---|---|---|
    | `P`, sem marca | o último passo não é um `Cancel` que falhou | `Executed` |
    | `P`, sem marca | o último passo é um `Cancel` que falhou | `CompensationFailed` |
    | `C`, sem marca | — | `Confirmed` |
    | `P`, com marca | — | `Cancelled` |
    | `C`, com marca | — | `Reversed`: com o `ReversalTransactionId` no estorno por transação, nulo no estorno automático |

12. **Sem linha no log, o estado sai da chave e do tempo limite do código no catálogo:**

    | Chave | Idade da chave | `BksStatus` |
    |---|---|---|
    | em andamento | dentro do tempo limite, ou tempo limite zero | `Executing` |
    | em andamento | além do tempo limite | `ExecutionUnknown` |
    | erro | — | `Cancelled`: falhou antes de commitar o `Execute`, sem compensação |

    A idade é medida no banco, com o relógio do banco, para não depender do relógio da aplicação. Com o
    tempo limite zero, que é "sem limite", a execução nunca vira desconhecida.
13. **Na linha sem chave, `CompensationFailed` não é apurável.** Sem trilha, o `Cancel` que falhou deixa
    o log como `P` sem marca, e o estado devolvido é `Executed`. A limitação vai para o README do motor.
14. **`Pending` não é devolvido pela recuperação.** A chave em andamento antes do `Execute` e durante a
    `spt` são indistinguíveis pelo que o banco grava, e as duas saem como `Executing`. O valor fica no
    `BksStatus`, que tem os oito estados da máquina.

### As actions permitidas

15. **As actions permitidas derivam só do estado**, sem olhar o tempo nem o registro do consumidor:

    | `BksStatus` | Actions permitidas |
    |---|---|
    | `Executed` | `Confirm` e `Cancel`, pelas decisões da 4c-1 |
    | `Confirmed` | `Reverse` |
    | `ExecutionUnknown` | `Close` |
    | `Executing`, `Cancelled`, `Reversed`, `CompensationFailed` | nenhuma |

16. **A órfã do modo completo é decidida pelas decisões que já existem.** `ConfirmPendingAsync` e
    `CancelPendingAsync` leem só o log e já aceitam a transação `P` sem marca, venha ela do modo pendente
    ou de uma execução completa que caiu entre o `Execute` e o `Confirm`. Nada muda nelas.
17. `Reverse` aparece na confirmada mesmo que o consumidor não tenha registrado um código de estorno para
    aquele código: a action permitida é da máquina de estados, e o estorno recusa na hora com `40013`.

### O encerramento da chave presa

18. **A chave grava quem a abriu.** Quando a chave entra em andamento, a `bks.spx_idempotency` grava
    também o usuário e o dispositivo da sessão. A chave que já existia antes desta FEAT não existe:
    nenhum schema foi publicado. *(autor, 2026-12-04)*
19. **`CloseUnknownAsync(code, idempotencyKey)` encerra a execução desconhecida.** A ordem é registro, uso
    concorrente, autorização, catálogo, leitura pela chave, cabeçalho, estado e encerramento.
    *(autor, 2026-12-04)*
20. **O cabeçalho do encerramento é o da chave.** O motor compara o usuário, o dispositivo e o canal da
    sessão com os gravados na chave, nessa ordem. A primeira diferença recusa com `60700`, nomeando o
    campo, como na decisão da pendente.
21. **Só a `ExecutionUnknown` é encerrada.** Qualquer outro estado, inclusive o `Executing` ainda dentro
    do tempo limite e toda transação com linha no log, recusa com `60707`,
    `CloseRequiresUnknownExecution`, nomeando o estado apurado.
22. **O encerramento conclui a chave com erro, com a causa `60708`**, `ExecutionClosed`, do tipo
    `Business`, com a mensagem "execução encerrada sem gravação". Ele não chama a `spt` nem grava log, e a
    trilha ganha um passo. O reenvio da chave passa a devolver `60708`.
23. **O encerramento devolve o estado depois de encerrar**, um `BksTransactionState` com `Cancelled`.
    Encerrar de novo a chave já encerrada recusa com `60707`, porque o estado já não é desconhecido.
24. **A `spt` atrasada não grava depois do encerramento.** A etapa 1 do `Execute` na
    `bks.spx_log_transaction` passa a só inserir a linha quando a chave da chamada está em andamento. Com
    a chave já concluída, ela não insere, e o template da `spt` recusa com `60708` e desfaz a transação.
    Isso fecha a corrida em que o banco ainda rodava a `spt` de uma aplicação que caiu. O encerramento e
    essa guarda leem a chave sob lock.

### O estorno

25. **`ReverseAsync(code, original, input, idempotencyKey)` estorna a original confirmada.** `code` é o
    código de estorno, e `original` é o `BksTransactionKey` da transação a estornar. O estorno roda só no
    modo completo: executa e confirma numa requisição. *(autor, 2026-12-04)*
26. **O código de estorno declara, no registro, qual código ele desfaz**:
    `.Reverses("WALLET.PAYMENT")` no `BksTransactionBuilder`. Ninguém declara isso no banco.
    *(autor, 2026-12-04)*
27. **A composição recusa na subida** a ligação para um código não registrado, o código de estorno ligado
    a outro código de estorno e o código ligado a si mesmo, nomeando o código. Mais de um código de
    estorno para o mesmo original é permitido.
28. **A ordem é registro, uso concorrente, autorização, catálogo, ligação, leitura da original, chave,
    contexto, contrato, etapa da chave e executor.** A autorização é a do código de estorno. O estorno
    não exige o cabeçalho da original, porque é transação nova, normalmente feita por outro operador.
    *(autor, 2026-12-04)*
29. **O código de estorno só roda pelo `ReverseAsync`, e o `ReverseAsync` só roda código de estorno.**
    O código de estorno chamado por `ExecuteAsync` ou `ExecutePendingAsync`, e o `ReverseAsync` com um
    código sem `.Reverses`, recusam com `40013`, `ReversalRouteMismatch`, sem chamar a `spt`.
30. **A original de outro código recusa com `40012`**, `ReversalOfOtherCode`, antes de ler o log, quando
    o código do `BksTransactionKey` difere do ligado. O código de estorno sem `writes_log` recusa com `40011`.
31. **O motor confere a original antes de chamar a `spt`**, pela mesma leitura da recuperação. As recusas
    são as da `bks.spx_reverse_transaction`, agora também com origem `Engine`:

    | Original | Código |
    |---|---|
    | não existe, é de outro código ou de outro tenant | `60600` |
    | é um estorno | `60601` |
    | não está confirmada | `60602` |
    | já foi estornada | `60603` |

    A conferência poupa a chamada. **A `spt` continua guardando sob lock** e recusa com as mesmas razões
    se a original mudou entre a leitura e a chamada, com origem `Spt`.
32. **O NSU da original viaja no contexto.** O motor grava `reversal_of` no `p_context`, ao lado do modo
    da regra, e no `BksTransactionContext.ReversalOf`. A assinatura da `spt` não muda. A `spt` de estorno
    lê o NSU do contexto, grava a linha com o `reversal_of` e marca a original no `Execute`. A regra que
    dizia que o contexto leva só o modo da regra passa a dizer "o modo da regra e, no estorno, o NSU da
    original". *(autor, 2026-12-04)*
33. **O estorno é uma transação como as outras depois da conferência.** Ele usa idempotência, se o código
    declarar, e compensa a falha depois do `Execute` com o `Cancel`, que desfaz a marca. O reenvio da
    chave devolve a primeira resposta. O sucesso devolve a saída do estorno e o `TransactionSeqLogId` do
    estorno.
34. **O estorno cancelado fica no log** e libera a original para um novo estorno, como o índice do
    estorno ativo já garante. Como o estorno não tem modo pendente, ele só é cancelado pela compensação.
35. **A linha de log sem chave é estornada como qualquer outra**: a original é achada pelo
    `TransactionSeqLogId`, e a chave nunca é lida na conferência.

### Forma interna

36. **A recuperação e o encerramento são um tipo interno próprio em `Internal/Pipeline/`**, que reusa a
    porta `ITransactionLogReader`, ampliada com a leitura pela chave e a trilha. O estorno passa pelo
    `CompleteExecution` com o modo `Reverse` e a conferência da original antes da etapa da chave. Cada rota
    tem sete saltos ou menos, e a tabela de saltos do `ARCHITECTURE.md` é atualizada.
37. **A `bks.spx_recover_transaction` passa a achar pela chave sem linha no log.** Ela devolve o estado,
    o usuário, o dispositivo e a idade da chave, além do que já devolve, e continua só lendo. O script
    remove a procedure e a cria de novo, porque os parâmetros de saída mudam.
38. **A `bks.spx_idempotency` passa a gravar o usuário e o dispositivo** na chave nova, e a tabela
    `bks.idempotency` ganha as duas colunas. O SQL muda nos próprios scripts, não por migração: a pasta
    `migrations/` segue vazia no 1.0.0.

### Erros

| Código | Natureza | Constante em `BksErrorCodes` | Quando |
|---|---|---|---|
| `40012` | `Contract` | `ReversalOfOtherCode` | a original informada é de código diferente do ligado ao estorno |
| `40013` | `Contract` | `ReversalRouteMismatch` | código de estorno fora do `ReverseAsync`, ou `ReverseAsync` com código que não é de estorno |
| `60706` | `Business` | `TransactionNotFound` | a recuperação não acha a transação com esse identificador e código |
| `60707` | `Business` | `CloseRequiresUnknownExecution` | encerrar o que não é execução desconhecida |
| `60708` | `Business` | `ExecutionClosed` | causa do encerramento; recusa da `spt` atrasada depois dele |

39. Os códigos nascem como constantes em `BksErrorCodes`, com origem `Engine`, e entram na tabela de
    códigos do `ARCHITECTURE.md` e no `VOCABULARIO.md`. O `40011` passa a valer para a recuperação, o
    encerramento e o estorno em código sem log, e a constante dele passa a se chamar
    `OperationRequiresLog`. A guarda de número solto continua valendo. *(autor, 2026-12-04)*

### API de exemplo

40. A carteira ganha o estorno do pagamento, `WALLET.PAYMENT.REVERSAL`, com `spt` própria que devolve o
    valor debitado. O código grava log, usa idempotência e é registrado com `.Reverses("WALLET.PAYMENT")`.
41. Os endpoints do exemplo ganham a recuperação pelo NSU e pela chave, o encerramento e o estorno. O
    `.http` mostra a recuperação de uma pendente, com as actions permitidas, o estorno de um pagamento
    confirmado, o segundo estorno recusado com `60603` e a recuperação da original estornada. O README do
    exemplo explica o fluxo.
42. A `spt_sample_note_reversal` passa a ler o NSU da original do contexto, e não do payload.

### O que já está implementado continua valendo

43. **A suíte atual continua verde.** Os 786 testes passam, exceto os que fixam o comportamento que esta
    FEAT muda, reescritos:
    - os testes do esquema SQL da `bks.spx_recover_transaction`, da `bks.spx_idempotency` e da etapa 1 do
      `Execute` passam a conferir os parâmetros, as colunas e a guarda novos;
    - os testes da `spt_sample_note_reversal` passam a pôr o NSU no contexto.
44. Nada muda no `ExecuteAsync`, no `ExecutePendingAsync` e nas decisões, além da recusa `40013` para
    código de estorno, da gravação do usuário e do dispositivo na chave e do passo da regra 46.
45. **Dois nomes da 4c-1 mudam.** O `BksPendingKey` passa a se chamar `BksTransactionKey`, porque serve
    também à recuperação e à original do estorno. A constante `PendingModeRequiresLog` passa a se chamar
    `OperationRequiresLog`, e o código continua `40011`. O pacote não foi publicado, então a troca não
    sobe a major. Os testes, o exemplo, a lista aprovada da superfície e a documentação acompanham.
    *(autor, 2026-12-04)*
46. **O motor registra a compensação que falhou.** Quando o `Cancel` da compensação falha, em qualquer
    rota que compensa, o motor grava na trilha da chave um passo com a action `Cancel`, o estado atual da
    chave e o código `50204`, sem mudar o estado da chave. É esse passo que a regra 11 lê para apurar
    `CompensationFailed`. A `bks.spx_idempotency` ganha o jeito de gravar o passo sem transição. O código
    sem chave não tem trilha e segue a regra 13. A falha ao gravar o passo vai ao span como evento e não
    muda o resultado. *(autor, 2026-12-07)*

---

## Entidades e tipos

| Tipo | Onde | Forma |
|---|---|---|
| `IBksSession.RecoverAsync(transaction, ct)` | `Bks.Engine.Sessions` | método novo; devolve `BksResult<BksTransactionState>` |
| `IBksSession.RecoverByKeyAsync(code, idempotencyKey, ct)` | `Bks.Engine.Sessions` | método novo; idem |
| `IBksSession.CloseUnknownAsync(code, idempotencyKey, ct)` | `Bks.Engine.Sessions` | método novo; idem |
| `IBksSession.ReverseAsync<TIn, TOut>(code, original, input, idempotencyKey, ct)` | `Bks.Engine.Sessions` | método novo; devolve `BksResult<TOut>` |
| `BksTransactionState` | `Bks.Engine.Sessions.Transactions` | `sealed record`, com `Steps` e `AllowedActions` como `IReadOnlyList<>` |
| `BksExecutionHeader` | `Bks.Engine.Sessions.Transactions` | `sealed record` com `UserId`, `DeviceId`, `ApproverId`, `Channel` e `IdempotencyKey`; sem credencial |
| `BksTransactionStep` | `Bks.Engine.Sessions.Transactions` | `sealed record` com `Action`, `KeyStatus`, `Code`, `Message` e `At` |
| `BksStatus` | `Bks.Engine.Sessions.Transactions` | `enum` com os oito estados; sai de "planejado" para "entregue" |
| `BksAllowedAction` | `Bks.Engine.Sessions.Transactions` | `enum`: `Confirm`, `Cancel`, `Reverse` e `Close` |
| `BksExecutionMode` | `Bks.Engine.Sessions.Transactions` | ganha `Reverse` |
| `BksTransactionContext.ReversalOf` | `Bks.Engine.Sessions.Transactions` | `long?` novo; o NSU da original no estorno, nulo fora dele |
| `BksTransactionBuilder.Reverses(code)` | `Bks.Engine.Hosting` | método novo |
| `BksTransactionKey` | `Bks.Engine.Sessions` | renomeado de `BksPendingKey`, sem outra mudança |
| `BksErrorCodes.OperationRequiresLog` | `Bks.Engine.Sessions.Results` | renomeada de `PendingModeRequiresLog`; o código segue `40011` |
| `BksErrorCodes`: os cinco códigos da tabela de erros | `Bks.Engine.Sessions.Results` | constantes |
| a recuperação e o encerramento | `Internal/Pipeline/` | `internal sealed class` |

Toda mudança de superfície pública entra na lista aprovada em `PublicApi/` e no `VOCABULARIO.md`.

---

## Operações e pipeline

```
RecoverAsync (BksTransactionKey) / RecoverByKeyAsync (código, chave)
  ├── registro, uso concorrente, autorização, catálogo         sem writes_log: 40011
  ├── leitura: log, chave e trilha                             ausente, outro código ou tenant: 60706
  └── apuração: estado, cabeçalho, passos, actions permitidas  só lê

CloseUnknownAsync (código, chave)
  ├── registro, uso concorrente, autorização, catálogo         sem writes_log: 40011
  ├── leitura pela chave                                       ausente: 60706
  ├── cabeçalho da chave: usuário, dispositivo, canal          diferente: 60700
  ├── estado                                                   não é desconhecida: 60707
  └── chave concluída com erro 60708, sob lock                 sem spt, sem log

ReverseAsync (código de estorno, BksTransactionKey da original, entrada, chave)
  ├── registro, uso concorrente, autorização, catálogo         sem writes_log: 40011
  ├── ligação                                                  rota: 40013 · outro código: 40012
  ├── leitura da original                                      60600 a 60603
  ├── chave, contexto (modo Reverse, reversal_of), contrato
  ├── [20] etapa da chave                                      reenvio da primeira resposta
  └── [40] executor: Validate → regra → Execute → Confirm       falha depois do Execute compensa
```

As etapas `[10]` e `[50]` entram na 4d, em todas as rotas que executam.

---

## Integrações

Nenhuma integração nova e nenhum pacote NuGet novo. O SQL muda na tabela `bks.idempotency`, na
`bks.spx_idempotency`, na `bks.spx_recover_transaction`, na etapa 1 do `Execute` da
`bks.spx_log_transaction`, no template da `spt` e nas `spt` de exemplo.

---

## Fora de escopo

- O estorno no modo pendente, executado agora e decidido depois. *(autor, 2026-12-04)*
- A varredura das órfãs, o prazo de pendência e a consulta de transações em aberto: são do host.
- O estorno parcial, de valor menor que o da original: é regra da `spt` de estorno.
- Data contábil, agência e posto como identidade da transação.
- A recuperação em lote e a listagem por filtro.
- `EvaluateAsync` e as etapas `[10]` e `[50]`: 4d.
- Atributos de telemetria próprios das rotas novas: FEAT de telemetria.

---

## Critérios de aceite (verificáveis — viram goals do LOOP-4)

**Recuperação**

- **CA-01** `RecoverAsync` de uma pendente devolve `Executed`, o cabeçalho gravado, o gravado legível por
  `ReadInput<T>()` e `ReadOutput<T>()`, os passos da trilha em ordem e as actions `Confirm` e `Cancel`.
- **CA-02** A confirmada devolve `Confirmed` com `Reverse`. A cancelada devolve `Cancelled` sem actions.
  A estornada por transação devolve `Reversed` com o `ReversalTransactionId`, e a estornada pelo estorno
  automático devolve `Reversed` com ele nulo.
- **CA-03** A compensação que falha grava o passo `Cancel` com `50204` na trilha, sem mudar a chave, e a
  recuperação devolve `CompensationFailed` sem actions.
- **CA-04** Pela chave, sem linha no log: a chave em andamento dentro do tempo limite devolve
  `Executing`, além dele devolve `ExecutionUnknown` com `Close`, e a chave com erro devolve `Cancelled`.
  Com o tempo limite zero, nunca devolve `ExecutionUnknown`.
- **CA-05** A linha de log sem chave é recuperada pelo NSU, com passos vazios, e o estado sai do log.
- **CA-06** A transação inexistente, a de outro código e a de outro tenant recusam com `60706`, com a mesma
  mensagem, e a busca pela chave não põe o valor da chave na mensagem.
- **CA-07** A sessão sem autorização no código recusa como a execução recusaria; o código sem log recusa
  com `40011`.
- **CA-08** A recuperação não grava log, chave nem trilha, e nenhum span ou evento contém o gravado.

**Encerramento**

- **CA-09** A chave em andamento grava o usuário e o dispositivo da sessão.
- **CA-10** `CloseUnknownAsync` da execução desconhecida, com o mesmo cabeçalho, conclui a chave com
  `60708`, grava um passo, não chama a `spt` e devolve `Cancelled`; o reenvio da chave devolve `60708`.
- **CA-11** O usuário, o dispositivo ou o canal diferentes recusam com `60700` nomeando o campo.
- **CA-12** Encerrar `Executing`, uma transação com linha no log ou a chave já encerrada recusa com
  `60707` e não muda nada.
- **CA-13** Com a chave já encerrada, a etapa 1 do `Execute` não insere a linha, e a `spt` do template
  recusa com `60708` e desfaz a transação.

**Estorno**

- **CA-14** `ReverseAsync` de uma confirmada grava a linha do estorno com o `reversal_of`, marca a
  original com o `reversed_at` e o `reversal_transaction_id`, e devolve a saída e o NSU do estorno. A
  `spt` recebe o NSU da original no `p_context`.
- **CA-15** O estorno recusa antes de chamar a `spt`: com `60600` a original inexistente, de outro código
  ou de outro tenant; com `60601` a original que é estorno; com `60602` a pendente; com `60603` a já
  estornada.
- **CA-16** O código de estorno pelo `ExecuteAsync` ou pelo `ExecutePendingAsync`, e o `ReverseAsync` com
  um código que não é de estorno, recusam com `40013`; a original de outro código que o ligado recusa com
  `40012`.
- **CA-17** A composição recusa na subida a ligação para um código não registrado, para um estorno e para
  si mesmo.
- **CA-18** A falha depois do `Execute` do estorno compensa: a marca na original é desfeita, a linha do
  estorno fica no log, e um novo estorno da mesma original é aceito. Um terceiro, depois de o segundo
  confirmar, recusa com `60603`.
- **CA-19** O estorno de uma linha de log sem chave funciona como o de uma com chave.
- **CA-20** A original estornada entre a conferência e a chamada é recusada pela `spt` com `60603`, com
  origem `Spt`.

**SQL, forma, exemplo e regressão**

- **CA-21** A instalação limpa roda com a tabela, as procedures, o template e as `spt` de exemplo novos.
- **CA-22** As rotas novas têm sete saltos ou menos, conferidos pelo teste de saltos.
- **CA-23** A lista aprovada da superfície pública tem os tipos e métodos novos, `BksTransactionKey` e
  `OperationRequiresLog` no lugar dos nomes antigos, e nada além disso.
- **CA-24** A API de exemplo sobe, e o `.http` da recuperação e do estorno roda de ponta a ponta contra o
  banco do exemplo.
- **CA-25** `dotnet build` com `0 Aviso(s) · 0 Erro(s)`; `dotnet test` verde, com os 786 testes anteriores
  passando, menos os reescritos pela regra 43 e os ajustados pelos nomes da regra 45.
- **CA-26** `README.md` e `ARCHITECTURE.md` do motor, o README do SQL e o README do exemplo descrevem a
  recuperação, o encerramento, o estorno, a limitação da linha sem chave e os códigos novos.
