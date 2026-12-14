# Revisão independente do motor antes do 1.0.0

**Data:** 2026-12-14. **Etapa:** T-16 do plano de fechamento.
**Revisores:** dois, em invocações separadas e só de leitura. Um cobriu segurança e conformidade (achados
`S-`), o outro legibilidade e correção (achados `Q-`). Nenhum corrigiu código.
**Base:** o `HEAD` `3406b0b` mais a correção do código `unregistered` na métrica, ainda sem commit.

O revisor de segurança achou 1 bloqueante, 3 importantes, 2 sugestões e 1 item que já está no backlog. O
revisor de correção achou 2 bloqueantes, 7 importantes e 14 sugestões. O `S-02` e o `Q-01` são o mesmo
defeito, e o `S-01` e o `Q-09` também. Consolidado: **2 bloqueantes, 9 importantes, 16 sugestões e 1 já no
backlog**.

**Conferido no código pela sessão principal:** `R-01`, `R-02`, `R-03`, `R-05`, `R-06` e `R-09`. Os outros
achados estão como os revisores os descreveram.

## Bloqueantes

| Id | Origem | Onde | Defeito | Correção proposta |
|---|---|---|---|---|
| R-01 | S-02, Q-01 | `CompleteExecution.cs:58` e `:188-194`; `BksTransactionalExecutor.cs:71` | Uma exceção antes de a `spt` do `Execute` ser enviada passa direto pelo `FailAsync`. Vale para `ApplyRuleAsync`, `ValidateAsync` e `ExecutorOf`. O `catch` do núcleo responde `50002`, e a chave fica em 1. Com `timeout_seconds = 0`, ela nunca vira `ExecutionUnknown`, e o `CloseUnknownAsync` recusa: a chave trava para sempre. O `ARCHITECTURE.md:694-696` promete a chave em 3. | No `RunExecutorAsync`, capturar a exceção que não é cancelamento do token, com o `Execute` não enviado, e concluir a chave em 3 com `50002` |
| R-02 | Q-02 | `BksTransactionalExecutor.cs:66-75`; `ActionGateway.cs:94` | Uma `OperationCanceledException` que não vem do token da chamada não cai em nenhum dos dois `catch` da base. É o caso do tempo limite de um `HttpClient`. A exceção escapa sem compensar: a linha fica `P` e a chave fica em 1. No `Cancel` da compensação, ela derruba o desfazer. O `PostProcessing.cs:110` já trata esse caso. | Usar o filtro do pós nos dois `catch` e no gateway: `exception is not OperationCanceledException \|\| !ct.IsCancellationRequested` |

## Importantes

| Id | Origem | Onde | Defeito | Correção proposta |
|---|---|---|---|---|
| R-03 | S-01, Q-09 | `BksSessionFactory.cs:20` e `:23`; `EngineMetrics.cs:41` | O `bks.session.open.duration` mede o `header.Channel` cru, antes do resolvedor de identidade. Um canal arbitrário por requisição faz a métrica crescer sem limite, mesmo na abertura recusada. As operações usam o canal resolvido. | Medir a abertura com o canal da identidade resolvida, vazio na recusa anterior a ela; escrever no README que o canal é conjunto fechado do host |
| R-04 | S-03 | `BksRequestHeader.cs:6` e `:38` | O `record struct` público guarda `Credential` como `string`, e o `ToString` gerado imprime o valor. Trocar o tipo depois de publicar sobe a major. | `BksSecret?` ou `PrintMembers` com máscara, antes do 1.0.0 |
| R-05 | Q-05 | `DecisionExecution.cs:106` | A decisão monta o `ActionGateway` sem `keys`. Quando o estorno automático falha no `ConfirmPendingAsync`, o passo `Cancel` com `50204` não vai para a trilha. A recuperação então devolve `Confirmed` e permite `Reverse`. | Passar `core.Ports.Keys` ao gateway da decisão |
| R-06 | Q-06 | `BksTransactionalExecutor.cs:108`; `SptReply.cs:33-35` | O `Confirm` vazio herda a saída do `Execute` só se `Value` é nulo. Com `TOut` de tipo valor, `default` não é nulo: um `Execute` que devolve `42` responde `0`. | Decidir a herança por um indicador de payload vazio no `CallReply` |
| R-07 | S-04 | `app/sql/README.md:96-107`; procedures `200` e `210` | Os scripts não têm `GRANT`, `REVOKE` nem `SECURITY DEFINER`. O papel de runtime precisa de escrita direta em `bks.idempotency` e `bks.business_log`, e a posse das tabelas que o README descreve não se impõe. | Script de papéis: as `spx` e `fcn` como `SECURITY DEFINER` com `search_path` fixo, e o runtime com `EXECUTE` e `SELECT` |
| R-08 | Q-03 | `CompleteExecution.cs:58`; `DecisionExecution.cs:33`; `RecoveryExecution.cs:46` | O cancelamento interno de uma porta, como um autorizador por HTTP que estoura o tempo, escapa da operação pública como exceção, em vez de `50002`. | Relançar só quando `ct.IsCancellationRequested`, nos três núcleos |
| R-09 | Q-04 | `CompleteExecution.cs:191-199`; `IdempotencyStep.cs:59-60` | O `FailAsync` não tem o invólucro das outras escritas da chave. Uma falha dele troca o erro de negócio por `50002`. A escrita da chave depois do commit usa o token da chamada, e o cancelamento logo depois de um `Execute` pendente deixa a chave em 1. | Mesmo invólucro do `AwaitDecisionAsync`, e token vivo nas escritas depois do commit |
| R-10 | Q-07 | `DecisionExecution.cs:201-206` contra `:100` | No `Cancel` de uma pendente sem saída, a primeira resposta é sucesso nulo e o reenvio responde `60999`. Isso quebra o resultado único que o README promete. | Uma regra só para as duas respostas |
| R-11 | Q-08 | `ARCHITECTURE.md:773` e `:795`; `ExecutionPathTests.cs:25` e `:158` | A seção diz "oito saltos" e "no máximo seis métodos", e o teto do projeto é sete. O teste não mede o trecho do runner ao driver e descarta a última linha da tabela. | Uma unidade só de contagem, e o trecho não medido declarado. Resíduo do item `C10` do backlog |

