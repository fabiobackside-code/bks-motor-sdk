# Bks.Engine

Componente .NET 10 que padroniza o fluxo transacional de APIs e serviços sobre banco relacional,
falando com o banco só por stored procedure. É biblioteca: não tem host nem ponto de entrada.

## Motor e exemplo

Esta pasta tem duas coisas, e só uma delas é o produto:

| O que | Onde | Vai no pacote |
|---|---|---|
| o motor, `Bks.Engine` | `src/Bks.Engine/` | sim, é o pacote |
| os testes e as guardas | `tests/Bks.Engine.Tests/` | não |
| a API de exemplo | `samples/Bks.Engine.Sample.Api/` | não |

A API de exemplo existe só para teste manual da superfície pública, com três domínios de uso: carteira,
academia e clínica. Ela referencia o motor como projeto, sem `PackageReference`, e não vê os tipos
internos. O roteiro para subir a API está em `samples/Bks.Engine.Sample.Api/README.md`.

## Como compilar

```
dotnet build Bks.Engine.slnx
dotnet test Bks.Engine.slnx
dotnet pack Bks.Engine.slnx
```

O `pack` gera um único pacote, `Bks.Engine`, com um único assembly; a API de exemplo não gera pacote.

O `dotnet test` precisa de Docker. A suíte de `tests/Bks.Engine.Tests/Sql/` sobe um contêiner
`postgres:18-alpine` por execução, aplica os scripts e chama as rotinas por `Npgsql`. Sem Docker, esses
testes falham com a mensagem do Testcontainers; nunca são pulados.

## Estrutura

```
Bks.Engine.slnx
Directory.Build.props            Nullable, ImplicitUsings desligado, warning é erro
src/Bks.Engine/                  o componente — a pasta é o namespace; a raiz não tem código
tests/Bks.Engine.Tests/          testes; Architecture/ traz as guardas, PublicApi/ a lista aprovada da superfície
samples/Bks.Engine.Sample.Api/   a API de exemplo, fora do pacote
../sql/postgresql/               os scripts do esquema no PostgreSQL, entregues à parte do pacote
```

| Área | Papel |
|---|---|
| `Hosting` | o que o consumidor configura: registro do motor, options, troca das portas |
| `Diagnostics` | nomes da fonte de tracing e do medidor |
| `Sessions` | sessão, cabeçalho e identidade |
| `Sessions.Results` | resultado e erros |
| `Sessions.Transactions` | actions, estados, etapas e os executores que conduzem a transação |
| `Extensibility` | as portas que o consumidor implementa |
| `Internal` | o que não é público, uma pergunta por pasta: abertura da sessão, etapas, catálogo, portas internas, regras puras e o adaptador de banco |

## Composição

O host liga as options da configuração e as entrega prontas ao motor:

```csharp
var options = builder.Configuration.GetSection("Bks").Get<BksEngineOptions>()!;
builder.Services.AddBksEngine(options);
```

`TenantId` é obrigatório. As outras options têm padrão:

| Option | Padrão |
|---|---|
| `Database` | `PostgreSql` |
| `ExecutionTimeout` | 5 minutos |
| `ConnectionSecretName` | `"ConnectionString"` |
| `Secrets` | vazio |
| `DefaultFailureMessage` | `"Transação não concluída"` |
| `DefaultFailureCode` | `60999` (`BksErrorCodes.TransactionNotCompleted`), entre 60000 e 69999 |

Option inválida, ou uma segunda chamada de `AddBksEngine`, lança `BksCompositionException` na subida. A
composição não abre conexão nem cria provider de telemetria.

Cada porta tem um padrão e uma troca, encadeada em `AddBksEngine`. A troca aceita o tempo de vida que o
consumidor declarar, `Scoped` por padrão:

| Porta | Padrão | Troca |
|---|---|---|
| `IBksSecretProvider` | os segredos de `Secrets`, em memória | `AddBksSecretProvider<T>()` |
| `IBksIdentityResolver` | o host confiável: aceita o `UserId` do cabeçalho | `AddBksIdentityResolver<T>()` |
| `IBksReferenceDateProvider` | nenhum: a data fica nula | `AddBksReferenceDateProvider<T>()` |
| `IBksAuthorizer` | o host confiável: autoriza tudo | `AddBksAuthorizer<T>()` |

