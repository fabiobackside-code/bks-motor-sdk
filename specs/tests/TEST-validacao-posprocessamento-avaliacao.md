# Test Spec — Validar, pós-processar e avaliar

- **Feature:** marco `F3`, fechamento — a validação da entrada, o pós-processamento crítico e não crítico
  com o estorno automático, a avaliação e a falha depois da confirmação, parte 4d da especificação de
  feature (FEAT) de transação do release 1.0.0
- **Arquivo de feature:** `specs/features/FEAT-validacao-posprocessamento-avaliacao.md` (aprovada em 2026-12-10)
- **Projeto:** bks-motor-sdk
- **Status:** Concluído em 2026-12-11: os cenários 1 a 28 e 30 verdes na suíte, o 29 rodado contra o banco do exemplo na TASK-159 e o 31 pela inspeção da TASK-158. Aprovado em 2026-12-10
- **Criado:** 2026-12-10

---

## 1. Objetivo

Provar que a validação da entrada recusa antes de gravar qualquer coisa e que a avaliação responde o que a
execução responderia até a regra, sem gravar. Provar que o pós-processamento não crítico não segura a
resposta nem muda o resultado. Provar que o crítico que falha desfaz a transação confirmada pelo
cancelamento com o estado esperado `Confirmed`, que a chave passa a devolver a mesma falha que o cliente
recebeu e que a origem da falha fica registrada. Provar que a falha depois da confirmação não muda o
resultado. Os cenários cobrem os critérios de aceite `CA-01` a `CA-31` da FEAT.

**Convenção dos cenários.** Vale a convenção do `TEST-recuperacao-estorno.md`, § 1: a base roda em
contêiner, o tenant é `acme`, e a sessão tem canal `wallet`, usuário `u-1` e dispositivo `d-1`. "A nota",
"a pendente", "confirmar", "cancelar", "estornar `id`", "recuperar `id`" e "o retrato do banco" seguem
como lá. Acrescenta:

- "A validação de teste" é uma `BksValidationStep<TIn>` da nota, que recusa o texto `"invalido"` com um
  erro `Business` `62901`, lança com o texto `"lanca"` e aceita o resto.
- "O pós de teste" é uma `BksPostProcessingStep<TEnvelope, TOut>` da nota, programável: registra o
  `outcome` e o escopo que recebeu, devolve sucesso, devolve um erro `Business` `62902`, lança, espera um
  sinal, ou chama o `decision`.
- "A nota com pós crítico" e "a nota com pós não crítico" são a nota registrada com o pós de teste e
  `critical: true` ou `critical: false`.
- "O executor que falha depois do `Execute`" é o executor de teste que devolve falha `62903` no corpo do
  `ExecuteAsync`, depois de a `spt` executar, como na suíte atual.
- Os códigos de teste ficam na faixa `629xx`, como na suíte atual.

---

## 2. Cenários Principais

### Cenário 1 — A validação recusa antes do banco — integração

```gherkin
Given a nota com a validação de teste, em cada rota da tabela
When  a rota é chamada com o texto "invalido" e a chave "v-01"
Then  o resultado é falha com o único erro 62901, com origem Application
And   a spt não foi chamada, e o retrato do banco é igual ao de antes
When  a rota é chamada com o texto "ok" e a chave "v-02"
Then  o resultado é sucesso
```

| Rota |
|---|
| `ExecuteAsync` |
| `ExecutePendingAsync` |
| `ReverseAsync`, com a validação no código de estorno e uma original confirmada |

**Critério de aceite coberto:** `CA-01`.

### Cenário 2 — A validação que lança — integração

```gherkin
Given a nota com a validação de teste
When  ExecuteAsync com o texto "lanca"
Then  o resultado é falha com o erro 50002
And   o span step.10 está marcado em erro, e a spt não foi chamada
```

**Critério de aceite coberto:** `CA-02`.

### Cenário 3 — A composição da validação — unidade

```gherkin
Given um código registrado com .Validation<T>() duas vezes
When  o host sobe
Then  a subida lança BksCompositionException nomeando o código
And   a validação de outro TIn não compila, conferido pelo teste de superfície do builder
```

**Critério de aceite coberto:** `CA-03`.

### Cenário 4 — O não crítico não segura a resposta — integração

```gherkin
Given a nota com pós não crítico, programado para esperar um sinal
When  ExecuteAsync com a chave "n-04"
Then  o resultado volta com sucesso antes de o sinal ser dado
When  o sinal é dado
Then  o pós de teste termina, e o resultado já devolvido não mudou
```

