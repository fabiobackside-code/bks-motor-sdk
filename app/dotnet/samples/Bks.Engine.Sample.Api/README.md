# Bks.Engine.Sample.Api

API de exemplo do motor `Bks.Engine`, só para teste manual da superfície pública. Não é parte do pacote
e não vai para produção.

Ela mostra o motor em três domínios, cada um num grupo de rotas com o seu canal, e duas transações por
domínio, mais o pagamento, o pagamento com recibo e o estorno da carteira. Cada transação é um `POST` com a entrada no corpo:

| Rota | Código | O que faz |
|---|---|---|
| `POST /wallet/password/validate` | `WALLET.PASSWORD.VALIDATE` | compara a senha com o hash da conta e devolve `valid` |
| `POST /wallet/balance` | `WALLET.BALANCE.GET` | devolve o saldo da conta |
| `POST /wallet/payments` | `WALLET.PAYMENT` | executa o pagamento pendente: reserva o valor e devolve o `transaction_id` |
| `POST /wallet/payments/evaluate` | `WALLET.PAYMENT` | avalia o pagamento até a regra, sem chave e sem gravar: `true` ou a recusa |
| `POST /wallet/payments/{id}/confirm` | `WALLET.PAYMENT` | confirma a pendente `{id}`: debita a reserva |
| `POST /wallet/payments/{id}/cancel` | `WALLET.PAYMENT` | cancela a pendente `{id}`: libera a reserva |
| `POST /wallet/payments/{id}/reverse` | `WALLET.PAYMENT.REVERSAL` | estorna o pagamento confirmado `{id}`: devolve o valor ao saldo |
| `GET /wallet/payments/{id}` | `WALLET.PAYMENT` | recupera o estado da transação `{id}`, sem gravar nada |
| `GET /wallet/payments/by-key` | `WALLET.PAYMENT` | recupera o estado pela `Idempotency-Key` |
| `POST /wallet/payments/close` | `WALLET.PAYMENT` | encerra a execução de desfecho desconhecido da `Idempotency-Key` |
| `POST /wallet/receipt-payments` | `WALLET.PAYMENT.RECEIPT` | paga de uma vez e emite o recibo; a falha do recibo desfaz o pagamento |
| `GET /wallet/receipt-payments/by-key` | `WALLET.PAYMENT.RECEIPT` | recupera o estado do pagamento com recibo pela `Idempotency-Key` |
| `POST /gym/students` | `GYM.STUDENT.CREATE` | cadastra o aluno, com a regra da idade no `ApplyRuleAsync` |
| `POST /gym/workout` | `GYM.WORKOUT.GET` | devolve o treino do dia da semana |
| `POST /clinic/doctors` | `CLINIC.DOCTOR.CREATE` | cadastra o médico, com a regra do registro repetido na `spt` |
| `POST /clinic/schedule` | `CLINIC.SCHEDULE.GET` | devolve a agenda de um médico, ou de todos com `registry` nulo |

## Como cada transação é montada

Cada transação tem quatro tipos, na pasta do domínio: a entrada, o envelope, a saída e o executor. O
executor deriva de `BksTransactionalExecutor<TEnvelope, TValidation, TOut>` e percorre `Validate`,
`Execute` e `Confirm`, cada um chamando a `spt` do catálogo. Os dois cadastros, de aluno e de médico, têm um quinto
tipo, o da validação, `StudentValidation` e `DoctorValidation`, para o que o `Validate` devolve não se
confundir com a saída. Nas consultas, o `Validate` não traz dado, e o executor devolve a validação como
veio. O envelope manda a entrada à `spt` como veio
do cliente. O `WalletModule`, o `GymModule` e o `ClinicModule` registram as transações com
`AddBksTransaction` e mapeiam as rotas.

Os dois cadastros mostram, lado a lado, os dois lugares da regra de negócio:

- **Cadastrar aluno** tem a regra no `ApplyRuleAsync` do executor. O aluno precisa ter 14 anos na data de
  referência da transação; abaixo disso, a recusa é `62201`, com origem `Application`, antes do
  `Execute`. A data vem do provedor que o `Program.cs` registra com `AddBksReferenceDateProvider`, o
  `CalendarReferenceDate`: a data local do `TimeProvider` da aplicação, lida uma vez na abertura da
  sessão. O executor não lê o relógio; sem provedor registrado, ele falha.
