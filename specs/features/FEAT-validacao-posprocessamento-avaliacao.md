---
relacionada: [ADR-004, ADR-024, ADR-026, ADR-029, ADR-030, ADR-039, ADR-042, ADR-043, ADR-044, ADR-053, ADR-054]
---
# FEAT-validacao-posprocessamento-avaliacao

- **Bounded Context:** As etapas do consumidor em volta do executor: a validação pura da entrada, antes
  dele, e o pós-processamento, depois dele, com o estorno automático da transação quando o
  pós-processamento crítico falha. Inclui a avaliação, que responde sem gravar.
- **Status:** Concluída em 2026-12-11, pelas TASKs 144 a 159, com build sem cache com `0 Aviso(s) · 0 Erro(s)` e `total: 986 · falhou: 0 · concluído com êxito: 986 · ignorados: 0`. Aprovada em 2026-12-10
- **Projeto:** bks-motor-sdk
- **Marco do PRD (documento de requisitos do produto):** `F3`, fechamento. É a parte 4d da especificação
  de feature (FEAT) de transação, depois da 4c-2, que entregou a recuperação, o encerramento e o estorno.
- **Baseado em:** `docs/canonical/PRD-bks-motor-sdk.md` (v14), `docs/canonical/CONTEXT.md` (v27), as FEATs
  concluídas da 4a à 4c-2 e as decisões do autor de 2026-12-10, tomadas na entrevista desta FEAT.
- **Padrão de implementação:** `[TXC]`. As duas etapas novas derivam da base interna de etapa, que abre o
  span, mede e captura o erro. A avaliação passa pelo mesmo núcleo de execução, parando depois da regra.
- **Depende de:** a FEAT de recuperação e estorno, concluída em 2026-12-07
- **Criado:** 2026-12-10

---

## Objetivo

Hoje o pipeline do motor tem duas etapas: a guarda da chave e o executor. A validação da entrada, o
pós-processamento e a avaliação estão no canônico, mas não existem no código. Ao fim desta FEAT:

- **A validação da entrada** roda antes da guarda da chave, sem ler o banco, e recusa com a mesma resposta
  na execução e na avaliação.
- **O pós-processamento** roda depois do executor, em sucesso e em falha, para concluir uma perna externa
  ou difundir o resultado. O não crítico roda sem que a resposta espere por ele. O crítico roda antes da
  resposta. Se ele falha depois da confirmação, o motor desfaz a própria transação e responde falha,
  deixando registrado que a falha nasceu no pós-processamento, não no processamento.
- **A avaliação**, `EvaluateAsync`, responde o que a execução responderia até a regra, sem gravar nada e
  sem consumir a chave.
- **A falha depois da confirmação não muda o resultado.** O código de hoje compensa, ou deixa escapar a
  exceção, quando a ação de confirmar falha depois de a `spt` confirmar. Esta FEAT corrige isso.

Quem usa é o time que escreve a transação: a validação e o pós-processamento são as duas etapas que ele
implementa além do executor, e a avaliação serve à tela que pergunta "posso?" antes de executar.

Cobre do PRD:

- requisitos: as quatro etapas de ordem fixa, a validação pura, as actions fixadas pela base da etapa, o
  pós-processamento crítico e não crítico e a avaliação;
- cenários: a transação bem-sucedida, inteira; a avaliação; o pós-processamento crítico que falha; o efeito
  depois da confirmação que falha.

> *Decisão: o estorno automático passa pela ação de cancelar da própria `spt`, ampliada para aceitar a
> transação confirmada quando o motor informa o estado esperado "confirmada". Não há rotina nova nem
> transação de estorno. (autor, 2026-12-10)*

> *Decisão: a criticidade é declarada pelo consumidor e é ele quem a revisa. O registro do estorno
> automático diz que a falha veio do pós-processamento crítico. Se a criticidade estava errada, o
> consumidor declara o pós-processamento como não crítico, e o desfecho do processamento passa a valer sem
> esperar por ele. (autor, 2026-12-10)*

---

## Regras de negócio

