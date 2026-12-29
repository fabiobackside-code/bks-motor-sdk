# Módulo 5 — Duas fases: preparar, confirmar ou desfazer

**Objetivo:** preparar um pagamento com cartão, confirmá-lo ou desfazê-lo depois, prever cada recusa da
decisão e achar as preparadas que ficaram abertas.

**Duração estimada:** 60 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 15 |
| Demonstração | 8 |
| Exercícios | 37 |

**Pré-requisito:** módulos 1 a 4.

## Conceito

**Duas fases servem à saga da aplicação.** A aplicação prepara o efeito interno, faz o que precisa fora,
como falar com a adquirente, e depois confirma ou desfaz. O motor não chama sistema externo e não controla
prazo. Quando a sessão do canal vence, é o canal que pede o desfazimento.

**A linha do catálogo tem o modo `TwoPhase`.** Na API de exemplo, a `1003` `CARD.PAYMENT` tem etapas em código e
um layout com dois campos opcionais:

```sql
CALL bks.spxCatalogRegister(1003, 'CARD.PAYMENT', 1, 'TwoPhase', 'wallet.sptCardPayment',
    bks.fcnLayout('account text(20), amount decimal, acquirerCode text(20) optional, reason text(40) optional'),
    bks.fcnLayout('balance decimal, blocked decimal, phase text'), pRequiresCode => true);
```

**A preparação é a mesma chamada da fase única.** `ExecuteAsync` grava o log em `Prepared`, e não em
`Succeeded`, e devolve o número de autorização. A decisão vem depois, por `ConfirmAsync` ou `UndoAsync`,
com um `BksTransactionLocator` e uma entrada nova.

```csharp
var prepared = await session.ExecuteAsync(1003, BksPayload.Parse(json), idempotencyKey, ct);
var target = BksTransactionLocator.ByCode(prepared.Value!.AuthorizationCode!.Value);
var decided = approved
    ? await session.ConfirmAsync(target, BksPayload.Parse(confirmJson), ct)
    : await session.UndoAsync(target, BksPayload.Parse(undoJson), ct);
```

O localizador acha a preparada pelo número, pela chave ou pelos dois. A chave vale no canal da sessão.
Com os dois, eles precisam ser da mesma transação.

**As três fases usam o mesmo layout.** Quem chama passa o conjunto inteiro toda vez, e o campo que só ganha
valor depois vai nulo na preparação. O campo preenchido na preparação fica fixo: a decisão que o muda ou o
tira volta `40505` `TWOPHASE.CONFLICT`, com o nome do campo, antes de qualquer etapa. O número vale pelo valor, não
pela grafia. O campo sensível fica fora dessa comparação, e conferi-lo é da procedure.

**A mesma procedure atende as três fases.** Ela lê a fase em `pHeader->>'phase'`: `Prepare`, `Confirm` ou
`Undo`. Na decisão, `pPayload` é a entrada nova; a da preparação a procedure lê no log, pelo
`authorizationCode` do cabeçalho. A `wallet.sptCardPayment` bloqueia o valor na preparação, debita na
confirmação e libera no desfazimento.

**Toda etapa em código roda em toda fase.** Cada uma lê a fase em `context.Phase`. No exemplo, a [20]
`UndoNeedsReason` só recusa no desfazimento sem `reason`. A [50] `PaymentLog` roda depois do commit de
cada fase. A etapa que faz `COMMIT` pela conexão na confirmação ou no desfazimento é barrada, e a chamada volta
`40411` `STEP.TRANSACTIONENDED`: tudo é desfeito, e a preparada continua preparada. A que engole esse erro, ou
faz `ROLLBACK`, e segue recebe o mesmo `40411`.

**A decisão segue uma ordem.** Ela lê a linha pelo localizador, autoriza o código e recusa o que não
depende da entrada. Compara os campos fixos e roda a [10], o layout e a [20], tudo antes de abrir a
transação de banco. Depois trava a linha com `bks.spxTransactionDecide` até o commit. A trava e a conclusão
usam o tempo limite da linha do catálogo.

