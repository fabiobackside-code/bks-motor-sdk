# Bks.Engine 2.0

Motor de transações multitenant sobre procedures do PostgreSQL. Versão atual: `2.0.0`.

A transação é do banco. O motor manda uma `CALL` só, com a ação e o estado de partida. A procedure de negócio
abre o estado da transação, faz o efeito, fecha o estado e roda o `COMMIT`. O motor não abre transação de banco,
não marca savepoint e não comita.

| Documento | Para quê |
|---|---|
| este README | usar o motor |
| `ARCHITECTURE.md` | as regras que o código garante e por quê |
| `CHANGELOG.md` | o que entrou e o que saiu em cada versão |
| `MIGRATION.md` | migrar do 1.0.0 e das prévias do 2.0 |
| `../sql/README.md` | instalar o esquema e escrever a procedure no template |
| `samples/Bks.Engine.Sample.Api` | testar à mão, com PostgreSQL em contêiner |

## O que já faz

- Sessão por tenant: tenant, banco e identidade são resolvidos ao abrir a sessão, e não no registro.
- Três fluxos de gravação sobre a mesma procedure: tudo numa chamada, validar antes e executar depois, ou
  preparar e decidir depois.
- Consulta em somente leitura, sem log.
- Catálogo por código numérico, com uma tag de descrição, a versão 1 ativa desde o registro e conferência do JSON
  pelo layout.
- Registro que recusa a procedure fora do template, e uma função que confere o catálogo inteiro no pipeline.
- Etapas em código antes e depois da chamada ao banco: completar a entrada, validar a entrada e reagir ao
  sucesso.
- Contexto da transação: um conjunto fixo do motor e um espaço do cliente, levados à procedure e às etapas.
- Número de autorização em toda transação gravada.
- Estorno de transação confirmada, por um código próprio do catálogo.

## O que não faz

- Chamar sistema externo. A perna externa, o prazo da preparada e a conciliação são da aplicação.
- Rodar regra de negócio em C# com a transação de banco aberta. A regra de saldo, de limite ou de horário fica
  na procedure.
- Garantir o pós-processamento. Se o processo cair entre o `COMMIT` e ele, a etapa não roda, nem no reenvio. O
  aviso que não pode se perder vai para uma tabela gravada pela própria procedure.
- Exportar telemetria. A fonte `Bks.Engine` emite spans e a medida `bks.transaction.duration`; ligue o
  exportador na aplicação. Nenhum valor de campo entra na telemetria.
- Migrar o log do 1.0.0.

## Instalar o pacote

A release `v2.0.0` do repositório traz o `Bks.Engine.2.0.0.nupkg`, para .NET 10. Publique-o no registro interno,
ou aponte para a pasta onde ele foi baixado:

```bash
dotnet add package Bks.Engine --version 2.0.0 --source ./pacotes
```

## Instalar o banco

A mesma release traz os scripts em `bks-engine-sql-2.0.0.tar.gz`, iguais aos de `app/sql/postgresql`. Rode-os em
ordem de nome. Depois registre cada transação:

```sql
CALL bks.spxCatalogRegister(1001, 'WALLET.DEPOSIT', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'),
    bks.fcnLayout('balance decimal'));

-- da versão 2 em diante, e para voltar atrás
CALL bks.spxCatalogActivate(1001, 2);
```

O código é um inteiro maior que zero e, com a versão, é a chave do catálogo. A tag (`WALLET.DEPOSIT`) é
obrigatória, serve só para leitura humana, não tem formato nem unicidade e não localiza a linha. O motor a leva
ao contexto, ao log e à telemetria.

O registro confere a procedure antes de gravar a linha:

| Linha | Resultado |
|---|---|
| sem procedure, ou com `pContract` diferente de `BKS` | recusada com SQLSTATE `22023` |
| gravação cuja procedure não segue o template | recusada com `42883` e a lista dos defeitos |
| consulta sem a assinatura `(pHeader, pPayload, INOUT pOutput, INOUT pError)` | recusada com `42883` |

O template e os defeitos que o registro procura estão em `app/sql/README.md`. O registro olha o texto da
procedure no momento da chamada. Um `CREATE OR REPLACE` depois dele não passa pela conferência, e por isso o
pipeline roda `bks.fcnCatalogDefects()`, que precisa voltar vazia:

```sql
SELECT code, version, procedureName, defects FROM bks.fcnCatalogDefects();
```

O campo marcado `optional` no layout pode faltar ou vir nulo.

## Tempo limite

O `pTimeoutSeconds` da linha, 30 por padrão, vira o `lock_timeout` da transação: a procedure que espera uma
linha travada por mais tempo desfaz tudo e devolve `50102` `DATABASE.TIMEOUT`. O motor dá ao comando esse limite
mais 5 segundos. Se o comando passa disso, o Npgsql pede o cancelamento por outra conexão ao mesmo host e espera
mais 2 segundos; depois, a chamada devolve `50103` `DATABASE.OUTCOMEUNKNOWN`. Com o limite de 30, a resposta de
dúvida chega em cerca de 37 segundos. Use um host que o banco atenda pelas duas conexões, como `127.0.0.1` para
um contêiner publicado só em IPv4.

O cancelamento pelo `CancellationToken` sai como `OperationCanceledException`. Depois do envio da `CALL`, ele
também deixa o desfecho incerto: reenvie com a mesma chave para saber se gravou.

## Usar

```csharp
services.AddBksEngine(engine => engine
    .UsePostgreSql()
    .SourceSystem("api-pagamentos")
    .Tenants<TenantDirectory>()
    .Identity<TokenIdentityResolver>()
    .Authorization<RoleAuthorizer>());

var opened = await engine.OpenSessionAsync(new BksSessionRequest
{
    TenantId = "banco1",
    UserId = operatorId,
    Channel = "caixa",
    ApproverId = supervisorId,
    DeviceId = terminal,
    ReferenceDate = accountingDate,
    CorrelationId = correlationId,
    Custom = BksPayload.From(new { agency = 12, post = 3 }),
}, ct);

await using var session = opened.Value!;
var result = await session.ExecuteAsync(1001, BksPayload.Parse(json), idempotencyKey, ct);
// result.Value.AuthorizationCode é o número de autorização da transação
```

A identidade e o tenant, que a sua aplicação cria, usam inicializador de objeto. `TenantId` e `UserId` são
obrigatórios na identidade; `TenantId` e `ConnectionString`, no tenant:

```csharp
new BksIdentity { TenantId = tenantId, UserId = userId }
new BksTenant { TenantId = tenantId, ConnectionString = new BksSecret(connection), SensitiveKey = new BksSecret(hmacKey) }
```

`BksReply`, `BksLogEntry` e `BksPreparedEntry` vêm do motor, e têm construtor público sem parâmetros e
propriedades `init`. Com isso, a sua aplicação escreve um dublê da sessão, testa o próprio pós-processamento e
desserializa uma linha do log:

```csharp
var reply = new BksReply { Output = BksPayload.Parse(json), AuthorizationCode = 42 };
var entry = JsonSerializer.Deserialize<BksLogEntry>(json);
```

A sessão é descartada com `await using`. O contêiner de injeção de dependência pode ser descartado de forma
assíncrona ou síncrona.

## Os três fluxos de gravação

A procedure atende quatro ações: `Validate` confere, `Prepare` faz o efeito, `Confirm` o conclui e `Undo` o
desfaz. Cada método da sessão manda uma combinação delas numa `CALL` só, e o estado do log diz de onde a chamada
parte e onde ela chega.

| Método | Ações | De | Para | Modo da linha |
|---|---|---|---|---|
| `ExecuteAsync` | Validate, Prepare, Confirm | — | `Succeeded` | `SinglePhase` ou `TwoPhase` |
| `ValidateAsync` | Validate | — | nada é gravado | `SinglePhase` ou `TwoPhase` |
| `PrepareAsync` | Validate, Prepare | — | `Prepared` | `TwoPhase` |
| `ConfirmAsync` | Confirm | `Prepared` | `Succeeded` | `TwoPhase` |
| `UndoAsync` | Undo | `Prepared` | `Undone` | `TwoPhase` |

Os fluxos são três:

1. **Tudo numa chamada:** `ExecuteAsync`. Também na linha `TwoPhase`, onde ele prepara e confirma de uma vez.
2. **Validar antes e executar depois:** `ValidateAsync` e, se passar, `ExecuteAsync`. A validação roda com o banco
   em somente leitura, sem chave, sem log e sem número de autorização. A execução valida de novo, porque o saldo
   pode ter mudado entre as duas chamadas.