**Critério de aceite coberto:** `CA-04`.

### Cenário 5 — O não crítico tem escopo próprio — integração

```gherkin
Given a nota com pós não crítico, programado para esperar um sinal e registrar o escopo
When  ExecuteAsync com a chave "n-05", e a sessão é descartada antes do sinal
And   o sinal é dado
Then  o pós de teste resolve um serviço Scoped do próprio escopo sem ObjectDisposedException
And   o escopo dele é diferente do escopo da sessão
And   com o executor que falha depois do Execute, o outcome recebido é a falha 62903
```

**Critério de aceite coberto:** `CA-05`.

### Cenário 6 — A falha do não crítico fica no span — integração

```gherkin
Given a nota com pós não crítico, em cada programação da tabela
When  ExecuteAsync com uma chave nova
Then  o resultado é sucesso
And   o span step.50 está marcado em erro
And   a chave e o log são os de uma execução confirmada, sem marca
```

| Programação do pós | `decision` |
|---|---|
| devolve `62902` | — |
| lança | — |
| chama `decision.ConfirmAsync` | recusa com `40014`, sem chamar a `spt` |

**Critério de aceite coberto:** `CA-06`.

### Cenário 7 — O crítico roda antes, e a falha do executor não é desfeita — integração

```gherkin
Given a nota com pós crítico, programado para devolver sucesso
When  ExecuteAsync com a chave "c-07a"
Then  o pós de teste terminou antes de o resultado voltar e recebeu o outcome de sucesso, com o NSU
Given a nota com pós crítico, programado para devolver 62902, e o executor que falha depois do Execute
When  ExecuteAsync com a chave "c-07b"
Then  o resultado é falha com os erros 62903 e 62902, nessa ordem
And   houve um só Cancel, o da compensação do executor, e não há 50205
```

**Critério de aceite coberto:** `CA-07`.

### Cenário 8 — O crítico que falha desfaz a confirmada — integração

```gherkin
Given a nota com pós crítico, programado para devolver 62902
When  ExecuteAsync com a chave "c-08"
Then  o resultado é falha com os erros 62902 e 50205, nessa ordem, e TransactionSeqLogId id
And   o 50205 é Infrastructure, com origem Engine e a mensagem "o pós-processamento crítico falhou e a transação foi desfeita"
And   a linha do log de id está em C, com reversed_at preenchido e reversal_transaction_id nulo
When  recuperar id
Then  o BksStatus é Reversed, com ReversalTransactionId nulo e sem actions permitidas
```

Repetir com o pós programado para lançar: os erros são `50002` e `50205`.

**Critério de aceite coberto:** `CA-08`.

### Cenário 9 — O reenvio devolve a mesma falha — integração

```gherkin
Given a transação desfeita do cenário 8, com a chave "c-08"
When  ExecuteAsync com a chave "c-08" de novo
Then  o resultado é falha com os erros 62902 e 50205, nessa ordem, e TransactionSeqLogId id
And   a spt não foi chamada, e o pós de teste não rodou
And   a trilha da chave "c-08" termina com o passo Cancel, o estado de erro e o código 50205
And   o info_cancel da linha de id guarda os dois erros
```

**Critério de aceite coberto:** `CA-09`.

### Cenário 10 — O ramo Confirmed do template — integração

```gherkin
Given a nota com pós crítico, programado para devolver 62902, e a spt de teste que registra os parâmetros
When  ExecuteAsync com a chave "c-10"
Then  o Cancel chegou à spt com p_expected_status Confirmed e p_target_status Reversed
And   o ramo Confirmed do bloco Cancel rodou, e o ramo Executed não
Given o pagamento da carteira com pós crítico que falha, e um saldo de 100
When  pagar 30
Then  o saldo volta a 100, e não há reserva aberta
```

**Critério de aceite coberto:** `CA-10`.

### Cenário 11 — O crítico nas decisões — integração

```gherkin
Given a pendente "d-11a", e a nota com pós crítico programado para devolver 62902
When  confirmar id pela mesma sessão
Then  o resultado é falha com os erros 62902 e 50205, a linha está em C com marca, e recuperar devolve Reversed
Given a pendente "d-11b", e a nota com pós crítico programado para devolver 62902
When  cancelar id pela mesma sessão
Then  o resultado é a falha 60705 seguida de 62902, sem 50205
And   a spt foi chamada só pelo Cancel da decisão, e recuperar devolve Cancelled
```