### A ordem das etapas

1. **A ordem é fixa: validação da entrada, guarda da chave, executor, pós-processamento.** O consumidor só
   decide se registra as duas opcionais. Os spans seguem `step.10`, `step.20`, `step.40` e `step.50`.
2. **Em cada rota:**

   | Rota | Validação da entrada | Pós-processamento |
   |---|---|---|
   | `ExecuteAsync` | sim, depois do contrato | sim |
   | `ExecutePendingAsync` | sim, depois do contrato | sim |
   | `ReverseAsync` | sim, depois do contrato | sim *(autor, 2026-12-10)* |
   | `ConfirmPendingAsync` e `CancelPendingAsync` | não: não há entrada nova | sim |
   | `EvaluateAsync` | sim, depois do contrato | não |

3. **A validação roda depois do contrato e antes da guarda da chave.** A recusa da validação não grava
   chave, log nem trilha, e não chama a `spt`.
4. **O pós-processamento roda sempre que o executor foi chamado**, com sucesso ou com falha. Não roda quando
   o pipeline parou antes do executor: recusa de contrato, de validação ou da guarda da chave, e reenvio
   respondido pela chave ou pelo cache.

### A validação da entrada

5. **A base é `BksValidationStep<TIn>`.** O consumidor implementa `ValidateAsync(TIn input, CancellationToken
   ct)`, que devolve `BksResult<bool>`. A base não recebe chamada à `spt` nem porta do motor. A validação
   pura não lê o banco nem chama sistema externo, porque roda também na avaliação.
6. **A falha da validação devolve a coleção de erros que o consumidor declarou**, inteira, com origem
   `Application`. A exceção lançada dentro dela vira `50002`, como no resto do pipeline, e o span é marcado.
7. **O registro é `.Validation<T>()`**, e o tipo só aceita `BksValidationStep<TIn>` do `TIn` da transação.
   Registrar duas vezes recusa na subida, com `BksCompositionException` nomeando o código.

### O pós-processamento

8. **A base é `BksPostProcessingStep<TEnvelope, TOut>`.** O consumidor implementa
   `ProcessAsync(TEnvelope envelope, BksResult<TOut> outcome, BksPendingDecision<TOut> decision,
   CancellationToken ct)`, que devolve `BksResult<bool>`. O `outcome` é o resultado do executor, sucesso ou
   falha, com o `TransactionSeqLogId`. O pós-processamento não monta resposta.
9. **O registro é `.PostProcessing<T>(critical)`**, sem padrão: o consumidor escreve `critical: true` ou
   `critical: false`. Registrar duas vezes recusa na subida, com `BksCompositionException` nomeando o código.
   O booleano torna impossível declarar o crítico como desacoplado.
10. **A falha do pós-processamento** é a coleção de erros que ele devolve, ou `50002` quando ele lança. Em
    qualquer dos dois casos, o span `step.50` é marcado.

### O não crítico

11. **O não crítico não segura a resposta.** O motor o dispara em segundo plano e devolve o resultado do
    executor. O disparo abre um escopo de injeção de dependência próprio, resolve nele o tipo do
    pós-processamento e o descarta no fim. Assim, o disparo sobrevive ao descarte da sessão.
    *(autor, 2026-12-10)*
12. **O não crítico não usa a conexão da sessão** e não decide a pendente: o `decision` recusa com `40014`.
13. **A falha do não crítico fica só no span**, como a exceção. O resultado já entregue não muda, e nada é
    gravado na chave nem no log.
14. **O motor não garante que o não crítico termine** quando o processo para. O README do motor diz isso.

### O crítico

15. **O crítico roda antes da resposta**, na mesma sessão.
16. **Com o executor em falha, não há o que desfazer.** A resposta é a coleção do executor seguida da
    coleção do pós-processamento, se ele falhou. O sucesso do pós-processamento não apaga a falha do
    executor.
17. **Com o executor em sucesso no modo completo, a falha do crítico desfaz a transação confirmada** pelo
    estorno automático (regras 21 a 28). Vale no `ExecuteAsync`, no `ReverseAsync` e no
    `ConfirmPendingAsync`.