3. **Preparar e decidir depois:** `PrepareAsync`, e então `ConfirmAsync` ou `UndoAsync`. É o fluxo da saga.

A chave de idempotência pertence ao fluxo que a usou. A mesma chave em `PrepareAsync` e depois em `ExecuteAsync`,
com a mesma entrada, dá `40202` `KEY.CONFLICT`.

`PrepareAsync` na linha `SinglePhase` dá `40402` `CATALOG.MODEMISMATCH`, sem ir à procedure.

## A procedure no template

Toda procedure que grava tem os mesmos seis parâmetros:

```sql
CREATE PROCEDURE wallet.sptDeposit(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
```

| Parâmetro | O que leva |
|---|---|
| `pHeader` | o contexto da transação, com `actions`, `fromStatus` e `toStatus` |
| `pPayload` | a entrada conferida pelo layout, completada pela etapa [10] |
| `pRequest` | o que o log grava: a entrada sem o campo sensível, a completada e o HMAC (Hash-based Message Authentication Code) dos campos sensíveis |
| `pState` | o estado da transação, que `bks.spxTransactionOpen` abre e `bks.spxTransactionClose` fecha |
| `pOutput` | a saída, um objeto JSON |
| `pError` | a recusa de negócio, com `code` de 61000 a 69999, `tag`, `description` e `field` |

O corpo segue sempre a mesma ordem: `Open`, o efeito num bloco interno, `Close` e `COMMIT`. A procedure só faz o
efeito quando `Open` devolve `outcome` igual a `Run`; no reenvio, `Open` já devolve a resposta gravada, e a
procedure pula direto para o `COMMIT`. A recusa preenche `pError` e levanta `BKS01` dentro do bloco, para o
PostgreSQL desfazer o efeito e o log ficar. O exemplo completo está em `app/sql/README.md`.

A procedure de consulta tem quatro parâmetros, `(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError
jsonb)`, e o motor a chama por `bks.spxQueryRun`, que põe a transação em somente leitura antes. O `COMMIT` dentro
dela é recusado pelo banco.

## Contexto da transação

A cada chamada, o motor monta um `BksTransactionContext`. A procedure o recebe inteiro em `pHeader`, e as
etapas em código, em `BksStepContext.Transaction`.

| Campo do cabeçalho | De onde vem |
|---|---|
| `tenantId`, `userId` | a identidade confirmada na abertura da sessão |
| `approverId`, `channel`, `deviceId`, `referenceDate`, `correlationId` | o `BksSessionRequest`; sem correlação, o motor gera uma |
| `sourceSystem` | `SourceSystem(...)` no registro; o padrão é o nome do assembly de entrada |
| `transactionCode` (número), `transactionTag`, `version` | a linha do catálogo |
| `phase` | `Single`, `Validate`, `Prepare`, `Confirm`, `Undo` ou `Query` |
| `actions`, `fromStatus`, `toStatus` | o fluxo da chamada, como na tabela dos três fluxos; só na gravação |
| `idempotencyKey` | a chamada que grava; na decisão, a da preparação |
| `authorizationCode` | na decisão, o da preparada; nulo nas outras chamadas, que o recebem em `pState` depois do `Open` |
| `reversesAuthorizationCode` | a original, no estorno |
| `traceId`, `spanId` | o span corrente; nulos sem ouvinte |
| `startedAt` | o momento em que o motor montou o contexto |
| `custom` | o `Custom` da sessão, sem interpretação |

O log grava o contexto na coluna `context`, sem o `custom`. O que vai no espaço do cliente não entra no log,
salvo se a procedure o devolver na saída.

## Número de autorização e chave de idempotência

A chave de idempotência vem de quem chama e marca a mensagem: o reenvio com a mesma chave devolve a mesma
resposta, sucesso ou recusa. O número de autorização é o número sequencial (NSU) que o log dá à transação
gravada. Os dois ficam na mesma linha do log, e qualquer um deles localiza a transação. A chave tem até 200
caracteres; acima disso, a chamada devolve `40203` `KEY.TOOLONG` sem ir ao banco. Esse erro e o `40201`
`KEY.REQUIRED` voltam antes de o span ser aberto: não aparecem nos spans nem na medida de duração.