**Critério de aceite coberto:** `CA-11`.

### Cenário 12 — O crítico que falha no pendente cancela — integração

```gherkin
Given a nota com pós crítico, programado para devolver 62902
When  ExecutePendingAsync com a chave "p-12"
Then  o resultado é falha com os erros 62902 e 50205
And   o Cancel chegou à spt com p_expected_status Executed
And   a linha do log está em P com marca, e recuperar devolve Cancelled
```

**Critério de aceite coberto:** `CA-12`.

### Cenário 13 — O crítico que falha no estorno desfaz o estorno — integração

```gherkin
Given uma nota confirmada id, e o estorno da nota com pós crítico programado para devolver 62902
When  estornar id com a chave "e-13a"
Then  o resultado é falha com os erros 62902 e 50205
And   a linha do estorno está em C com marca, e a original id está em C sem marca
When  recuperar id
Then  o BksStatus é Confirmed, com Reverse
When  estornar id com a chave "e-13b", com o pós programado para devolver sucesso
Then  o resultado é sucesso, e a original fica Reversed com o NSU do novo estorno
```

**Critério de aceite coberto:** `CA-13`.

### Cenário 14 — O desfazer que falha — integração

```gherkin
Given a nota cuja spt recusa o Cancel, com pós crítico programado para devolver 62902
When  ExecuteAsync com a chave "c-14"
Then  o resultado é falha com os erros 62902, 50205 e 50204, nessa ordem
And   a trilha ganhou o passo Cancel com 50204, e recuperar devolve CompensationFailed
```

**Critério de aceite coberto:** `CA-14`.

### Cenário 15 — As guardas do SQL — integração

```gherkin
Given uma linha do log no estado da tabela
When  a etapa 1 do Cancel da bks.spx_log_transaction é chamada com o estado esperado da tabela
Then  p_rows e a linha são os da tabela
```

| Linha | Estado esperado | `p_rows` | Linha depois |
|---|---|---|---|
| `P` sem marca | `Executed` | 1 | `P` com marca |
| `P` sem marca | nulo | 1 | `P` com marca |
| `P` sem marca | `Confirmed` | 0 | sem mudança |
| `C` sem marca | `Confirmed` | 1 | `C` com marca |
| `C` sem marca | `Executed` | 0 | sem mudança |
| `C` com marca | `Confirmed` | 0 | sem mudança |
| qualquer | `Reversed` | lança `22023` | sem mudança |

```gherkin
And   a spt do template com p_rows 0 recusa com 60701
And   a bks.spx_idempotency lança 22023 ao gravar numa chave concluída sem o pedido explícito
And   com o pedido explícito, só a chave concluída com sucesso passa a erro; a concluída com erro lança 22023
```

**Critério de aceite coberto:** `CA-15`.

### Cenário 16 — O crítico decide a pendente — integração

```gherkin
Given a nota com pós crítico, programado para chamar decision.ConfirmAsync
When  ExecutePendingAsync com a chave "p-16a"
Then  o resultado é sucesso com a saída do Confirm, a chave está concluída, e recuperar devolve Confirmed
Given a nota com pós crítico, programado para chamar decision.CancelAsync com o erro 62904
When  ExecutePendingAsync com a chave "p-16b"
Then  o resultado é falha com o erro 62904, e recuperar devolve Cancelled
```

**Critério de aceite coberto:** `CA-16`.

### Cenário 17 — A decisão fora do lugar — integração

```gherkin
Given a nota com pós crítico, programado para chamar o decision no caso da tabela
When  a rota da tabela é chamada
Then  o decision recusa com 40014, e a spt não recebe Confirm nem Cancel por ele
```

| Caso | Rota |
|---|---|
| modo completo | `ExecuteAsync` |
| executor em falha | `ExecutePendingAsync`, com o executor que falha depois do `Execute` |
| segunda chamada, depois de um `ConfirmAsync` | `ExecutePendingAsync` |

**Critério de aceite coberto:** `CA-17`.

### Cenário 18 — Decidir e depois falhar — integração

```gherkin
Given a nota com pós crítico, programado para chamar decision.ConfirmAsync e depois devolver 62902
When  ExecutePendingAsync com a chave "p-18"
Then  o resultado é falha com os erros 62902 e 50205
And   o Cancel chegou à spt com p_expected_status Confirmed, e recuperar devolve Reversed sem referência
```

**Critério de aceite coberto:** `CA-18`.

### Cenário 19 — A avaliação não grava — integração