```csharp
builder.Services.AddBksEngine(options)
    .AddBksSecretProvider<VaultSecretProvider>()
    .AddBksIdentityResolver<TokenIdentityResolver>()
    .AddBksReferenceDateProvider<CalendarDateProvider>();
```

A string de conexão vem só da porta de segredo. O segredo chega como `BksSecret`, que devolve `***` em
`ToString()`; o valor sai só por `Reveal()`.

Cada transação é registrada pelo código, também encadeada em `AddBksEngine`. O registro declara a
fábrica do envelope e o executor:

```csharp
builder.Services.AddBksEngine(options)
    .AddBksTransaction<CreateNoteInput, CreateNoteEnvelope, CreateNoteOutput>(
        "SAMPLE.NOTE", note => note
            .Envelope((seed, input) => new CreateNoteEnvelope(seed, input))
            .Executor<CreateNoteExecutor>());
```

A fábrica recebe a semente e a entrada e só monta o envelope, sem I/O. O executor precisa derivar da
base do mesmo envelope e da mesma saída; o compilador recusa outro. Ele entra no contêiner como `Scoped`,
uma instância por sessão, e recebe pelo construtor as portas da aplicação.

O registro sem `.Envelope`, sem `.Executor<T>()` ou com um código já registrado lança
`BksCompositionException` na subida, com o código na mensagem. Log, idempotência e onde mora a regra não
se declaram aqui: vêm da linha do catálogo do código.

## Sessão

Uma sessão por unidade de trabalho. O host monta o cabeçalho, abre a sessão e a descarta com
`await using`, o que fecha o escopo do contêiner.

Numa Minimal API, o cabeçalho vem da requisição:

```csharp
app.MapPost("/wallet/session", async (HttpRequest request, IBksSessionFactory sessions, CancellationToken ct) =>
{
    var header = new BksRequestHeader(
        request.Headers["X-Device-Id"].ToString(),
        "wallet",
        request.Headers["X-User-Id"].ToString(),
        approverId: null,
        credential: null,
        headers: null);

    var opened = await sessions.OpenAsync(header, ct);
    if (!opened.IsSuccess)
    {
        var errors = opened.Errors.Select(error => new { error.Code, Type = error.Type.ToString(), error.Message });
        return Results.Json(new { Errors = errors }, statusCode: 422);
    }

    await using var session = opened.Value!;
    return Results.NoContent();
});
```

Num Worker, o serviço monta o próprio cabeçalho, com o usuário dele, e abre uma sessão por unidade de
trabalho:

```csharp
public sealed class SettlementWorker(IBksSessionFactory sessions) : BackgroundService
{
    private static readonly BksRequestHeader Header =
        new("settlement-worker", "batch", "svc-settlement", approverId: null, credential: null, headers: null);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var opened = await sessions.OpenAsync(Header, ct);
            if (opened.IsSuccess)
            {
                await using var session = opened.Value!;
                // a unidade de trabalho usa session.Identity, session.CorrelationId e session.ReferenceDate
            }

            await Task.Delay(TimeSpan.FromMinutes(1), ct);
        }
    }
}
```

As saídas públicas devolvem `BksResult<T>`, com o valor ou a coleção de `BksError`. Falha de validação,
de identidade ou de infraestrutura volta como resultado, não como exceção. Na falha, `Errors` traz o
erro técnico e, em seguida, o reportável com `DefaultFailureCode` e `DefaultFailureMessage`. O que
mostrar ao cliente é decisão do host.

| Código | Quando |
|---|---|
| `40001` | `DeviceId` vazio |
| `70001` | identidade recusada ou de outro tenant |
| `52001` | string de conexão indisponível |
| `52002` | string de conexão recusada pela política do banco |
| `52003` | data de referência indisponível |
| `50001` | falha inesperada numa porta |

A política do PostgreSQL exige SSL (Secure Sockets Layer) na string de conexão, salvo quando todo host
é `localhost` ou `127.0.0.1`.

## A transação: envelope, executor e mensagem

Uma transação do consumidor tem três peças, todas em `Bks.Engine.Sessions.Transactions`: o envelope, a
mensagem e o executor. O motor as conduz na ordem fixa `Validate`, regra, `Execute` e `Confirm`.

**O envelope** deriva de `BksTransactionEnvelope<TOut>` e diz a mensagem que cada action leva à `spt`.
O construtor recebe a `BksEnvelopeSeed`, que o motor entrega à fábrica com o contexto da transação e o
código. Só `ToInputMessage` é obrigatório:

```csharp
public sealed class CreateNoteEnvelope(BksEnvelopeSeed seed, CreateNoteInput input)
    : BksTransactionEnvelope<CreateNoteOutput>(seed)
{
    public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { input.Text });
}
```

O `Confirm` leva, por padrão, a saída do `Execute`. O `Cancel` leva
`{ "compensation": true, "error": { "type", "code", "message", "source" } }`, com o erro que causou a
compensação.

**A mensagem** nasce só por `BksActionMessage.From<T>(body)`, com `T` não nulo. O motor a serializa uma vez, com as opções web
do `System.Text.Json`, e o mesmo JSON vai à `spt` e ao log. `From` lança `ArgumentException` com texto e
com o próprio envelope: os dois produziriam um JSON que a `spt` não espera.

**O executor** deriva de `BksTransactionalExecutor<TEnvelope, TValidation, TOut>`, a única base que o
consumidor deriva, para gravação e para consulta. Só `ApplyRuleAsync` é obrigatório. Cada action recebe
um `BksSptCall<T>`, a chamada à `spt` já amarrada a ela, e o corpo padrão é chamá-la:

```csharp
public sealed class CreateNoteExecutor : BksTransactionalExecutor<CreateNoteEnvelope, NoteCheck, CreateNoteOutput>
{
    protected override Task<BksResult<NoteCheck>> ApplyRuleAsync(
        CreateNoteEnvelope envelope, NoteCheck validation, CancellationToken ct) =>
        Task.FromResult(BksResult<NoteCheck>.Success(validation));
}
```

Esse executor grava só com o `ApplyRuleAsync`: as quatro actions ficam no padrão, e a `spt` faz o resto. A
consulta deriva da mesma base, e o `ApplyRuleAsync` dela só devolve o que o `Validate` trouxe:

```csharp
public sealed class ReadNoteExecutor : BksTransactionalExecutor<ReadNoteEnvelope, ReadNoteOutput, ReadNoteOutput>
{
    protected override Task<BksResult<ReadNoteOutput>> ApplyRuleAsync(
        ReadNoteEnvelope envelope, ReadNoteOutput validation, CancellationToken ct) =>
        Task.FromResult(BksResult<ReadNoteOutput>.Success(validation));
}
```

`ValidateAsync`, `ExecuteAsync`, `ConfirmAsync` e `CancelAsync` são `virtual` e podem ser sobrescritas.
A ação que sobrescreve chama a `spt` uma vez só. A segunda chamada não chega ao banco e falha a ação com
`Infrastructure` `50202`. O `ExecuteAsync`, o `ConfirmAsync` e o `CancelAsync` que devolvem sucesso sem
chamar a `spt` viram `Infrastructure` `50201`; o `ValidateAsync` pode não chamar. A saída da transação é a
do `Confirm` e, quando ela vem vazia, a do `Execute`.
O contexto da transação, `BksTransactionContext`, é imutável e não traz retorno da `spt`. O NSU (número sequencial único) que o
log gera no `Execute` volta em `BksResult<T>.TransactionSeqLogId`. O campo de mesmo nome no contexto vem
nulo na execução e, na decisão sobre uma pendente, traz o NSU do `BksTransactionKey`.

### Executar agora, decidir depois

`ExecutePendingAsync` valida, aplica a regra e executa, e para antes do `Confirm`. O código precisa gravar
log; sem `writes_log`, recusa com `Contract` `40011`. O sucesso traz a saída do `Execute` e o NSU, e com
idempotência a chave fica aguardando decisão: o reenvio dela devolve a mesma saída.

A decisão vem depois, pela mesma sessão ou por outra com o mesmo cabeçalho:

```csharp
var pending = new BksTransactionKey(result.TransactionSeqLogId!.Value, "SAMPLE.NOTE");
var confirmed = await session.ConfirmPendingAsync<NoteOutput>(pending, idempotencyKey, ct);
var cancelled = await session.CancelPendingAsync<NoteOutput>(pending, idempotencyKey, ct);
```

| Situação | Resposta |
|---|---|
| pendente | confirma, ou cancela com a causa `Business` `60705` |
| decisão repetida | o desfecho da primeira vez, sem chamar a `spt` |
| cabeçalho diferente do da execução | `Business` `60700`, com o nome do campo |
| sem pendente com esse NSU e código, ou cancelar a confirmada, ou confirmar a estornada | `Business` `60701` |
| confirmar a cancelada | `Business` `60702` |
| `rehydrate` que devolve nulo | `Business` `60704` |
| código sem `writes_log` | `Contract` `40011` |
| cancelar a estornada | `Business` `60703` |