```csharp
BksTransactionLocator.ByCode(authorizationCode)
BksTransactionLocator.ByKey(idempotencyKey)          // no canal da sessão
new BksTransactionLocator(authorizationCode, idempotencyKey)   // os dois precisam ser da mesma transação

var log = await session.FindTransactionAsync(BksTransactionLocator.ByKey(idempotencyKey), ct);
```

## Resposta de dúvida: reenvie com a mesma chave

`50103` `DATABASE.OUTCOMEUNKNOWN` quer dizer que o motor não sabe se a transação foi gravada. Ele vem quando a
conexão cai depois do envio da `CALL`, quando a resposta se perde depois do `COMMIT` e quando o tempo do comando
se esgota. Nos três casos a procedure pode ter terminado e comitado.

Trate a dúvida reenviando com a **mesma chave**. Se a primeira chamada já comitou, o reenvio devolve a resposta
dela, com `IsReplay`. Se ainda está rodando, o reenvio espera por ela e devolve a mesma resposta. Se nada foi
gravado, o reenvio executa. Reenviar com chave nova grava a transação duas vezes.

`FindTransactionAsync` serve para só olhar. Não achar a linha não prova que nada aconteceu: a primeira chamada pode
estar em andamento.

## Etapas em código

A linha do catálogo leva `pRequiresCode => true`. A aplicação que não registrou as etapas recusa a chamada, e o
código zero ou negativo no registro recusa a subida. O record tipado leva o código em `[BksCode(1001)]`.

```csharp
.Transaction(1005, t => t
    .Step<PaymentValidationStep>()
    .Step<PaymentNotifyStep>())
```

| Herde de | Etapa | Regra |
|---|---|---|
| `BksPreProcessingStep` | [10] | completa a entrada antes da conferência do layout; roda também no reenvio |
| `BksValidationStep` | [20] | só olha a entrada; roda também no reenvio |
| `BksPostProcessingStep` | [50] | depois do `COMMIT`, uma vez por fase, só no sucesso; a falha marca `PostProcessingFailed` |

As três rodam fora da transação de banco: [10] e [20] antes da `CALL`, [50] depois da resposta. A validação
separada não roda o pós-processamento. A etapa recusa com `BksError.Business(61002, "REASON.REQUIRED", "...")`.

## Duas fases

O motor não chama nada de fora e não controla prazo. A saga da sua aplicação prepara o efeito interno, faz o
que precisa no externo e depois confirma ou desfaz. Quando a sessão do canal vence, é o canal que chama o
desfazimento.

```sql
CALL bks.spxCatalogRegister(1003, 'CARD.PAYMENT', 1, 'TwoPhase', 'wallet.sptCardPayment',
    bks.fcnLayout('account text(20), amount decimal, acquirerCode text(20) optional, reason text(40) optional'),
    bks.fcnLayout('balance decimal, blocked decimal, phase text'));
```

As fases usam o mesmo layout: quem chama passa o conjunto inteiro toda vez, e o campo que só ganha valor
depois vai nulo na preparação. O campo preenchido na preparação fica fixo: a decisão que o muda ou o tira é
recusada com `TWOPHASE.CONFLICT`, com o nome do campo, antes de ir ao banco. O campo sensível fica fora dessa
comparação, e conferi-lo é da procedure.

Na decisão, `pPayload` é a entrada nova. A procedure lê a conta e o valor da preparação no log, pelo
`authorizationCode` de `pState`, e não da entrada nova: assim a decisão não move dinheiro de outra conta.

```csharp
var prepared = await session.PrepareAsync(1003, BksPayload.Parse(json), idempotencyKey, ct);
// prepared.Value.Status == BksTransactionStatus.Prepared

var target = BksTransactionLocator.ByCode(prepared.Value.AuthorizationCode!.Value);
var decided = approved
    ? await session.ConfirmAsync(target, BksPayload.Parse(confirmJson), ct)
    : await session.UndoAsync(target, BksPayload.Parse(undoJson), ct);
```

A decisão lê o log, confere os campos fixos e roda [10] e [20]. Depois manda uma `CALL`: `Open` trava a linha da
preparada, a procedure roda a ação, e `Close` grava a decisão antes do `COMMIT`. Decisões simultâneas sobre a
mesma preparada dão um desfecho só, porque a segunda espera a trava e lê o estado que a primeira gravou.