- **Cadastrar médico** tem a regra na `spt`, e o `ApplyRuleAsync` só devolve a validação, porque o
  motor não o chama. A `spt` recusa o registro já cadastrado no tenant com `62301`, nos dois pontos de
  regra do template. O do `Validate` consulta a tabela e recusa cedo, sem gravar. O do `Execute` grava
  contra o índice único `uq_doctor_registry`, de tenant e registro, e traduz a violação para o `62301`.
  O segundo ponto cobre a corrida: duas chamadas com o mesmo médico passam juntas pelo `Validate`, e a
  que grava depois é recusada no `Execute`. As duas `spt` sabem onde mora a regra pelo `p_context` que
  o motor passa.

## O catálogo

Cada linha do catálogo declara três colunas, e o motor age por elas:

| Código | `writes_log` | `uses_idempotency` | `rule_in_spt` |
|---|---|---|---|
| `WALLET.PASSWORD.VALIDATE` | `false` | `false` | `false` |
| `WALLET.BALANCE.GET` | `false` | `false` | `false` |
| `WALLET.PAYMENT` | `true` | `true` | `false` |
| `WALLET.PAYMENT.RECEIPT` | `true` | `true` | `false` |
| `WALLET.PAYMENT.REVERSAL` | `true` | `true` | `false` |
| `GYM.STUDENT.CREATE` | `true` | `true` | `false` |
| `GYM.WORKOUT.GET` | `false` | `false` | `false` |
| `CLINIC.DOCTOR.CREATE` | `true` | `true` | `true` |
| `CLINIC.SCHEDULE.GET` | `false` | `false` | `false` |

As quatro consultas não gravam log nem chave. A validação de senha é uma delas, e por isso a senha não
chega ao `bks.business_log`; ela também não entra em span nem no log da API, e o `PasswordInput` é uma
classe sem `ToString` que a mostre. Quando a conta não existe, a `spt` calcula o `crypt` contra um hash
`bf` fixo e recusa com o mesmo `62101` da senha errada, para o tempo de resposta não dizer se a conta
existe.

As `spt` seguem o template do motor. A recusa de negócio no `Execute` preenche `p_status` e `p_error` e
lança a exceção que desfaz o bloco, sem `RETURN`. O `confirmed` do aluno e do médico não tem valor
padrão: toda gravação diz o valor. O médico tem ainda o `CHECK` `ck_doctor_confirmed`,
`confirmed OR transaction_id IS NOT NULL`, porque o da carga, sem transação, só entra confirmado. Os cinco códigos que gravam, os
dois cadastros e o pagamento, o pagamento com recibo e o estorno da carteira, exigem o cabeçalho `Idempotency-Key`: sem ele, o motor recusa com `40007`. As consultas não leem o cabeçalho.

Os erros de negócio das `spt` ficam na faixa de cada domínio: `62100` a `62199` na carteira, `62200` a
`62299` na academia e `62300` a `62399` na clínica.

## O que é preciso

- SDK do .NET 10: `dotnet --version` começa com `10.`.
- Um PostgreSQL local, com a instalação do motor e o `sql/` desta API aplicados.

## Como aplicar o `sql/`

Primeiro a instalação do motor, de `app/sql/postgresql/`, pelo roteiro de `app/sql/README.md`. Depois os
scripts de `sql/` desta pasta, na ordem do prefixo numérico:

| Script | O que cria |
|---|---|
| `000-extensions.sql` | o `pgcrypto`, para o hash da senha |
| `100` a `140` | o schema `wallet`, as contas com a reserva, os pagamentos e as quatro `spt` da carteira |
| `200` a `220` | o schema `gym`, os alunos, os treinos e as duas `spt` da academia |
| `300` a `320` | o schema `clinic`, os médicos, as consultas e as duas `spt` da clínica |
| `800-catalog.sql` | as nove linhas do catálogo |
| `900-seed.sql` | a carga das consultas, no tenant `demo` |

Com o `psql`, a partir de `app/dotnet/samples/Bks.Engine.Sample.Api/`:

```
for f in sql/*.sql; do psql -v ON_ERROR_STOP=1 -d bks -f "$f"; done
```

A carga traz as contas `acc-001`, com a senha `senha-001`, e `acc-002`, com a senha `senha-002`; o treino
de segunda a sexta; e os médicos `CRM-SP-100001` e `CRM-SP-100002`, com uma consulta cada.

## A string de conexão

A string de conexão não entra no repositório. O `appsettings.json` versionado traz só o `TenantId` e o
nome do segredo, `ConnectionSecretName`. A string vem de user-secrets:

```
dotnet user-secrets set "Bks:Secrets:ConnectionString" "Host=localhost;Database=bks;Username=bks" --project samples/Bks.Engine.Sample.Api
```

Ou da variável de ambiente, que vale também fora do ambiente de desenvolvimento:

```
Bks__Secrets__ConnectionString=Host=localhost;Database=bks;Username=bks
```

Com `Host=localhost` ou `127.0.0.1`, o motor aceita a string sem SSL (Secure Sockets Layer). Com outro
host, a string precisa de `SSL Mode=Require`, `VerifyCA` ou `VerifyFull`, senão a sessão recusa com
`52002`.

## Como subir

A partir de `app/dotnet/`:

```
dotnet run --project samples/Bks.Engine.Sample.Api
```

A API sobe em `http://localhost:5080`.

## A telemetria

A API compõe a telemetria pelo motor, com `AddSampleTelemetry`, e acrescenta a dela:

- cada rota de transação abre um span da API, `POST /wallet/payments` por exemplo, com o canal, o código, a
  operação, o status HTTP e se a `Idempotency-Key` veio. Os spans do motor ficam embaixo dele;
- o contador `sample.transaction.calls` conta as chamadas por canal, código, operação e status.

Tudo sai pelo protocolo do OpenTelemetry (OTLP), pelo exportador que o motor já traz; a API não referencia pacote nenhum. Para ver o
trace, suba um painel que recebe OTLP, como o do .NET Aspire:

```
docker run --rm -d -p 18888:18888 -p 4317:18889 --name aspire-dashboard mcr.microsoft.com/aspire/dashboard:latest
```

Rode a API, chame uma rota do `.http` e abra `http://localhost:18888`, com o token do login que o painel escreve no log do contêiner (`docker logs aspire-dashboard`). O nome do serviço vem de
`Sample:Telemetry:ServiceName`, `bks-engine-sample-api` por padrão.

## O que o `.http` exercita

`Bks.Engine.Sample.Api.http` traz duas chamadas por transação, uma de sucesso e uma de recusa:

| Transação | Sucesso | Recusa |
|---|---|---|
| validar senha | a senha `senha-001` da `acc-001`, `200` com `valid` | a senha errada, `422` com `62101` |
| consultar saldo | o saldo da `acc-002` | a conta que não existe, `62102` |
| cadastrar aluno | um aluno adulto, `200` com `transaction_id` | um aluno de 6 anos, `62201`, do `ApplyRuleAsync` |
| consultar o treino | o treino de quarta | o domingo, sem treino, `62202` |
| cadastrar médico | um registro novo, `200` com `transaction_id` | o registro da carga, `62301`, da `spt` |
| consultar a agenda | a agenda de todos, com `registry` nulo | o médico que não existe, `62302` |

Toda chamada leva `X-User-Id` e `X-Device-Id`; a clínica leva também `X-Approver-Id`, que vai à
identidade como aprovador. Os cadastros levam uma `Idempotency-Key` nova a cada chamada; os pagamentos usam chaves fixas, como
`pag-001` e `rec-001`. Por isso o saldo esperado no `.http` só vale na primeira execução depois da carga: de
novo, as chaves fixas devolvem as respostas antigas e o saldo da `acc-001` já mudou.

Por fim, o reenvio: cadastrar aluno e cadastrar médico rodam duas vezes com a mesma `Idempotency-Key`
fixa. A segunda chamada não grava nada e devolve o `transaction_id` da primeira. Com o cache ligado, quem
responde é a memória; desligado, é o banco. Como a chave é fixa, rodar o arquivo de novo devolve sempre a
primeira resposta.