| Situação | Resposta |
|---|---|
| a mesma decisão de novo, com a mesma entrada e pelo mesmo usuário | a saída da primeira decisão, com `isReplay` |
| a mesma decisão de novo, com outra entrada, inclusive no campo sensível | `40505` `TWOPHASE.CONFLICT`, sem campo |
| a mesma decisão de novo, por outro usuário | `40505` `TWOPHASE.CONFLICT`, sem campo |
| decisão que muda ou tira um campo preenchido na preparação | `40505` `TWOPHASE.CONFLICT`, com o campo |
| desfazer a confirmada | `40503` `TWOPHASE.ALREADYCONFIRMED`; o caminho é o estorno |
| confirmar a desfeita | `40504` `TWOPHASE.ALREADYUNDONE` |
| decidir a fase única, a recusada ou o estorno | `40502` `TWOPHASE.NOTPREPARED` |
| localizador de outro tenant, ou número e chave de transações diferentes | `40501` `TWOPHASE.NOTFOUND` |
| recusa de negócio ou de validação na decisão | o erro volta, e a preparada continua preparada |
| corpo que não é objeto JSON na decisão | `40101` `INPUT.NOTJSON`, e a preparada continua preparada |
| reenvio da preparação | a primeira resposta, com o estado atual |

**A decisão repetida só é reenvio se tudo for igual.** O motor compara a entrada da decisão sem os campos
sensíveis, o HMAC (Hash-based Message Authentication Code) dos campos sensíveis e o usuário que decidiu. O HMAC vai à coluna `decisionSensitiveDigest`, e
o cálculo inclui o tenant, o número de autorização, a decisão, o usuário e o código. Por isso a linha com
campo sensível pede a chave de HMAC do tenant também na decisão; sem ela, a decisão volta `40406`
`CATALOG.SENSITIVEKEYMISSING`.

Todos os erros `TWOPHASE.*` são do tipo `System`. Na API de exemplo, `TWOPHASE.NOTFOUND` volta `404`, e os
demais, `409`.

A recusa na decisão desfaz a transação inteira, então não vai ao log. Decisões simultâneas sobre a mesma
preparada dão um desfecho só: a segunda lê o estado que a primeira gravou.

**Decide quem o autorizador liberar.** Qualquer identidade do tenant que possa chamar o código decide, como
o webhook da adquirente ou um Worker com conta de serviço. O log grava quem preparou em `userId` e quem
decidiu em `decidedBy`, com `decision`, `decidedAt`, `decisionInput`, `decisionOutput` e
`decisionContext`.

**As preparadas abertas se listam.** `ListPreparedAsync(limit, ct)` devolve as preparadas do tenant, da
mais antiga para a mais nova, cada uma com o código e a tag. A lista não passa pelo autorizador: o motor
filtra só pelo tenant da sessão, e a aplicação que expõe a lista controla quem a vê. A regra de idade também
é da aplicação.

## Demonstração

Leia a `wallet.sptCardPayment` em `Sql/900-sample.sql`: a leitura do valor no log fora da preparação, os
três ramos por fase e a recusa `61004` `ACQUIRER.REQUIRED` na confirmação sem código da adquirente.

Rode no `Bks.Engine.Sample.Api.http` a sequência "Preparar o pagamento", "Preparadas abertas do tenant" e
"Confirmar pela chave, com o código da adquirente".