18. **Com o executor em sucesso no modo pendente, a falha do crítico cancela a pendente.** O motor chama o
    cancelamento comum, com o estado esperado `Executed`, e a transação termina `Cancelled`. Se o próprio
    pós-processamento já tinha confirmado a pendente pelo `decision`, vale o estorno automático.
    *(autor, 2026-12-10)*
19. **No `CancelPendingAsync`, a falha do crítico não desfaz nada**, porque a transação já está cancelada:
    a resposta é o resultado do cancelamento seguido da coleção do pós-processamento.
20. **A resposta da falha do crítico desfeita** é a coleção do pós-processamento seguida de `50205`,
    `CriticalPostProcessingFailed`, do tipo `Infrastructure`, com origem `Engine` e a mensagem "o
    pós-processamento crítico falhou e a transação foi desfeita". Se o desfazer falha, entra também `50204`
    no fim, e a transação fica `CompensationFailed`, como em toda compensação que falha.

### O estorno automático

21. **O motor chama o `CancelAsync` do executor** com a causa `50205`, sobre a mesma transação, e passa à
    `spt` `p_expected_status` igual a `Confirmed` e `p_target_status` igual a `Reversed`. O cancelamento
    comum segue com `Executed` e `Cancelled`. Não abre transação de estorno nem chama a `spt` de estorno.
22. **A etapa 1 do `Cancel` na `bks.spx_log_transaction` passa a receber o estado esperado.** Com
    `Executed`, ou sem valor, faz o que faz hoje: só marca a linha em `P` sem marca. Com `Confirmed`, só
    marca a linha em `C` sem marca. Outro valor lança `22023`. Nos dois casos, a linha não achada devolve `p_rows = 0`, e o template
    recusa com `60701`.
23. **A transação desfeita fica `C` com a marca**: `reversed_at` preenchido e `reversal_transaction_id`
    nulo. A recuperação já a apura como `Reversed` sem referência, e o índice do estorno ativo não a
    enxerga.
24. **A etapa 2 do `Cancel` sobre a confirmada grava a saída e os erros em `info_cancel`** e mantém o
    `completed_at` da confirmação.
25. **A chave concluída com sucesso passa a concluída com erro só neste caminho.** A `bks.spx_idempotency`
    continua recusando gravar em chave concluída, exceto quando o pedido é explícito: a conclusão em erro
    de uma chave concluída com sucesso, feita pelo cancelamento da confirmada. A trilha ganha um passo com a
    action `Cancel`, o estado de erro e o código `50205`. *(autor, 2026-12-10)*
26. **O reenvio da chave devolve a mesma falha que o cliente recebeu**: o erro do pós-processamento e o
    `50205`, nessa ordem, com o `TransactionSeqLogId`. A chave e o `info_cancel` guardam os dois erros.
    *(autor, 2026-12-10)*
27. **O template da `spt` ganha um ramo explícito no bloco `Cancel`**, pelo `p_expected_status`. `Executed`
    desfaz a execução; `Confirmed` desfaz a confirmação. O template repassa o valor à etapa 1. Quem escreve a `spt` implementa os dois ramos. O
    comentário de contrato do template e o README do SQL dizem isso.
28. **O estorno automático de um estorno desfaz também a marca na original.** A `spt` de estorno, no ramo
    `Confirmed`, tira o `reversed_at` e o `reversal_transaction_id` da original, como já faz no ramo
    `Executed`, e a original volta a `Confirmed` sem marca. Um novo estorno dela passa a ser aceito.

### A decisão da pendente pelo pós-processamento

29. **`BksPendingDecision<TOut>` decide a pendente na mesma requisição.** Expõe `ConfirmAsync(ct)` e
    `CancelAsync(BksError cause, ct)`, que chamam o `ConfirmAsync` ou o `CancelAsync` do executor, como faz
    a decisão posterior. É o commit em duas fases da arquitetura por eventos: a perna externa concluiu, e
    a pendente é decidida. *(autor, 2026-12-10)*