| Situação | Resposta |
|---|---|
| a mesma decisão de novo, com a mesma entrada e o mesmo usuário | a saída da primeira decisão, com `IsReplay` |
| a mesma decisão de novo, com outra entrada, inclusive no campo sensível | `TWOPHASE.CONFLICT` |
| a mesma decisão de novo, por outro usuário | `TWOPHASE.CONFLICT` |
| decisão que muda ou tira um campo preenchido na preparação | `TWOPHASE.CONFLICT`, com o nome do campo |
| desfazer a confirmada | `TWOPHASE.ALREADYCONFIRMED`; o caminho é o estorno |
| confirmar a desfeita | `TWOPHASE.ALREADYUNDONE` |
| decidir a transação concluída por `ExecuteAsync` | `TWOPHASE.NOTPREPARED` |
| recusa de negócio da procedure na decisão | o erro volta, o efeito é desfeito e a preparada continua preparada |
| reenvio da preparação | a primeira resposta, com o estado atual |
| localizador de outro tenant, ou número e chave de transações diferentes | `TWOPHASE.NOTFOUND` |
| corpo que não é objeto JSON na decisão | `INPUT.NOTJSON` |

Decide qualquer identidade do tenant que o autorizador libere para o código, como o webhook ou o Worker com
conta de serviço. O log grava quem preparou (`UserId`), quem decidiu (`DecidedBy`), e a entrada, a saída e o
contexto da decisão.

Para achar preparadas esquecidas, por exemplo quando o canal caiu antes de desfazer, liste as abertas e
aplique a sua regra de idade:

```csharp
var open = await session.ListPreparedAsync(limit: 100, ct);   // da mais antiga para a mais nova
```

## Quem lê o log e as preparadas

`FindTransactionAsync` não passa pelo autorizador: o motor filtra só pelo tenant da sessão. A aplicação que
expõe essa leitura controla o acesso, porque a linha traz entrada, contexto e chave, e o número de autorização é
sequencial. `ListPreparedAsync` também lê só pelo tenant, sem o autorizador; a aplicação que a expõe controla o
acesso do mesmo modo.

## Estorno

O estorno é outra linha do catálogo, de fase única, que declara o código que estorna. A procedure recebe
`reversesAuthorizationCode` no cabeçalho e lê a original no log.

```sql
CALL bks.spxCatalogRegister(1004, 'WALLET.DEPOSIT.REVERSE', 1, 'SinglePhase', 'wallet.sptDepositReverse',
    bks.fcnLayout('reason text(40) optional'), bks.fcnLayout('balance decimal, reverses integer'),
    pReverses => 1001);
```

```csharp
var reversed = await session.ReverseAsync(1004, originalAuthorizationCode, BksPayload.Parse("{}"), idempotencyKey, ct);
```

A original precisa existir no tenant, ser do código numérico declarado e estar confirmada. Cada original tem um
estorno só (`REVERSAL.ALREADYREVERSED`); o estorno recusado por negócio não conta. O código de estorno não
roda por `ExecuteAsync`, e `ReverseAsync` não roda código comum: os dois casos dão `CATALOG.MODEMISMATCH`.

## Erros

Toda chamada devolve `BksResult<T>`. Na falha, `Errors` traz um ou mais `BksError`, com o código numérico, a tag
em texto estável, o tipo e a descrição. O campo, a origem e o stack trace vêm quando há.

```csharp
public sealed record BksError(
    int Code, string Tag, BksErrorKind Kind, string Description, string? Field = null, string? Source = null, string? StackTrace = null)
{
    public long? AuthorizationCode { get; init; }   // só no 40412
}
```

| Tipo | Faixa | O que é |
|---|---|---|
| `Business` | 60000 a 69999 | o erro que o usuário entende e que tem relação com o negócio; o motor reserva 60000 a 60999, e a procedure e as etapas usam 61000 a 69999 |
| `System` | 40000 a 49999 | os demais: entrada fora do layout, chave, acesso, catálogo, duas fases, estorno e defeito |
| `Infrastructure` | 50000 a 59999 | só o recurso indisponível ou a falha dele: banco fora, conexão caída, tempo esgotado |

Leia o erro pelo código ou pela tag, e classifique pelo tipo. Os códigos do motor estão em `BksErrorCodes`, com o
número e a tag lado a lado: `BksErrorCodes.KeyConflict` vale `40202`, e `BksErrorCodes.KeyConflictTag` vale
`KEY.CONFLICT`.