## Exercícios

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-Tenant: banco1`, `X-User: ana`, `X-Channel: caixa` e
`Content-Type: application/json`, salvo quando o exercício diz outro valor. A decisão não leva
`Idempotency-Key`: ela localiza a preparada pela chave da preparação.

**Exercício 1 — preparar.** Consulte o saldo da `001`. Mande `POST {{api}}/transactions/1003` com a
chave `m05-{{s}}-p1` e `{"account":"001","amount":40,"acquirerCode":null,"reason":null}`. Anote o
`status`, o `output` e o número. Consulte o saldo de novo.

**Exercício 2 — as abertas.** Mande `GET {{api}}/prepared` com `X-User: worker`. Depois repita com
`X-User: blocked` e, por fim, com `X-Tenant: banco2`.

**Exercício 3 — a recusa na confirmação.** Mande `POST {{api}}/prepared/confirm?key=m05-{{s}}-p1` com
`X-User: webhook` e o mesmo corpo da preparação. Anote o resultado e confira o estado:

```sql
SELECT status, decision FROM bks.transactionLog WHERE idempotencyKey = 'm05-a1-p1';
```

**Exercício 4 — o campo fixo.** Confirme pela mesma chave com `"amount":4000` e `"acquirerCode":"A1B2"`.
Depois confirme sem o campo `account`, com `{"amount":40,"acquirerCode":"A1B2","reason":null}`. Por fim,
confirme com o corpo `[1]`.

**Exercício 5 — confirmar.** Confirme pela mesma chave, com `X-User: webhook` e
`{"account":"001","amount":40.00,"acquirerCode":"A1B2","reason":null}`. Anote o `status` e o `output` e
confira o log:

```sql
SELECT userId, decision, decidedBy, decisionInput FROM bks.transactionLog WHERE idempotencyKey = 'm05-a1-p1';
```

**Exercício 6 — depois de confirmar.** Repita a confirmação do exercício 5, igual. Repita de novo, agora com
`X-User: ana`. Depois confirme com `"acquirerCode":"ZZ"`, com `X-User: webhook`. Depois mande
`POST {{api}}/prepared/undo?key=m05-{{s}}-p1` com
`{"account":"001","amount":40,"acquirerCode":null,"reason":"SESSION_EXPIRED"}`.

**Exercício 7 — reenviar a preparação.** Reenvie a preparação do exercício 1, igual, com a mesma chave.
Anote o `status`, o `isReplay` e o `output`.

**Exercício 8 — desfazer.** Prepare 25 na `001` com a chave `m05-{{s}}-p2`. Mande
`POST {{api}}/prepared/undo?key=m05-{{s}}-p2` com o mesmo corpo da preparação. Depois desfaça com
`{"account":"001","amount":25,"acquirerCode":null,"reason":"SESSION_EXPIRED"}`. Por fim, confirme pela
mesma chave com `{"account":"001","amount":25,"acquirerCode":"A9","reason":"SESSION_EXPIRED"}`.

**Exercício 9 — o localizador.** Tente confirmar, sempre com `{}`:

- o depósito do módulo 1, por `?authorizationCode=` com o número dele;
- `?key=m05-{{s}}-p2` com `X-Channel: web`;
- `?authorizationCode=` com o número do depósito e `&key=m05-{{s}}-p2`;
- `?key=m05-{{s}}-p2` com `X-Tenant: banco2`.

**Exercício 10 — a preparação recusada.** Prepare 5000 na conta `002` com a chave `m05-{{s}}-p3`. Depois
tente confirmar pela chave, com `"acquirerCode":"A1"`.

**Exercício 11 — o pós-processamento por fase.** No console da API, procure as linhas "Pagamento ...
concluído" deste módulo e anote a fase de cada uma.

**Exercício 12 — o campo sensível na decisão.** Suba a API com a chave de HMAC do `banco1`, como no módulo 3.
Registre um pagamento de laboratório com senha, que usa a procedure do cartão:

```sql
CALL bks.spxCatalogRegister(9007, 'LAB.CARD.PIN', 1, 'TwoPhase', 'wallet.sptCardPayment',
    bks.fcnLayout('account text(20), amount decimal, acquirerCode text(20) optional, reason text(40) optional, pin text(6) optional sensitive'),
    bks.fcnLayout('balance decimal, blocked decimal, phase text'));