## Sugestões

| Id | Origem | Onde | O quê |
|---|---|---|---|
| R-12 | S-05 | `FailureResults.cs:24`, no exemplo | A API devolve ao cliente os erros técnicos, com o nome da `spt` e o `SQLSTATE`, contra o `ARCHITECTURE.md:434` |
| R-13 | S-06 | `InMemoryIdempotencyCache.cs:21`, no exemplo | Cache sem limite nem expiração |
| R-14 | Q-10 | `ARCHITECTURE.md:882-892` | A tabela da recuperação omite o `TracedLogReader.ReadAsync` |
| R-15 | Q-11 | `ARCHITECTURE.md:373-390` | "Três portas" omite o `ITransactionLogReader`; faltam métodos do `IIdempotencyStore` |
| R-16 | Q-12 | `IdempotencyStep.cs:43` e `:69` | As escritas da chave depois do `Execute` abrem `bks.idempotency.check`, que a lista põe dentro do `step.20` |
| R-17 | Q-13 | os três núcleos | O mesmo esqueleto repetido três vezes; o `registry.Find` roda duas vezes por chamada |
| R-18 | Q-14 | `BksSession.cs:84-88` e `:109` | Dois `TracedLogReader` por decisão e por recuperação |
| R-19 | Q-15 | os três núcleos | A variável `activity` é um `OperationTelemetry`, e a leitura fica `activity.Activity` |
| R-20 | Q-16 | `TransactionErrors.cs:55` | A mensagem do `50205` diz "foi desfeita" também quando o desfazer falhou |
| R-21 | Q-17 | `ARCHITECTURE.md:1048-1049` | A causa passada ao `Cancel` é o `50205`, não o `50203` |
| R-22 | Q-18 | `ActionGateway.cs:179-183` | `ExecutedTransactionId` faz dois papéis; com o número sequencial único (NSU) igual a 0, a chave fica em 1. Plausível, não confirmado em teste |
| R-23 | Q-19 | `ActionGateway.cs:144-148` | Se o runner lança exceção, o span `CALL` fecha sem erro e a duração não é medida |
| R-24 | Q-20 | `IdempotencyStep.cs:15-18` e `:123-129` | Duas numerações em inteiros soltos; desfecho desconhecido cai em `40010` |
| R-25 | Q-21 | `DecisionExecution.cs:197` | Um `info_*` malformado vira `50002`, não `50106` |
| R-26 | Q-22 | `RecoveryExecution.cs:302` | `DateTimeOffset.UtcNow` direto, sem relógio injetado |
| R-27 | Q-23 | `UncertainOutcomeTests.cs:51-54` | O teste descarta o resultado e não prova o sucesso |

## Já no backlog

| Id | Origem | O quê | Backlog |
|---|---|---|---|
| — | S-07 | A identidade do exemplo vem de cabeçalhos sem autenticação | `A12` |

## Resultado da T-17