30. **Só decide o crítico, no `ExecutePendingAsync`, com o executor em sucesso, e uma vez.** Fora disso, ou
    numa segunda chamada, `decision` recusa com `40014`, `PendingDecisionNotAllowed`, sem chamar a `spt`.
31. **Quando o pós-processamento decide, a resposta é a da decisão**: a saída do `Confirm`, ou a falha que
    motivou o `Cancel`. A chave segue o que a decisão posterior já faz.
32. **Sem decisão, a pendente segue aguardando**, como hoje, se o crítico não falhou.

### A avaliação

33. **`EvaluateAsync<TIn>(code, input, ct)` devolve `BksResult<bool>`**: verdadeiro no sucesso, ou a
    coleção de erros. O tipo do que a validação traz não aparece na superfície pública.
    *(autor, 2026-12-10)*
34. **A ordem é registro, uso concorrente, autorização com a máscara de `Validate`, catálogo, contexto,
    fábrica, contrato, validação da entrada, `Validate` da `spt` e regra.** A regra é o `ApplyRuleAsync` ou,
    com `rule_in_spt`, o `Validate` da `spt`.
35. **Nada é gravado.** A `spt` recebe só `Validate`, sem o bit de registro. Não há guarda da chave, chave
    consumida, log, trilha nem pós-processamento. A mesma chave executa de verdade depois.
36. **A recusa é a mesma da execução até a regra**: os mesmos códigos, na mesma ordem.
37. **O modo é `Evaluate`** em `BksExecutionMode`, e o contexto da transação não tem chave de idempotência.
38. **A avaliação de um código de estorno recusa com `40013`**, porque o estorno só roda pelo
    `ReverseAsync`, que conhece a original.

### A falha depois da confirmação

39. **Depois de a `spt` do `Confirm` confirmar, nada no corpo da ação muda o resultado.** A falha que o
    `ConfirmAsync` do executor devolve, a exceção que ele lança e o cancelamento da chamada vão ao span, e
    a resposta é sucesso, com a saída da `spt`. Só um estorno desfaz a confirmada.
40. **Depois de a `spt` do `Cancel` cancelar, a resposta é a falha que motivou a compensação**, mesmo que o
    corpo do `CancelAsync` falhe ou lance depois dela.
41. A saída fora do `output_schema` depois do `Confirm` segue devolvendo `50107` com o
    `TransactionSeqLogId`, sem compensar.

### O tempo limite das options

42. **`BksEngineOptions.ExecutionTimeout` sai.** Ele está sem efeito desde a 4c-2, porque o tempo limite é o
    `timeout_seconds` do catálogo, por código. Sai das options, da validação da composição, dos testes e do
    README. O pacote não foi publicado, então a remoção não sobe a major. *(autor, 2026-12-08)*

### Erros

| Código | Natureza | Constante em `BksErrorCodes` | Quando |
|---|---|---|---|
| `40014` | `Contract` | `PendingDecisionNotAllowed` | o pós-processamento decide fora do crítico com o executor em sucesso no modo pendente, ou decide duas vezes |
| `50205` | `Infrastructure` | `CriticalPostProcessingFailed` | o pós-processamento crítico falhou e a transação foi desfeita; é também a causa do estorno automático |

43. Os códigos nascem como constantes em `BksErrorCodes`, com origem `Engine`, e entram na tabela de códigos
    do `ARCHITECTURE.md`. A guarda de número solto continua valendo.
    *(Correção de 2026-12-13, decisão do autor: a menção ao `VOCABULARIO.md` era engano. O dicionário lista
    só tipos públicos, e membro de tipo não entra nele.)*

### Forma interna

44. **As duas bases públicas derivam da base interna de etapa**, que abre o span `step.{Order}`, mede e
    marca o erro. Quem escreve a etapa não escreve instrumentação.
45. **A avaliação passa pelo núcleo de execução** com o modo `Evaluate`, que para depois da regra. O
    executor não ganha método novo.