## O pagamento pendente

O pagamento é a transação em duas fases do exemplo. A `spt` `wallet.spt_payment` reserva o valor no
`Execute`, sem mexer no saldo; o `Confirm` debita a reserva; o `Cancel` a libera. A conta sem saldo livre
recusa com `62104`. O valor que não é positivo nem chega à `spt`: a validação do pagamento o recusa antes
com `62106`, e o `62103` da `spt` fica como a segunda barreira.

O fluxo do `.http`:

1. `POST /wallet/payments` com `pag-001` reserva 100,00 da `acc-001` e devolve o `transaction_id`, o NSU (número sequencial único) que
   identifica a pendente;
2. a mesma chave reenviada devolve a mesma resposta, sem reservar de novo;
3. a confirmação com `X-User-Id: u-2` recusa com `422` e `60700`: a decisão precisa do mesmo cabeçalho da
   execução, inclusive a chave;
4. a confirmação com `u-1` debita; repetida, devolve a mesma resposta, sem debitar de novo;
5. outro pagamento, com `pag-002`, é cancelado, e a reserva dele volta a ficar livre.

O registro usa `Envelope(create, rehydrate)`. O log grava como entrada a mensagem que foi à `spt`, a
`PaymentOrder`, e não o pedido do cliente; na decisão, o `PaymentEnvelope.Rehydrate` remonta o envelope
dessa mensagem.

A rota pendente não aquece o cache de idempotência: a chave dela fica aguardando decisão, e o reenvio é
respondido pelo banco.

## O cache de idempotência

O exemplo traz um cache em memória, o `InMemoryIdempotencyCache`, **desligado por padrão**. Para ligá-lo,
ponha `Sample:IdempotencyCache:Enabled` em `true`, no `appsettings.json` ou pela variável de ambiente
`Sample__IdempotencyCache__Enabled=true`.

O motor só lê o cache. Quem aquece é o endpoint: depois do `ExecuteAsync` de uma transação com chave,
ele grava o sucesso que recebeu, com o tenant, o canal, a chave e o código da transação. A recusa não é
gravada, porque o endpoint não distingue o erro que concluiu a chave do que a deixou em andamento. O
reenvio de uma recusa segue respondido pelo banco.

Com o cache ligado, o reenvio do sucesso é respondido pela memória, sem consultar a chave no banco. Com
ele desligado, a mesma resposta vem do banco. Nos dois casos o cliente recebe o mesmo `transaction_id`.
O span `bks.idempotency.check` diz quem respondeu, no atributo `bks.idempotency.cache.outcome`. O
cache vive na memória do processo e some quando a API reinicia.

## Como a falha vira resposta

O motor não decide o que o cliente vê. A API de exemplo mostra uma política de exposição, a mesma da
API de depuração do motor NQuantic: toda recusa do motor sai `422`, com a coleção inteira de erros, na ordem em
que o motor a devolveu. O corpo que não se lê como JSON, como o estorno sem `{}`, recusa antes, com o `400` do
ASP.NET Core. Quem recebe escolhe o que mostrar.

```json
{
  "errors": [
    { "code": 40007, "type": "Contract", "message": "A transação GYM.STUDENT.CREATE exige a chave de idempotência." },
    { "code": 60999, "type": "Business", "message": "Transação não concluída" }
  ]
}
```

O primeiro erro é o técnico, com o código da capacidade; o último é o reportável, com o código e a
mensagem padrão das options. A recusa de negócio da `spt` ou do `ApplyRuleAsync` já é `Business` e sai
sozinha. A fonte de cada erro vai só ao log da API, nunca à resposta.

## A recuperação e o estorno

O estorno desfaz um pagamento confirmado. O `WALLET.PAYMENT.REVERSAL` é registrado depois do `WALLET.PAYMENT`,
com `.Reverses(WalletModule.Payment)`, e o motor confere a ligação na composição. A `spt`
`wallet.spt_payment_reversal` lê o NSU do pagamento em `p_context ->> 'reversal_of'`: o `Execute` marca a
original pela `bks.spx_reverse_transaction` e devolve o valor ao saldo, e o `Cancel` desfaz as duas coisas.
A original que não é um pagamento debitado recusaria na `spt` com `62105`, mas o motor confere antes e
recusa com `60602` ou `60603`: o `62105` fica como segunda barreira. O estorno exige `Idempotency-Key`, como o
pagamento.