Aprovados pelo autor em 2026-12-14: os 2 bloqueantes, os 9 importantes e as sugestões de documentação
`R-14`, `R-15`, `R-20` e `R-21`. As outras sugestões ficam registradas aqui, sem correção. Do backlog de
manutenibilidade, o autor aprovou o `A13`; o `C15`, as 198 renomeações de teste, fica como dívida.

Build sem aviso. Suíte com o Docker no ar: `total: 1086 · falhou: 0 · ignorados: 0`. Guarda de escrita: 0
achados no `ARCHITECTURE.md`, no `README.md` do motor e no do SQL.

| Id | Desfecho | O que mudou | Teste |
|---|---|---|---|
| R-01 | corrigido | a exceção antes do commit do `Execute` vira `50002` no `RunExecutorAsync` e conclui a chave em 3; a exceção do runner no `Execute` deixa a chave em 1, pelo `ExecuteUnanswered` do gateway | `ConsumerException_InTheRule_FailsTheKeyWith50002`, `ExecuteThatThrowsInTheRunner_LeavesTheKeyOpen` |
| R-02 | corrigido | um filtro só, `CallCancellation.IsFailure`, na base do executor, no gateway, no pós e nos núcleos: só o cancelamento do token da chamada sobe | `ConsumerTimeout_BeforeTheExecute_Returns50002`, `CallCancellation_BeforeTheExecute_Propagates` |
| R-03 | corrigido | a métrica da abertura leva o canal da identidade resolvida, e vazio antes dela | `Duration_MeasuresTheResolvedChannel_AndAnEmptyOneBeforeTheIdentity` |
| R-04 | corrigido | `PrintMembers` privado no `BksRequestHeader`: a credencial sai `***`, os cabeçalhos pela contagem; a superfície pública não mudou | `RequestHeaderTests` |
| R-05 | corrigido | o gateway da decisão recebe a porta da chave | `FailedUndo_OnTheLaterConfirm_GoesToTheTrail_AndRecoveryReadsCompensationFailed` |
| R-06 | corrigido | a chamada guarda se a `spt` respondeu sem payload; a herança da saída usa esse indicador, no `Confirm` e na decisão | `EmptyConfirm_OfAValueOutput_KeepsTheExecuteOutput` |
| R-07 | corrigido | `bks.spx_grant_runtime(p_role)`: rotinas `SECURITY DEFINER` com `search_path` fixo, runtime só com leitura e execução | `RuntimeRoleTests`, com papel real no PostgreSQL |
| R-08 | corrigido | o mesmo filtro do `R-02` nos três núcleos | `AuthorizerTimeout_Returns50002` |
| R-09 | corrigido | `FailAsync` com o invólucro das outras escritas da chave; a chave em 4 escrita sem o token da chamada | `FailingKeyWrite_KeepsTheBusinessError`, `KeyAwaitingDecision_IsWrittenWithoutTheCallToken` |
| R-10 | corrigido | decisão do autor em 2026-12-14: cancelar a pendente é sucesso também no reenvio. O reenvio sem saída olha o motivo gravado no log: o cancelamento por decisão responde sucesso nulo, e a linha cancelada pela compensação segue com `60999`. A regra 16 da especificação da decisão foi emendada | `ReplayOfTheCancelDecision_WithoutAnyOutput_IsTheSameSuccess`, vermelho conferido contra a regra antiga |
| R-11 | corrigido | a seção do caminho diz a unidade da contagem e que o trecho do runner ao driver não é medido | documentação |
| R-14, R-15, R-21 | corrigidos | a linha do `TracedLogReader`, as quatro portas e a causa do desfazer | documentação |
| R-20 | corrigido | a mensagem do `50205` passou a "o pós-processamento crítico falhou" | `AutomaticReversalTests` |
| `A13` do backlog | corrigido | o corpo da recusa da API de exemplo passou a `FailureBody` e `FailureItem`, `sealed record`, com o mesmo JSON | `SampleApiRefusalTests` |

**Desvios:**
- O `R-02` e o `R-08` mudam a regra 65 da especificação de feature (FEAT) da transação, que mandava propagar
  toda `OperationCanceledException`. Agora só propaga a do token da chamada, como a 4d já fazia no
  pós-processamento. O teste que fixava a regra antiga foi reescrito em dois.
- A guarda do `R-01` ficou dentro do `RunExecutorAsync`, e a conclusão da chave saiu para o `SettleKeyAsync`.
  Um método novo no caminho estourava o teto de seis métodos entre a sessão e o runner.
- O vermelho dos testes novos não foi demonstrado contra o código antigo. O `stash` do código-fonte não
  compila com o projeto de teste, que já usa a constante do `unregistered`.