Para remontar o envelope, a decisão usa a fábrica do registro. Com
`Envelope(create, rehydrate)`, chama `rehydrate` com a semente e um `BksRecordedExecution`, que lê a entrada e
a saída gravadas no `Execute`; nulo recusa com `60704`. Sem `rehydrate`, chama `create` com a entrada
gravada. A falha da decisão não compensa: a transação segue pendente, e pode ser decidida de novo.

A autorização é a porta `IBksAuthorizer`: recebe a identidade, o código e a máscara de actions pedida, e
devolve `BksResult<bool>`.

### Depois da execução: quatro rotas e um estado

Quatro rotas da sessão cuidam da transação depois que ela executou: `RecoverAsync`, `RecoverByKeyAsync`,
`CloseUnknownAsync` e `ReverseAsync`. As três primeiras nunca chamam a `spt`.

| Rota | Para que serve | O que grava | Recusas próprias |
|---|---|---|---|
| `RecoverAsync` | apura o estado pelo NSU e pelo código | nada | `60706` |
| `RecoverByKeyAsync` | apura o estado pela chave de idempotência e pelo código | nada | `60706` |
| `CloseUnknownAsync` | encerra a chave presa de uma execução que nunca gravou | a chave, com a causa `60708` | `60707`, `60700`, `40007` |
| `ReverseAsync` | estorna a transação confirmada | o log e a marca na original, pela `spt` de estorno | `60600` a `60603`, `40012`, `40013` |

As quatro recusam com `40011` o código sem `writes_log`, porque sem log não há o que apurar, encerrar ou
estornar. As três de leitura e encerramento passam pela mesma autorização da execução do código.

O estado devolvido é um `BksTransactionState`, e o `Status` é um dos valores de `BksStatus`. As actions
permitidas vêm só do estado, sem olhar o relógio nem o registro do consumidor:

| `Status` | Quando | Actions permitidas |
|---|---|---|
| `Executing` | a chave está em andamento, dentro do tempo limite do código, ou o tempo limite é zero | nenhuma |
| `ExecutionUnknown` | a chave está em andamento além do tempo limite e não há linha no log | `Close` |
| `Executed` | o `Execute` gravou e a decisão não veio | `Confirm` e `Cancel` |
| `Confirmed` | a transação foi confirmada | `Reverse` |
| `Reversed` | a confirmada foi estornada | nenhuma |
| `Cancelled` | a transação foi cancelada, ou a chave falhou antes de gravar | nenhuma |
| `CompensationFailed` | o `Cancel` da compensação falhou e a transação segue gravada | nenhuma |

O valor `Pending` existe no enum, mas a recuperação nunca o devolve: a chave aberta antes do `Execute` e a
chave durante a `spt` não se distinguem pelo que o banco grava, e as duas saem como `Executing`. A action
`Reverse` aparece na confirmada mesmo sem código de estorno registrado para ela; nesse caso, o
`ReverseAsync` recusa na hora com `40013`.

### Recuperar o estado

`RecoverAsync` apura o estado de uma transação pelo `BksTransactionKey`, e `RecoverByKeyAsync`, pelo código e
pela chave de idempotência. A resposta traz o `Status`, o cabeçalho da execução, o gravado, os passos da
trilha da chave e as actions permitidas.

```csharp
var state = await session.RecoverAsync(new BksTransactionKey(nsu, "SAMPLE.NOTE"), ct);
var byKey = await session.RecoverByKeyAsync("SAMPLE.NOTE", idempotencyKey, ct);
```

Com linha no log, o estado sai do log e da trilha. A pendente sem marca é `Executed`, ou `CompensationFailed`
quando o último passo da trilha é um `Cancel` com `50204`. A confirmada é `Confirmed`, e a que tem a marca
de estorno é `Reversed`, com o `ReversalTransactionId` preenchido no estorno por transação e nulo no
estorno automático da compensação. Sem linha no log, o estado sai da chave e da idade dela, medida com o
relógio do banco contra o tempo limite do código no catálogo.