O erro técnico desfaz tudo, inclusive a chave: o reenvio com a mesma chave executa de novo. Os que vêm do template:

| Código | Tag | Quando |
|---|---|---|
| `40407` | `CATALOG.REFUSALINVALID` | `pError` sem código, tag ou descrição, com código fora de 61000 a 69999, ou preenchido fora do bloco que levanta `BKS01` |
| `40408` | `PROCEDURE.FAILURE` | erro de SQL na procedure, ou a procedure fora da ordem do template |
| `40410` | `CATALOG.OUTPUTINVALID` | a saída não é objeto JSON |
| `40413` | `PROCEDURE.STATEMISSING` | a procedure voltou sem o estado que `Close` grava em `pState` |
| `50102` | `DATABASE.TIMEOUT` | a procedure esperou uma linha travada além do tempo limite da linha |
| `50103` | `DATABASE.OUTCOMEUNKNOWN` | não se sabe se gravou; reenvie com a mesma chave |

A origem diz de onde o erro veio:

- **o motor:** `Bks.Engine`;
- **a recusa da procedure:** o nome dela;
- **um erro no retorno da procedure:** o nome dela, o SQLSTATE e os metadados do banco que não levam valor: a
  tabela, a coluna e a restrição. O texto da mensagem não sai, porque a procedure pode pôr valor de campo nele; ele
  fica no log do próprio PostgreSQL;
- **a recusa de uma etapa em código:** o nome da classe.

O stack trace vem só no erro nascido de exceção. Uma API que repassa o erro inteiro expõe a estrutura interna:
filtre `Source` e `StackTrace` antes de responder ao usuário final.

O `40410` significa que **nada foi gravado**. Na chamada tipada, a saída que não converte para o `TResponse` é
`40412` `CATALOG.RESPONSEUNREADABLE`, tipo Sistema. Nesse caso a transação existe: o erro traz o número dela em
`AuthorizationCode`. Não a trate como desfeita e não reenvie com chave nova, porque isso grava a transação duas
vezes; leia o log pelo número.

O JSON de entrada com chave repetida, como `{"amount":1,"amount":2}`, é `40101` `INPUT.NOTJSON`. O nome de um campo
desconhecido volta em `Field`, mas não vai à telemetria.

## Campo sensível e reenvio

O campo marcado `sensitive` no layout não vai ao log. Para o reenvio com outro valor nele não passar como
reenvio, o motor guarda o HMAC (Hash-based Message Authentication Code) SHA-256 dos campos sensíveis, com uma
chave por tenant. O cálculo inclui o tenant, o canal, a chave de idempotência, o usuário e o código da transação.
O reenvio legítimo repete esses valores e dá o mesmo resumo; duas transações diferentes com o mesmo valor no campo
sensível dão resumos diferentes. Na decisão das duas fases, o resumo inclui o tenant, o número de autorização, a
decisão, o usuário e o código, e a confirmação repetida com outro PIN (Personal Identification Number) dá `40505`
`TWOPHASE.CONFLICT`. O diretório de tenants entrega a chave em `BksTenant.SensitiveKey`:

```csharp
return BksResult<BksTenant>.Success(new BksTenant
{
    TenantId = tenantId, ConnectionString = new BksSecret(connection), SensitiveKey = new BksSecret(hmacKey),
});
```

A mesma chave com outro PIN dá `40202` `KEY.CONFLICT`. Sem a chave do tenant, a gravação de transação com campo
sensível é `40406` `CATALOG.SENSITIVEKEYMISSING`. A confirmação e o desfazimento de linha com campo sensível também
exigem a chave de HMAC do tenant, e sem ela dão o mesmo erro. A transação sem campo sensível não exige a chave.

A saída também respeita o layout: `Close` tira da saída gravada no log os campos marcados `sensitive` no layout
de saída. Como essa conferência não acompanha referência, a gravação cujo layout de saída usa `$ref` falha com
`40408` `PROCEDURE.FAILURE`.

## Testar

`dotnet test` sobe um PostgreSQL 18 em contêiner. Para usar um banco já existente, defina `BKSENGINETESTDB` com a
conexão de um usuário que possa criar bancos. O SQL tem um kit próprio, sem C#, em `app/sql/test`.