```

Prepare `{"account":"001","amount":10,"acquirerCode":null,"reason":null,"pin":null}` pelo código `9007` com a
chave `m05-{{s}}-pin`. Confirme pela chave, com `X-User: webhook` e
`{"account":"001","amount":10,"acquirerCode":"A1","reason":null,"pin":"1111"}`. Repita igual. Repita com
`"pin":"2222"`. Por fim, prepare o primeiro corpo com `X-Tenant: banco2` e a chave `m05-{{s}}-pin2`. Confira o
log:

```sql
SELECT decidedBy, decisionInput, decisionSensitiveDigest FROM bks.transactionLog WHERE idempotencyKey = 'm05-a1-pin';
```

## Gabarito

**Exercício 1.** `200` com `status` igual a `Prepared` e `output` com `phase` igual a `Prepare`, o
saldo e o bloqueado. O saldo não muda; só o `blocked` sobe 40.

**Exercício 2.** Com `worker`, a lista traz a preparada com o número, `transactionCode` igual a `1003`,
`transactionTag` igual a `CARD.PAYMENT`, o canal, a chave, o usuário que preparou e o momento. Com `blocked`,
a mesma lista: ela não passa pelo autorizador. Com `banco2`, a lista vem vazia, porque o motor filtra pelo
tenant da sessão. A API de exemplo não controla quem lê a lista; a aplicação real controla antes de chamar.

**Exercício 3.** `422` com `61004` `ACQUIRER.REQUIRED` no campo `acquirerCode` e `source` igual a
`wallet.sptCardPayment`, devolvido pela procedure. A linha
continua `Prepared` e `decision` nulo: a recusa desfez a decisão inteira e não foi ao log.

**Exercício 4.** As duas primeiras voltam `409` com `40505` `TWOPHASE.CONFLICT`. O `field` é `amount` na primeira e
`account` na segunda. Nenhuma etapa rodou. O corpo `[1]` volta `400` com `40101` `INPUT.NOTJSON`, sem exceção, e
a preparada continua aberta.

**Exercício 5.** `200` com `status` igual a `Succeeded` e `output` com `phase` igual a `Confirm`. O saldo
cai 40 e o bloqueado volta. A linha mostra `userId` igual a `ana`, `decision` igual a `Confirm`,
`decidedBy` igual a `webhook` e a entrada da confirmação. O `40.00` não deu conflito: o número vale pelo
valor.

**Exercício 6.** A repetição igual volta `200` com `isReplay` verdadeiro e a mesma saída, sem debitar de
novo. A repetição por `ana` volta `409` com `40505` `TWOPHASE.CONFLICT`, sem campo: quem decidiu foi o
`webhook`, e outro usuário não reenvia a decisão dele. Com outro `acquirerCode`, o mesmo `409` com `40505`: a
mesma decisão veio com outra entrada. O desfazimento volta `409` com `40503` `TWOPHASE.ALREADYCONFIRMED`; o caminho é o estorno.

**Exercício 7.** `200` com `isReplay` verdadeiro, o mesmo número e `status` igual a `Succeeded`: o estado
de agora. O `output` é o da preparação, com `phase` igual a `Prepare`.

**Exercício 8.** O desfazimento sem motivo volta `422` com `61005` `REASON.REQUIRED`, tipo `Business`, e
`source` igual a `UndoNeedsReason`, a [20]. A preparada continua aberta. Com motivo, `200` com `status` igual
a `Undone`, e o bloqueado volta. A confirmação depois volta `409` com `40504` `TWOPHASE.ALREADYUNDONE`.

**Exercício 9.** O depósito volta `409` com `40502` `TWOPHASE.NOTPREPARED`. Os outros três voltam `404` com
`40501` `TWOPHASE.NOTFOUND`. A chave vale no canal da sessão, número e chave de transações diferentes não
acham nada, e outro tenant não enxerga a preparada.

**Exercício 10.** A preparação volta `422` com `61003` `BALANCE.INSUFFICIENT`, e a linha fica `Refused`. A
confirmação volta `409` com `40502` `TWOPHASE.NOTPREPARED`: a recusada não é uma preparada.

**Exercício 11.** `Prepare` e `Confirm` para `m05-a1-p1`, e `Prepare` e `Undo` para `m05-a1-p2`. As
recusas e os reenvios não geram linha.

**Exercício 12.** A preparação volta `200` com `status` igual a `Prepared`. A confirmação volta `200` com
`status` igual a `Succeeded`, e a repetição igual, `200` com `isReplay` verdadeiro. Com outro PIN (Personal Identification Number), `409` com
`40505` `TWOPHASE.CONFLICT`, sem campo: o HMAC do PIN novo não bate com o da decisão gravada. O `banco2` volta
`500` com `40406` `CATALOG.SENSITIVEKEYMISSING` já na preparação, porque não tem chave. A linha mostra
`decidedBy` igual a `webhook`, `decisionInput` sem o `pin` e `decisionSensitiveDigest` com o HMAC em 64 dígitos
hexadecimais.