O cabeçalho traz usuário, dispositivo, aprovador, canal e chave. Sem linha no log, vem da chave, e o
aprovador fica nulo. O gravado, um `BksRecordedExecution`, lê a entrada e a saída do `Execute` só quando
`ReadInput<T>()` ou `ReadOutput<T>()` é chamado, e fica nulo sem linha no log. Cada passo da trilha traz a
action, o estado da chave depois da chamada, o código, a mensagem e o instante, sem payload.

A transação inexistente, a de outro código e a de outro tenant recusam com `Business` `60706`, sem dizer
qual dos três casos houve. Na busca pela chave, a mensagem diz "chave" e nunca traz o valor dela. O código
sem `writes_log` recusa com `Contract` `40011`.

A órfã do modo completo, que caiu entre o `Execute` e o `Confirm`, aparece como `Executed` e é decidida
pelas mesmas `ConfirmPendingAsync` e `CancelPendingAsync` da pendente.

**A linha de log sem chave tem uma limitação.** O código sem `uses_idempotency` não tem trilha, e o `Cancel`
que falhou na compensação não deixa rastro. O log fica pendente e sem marca, e o estado devolvido é
`Executed`, com `Confirm` e `Cancel` permitidos, e não `CompensationFailed`. Quem precisa distinguir esse
caso tem de declarar a idempotência no código.

### Encerrar a execução desconhecida

`CloseUnknownAsync` encerra a chave presa de uma execução cujo desfecho se perdeu, e só a sessão do mesmo
usuário e dispositivo que a abriu consegue. A resposta é o `BksTransactionState` depois de encerrar, com o
status `Cancelled`.

```csharp
var closed = await session.CloseUnknownAsync("SAMPLE.NOTE", idempotencyKey, ct);
```

**Encerre só quando a recuperação devolve `ExecutionUnknown`.** Sem o encerramento, o reenvio da chave presa
recebe `40010` para sempre. O fluxo é do worker do host: ele varre as chaves órfãs, chama
`RecoverByKeyAsync` e, quando o estado é `ExecutionUnknown` com a action `Close`, chama o encerramento.
Quando o estado é `Executed`, a execução gravou, e a saída é decidir a pendente, não encerrar.

Só passa a execução desconhecida: o estado em andamento dentro do tempo limite, qualquer transação com linha
no log e a chave já encerrada recusam com `Business` `60707`, que nomeia o estado. O usuário ou o
dispositivo diferente recusa com `60700`, e a chave nula ou vazia, com `40007`. Depois de encerrar, o reenvio
da chave por `ExecuteAsync` devolve `60708`.

A `spt` atrasada, de uma aplicação que caiu mas cujo `CALL` ainda rodava no banco, não grava depois do
encerramento: a etapa 1 do `Execute` só insere a linha com a chave em andamento, e o template recusa com
`60708`. No sentido inverso, a `spt` que grava a linha antes da conclusão faz o encerramento recusar com
`60707`, porque a conclusão confere sob lock que a chave não tem linha no log.

### Estornar uma transação confirmada

`ReverseAsync` estorna a original confirmada por um código de estorno, que o registro liga ao código que ele
desfaz. O estorno executa e confirma numa requisição, e não existe estorno no modo pendente.

Para registrar um código de estorno, siga quatro passos:

1. registre o código original primeiro, porque a ligação é conferida em `AddBksTransaction`;
2. registre o código de estorno com `.Reverses("{código original}")`;
3. cadastre o código de estorno no catálogo com `writes_log` ligado, e a `spt` própria dele;
4. na `spt`, leia o NSU da original em `p_context ->> 'reversal_of'`, grave a linha com o `reversal_of` e marque a
   original pela `bks.spx_reverse_transaction` no `Execute`.

```csharp
services.AddBksTransaction<PaymentIn, PaymentEnvelope, PaymentOut>("WALLET.PAYMENT", ...);
services.AddBksTransaction<PaymentIn, ReversalEnvelope, PaymentOut>("WALLET.PAYMENT.REVERSAL", reversal => reversal
    .Envelope(...).Executor<ReversalExecutor>().Reverses("WALLET.PAYMENT"));

var reversed = await session.ReverseAsync<PaymentIn, PaymentOut>(
    "WALLET.PAYMENT.REVERSAL", new BksTransactionKey(nsu, "WALLET.PAYMENT"), input, idempotencyKey, ct);
```