```gherkin
Given a nota com a validação de teste e o pós de teste
When  EvaluateAsync com o texto "ok"
Then  o resultado é sucesso com o valor true
And   a spt recebeu só a máscara 1, sem o bit 16
And   o retrato do banco é igual ao de antes, e o pós de teste não rodou
```

**Critério de aceite coberto:** `CA-19`.

### Cenário 20 — A avaliação recusa como a execução — integração

```gherkin
Given uma entrada recusada no ponto da tabela
When  EvaluateAsync e ExecuteAsync são chamados com ela, cada um com chave nova
Then  os dois devolvem os mesmos códigos, na mesma ordem
```

| Ponto da recusa |
|---|
| contrato: a entrada viola o `input_schema` |
| validação da entrada: texto `"invalido"` |
| `Validate` da `spt`: texto vazio, `60100` |
| regra do `ApplyRuleAsync`: o executor de teste recusa com `62905` |
| regra na `spt`: o código com `rule_in_spt`, cujo `Validate` recusa; o `ApplyRuleAsync` não é chamado |

**Critério de aceite coberto:** `CA-20`.

### Cenário 21 — A chave sobrevive à avaliação — integração

```gherkin
Given a nota com pós não crítico
When  EvaluateAsync com o texto "ok"
And   ExecuteAsync com o texto "ok" e a chave "a-21"
Then  a execução é a primeira da chave "a-21": a spt recebe Execute e Confirm, e a trilha começa nela
And   o pós de teste rodou uma vez, na execução
```

**Critério de aceite coberto:** `CA-21`.

### Cenário 22 — A autorização e o estorno na avaliação — unidade e integração

```gherkin
Given um autorizador de teste que registra a máscara
When  EvaluateAsync da nota
Then  a máscara pedida é 1
When  EvaluateAsync do estorno da nota
Then  o resultado é falha com 40013, e a spt não foi chamada
```

**Critério de aceite coberto:** `CA-22`.

### Cenário 23 — A falha depois da confirmação — integração

```gherkin
Given o executor de teste cujo ConfirmAsync chama a spt e então faz o caso da tabela
When  ExecuteAsync com uma chave nova
Then  o resultado é sucesso com a saída da spt e o NSU
And   a spt não recebeu Cancel, a chave está concluída com sucesso, e o span da ação está marcado em erro
```

| Caso depois da `spt` |
|---|
| devolve falha `62906` |
| lança exceção |
| o token é cancelado e a ação lança `OperationCanceledException` |

**Critério de aceite coberto:** `CA-23`.

### Cenário 24 — A falha depois do cancelamento — integração

```gherkin
Given o executor que falha depois do Execute, cujo CancelAsync chama a spt e então devolve falha 62907 ou lança
When  ExecuteAsync com uma chave nova
Then  o resultado é a falha 62903, sem 62907 nem 50204
And   a linha do log está em P com marca, e a chave guarda 62903
```

**Critério de aceite coberto:** `CA-24`.

### Cenário 25 — A option removida — unidade

```gherkin
Given o tipo BksEngineOptions
Then  ele não tem a propriedade ExecutionTimeout
And   a validação da composição não cita ExecutionTimeout
And   o README do motor não cita ExecutionTimeout
```

**Critério de aceite coberto:** `CA-25`.

### Cenário 26 — A superfície pública — unidade

```gherkin
Given a lista aprovada em PublicApi/
When  o teste de superfície roda
Then  aparecem BksValidationStep, BksPostProcessingStep, BksPendingDecision, Validation<T>(), PostProcessing<T>(bool),
      EvaluateAsync, BksExecutionMode.Evaluate, PendingDecisionNotAllowed e CriticalPostProcessingFailed
And   ExecutionTimeout não aparece, e nada além disso mudou
```

**Critério de aceite coberto:** `CA-26`.

### Cenário 27 — Saltos e tamanho — unidade

```gherkin
Given o teste de saltos e o teste de tamanho de método
Then  cada rota tem sete saltos ou menos, incluindo EvaluateAsync
And   nenhum método novo passa de 30 linhas
```

**Critério de aceite coberto:** `CA-27`.

### Cenário 28 — Instalação limpa — integração

```gherkin
Given um banco vazio
When  os scripts do motor, o template e as spt de exemplo são instalados
Then  a instalação termina sem erro, e a verificação do esquema passa
```

**Critério de aceite coberto:** `CA-28`.

### Cenário 29 — A API de exemplo de ponta a ponta — inspeção