46. **O estorno automático passa pelo mesmo caminho da compensação**, no gateway das actions, com o estado
    esperado como dado da chamada. Não há segundo caminho de cancelamento.
47. Cada rota tem sete saltos ou menos, e nenhum método passa de 30 linhas. A tabela de saltos do
    `ARCHITECTURE.md` é atualizada.

### API de exemplo

48. O pagamento da carteira, `WALLET.PAYMENT`, ganha uma validação da entrada, que recusa valor não
    positivo antes do banco, e um pós-processamento não crítico, que registra a notificação no log da
    aplicação.
49. A `spt_payment` ganha os dois ramos do `Cancel`: a pendente libera a reserva; a confirmada devolve o
    valor debitado.
50. Um código de demonstração do exemplo registra um pós-processamento crítico que falha quando a entrada
    pede, para mostrar o estorno automático de ponta a ponta.
51. Os endpoints ganham a avaliação. O `.http` mostra a avaliação recusada e aceita, a execução com o
    crítico que falha, a recuperação da transação desfeita como `Reversed` sem referência e o reenvio da
    chave com os dois erros. O README do exemplo explica o fluxo.

### O que já está implementado continua valendo

52. **A suíte atual continua verde.** Os 897 testes passam, exceto os que fixam o comportamento que esta
    FEAT muda, reescritos:
    - os testes da compensação depois do `Confirm`, que passam a esperar sucesso (regra 39);
    - os testes do esquema SQL da etapa 1 do `Cancel` e da `bks.spx_idempotency`, que passam a conferir o
      estado esperado e a conclusão explícita;
    - os testes das options, sem o `ExecutionTimeout`.
53. Nada muda na recuperação, no encerramento, na guarda da chave nem na conferência da original do
    estorno.

---

## Entidades e tipos

| Tipo | Onde | Forma |
|---|---|---|
| `BksValidationStep<TIn>` | `Bks.Engine.Sessions.Transactions` | `abstract class`; `ValidateAsync(TIn, ct)` abstrato, devolve `BksResult<bool>` |
| `BksPostProcessingStep<TEnvelope, TOut>` | `Bks.Engine.Sessions.Transactions` | `abstract class`; `ProcessAsync(envelope, outcome, decision, ct)` abstrato, devolve `BksResult<bool>` |
| `BksPendingDecision<TOut>` | `Bks.Engine.Sessions.Transactions` | `sealed class`, construtor `internal`; `ConfirmAsync(ct)` e `CancelAsync(cause, ct)`, devolvem `BksResult<TOut>` |
| `BksTransactionBuilder.Validation<T>()` | `Bks.Engine.Hosting` | método novo |
| `BksTransactionBuilder.PostProcessing<T>(bool critical)` | `Bks.Engine.Hosting` | método novo |
| `IBksSession.EvaluateAsync<TIn>(code, input, ct)` | `Bks.Engine.Sessions` | método novo; devolve `BksResult<bool>` |
| `BksExecutionMode.Evaluate` | `Bks.Engine.Sessions.Transactions` | valor novo |
| `BksErrorCodes`: os dois códigos da tabela de erros | `Bks.Engine.Sessions.Results` | constantes |
| `BksEngineOptions.ExecutionTimeout` | `Bks.Engine.Hosting` | removido |

Toda mudança de superfície pública entra na lista aprovada em `PublicApi/` e no `VOCABULARIO.md`.

---

## Operações e pipeline