As rotas de recuperação não gravam nada. `GET /wallet/payments/{id}` e `GET /wallet/payments/by-key` devolvem
o estado: o `status`, as `allowed_actions` e, na original estornada, o NSU do estorno em
`reversal_transaction_id`. O NSU ou a chave que não existe recusa com `60706`. `POST /wallet/payments/close`
encerra a chave de quem abriu a execução e ficou sem desfecho; qualquer outro estado recusa com `60707`.

O fluxo do `.http`:

1. um pagamento de 100,00 fica pendente e é recuperado: `Executed`, com as actions `Confirm` e `Cancel`;
2. o estorno da pendente recusa com `60602`: a original precisa estar confirmada;
3. o pagamento é confirmado e estornado, e o saldo da `acc-001` volta ao valor anterior;
4. o segundo estorno do mesmo pagamento recusa com `60603`;
5. a recuperação da original traz `Reversed`, com o NSU do estorno.

Toda `spt` da carteira, da academia e da clínica que grava segue o template do motor. Isso inclui a recusa
`60708` quando a etapa 1 do `Execute` não insere. Com a chave já encerrada, uma `spt` atrasada não commita
nada.

## A validação, o pós-processamento e a avaliação

O `WALLET.PAYMENT` declara as duas etapas opcionais no registro, além do executor:

- **a validação**, `PaymentValidation`, com `.Validation<PaymentValidation>()`. Ela olha só a entrada e
  recusa o valor que não é positivo com `62106`, antes da chave de idempotência e da `spt`. A recusa não
  grava log nem chave, e a mesma chave pode ser reenviada com o valor certo;
- **o pós-processamento não crítico**, `PaymentNotification`, com `.PostProcessing<PaymentNotification>(critical: false)`.
  Ele roda depois do executor, fora da resposta, num escopo próprio de injeção de dependência, e registra
  a notificação no log da API com o NSU e o desfecho. A conta e o valor não vão ao log. A falha dele não
  muda a resposta.

`POST /wallet/payments/evaluate` chama a avaliação, `EvaluateAsync`: o motor percorre a validação, o
`Validate` da `spt` e a regra, e para aí. Não exige `Idempotency-Key`, não grava log e devolve `true` ou a
coleção de erros.

O `WALLET.PAYMENT.RECEIPT` é o código de demonstração do pós-processamento crítico. Ele usa a mesma
`wallet.spt_payment`, mas executa de uma vez, reservando no `Execute` e debitando no `Confirm`, e declara
`.PostProcessing<PaymentReceipt>(critical: true)`, além de uma validação igual à do pagamento,
`ReceiptPaymentValidation`, que recusa o valor não positivo com `62106` antes do banco. O crítico segura a resposta: o `PaymentReceipt` emite o
recibo e, quando a entrada traz `"fail_receipt": true`, recusa com `62107`. Aí o motor desfaz o pagamento
sozinho, chamando o `Cancel` da `spt` sobre a confirmada, e responde com o erro do recibo seguido do
`50205`, o do pós-processamento crítico que falhou. O saldo volta ao que era. O `fail_receipt` vai à `spt`
com o resto da entrada, que só lê a conta e o valor.

O fluxo do `.http`:

1. a avaliação de valor zero recusa com `62106`; a de 100,00 devolve `true`; nenhuma das duas grava;
2. o pagamento de valor negativo recusa com `62106`, da validação, sem chegar ao banco;
3. o pagamento com recibo e `fail_receipt` recusa com `62107` e `50205`, e o pagamento é desfeito;
4. a recuperação pela chave `rec-001` traz `Reversed`, sem `reversal_of` nem `reversal_transaction_id`: a
   desfeita não é um estorno, é o mesmo NSU voltado atrás;
5. o reenvio da mesma chave devolve os mesmos dois erros, sem pagar de novo;
6. o pagamento com recibo que sai debita 40,00 de uma vez.

Os erros da carteira dados pela aplicação seguem a faixa do domínio: `62106` da validação e `62107` do
recibo.