```gherkin
Given a API de exemplo no ar, contra o banco do exemplo
When  o .http da 4d roda
Then  a avaliação recusada e a aceita, o pagamento com valor não positivo recusado pela validação,
      a execução com o crítico que falha, a recuperação da desfeita como Reversed sem referência
      e o reenvio da chave com os dois erros respondem como o README do exemplo descreve
```

**Critério de aceite coberto:** `CA-29`.

### Cenário 30 — Build e suíte — verificação

```gherkin
When  dotnet build sem cache
Then  0 Aviso(s) · 0 Erro(s)
When  dotnet test
Then  falhou: 0, com os 897 testes anteriores passando, menos os reescritos pela regra 52 da FEAT
```

**Critério de aceite coberto:** `CA-30`.

### Cenário 31 — Documentação — inspeção

```gherkin
Given o README.md e o ARCHITECTURE.md do motor, o README do SQL e o README do exemplo
Then  eles descrevem as duas etapas, a criticidade e quem a revisa, o estorno automático com os dois ramos
      do Cancel, a avaliação, a falha depois da confirmação, a falta de garantia de término do não crítico
      e os códigos 40014 e 50205
And   a guarda de escrita e o orçamento de comentário passam com 0 achado
```

**Critério de aceite coberto:** `CA-31`.

---

## 3. Casos de Borda

| # | Caso | Esperado |
|---|---|---|
| `B1` | pós crítico registrado, executor devolve sucesso, pós devolve sucesso no `ExecutePendingAsync` sem decidir | sucesso; a pendente segue aguardando decisão |
| `B2` | reenvio da chave de uma execução confirmada com pós crítico de sucesso | resposta gravada; o pós não roda |
| `B3` | recusa da guarda da chave por execução em andamento, `40010` | o pós não roda |
| `B4` | o token é cancelado durante o pós crítico, depois da confirmação | estorno automático com token vivo, e a `OperationCanceledException` sobe, como na compensação atual |
| `B5` | código sem log, com pós crítico que falha | não há o que marcar: a `spt` recebe o `Cancel` sem o bit de registro, e a resposta leva o erro do pós e `50205` |
| `B6` | o pós crítico devolve sucesso depois de chamar `decision.CancelAsync` | a resposta é a falha da causa do cancelamento |
| `B7` | avaliação com a sessão em uso concorrente | `40009`, como nas outras rotas |

---

## 4. Cenários Fora de Escopo

- A fila do host para o não crítico e o reenvio do disparo.
- O término do não crítico quando o processo para.
- Mais de uma validação ou de um pós-processamento por código.
- O estorno no modo pendente.
- Atributos e métricas das etapas novas: FEAT de telemetria.

---

## 5. Pré-condições de Ambiente

As do `TEST-recuperacao-estorno.md`, § 5. Acrescenta, no kit de teste:

- a validação de teste e o pós de teste programável, com sinal de espera;
- a `spt` de teste que registra `p_expected_status` e `p_target_status` e qual ramo do `Cancel` rodou;
- um executor de teste com falha e exceção programáveis depois da `spt` no `ConfirmAsync` e no `CancelAsync`;
- um serviço `Scoped` de teste para conferir o escopo do não crítico;
- o banco do exemplo com o pagamento de dois ramos e o código de demonstração do crítico que falha.

Nenhum pacote novo.

---

## 6. Rastreabilidade

| Critério | Cenários |
|---|---|
| `CA-01` | 1 |
| `CA-02` | 2 |
| `CA-03` | 3 |
| `CA-04` | 4 |
| `CA-05` | 5 |
| `CA-06` | 6 |
| `CA-07` | 7 e a borda `B3` |
| `CA-08` | 8 e a borda `B5` |
| `CA-09` | 9 e a borda `B2` |
| `CA-10` | 10 |
| `CA-11` | 11 |
| `CA-12` | 12 |
| `CA-13` | 13 |
| `CA-14` | 14 |
| `CA-15` | 15 |
| `CA-16` | 16 e as bordas `B1` e `B6` |
| `CA-17` | 17 |
| `CA-18` | 18 |
| `CA-19` | 19 e a borda `B7` |
| `CA-20` | 20 |
| `CA-21` | 21 |
| `CA-22` | 22 |
| `CA-23` | 23 e a borda `B4` |
| `CA-24` | 24 |
| `CA-25` | 25 |
| `CA-26` | 26 |
| `CA-27` | 27 |
| `CA-28` | 28 |
| `CA-29` | 29 |
| `CA-30` | 30 |
| `CA-31` | 31 |