```
ExecuteAsync / ExecutePendingAsync / ReverseAsync (código, entrada, chave)
  ├── registro, uso concorrente, autorização, catálogo, [ligação e original no estorno]
  ├── contexto, fábrica, contrato
  ├── [10] validação da entrada                 falha: coleção do consumidor, nada gravado
  ├── [20] guarda da chave                      reenvio: resposta gravada, sem [50]
  ├── [40] executor                             Validate → regra → Execute → [Confirm]
  └── [50] pós-processamento
        não crítico: segundo plano, escopo próprio; falha só no span
        crítico, executor em falha: coleção do executor + do pós
        crítico, completo, falha: Cancel com Confirmed → Reversed sem referência; pós + 50205
        crítico, pendente, falha: Cancel com Executed → Cancelled; pós + 50205
        crítico, pendente, sucesso: pode decidir a pendente uma vez pelo decision

ConfirmPendingAsync / CancelPendingAsync (BksTransactionKey, chave)
  ├── recuperação, cabeçalho, aceitação, ação do executor
  └── [50] pós-processamento                    crítico que falha depois do Confirm: estorno automático

EvaluateAsync (código, entrada)
  ├── registro, uso concorrente, autorização (Validate), catálogo
  ├── contexto, fábrica, contrato
  ├── [10] validação da entrada
  └── [40] só Validate da spt e regra           nada gravado, sem [20] e sem [50]
```

---

## Integrações

Nenhuma integração nova e nenhum pacote NuGet novo. O disparo do não crítico usa o
`IServiceScopeFactory`, que já está no contêiner. O SQL muda na etapa 1 e na etapa 2 do `Cancel` da
`bks.spx_log_transaction`, na `bks.spx_idempotency`, no template da `spt` e nas `spt` de exemplo, nos
próprios scripts: a pasta `migrations/` segue vazia no 1.0.0.

---

## Fora de escopo

- A fila ou o serviço em segundo plano do host para o não crítico: o motor dispara e não reenvia.
- A garantia de término do não crítico quando o processo para.
- Mais de uma validação ou mais de um pós-processamento por código.
- O estorno no modo pendente.
- Atributos e métricas das etapas novas: FEAT de telemetria.
- O artefato de arquitetura que o `CLAUDE.md` aponta e não existe: tarefa do fechamento.

---

## Critérios de aceite (verificáveis — viram goals do LOOP-4)

**Validação da entrada**

- **CA-01** Com a validação registrada, a entrada inválida recusa com a coleção do consumidor, sem gravar
  chave, log nem trilha e sem chamar a `spt`, no `ExecuteAsync`, no `ExecutePendingAsync` e no
  `ReverseAsync`. A entrada válida segue o pipeline.
- **CA-02** A exceção lançada na validação vira `50002`, e o span `step.10` é marcado em erro.
- **CA-03** A composição recusa na subida a validação registrada duas vezes e a de `TIn` diferente, que nem
  compila.

**Pós-processamento não crítico**

- **CA-04** A resposta sai sem esperar o não crítico: com um pós-processamento que espera um sinal, o
  `ExecuteAsync` devolve antes de o sinal ser dado.
- **CA-05** O não crítico roda num escopo próprio, que continua válido depois do descarte da sessão, e
  recebe o resultado do executor, sucesso ou falha.
- **CA-06** A falha e a exceção do não crítico marcam o span `step.50` e não mudam a resposta, a chave nem o
  log. O `decision` recusa com `40014`.

**Pós-processamento crítico**

- **CA-07** O crítico roda antes da resposta e recebe o resultado do executor. Com o executor em falha, a
  resposta é a coleção do executor seguida da do pós-processamento.
- **CA-08** No `ExecuteAsync`, o crítico que falha desfaz a transação confirmada: o log fica `C` com
  `reversed_at` e sem `reversal_transaction_id`, a recuperação devolve `Reversed` sem referência, e a
  resposta é o erro do pós-processamento seguido de `50205`, com o `TransactionSeqLogId`.
- **CA-09** O reenvio da chave dessa transação devolve os mesmos dois erros, na mesma ordem. A trilha tem o
  passo `Cancel` com `50205`, e o `info_cancel` guarda os dois erros.
- **CA-10** A `spt` recebe `p_expected_status` `Confirmed` e `p_target_status` `Reversed` no estorno
  automático, e o ramo `Confirmed` do template roda. Na `spt_payment`, o valor debitado volta ao saldo.
- **CA-11** O crítico que falha no `ConfirmPendingAsync` desfaz a confirmada como no CA-08. No
  `CancelPendingAsync`, a resposta é o resultado do cancelamento seguido do erro do pós-processamento, sem
  outra chamada à `spt`.