O código de estorno só roda pelo `ReverseAsync`, e o `ReverseAsync` só roda código de estorno. O motor confere
a original antes de chamar a `spt`. As recusas têm origem `Engine`: `60600` para a que não existe, é de
outro código ou de outro tenant, `60601` para a que é um estorno, `60602` para a não confirmada e `60603` para a já
estornada. O código de estorno por `ExecuteAsync` ou `ExecutePendingAsync`, e o `ReverseAsync` de código sem ligação, recusam com
`40013`; o código do `BksTransactionKey` diferente do ligado recusa com `40012`.

A `spt` recebe o NSU da original em `reversal_of` no `p_context`, e o `BksTransactionContext.ReversalOf` o traz
ao executor. A `spt` continua guardando sob lock: se a original mudou entre a leitura do motor e a chamada, ela
recusa com as mesmas razões, com origem `Spt`. A falha depois do `Execute` compensa com o `Cancel`, que desfaz a
marca. A linha do estorno cancelado fica no log e libera a original para um novo estorno. O reenvio da chave de um estorno concluído devolve a
primeira resposta.

O estorno exige autorização do código de estorno, e não a do original, e não exige o cabeçalho da original: é
uma transação nova, normalmente de outro operador. A linha de log sem chave é estornada como qualquer outra,
porque a original é achada pelo NSU.

A ligação é conferida em `AddBksTransaction`: o código ligado a si mesmo, a outro código de estorno ou a
código não registrado recusa com `BksCompositionException`. Dois códigos de estorno podem desfazer o mesmo original.

### Chamar a transação

A sessão executa a transação pelo código, com a entrada, a chave de idempotência e o token:

```csharp
await using var session = (await factory.OpenAsync(header, ct)).Value!;
var result = await session.ExecuteAsync<CreateNoteInput, CreateNoteOutput>("SAMPLE.NOTE", input, "k-1", ct);
```

A chave é obrigatória só quando a linha do catálogo do código declara `uses_idempotency`. Nesse caso,
chave nula, vazia ou só com espaços recusa com `Contract` `40007`. No código sem idempotência, a chave
informada é ignorada. Toda falha traz o erro técnico primeiro e, por último, o `Business` padrão das
options, salvo quando já há um `Business`.

Cada código do motor tem uma constante em `BksErrorCodes`, e o consumidor trata o código por ela:

```csharp
if (!result.IsSuccess && result.Errors.Any(error => error.Code == BksErrorCodes.IdempotencyKeyAlreadyRegistered))
{
    return Results.Conflict();
}
```

O motor confere a mensagem de `ToInputMessage` contra o `input_schema` do catálogo. O corpo que não bate
com o schema, por propriedade que falta, que sobra ou de tipo errado, recusa com `Contract` `40004`. O
payload que viola o schema recusa com um `Contract` `40005` por violação, e o schema que não se lê, com
`Infrastructure` `50102`. O nome conferido é o que o serializador escreve, `[JsonPropertyName]` incluído.

A linha do catálogo do código declara três colunas, e cada uma muda a condução:

| Coluna | Ligada | Desligada |
|---|---|---|
| `writes_log` | o `Execute`, o `Confirm` e o `Cancel` levam o bit de log, e o `TransactionSeqLogId` volta no resultado | a `spt` recebe só a action, e o `TransactionSeqLogId` sai nulo |
| `uses_idempotency` | a chave é consultada e registrada antes do `Validate`; a chave já usada devolve a resposta da primeira chamada | a chave não é lida nem gravada, nem o cache |
| `rule_in_spt` | o motor não chama o `ApplyRuleAsync`, e a `spt` aplica a regra | a regra é do `ApplyRuleAsync` |

O motor avisa a `spt` do modo da regra em toda chamada, pelo `p_context` `{"bks": {"rule_in_spt": …}}`. No
código com idempotência, a falha antes do commit do `Execute` conclui a chave com o primeiro erro.

O `AddBksEngine` registra o adaptador PostgreSQL do catálogo, da chave e do runner. A falha do banco
chega tipada: procedure inexistente é `Infrastructure` `50103`, tempo limite da `spt` esgotado é `50104`,
e as demais falhas do banco, a conexão recusada inclusive, são `50105`, sem a mensagem do banco.

A saída da `spt` no `Execute` e no `Confirm` é conferida contra o `output_schema` do catálogo. A saída
que viola o schema vira `Infrastructure` `50107`.

### Reenvio e cache

**O reenvio de uma chave concluída devolve a resposta da primeira chamada**, igual e sem marca, e não
executa nada. Ele não chama o executor nem a `spt` e não grava log nem chave. A autorização, o catálogo e
o contrato da entrada rodam antes, como em toda chamada. O resultado é o mesmo `BksResult<T>` da primeira
vez:

| A chave está | O reenvio recebe |
|---|---|
| concluída com sucesso | o mesmo valor, desserializado dos dados brutos que a `spt` devolveu, e o mesmo `TransactionSeqLogId` |
| concluída com erro | o mesmo erro, com natureza, código, mensagem, fonte e origem, e o `Business` padrão quando a primeira resposta o tinha |
| em andamento | `Contract` `40010`, `BksErrorCodes.ExecutionInProgress` |
| aguardando a decisão de confirmar ou cancelar | a saída do `Execute` e o mesmo `TransactionSeqLogId` |

A chave fica em andamento enquanto a primeira chamada roda. Ela também fica assim depois do tempo
esgotado no `Execute` ou no `Confirm`, até a recuperação apurar o desfecho pelo log. O reenvio de uma chave
concluída com sucesso, se os dados brutos não desserializam no `TOut`, recusa com `Infrastructure` `50106`.

O `Contract` `40008`, `BksErrorCodes.IdempotencyKeyAlreadyRegistered`, sobra para dois casos. O primeiro
é a corrida: duas chamadas leem a chave ausente ao mesmo tempo, e a que pede o "em andamento" depois é
recusada. O segundo é a chave já usada por outro código de transação.

**A chave é de quem a gera e a encaminha ao motor.** O motor só a registra e confere; ele não a prende ao
usuário. O reenvio da mesma chave por outro usuário do mesmo canal devolve a resposta da primeira chamada,
depois de a autorização liberar o código. Por isso a chave precisa ser imprevisível e própria de quem a
usa, como um GUID (identificador global único) gerado pelo cliente a cada operação.

O consumidor pode pôr um cache na frente do banco, implementando `IBksIdempotencyCache`. O motor consulta
o cache antes do banco e nunca grava nele. Quem aquece o cache é o consumidor, com o desfecho final que
recebeu:

```csharp
services.AddBksIdempotencyCache<RedisIdempotencyCache>();               // não crítico
services.AddBksIdempotencyCache<RedisIdempotencyCache>(critical: true); // crítico
```

O cache tem uma operação, `FindAsync`, que recebe um `BksIdempotencyLookup`. A consulta traz o tenant, o
canal, a chave e o código da transação, e o cache acha a entrada pelos quatro. A resposta é uma de três:

- a entrada, um `BksIdempotencyEntry` montado por `Succeeded(transactionId, rawData)` ou
  `Failed(transactionId, error)`, que o motor devolve como reenvio;
- sucesso com `null`, quando o cache não tem a chave; o motor vai ao banco;
- falha, quando o cache está fora do ar. A exceção lançada pelo cache conta como falha, salvo o
  cancelamento da chamada, que segue relançado.

A entrada só expressa desfecho final: a chave em andamento ou aguardando decisão vai sempre ao banco.
Quando o cache falha, o cache não crítico deixa a etapa seguir pelo banco, com a mesma resposta que o
banco daria. O crítico recusa antes de executar, com `Infrastructure` `50301`,
`BksErrorCodes.CriticalIdempotencyCacheFailed`, sem tocar a chave. Registrar o cache duas vezes é
`BksCompositionException` na subida.

O contrato do cache é este: ele pode esquecer uma chave, nunca responder diferente do banco. O sucesso
gravado muda uma única vez, quando o estorno automático do pós-processamento crítico leva a chave a erro,
e acompanhar essa mudança é de quem aquece.

A suíte de conformidade confere esse contrato. Ela é código-fonte, a classe abstrata
`IdempotencyCacheConformance`, em `tests/Bks.Engine.Tests/Contracts/`. Quem escreve o adapter copia a
classe para a própria suíte, herda dela e implementa três membros: criar o cache, aquecer uma entrada e
derrubar o cache. Os casos conferem a chave ausente, o sucesso e o erro aquecidos, as quatro partes da
consulta e o cache derrubado, que devolve falha sem lançar.

### Compensação

A base compensa sozinha. Quando algo falha depois de o `Execute` commitar, ela chama o `CancelAsync`, e o
executor do consumidor não escreve `try` nem `catch` para isso. Vale em toda transação, consulta
inclusive. Disparam a compensação:

- a falha que o `ExecuteAsync` devolve depois de chamar a `spt`;
- a saída do `Execute` fora do `output_schema`;
- a recusa da `spt` no `Confirm`, ou a falha que o `ConfirmAsync` devolve.

O `Cancel` leva a máscara `24` no código com `writes_log` e `8` no código sem, o `transaction_id` do
`Execute` e a mensagem de `ToCancelMessage(cause)`, em que a causa é o primeiro erro da falha. A resposta
continua sendo a falha que motivou a compensação, com o `TransactionSeqLogId` quando houver. Se o `Cancel`
falha, a coleção ganha um `Infrastructure` `50204`, e a trilha da chave ganha o passo `Cancel` com esse código.

A base não compensa em três casos:

- a falha da própria `spt` do `Execute`, porque o `ROLLBACK` dela já desfez tudo;
- o tempo esgotado no `Execute` ou no `Confirm`, porque o motor não sabe se a `spt` commitou. A resposta
  é `50104`, e a chave fica em 1;
- a saída do `Confirm` fora do `output_schema`, porque o `Confirm` já commitou. A resposta é `50107`.

Quando a chamada é cancelada entre o `Execute` e o `Confirm`, a base chama o `CancelAsync` com um token
que não está cancelado e depois deixa a `OperationCanceledException` seguir. A causa passada ao `Cancel` é o
`Infrastructure` `50203`, `BksErrorCodes.CallCancelledBeforeConfirm`, e não o `Business` padrão das
options. A exceção do executor no mesmo intervalo também compensa, com a causa `50002`, que é também a
resposta.

## Telemetria

A fonte e o medidor do motor se chamam `Bks.Engine`, os dois em `BksDiagnostics`. O motor não cria
provider: o host liga a fonte e o medidor no provider dele. Com o provider ligado, a abertura da sessão
emite o span `bks.session.open`, o filho `bks.session.secret` e o histograma
`bks.session.open.duration`, com o desfecho `Success` ou `Failure`. Cada nome é uma constante de
`BksDiagnostics`. Usuário, dispositivo, aprovador, credencial e segredo não entram em span nem em
métrica.

O trace de uma transação começa em `bks.transaction.execute`. Abaixo dele vêm `bks.catalog.resolve`, a
leitura do catálogo, e `step.40`, o executor, com um `bks.spt.exec` por chamada de `spt`, a do `Cancel`
inclusive. Cada `bks.spt.exec` traz a `spt` em `bks.procedure` e a action em `bks.transaction.action`. No
código com idempotência, o trace ganha `step.20` e, dentro dele, `bks.idempotency.check`, com a chave e o
desfecho que a consulta achou; no código sem idempotência, os dois não aparecem. O mesmo span marca
`bks.idempotency.replay` quando a resposta é de uma chamada anterior, venha do cache ou do banco. Com
cache registrado, ele marca também `bks.idempotency.cache.outcome`, com `hit`, `miss` ou `failed`. A
falha do cache vira um evento `bks.error` com o código do erro ou o tipo da exceção, sem a mensagem, que
pode trazer endereço e credencial do cliente de cache. O span que falha termina
em erro. Payload, saída e senha não entram em span.

## As guardas de arquitetura

`dotnet test` roda, junto dos testes do motor, doze guardas que conferem a estrutura:

- cada pasta só usa o que o papel dela permite, e o driver de banco fica no adaptador;
- porta é assíncrona, e a superfície pública fica nas seis áreas, com o prefixo `Bks`;
- só entra pacote aprovado em `docs/canonical/PACOTES.md`, na versão escrita;
- todo tipo público consta de `docs/canonical/VOCABULARIO.md`, e todo membro público consta de
  `tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` e tem documentação XML;
- comentário tem até cinco linhas, sem marca de severidade nem ponteiro para documento, no C# e no SQL do
  motor;
- código de erro do motor nasce da constante de `BksErrorCodes`, nunca de número solto;
- todo `await` do motor leva `ConfigureAwait(false)`;
- tipo interno mora em `Internal/`, e a árvore de testes espelha a de código.

Quem acrescenta tipo, membro público ou pacote atualiza o documento ou a lista na mesma mudança; senão a
guarda reprova.

## Stack

.NET 10 · `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.14 ·
`OpenTelemetry.Api.ProviderBuilderExtensions` 1.19.1 · `Npgsql` 10.0.3 · `NJsonSchema` 11.6.1 ·
`Dapper` 2.1.89 · xUnit v3 com `Assert` nativo.