- **CA-12** No `ExecutePendingAsync`, o crítico que falha cancela a pendente: o log fica `P` com marca, e a
  recuperação devolve `Cancelled`. A resposta leva o erro do pós-processamento e `50205`.
- **CA-13** No `ReverseAsync`, o crítico que falha desfaz o estorno, e a original volta a `Confirmed` sem
  marca. Um novo estorno dela é aceito.
- **CA-14** Quando o próprio desfazer falha, a resposta ganha `50204` no fim, a trilha ganha o passo de
  compensação que falhou, e a recuperação devolve `CompensationFailed`.
- **CA-15** A etapa 1 do `Cancel` com `Confirmed` não marca a linha em `P`, e com `Executed` não marca a
  linha em `C`; outro valor lança `22023`; nos dois casos, o template recusa com `60701`. A `bks.spx_idempotency` segue recusando a
  gravação em chave concluída fora do pedido explícito.

**Decisão pelo pós-processamento**

- **CA-16** No `ExecutePendingAsync`, o crítico confirma a pendente pelo `decision`: a resposta é a saída do
  `Confirm`, a chave é concluída, e a recuperação devolve `Confirmed`. Cancelando, a resposta é a falha da
  causa, e a recuperação devolve `Cancelled`.
- **CA-17** O `decision` recusa com `40014`, sem chamar a `spt`, no modo completo, com o executor em falha
  e numa segunda chamada.
- **CA-18** O crítico que confirma pelo `decision` e depois falha leva ao estorno automático.

**Avaliação**

- **CA-19** `EvaluateAsync` com entrada válida devolve sucesso. A `spt` recebe só `Validate`, sem o bit de
  registro, e nada é gravado no log, na chave nem na trilha.
- **CA-20** A entrada recusada pelo contrato, pela validação, pelo `Validate` da `spt` ou pela regra devolve
  os mesmos códigos que o `ExecuteAsync` devolveria. Com `rule_in_spt`, o `ApplyRuleAsync` não é chamado.
- **CA-21** Depois da avaliação, a mesma chave executa pelo `ExecuteAsync` como se fosse a primeira vez, e o
  pós-processamento não rodou na avaliação.
- **CA-22** A autorização da avaliação recebe a máscara de `Validate`. A avaliação de um código de estorno
  recusa com `40013`.

**A falha depois da confirmação**

- **CA-23** O executor que devolve falha, lança exceção ou é cancelado no `ConfirmAsync`, depois de a `spt`
  confirmar, tem resposta de sucesso com a saída da `spt`. O `Cancel` não é chamado, e o span da ação é
  marcado em erro.
- **CA-24** O executor que falha ou lança no `CancelAsync` depois de a `spt` cancelar devolve a falha que
  motivou a compensação.

**Options, forma, exemplo e regressão**

- **CA-25** `BksEngineOptions` não tem `ExecutionTimeout`, a composição não o valida, e o README não o cita.
- **CA-26** A lista aprovada da superfície pública tem os tipos, os métodos e as constantes novos, não tem o
  `ExecutionTimeout` e não tem nada além disso.
- **CA-27** As rotas têm sete saltos ou menos, conferidos pelo teste de saltos, e nenhum método novo passa
  de 30 linhas.
- **CA-28** A instalação limpa roda com a `bks.spx_log_transaction`, a `bks.spx_idempotency`, o template e
  as `spt` de exemplo novos.
- **CA-29** A API de exemplo sobe, e o `.http` da avaliação, do pós-processamento crítico que falha e do
  reenvio roda de ponta a ponta contra o banco do exemplo.
- **CA-30** `dotnet build` com `0 Aviso(s) · 0 Erro(s)`; `dotnet test` verde, com os 897 testes anteriores
  passando, menos os reescritos pela regra 52.
- **CA-31** `README.md` e `ARCHITECTURE.md` do motor, o README do SQL e o README do exemplo descrevem as duas
  etapas, a criticidade e quem a revisa, o estorno automático com os dois ramos do `Cancel`, a avaliação, a
  falha depois da confirmação e os códigos novos.
