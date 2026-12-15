# Bks.Engine

Componente .NET 10 que padroniza o fluxo transacional de APIs e serviços sobre banco relacional,
falando com o banco só por stored procedure. É biblioteca: não tem host nem ponto de entrada.

Este arquivo é o guia de uso. Ao lado dele ficam o `DEBUG.md`, para investigar uma falha pelo código de erro,
pelo trace ou pela chave; o `CHANGELOG.md`, com o que muda em cada versão; e o `ARCHITECTURE.md`, com o porquê
de cada decisão.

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

## Publicação

Cada versão sai de uma tag `vX.Y.Z` com o pacote `Bks.Engine` e o arquivo `bks-engine-sql-X.Y.Z.tar.gz`, que
traz `app/sql/README.md` e a pasta `postgresql/`, `migrations/` incluída. O pacote vai ao GitHub Packages, e o
pacote, os símbolos e o arquivo de scripts ficam anexados à release da mesma tag no GitHub. Pacote e scripts
saem sempre com a mesma versão, e a tag precisa ser igual à `Version` do `Bks.Engine.csproj`.

Para instalar, adicione o feed `https://nuget.pkg.github.com/fabiobackside-code/index.json`, com um token que
leia pacotes, e baixe o arquivo de scripts da release da versão que você referencia. O `.gitlab-ci.yml` da
raiz ficou de uma decisão anterior e não roda no GitHub.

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

No deploy, a base tem dois papéis: o dono instala os scripts e roda `CALL bks.spx_grant_runtime('papel')`, e a
string de conexão da aplicação usa o papel de runtime, que só lê as tabelas do motor e grava por ele. O
`app/sql/README.md` descreve o que a procedure concede.

| Área | Papel |
|---|---|
| `Hosting` | o que o consumidor configura: registro do motor, options, troca das portas |
| `Diagnostics` | nomes da fonte de tracing e do medidor |
| `Sessions` | sessão, cabeçalho e identidade |
| `Sessions.Results` | resultado e erros |
| `Sessions.Transactions` | actions, estados, etapas e os executores que conduzem a transação |
| `Extensibility` | as portas que o consumidor implementa |
| `Internal` | o que não é público, uma pergunta por pasta: abertura da sessão, etapas, catálogo, portas internas, regras puras e o adaptador de banco |

## Como ler os tópicos de uso

Cada tópico de uso segue o mesmo roteiro: a **situação** em que ele serve, **o que fazer**, **o que o motor
faz** em resposta, um **exemplo** e o **limite**, o que o motor recusa ou não garante. Os exemplos usam só a
superfície pública do pacote; os nomes `Payment*`, `Balance*` e `CalendarReferenceDate` vêm da API de exemplo.

## Composição

**Situação.** O host vai usar o motor e precisa registrá-lo no contêiner de injeção de dependência, com as
options, as portas que quer trocar e as transações que vai chamar.

**O que fazer.** Ligue as options da configuração e entregue-as prontas ao `AddBksEngine`. Encadeie nele a
troca das portas e o registro de cada transação com `AddBksTransaction`.

**O que o motor faz.** `TenantId` é obrigatório. As outras options têm padrão:

| Option | Padrão |
|---|---|
| `Database` | `PostgreSql` |
| `ConnectionSecretName` | `"ConnectionString"` |
| `Secrets` | vazio |
| `DefaultFailureMessage` | `"Transação não concluída"` |
| `DefaultFailureCode` | `60999` (`BksErrorCodes.TransactionNotCompleted`), entre 60000 e 69999 |

Cada porta tem um padrão e uma troca, encadeada em `AddBksEngine`. A troca aceita o tempo de vida que o
consumidor declarar, `Scoped` por padrão:

| Porta | Padrão | Troca |
|---|---|---|
| `IBksSecretProvider` | os segredos de `Secrets`, em memória | `AddBksSecretProvider<T>()` |
| `IBksIdentityResolver` | o host confiável: aceita o `UserId` do cabeçalho | `AddBksIdentityResolver<T>()` |
| `IBksReferenceDateProvider` | nenhum: a data fica nula | `AddBksReferenceDateProvider<T>()` |
| `IBksAuthorizer` | o host confiável: autoriza tudo | `AddBksAuthorizer<T>()` |

A string de conexão vem só da porta de segredo. O segredo chega como `BksSecret`, que devolve `***` em
`ToString()`; o valor sai só por `Reveal()`.

O registro da transação declara a fábrica do envelope e o executor. A fábrica recebe a semente e a entrada e
só monta o envelope, sem I/O. O executor precisa derivar da base do mesmo envelope e da mesma saída; o
compilador recusa outro. Ele entra no contêiner como `Scoped`, uma instância por sessão, e recebe pelo
construtor as portas da aplicação. Log, idempotência e onde mora a regra não se declaram aqui: vêm da linha
do catálogo do código.

**Exemplo.** O `Program.cs` da API de exemplo liga as options e o provedor de data:

```csharp
var options = builder.Configuration.GetSection("Bks").Get<BksEngineOptions>()
    ?? throw new InvalidOperationException("A seção Bks não está na configuração.");
builder.Services.AddBksEngine(options);
builder.Services.AddBksReferenceDateProvider<CalendarReferenceDate>();
```

A troca das portas e o registro de uma transação se encadeiam na mesma chamada:

```csharp
builder.Services.AddBksEngine(options)
    .AddBksSecretProvider<VaultSecretProvider>()
    .AddBksIdentityResolver<TokenIdentityResolver>()
    .AddBksTransaction<CreateNoteInput, CreateNoteEnvelope, CreateNoteOutput>(
        "SAMPLE.NOTE", note => note
            .Envelope((seed, input) => new CreateNoteEnvelope(seed, input))
            .Executor<CreateNoteExecutor>());
```

**Limite.** Option inválida, ou uma segunda chamada de `AddBksEngine`, lança `BksCompositionException` na
subida. O registro sem `.Envelope`, sem `.Executor<T>()`, com etapa repetida ou com um código já registrado
também lança, com o código na mensagem. A composição não abre conexão nem cria provider de telemetria. Ela
também não confere o segredo: o segredo ausente só recusa na abertura da sessão, com `52001`.

## Sessão

**Situação.** Cada unidade de trabalho, uma requisição ou um item de lote, precisa de identidade, correlação
e data de referência antes de chamar uma transação.

**O que fazer.** Monte o `BksRequestHeader`, abra a sessão com `IBksSessionFactory.OpenAsync` e descarte-a
com `await using`, o que fecha o escopo do contêiner. Abra uma sessão por unidade de trabalho.

**O que o motor faz.** A abertura confere o `DeviceId`, resolve a identidade pela porta, confere o tenant,
pede a string de conexão, aplica a política do banco e resolve a data de referência. O primeiro passo que
recusa encerra, e o escopo é descartado antes de o resultado voltar.

A sessão aberta traz `Identity`, `CorrelationId` e `ReferenceDate`, que fica nula sem provedor. A data é lida
uma vez, na abertura, e vale para todas as transações da sessão. A conexão só abre na primeira chamada de
`spt`.

As saídas públicas devolvem `BksResult<T>`, com o valor ou a coleção de `BksError`. Falha de validação, de
identidade ou de infraestrutura volta como resultado, não como exceção. Na falha, `Errors` traz o erro
técnico e, em seguida, o reportável com `DefaultFailureCode` e `DefaultFailureMessage`. O que mostrar ao
cliente é decisão do host.

O `ToString` do cabeçalho não mostra a credencial nem os cabeçalhos extras: a credencial sai como `***`, e
os cabeçalhos, só pela contagem. O cabeçalho pode ir para log sem levar o segredo.

**Exemplo.**

```csharp
var opened = await sessions.OpenAsync(header, ct);
if (opened.IsSuccess)
{
    await using var session = opened.Value!;
    // a unidade de trabalho usa session.Identity, session.CorrelationId e session.ReferenceDate
}
```

**Limite.** A abertura recusa com estes códigos:

| Código | Natureza | Quando |
|---|---|---|
| `40001` | `Contract` | `DeviceId` vazio ou só com espaços |
| `70001` | `Security` | identidade recusada ou de outro tenant |
| `52001` | `Infrastructure` | string de conexão indisponível |
| `52002` | `Infrastructure` | string de conexão recusada pela política do banco |
| `52003` | `Infrastructure` | data de referência indisponível |
| `50001` | `Infrastructure` | falha inesperada numa porta |

Usuário ausente, credencial recusada e tenant divergente dão o mesmo `70001`, com a mesma mensagem: a resposta
não diz qual verificação falhou. A política do PostgreSQL exige SSL (Secure Sockets Layer) na string de
conexão, salvo quando todo host é `localhost` ou `127.0.0.1`. A sessão atende uma chamada por vez: a segunda,
enquanto a primeira corre, recusa com `Contract` `40009`.

### Numa Minimal API

**Situação.** Uma rota HTTP executa uma transação: o cabeçalho da sessão vem da requisição, e a resposta HTTP
sai do `BksResult<T>`.

**O que fazer.** Monte o cabeçalho com os cabeçalhos HTTP, abra a sessão dentro da rota e traduza a falha
numa resposta. Mande ao cliente o código, a natureza e a mensagem de cada erro, e a fonte só ao log.

**O que o motor faz.** O motor não conhece HTTP. Ele recebe o `CancellationToken` da requisição, e só o
cancelamento desse token sobe como exceção; o resto volta no resultado.

**Exemplo.** Uma rota mínima, com a recusa em `422`. A API de exemplo faz o mesmo numa rota genérica, em
`Transactions/TransactionEndpoints.cs`, com o cabeçalho montado por `RequestHeaders.ToHeader` e a recusa por
`FailureResults.From`:

```csharp
app.MapPost("/wallet/balance", async (BalanceInput input, HttpRequest request, IBksSessionFactory sessions, CancellationToken ct) =>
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
        return Refused(opened.Errors);
    }

    await using var session = opened.Value!;
    var result = await session.ExecuteAsync<BalanceInput, AccountBalance>("WALLET.BALANCE.GET", input, null, ct);
    return result.IsSuccess ? Results.Ok(result.Value) : Refused(result.Errors);
});

static IResult Refused(IReadOnlyList<BksError> errors) =>
    Results.Json(new { Errors = errors.Select(error => new { error.Code, Type = error.Type.ToString(), error.Message }) }, statusCode: 422);
```

**Limite.** A tradução de código para status HTTP é do host; o motor não sugere nenhuma. A `Source` do erro
diz o tipo e o membro que o criaram, e por isso vai ao span e ao log, nunca ao cliente.

### Num Worker

**Situação.** Um serviço em segundo plano processa lotes, sem requisição HTTP nem usuário externo.

**O que fazer.** Monte um cabeçalho fixo, com o usuário do próprio serviço, e abra uma sessão por unidade de
trabalho, nunca uma sessão para o processo inteiro.

**O que o motor faz.** O mesmo da rota HTTP: identidade, correlação e data por sessão. Como a data é lida na
abertura, a sessão nova a cada unidade de trabalho pega a data do dia.

**Exemplo.**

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

**Limite.** A sessão atende uma chamada por vez, e o worker que processa em paralelo abre uma sessão por
tarefa. O pós-processamento não crítico não tem garantia de terminar quando o processo para. O worker também
é quem varre as chaves presas, como descreve o tópico do encerramento.

## A transação: envelope, executor e mensagem

**Situação.** Uma operação de negócio vive numa `spt`, e o consumidor quer chamá-la como transação do motor,
seja uma gravação, seja uma consulta.

**O que fazer.** Escreva três peças, todas em `Bks.Engine.Sessions.Transactions`: o envelope, a mensagem e o
executor. Registre o envelope e o executor pelo código, como na composição.

**O que o motor faz.** O motor conduz as peças na ordem fixa `Validate`, regra, `Execute` e `Confirm`.

**O envelope** deriva de `BksTransactionEnvelope<TOut>` e diz a mensagem que cada action leva à `spt`. O
construtor recebe a `BksEnvelopeSeed`, que o motor entrega à fábrica com o contexto da transação e o código.
Só `ToInputMessage` é obrigatório. O `Confirm` leva, por padrão, a saída do `Execute`. O `Cancel` leva
`{ "compensation": true, "error": { "type", "code", "message", "source", "origin" } }`, com o erro que causou
a compensação.

**A mensagem** nasce só por `BksActionMessage.From<T>(body)`, com `T` não nulo. O motor a serializa uma vez,
com as opções web do `System.Text.Json`, e o mesmo JSON vai à `spt` e ao log.

**O executor** deriva de `BksTransactionalExecutor<TEnvelope, TValidation, TOut>`, a única base que o
consumidor deriva, para gravação e para consulta. Só `ApplyRuleAsync` é obrigatório. Cada action recebe um
`BksSptCall<T>`, a chamada à `spt` já amarrada a ela, e o corpo padrão é chamá-la. `ValidateAsync`,
`ExecuteAsync`, `ConfirmAsync` e `CancelAsync` são `virtual` e podem ser sobrescritas.

A saída da transação é a do `Confirm` e, quando a `spt` do `Confirm` não devolve payload, a do `Execute`,
também para saída de tipo valor. O NSU (número sequencial único) que o log gera no `Execute` volta em
`BksResult<T>.TransactionSeqLogId`.

O contexto da transação, `BksTransactionContext`, é imutável e não traz retorno da `spt`. O
`TransactionSeqLogId` dele vem nulo na execução e, na decisão sobre uma pendente, traz o NSU do
`BksTransactionKey`.

**Exemplo.** O envelope e o executor de uma gravação:

```csharp
public sealed class CreateNoteEnvelope(BksEnvelopeSeed seed, CreateNoteInput input)
    : BksTransactionEnvelope<CreateNoteOutput>(seed)
{
    public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { input.Text });
}

public sealed class CreateNoteExecutor : BksTransactionalExecutor<CreateNoteEnvelope, NoteCheck, CreateNoteOutput>
{
    protected override Task<BksResult<NoteCheck>> ApplyRuleAsync(
        CreateNoteEnvelope envelope, NoteCheck validation, CancellationToken ct) =>
        Task.FromResult(BksResult<NoteCheck>.Success(validation));
}
```

Esse executor grava só com o `ApplyRuleAsync`: as quatro actions ficam no padrão, e a `spt` faz o resto. A
consulta deriva da mesma base, e o `ApplyRuleAsync` dela só devolve o que o `Validate` trouxe, como o
`BalanceExecutor` da API de exemplo:

```csharp
public sealed class BalanceExecutor : BksTransactionalExecutor<BalanceEnvelope, AccountBalance, AccountBalance>
{
    protected override Task<BksResult<AccountBalance>> ApplyRuleAsync(
        BalanceEnvelope envelope, AccountBalance validation, CancellationToken ct) =>
        Task.FromResult(BksResult<AccountBalance>.Success(validation));
}
```

**Limite.** `From` lança `ArgumentException` com texto e com o próprio envelope: os dois produziriam um JSON
que a `spt` não espera. A action que sobrescreve chama a `spt` uma vez só. A segunda chamada não chega ao
banco e falha a action com `Infrastructure` `50202`. O `ExecuteAsync`, o `ConfirmAsync` e o `CancelAsync` que
devolvem sucesso sem chamar a `spt` viram `Infrastructure` `50201`; o `ValidateAsync` pode não chamar.

### Chamar a transação

**Situação.** A transação está registrada, a sessão está aberta, e o host quer executá-la de ponta a ponta
numa chamada.

**O que fazer.** Chame `ExecuteAsync<TIn, TOut>` com o código, a entrada, a chave de idempotência e o token.
Trate a falha pelo código, com a constante de `BksErrorCodes`, e não pelo número.

**O que o motor faz.** O motor confere, nesta ordem, o registro do código, os tipos, o uso concorrente da
sessão, a autorização, o catálogo, a chave, o contrato da entrada e a validação da entrada. Depois vêm a
guarda da chave e o executor. A primeira recusa encerra a chamada.

A autorização é a porta `IBksAuthorizer`: recebe a identidade, o código e a máscara de actions pedida, e
devolve `BksResult<bool>`. Ela roda antes do catálogo, sem tocar no banco.

O motor confere a mensagem de `ToInputMessage` contra o `input_schema` do catálogo. O nome conferido é o que
o serializador escreve, `[JsonPropertyName]` incluído.

A linha do catálogo do código declara três colunas, e cada uma muda a condução:

| Coluna | Ligada | Desligada |
|---|---|---|
| `writes_log` | o `Execute`, o `Confirm` e o `Cancel` levam o bit de log, e o `TransactionSeqLogId` volta no resultado | a `spt` recebe só a action, e o `TransactionSeqLogId` sai nulo |
| `uses_idempotency` | a chave é consultada e registrada antes do `Validate`; a chave já usada devolve a resposta da primeira chamada | a chave não é lida nem gravada, nem o cache |
| `rule_in_spt` | o motor não chama o `ApplyRuleAsync`, e a `spt` aplica a regra | a regra é do `ApplyRuleAsync` |

O motor avisa a `spt` do modo da regra em toda chamada, pelo `p_context` `{"bks": {"rule_in_spt": …}}`. O
`AddBksEngine` registra o adaptador PostgreSQL do catálogo, da chave e do runner. A saída da `spt` no
`Execute` e no `Confirm` é conferida contra o `output_schema` do catálogo.

Toda falha traz o erro técnico primeiro e, por último, o `Business` padrão das options, salvo quando já há um
`Business`.

**Exemplo.**

```csharp
await using var session = (await factory.OpenAsync(header, ct)).Value!;
var result = await session.ExecuteAsync<CreateNoteInput, CreateNoteOutput>("SAMPLE.NOTE", input, "k-1", ct);

if (!result.IsSuccess && result.Errors.Any(error => error.Code == BksErrorCodes.IdempotencyKeyAlreadyRegistered))
{
    return Results.Conflict();
}
```

**Limite.** A chave é obrigatória só quando a linha do catálogo do código declara `uses_idempotency`. Nesse
caso, chave nula, vazia ou só com espaços recusa com `Contract` `40007`. No código sem idempotência, a chave
informada é ignorada. As demais recusas da chamada:

| Código | Natureza | Quando |
|---|---|---|
| `40002` | `Contract` | o código não tem registro na composição |
| `40003` | `Contract` | `TIn` ou `TOut` diferentes dos do registro |
| `40004` | `Contract` | o corpo não bate com o `input_schema`, por propriedade que falta, que sobra ou de tipo errado |
| `40005` | `Contract` | o payload viola o `input_schema`, um erro por violação |
| `70002` | `Security` | a autorização negou o código |
| `50101` | `Infrastructure` | o código sem linha ativa no catálogo |
| `50102` | `Infrastructure` | o schema do catálogo não se lê |
| `50103` | `Infrastructure` | a procedure não existe no banco |
| `50104` | `Infrastructure` | o tempo limite da `spt` esgotou |
| `50105` | `Infrastructure` | as demais falhas do banco, a conexão recusada inclusive, sem a mensagem do banco |
| `50107` | `Infrastructure` | a saída da `spt` viola o `output_schema` |

No código com idempotência, a falha antes do commit do `Execute` conclui a chave com o primeiro erro. A
exceção do consumidor nesse trecho, na regra ou na validação, vira `Infrastructure` `50002` e também conclui a
chave. Só o cancelamento do token da chamada sobe como exceção. O tempo limite de um cliente HTTP dentro do
executor ou de uma porta é exceção como as outras e vira `50002`.

### Reenvio e cache

**Situação.** O cliente perdeu a resposta, por tempo esgotado ou queda de rede, e reenvia a mesma operação
sem poder gerar efeito duplo. Ou o host quer poupar o banco nesse reenvio.

**O que fazer.** Gere uma chave imprevisível por operação, como um GUID (identificador global único) gerado
pelo cliente, e reenvie a mesma chave na nova tentativa. Para poupar o banco, implemente
`IBksIdempotencyCache`, registre-o com `AddBksIdempotencyCache<T>()` e aqueça-o com o desfecho final que
recebeu.

**O que o motor faz.** **O reenvio de uma chave concluída devolve a resposta da primeira chamada**, igual e
sem marca, e não executa nada. Ele não chama o executor nem a `spt` e não grava log nem chave. A autorização,
o catálogo e o contrato da entrada rodam antes, como em toda chamada. O resultado é o mesmo `BksResult<T>` da
primeira vez:

| A chave está | O reenvio recebe |
|---|---|
| concluída com sucesso | o mesmo valor, desserializado dos dados brutos que a `spt` devolveu, e o mesmo `TransactionSeqLogId` |
| concluída com erro | o mesmo erro, com natureza, código, mensagem, fonte e origem, e o `Business` padrão quando a primeira resposta o tinha |
| em andamento | `Contract` `40010`, `BksErrorCodes.ExecutionInProgress` |
| aguardando a decisão de confirmar ou cancelar | a saída do `Execute` e o mesmo `TransactionSeqLogId` |

A chave fica em andamento enquanto a primeira chamada roda. Ela também fica assim depois do tempo esgotado no
`Execute` ou no `Confirm`, até a recuperação apurar o desfecho pelo log.

O motor consulta o cache antes do banco e nunca grava nele. O cache tem uma operação, `FindAsync`, que recebe
um `BksIdempotencyLookup`. A consulta traz o tenant, o canal, a chave e o código da transação, e o cache acha a
entrada pelos quatro. A resposta é uma de três:

- a entrada, um `BksIdempotencyEntry` montado por `Succeeded(transactionId, rawData)` ou
  `Failed(transactionId, error)`, que o motor devolve como reenvio;
- sucesso com `null`, quando o cache não tem a chave; o motor vai ao banco;
- falha, quando o cache está fora do ar. A exceção lançada pelo cache conta como falha, salvo o
  cancelamento da chamada, que segue relançado.

Quando o cache falha, o cache não crítico deixa a etapa seguir pelo banco, com a mesma resposta que o banco
daria. O crítico recusa antes de executar, com `Infrastructure` `50301`,
`BksErrorCodes.CriticalIdempotencyCacheFailed`, sem tocar a chave.

**Exemplo.** O registro escolhe a criticidade:

```csharp
services.AddBksIdempotencyCache<RedisIdempotencyCache>();               // não crítico
services.AddBksIdempotencyCache<RedisIdempotencyCache>(critical: true); // crítico
```

O cache em memória da API de exemplo, `Transactions/InMemoryIdempotencyCache.cs`, responde pelos quatro
campos da consulta e só guarda o sucesso. A rota o aquece depois da chamada, com o tenant e o canal da
identidade da sessão:

```csharp
public sealed class InMemoryIdempotencyCache : IBksIdempotencyCache
{
    private readonly ConcurrentDictionary<BksIdempotencyLookup, BksIdempotencyEntry> _entries = new();

    public Task<BksResult<BksIdempotencyEntry?>> FindAsync(BksIdempotencyLookup lookup, CancellationToken ct) =>
        Task.FromResult(BksResult<BksIdempotencyEntry?>.Success(_entries.TryGetValue(lookup, out var entry) ? entry : null));

    public void Warm<TOut>(BksIdempotencyLookup lookup, BksResult<TOut> result)
    {
        if (result.IsSuccess)
        {
            _entries[lookup] = BksIdempotencyEntry.Succeeded(
                result.TransactionSeqLogId, JsonSerializer.Serialize(result.Value, JsonSerializerOptions.Web));
        }
    }
}

// na rota, depois do ExecuteAsync
cache.Warm(new BksIdempotencyLookup(session.Identity.TenantId, session.Identity.Channel ?? string.Empty, key, code), result);
```

**Limite.** **A chave é de quem a gera e a encaminha ao motor.** O motor só a registra e confere; ele não a
prende ao usuário. O reenvio da mesma chave por outro usuário do mesmo canal devolve a resposta da primeira
chamada, depois de a autorização liberar o código. Por isso a chave precisa ser imprevisível e própria de
quem a usa.

O `Contract` `40008`, `BksErrorCodes.IdempotencyKeyAlreadyRegistered`, sobra para dois casos. O primeiro é a
corrida: duas chamadas leem a chave ausente ao mesmo tempo, e a que pede o "em andamento" depois é recusada.
O segundo é a chave já usada por outro código de transação. O reenvio de uma chave concluída com sucesso, se
os dados brutos não desserializam no `TOut`, recusa com `Infrastructure` `50106`.

A entrada do cache só expressa desfecho final: a chave em andamento ou aguardando decisão vai sempre ao
banco. Registrar o cache duas vezes é `BksCompositionException` na subida.

O contrato do cache é este: ele pode esquecer uma chave, nunca responder diferente do banco. O sucesso
gravado muda uma única vez, quando o estorno automático do pós-processamento crítico leva a chave a erro, e
acompanhar essa mudança é de quem aquece.

A suíte de conformidade confere esse contrato. Ela é código-fonte, a classe abstrata
`IdempotencyCacheConformance`, em `tests/Bks.Engine.Tests/Contracts/`. Quem escreve o adapter copia a classe
para a própria suíte, herda dela e implementa três membros: criar o cache, aquecer uma entrada e derrubar o
cache. Os casos conferem a chave ausente, o sucesso e o erro aquecidos, as quatro partes da consulta e o
cache derrubado, que devolve falha sem lançar.

### Compensação

**Situação.** Algo falhou depois de o `Execute` commitar, e o efeito gravado no banco precisa ser desfeito.

**O que fazer.** Nada no executor: ele não escreve `try` nem `catch` para isso. A `spt` precisa do bloco do
`Cancel`, e o host confere no resultado se a compensação falhou.

**O que o motor faz.** A base compensa sozinha, chamando o `CancelAsync`. Vale em toda transação, consulta
inclusive. Disparam a compensação:

- a falha que o `ExecuteAsync` devolve depois de chamar a `spt`;
- a saída do `Execute` fora do `output_schema`;
- a recusa da `spt` no `Confirm`, ou a falha que o `ConfirmAsync` devolve antes de chamar a `spt`.

O `Cancel` leva a máscara `24` no código com `writes_log` e `8` no código sem, o `transaction_id` do
`Execute` e a mensagem de `ToCancelMessage(cause)`, em que a causa é o primeiro erro da falha. A resposta
continua sendo a falha que motivou a compensação, com o `TransactionSeqLogId` quando houver. Se o `Cancel`
falha, a coleção ganha um `Infrastructure` `50204`, e a trilha da chave ganha o passo `Cancel` com esse
código.

Quando a chamada é cancelada entre o `Execute` e o `Confirm`, a base chama o `CancelAsync` com um token que não
está cancelado e depois deixa a `OperationCanceledException` seguir. A causa passada ao `Cancel` é o
`Infrastructure` `50203`, `BksErrorCodes.CallCancelledBeforeConfirm`, e não o `Business` padrão das options. A
exceção do executor no mesmo intervalo também compensa, com a causa `50002`, que é também a resposta. O
cancelamento que nasce dentro do executor, sem vir do token da chamada, conta como exceção.

**Exemplo.**

```csharp
var result = await session.ExecuteAsync<PaymentInput, PaymentReserved>("WALLET.PAYMENT", input, key, ct);
if (result.Errors.Any(error => error.Code == BksErrorCodes.CompensationFailed))
{
    // a transação segue gravada: apure o estado pela recuperação antes de qualquer nova tentativa
}
```

**Limite.** A base não compensa em três casos:

- a falha da própria `spt` do `Execute`, porque o `ROLLBACK` dela já desfez tudo;
- o tempo esgotado no `Execute` ou no `Confirm`, porque o motor não sabe se a `spt` commitou. A resposta
  é `50104`, e a chave fica em 1;
- a saída do `Confirm` fora do `output_schema`, porque o `Confirm` já commitou. A resposta é `50107`.

No código sem idempotência, o `Cancel` que falhou não deixa rastro na trilha, e a recuperação não distingue
esse caso.

### A falha depois da confirmação

**Situação.** O `ConfirmAsync` sobrescrito faz algo depois de chamar a `spt`, e esse trecho falha, lança ou é
cancelado.

**O que fazer.** Não conte com esse trecho para desfazer a transação. O que precisa desfazer a confirmada vai
num pós-processamento crítico, ou num estorno pedido pelo consumidor.

**O que o motor faz.** Depois de a `spt` do `Confirm` confirmar, nada no corpo da action muda o resultado. A
falha que o `ConfirmAsync` sobrescrito devolve depois da chamada, a exceção que ele lança e o cancelamento do
token vão só ao span, e a resposta é sucesso, com a saída da `spt`. Do mesmo modo, depois de a `spt` do
`Cancel` cancelar, a resposta é a falha que motivou a compensação, mesmo que o corpo do `CancelAsync` falhe ou
lance depois.

**Exemplo.**

```csharp
protected override async Task<BksResult<CreateNoteOutput>> ConfirmAsync(
    CreateNoteEnvelope envelope, CreateNoteOutput output, BksSptCall<CreateNoteOutput> persist, CancellationToken ct)
{
    var confirmed = await persist(ct);
    // daqui em diante, falha, exceção e cancelamento vão só ao span; a resposta é a de confirmed
    return confirmed;
}
```

**Limite.** A confirmada só se desfaz por estorno, pedido pelo consumidor ou automático. A saída do `Confirm`
fora do `output_schema` segue com `50107`, sem compensar.

### Validação da entrada e pós-processamento

**Situação.** A entrada tem uma regra pura, que dispensa o banco, como o valor positivo de um pagamento. Ou a
transação tem um efeito depois do executor, como a notificação, o recibo ou uma integração.

**O que fazer.** Derive de `BksValidationStep<TIn>` ou de `BksPostProcessingStep<TEnvelope, TOut>` e registre
com `.Validation<T>()` e `.PostProcessing<T>(critical: …)`, no máximo uma vez cada por código. Declare a
criticidade do pós.

**O que o motor faz.** O motor roda as etapas numa ordem fixa: validação da entrada, guarda da chave, executor
e pós-processamento. As duas etapas são resolvidas do escopo da sessão, e o construtor recebe as dependências
delas.

**A validação** implementa `ValidateAsync(input, ct)`, que devolve `BksResult<bool>`. Ela roda depois do
contrato e antes da chave. A recusa devolve a coleção que o consumidor declarou, com a origem que ele deu, e
não grava chave, log nem trilha; a `spt` não é chamada. A exceção lançada nela vira `50002`.

**O pós-processamento** implementa `ProcessAsync(envelope, outcome, decision, ct)`. O `outcome` é o resultado
do executor, sucesso ou falha, com o `TransactionSeqLogId`. O pós roda sempre que o executor foi chamado e não
monta a resposta. Ele não roda quando o pipeline parou antes: recusa de contrato, de validação ou da chave, e
reenvio respondido pela chave ou pelo cache.

| Rota | Validação | Pós-processamento |
|---|---|---|
| `ExecuteAsync`, `ExecutePendingAsync` e `ReverseAsync` | sim | sim |
| `ConfirmPendingAsync` e `CancelPendingAsync` | não, não há entrada nova | sim |
| `EvaluateAsync` | sim | não |

**A criticidade não tem padrão.** O registro exige `critical: true` ou `critical: false`, e quem a revisa é o
consumidor: o motor não sabe se a notificação, o recibo ou a integração do pós pode faltar.

- **O não crítico** não segura a resposta. O motor o dispara em segundo plano, num escopo de injeção de
  dependência próprio, aberto e descartado só para ele; por isso ele sobrevive ao descarte da sessão. Não usa
  a conexão da sessão, não decide a pendente, e a falha dele fica só no span.
- **O crítico** roda na sessão, antes da resposta. Com o executor em falha, não há o que desfazer: a resposta é
  a coleção do executor seguida da do pós. Com o executor em sucesso, a falha do crítico desfaz a transação.

| Rota, com o executor em sucesso | O crítico que falha |
|---|---|
| `ExecuteAsync`, `ReverseAsync` e `ConfirmPendingAsync` | desfaz a confirmada pelo estorno automático |
| `ExecutePendingAsync` | cancela a pendente, que termina `Cancelled`; se o pós já a confirmou, estorno automático |
| `CancelPendingAsync` | não desfaz nada: a resposta é `60705` seguida do erro do pós |

O estorno automático chama o `CancelAsync` do executor sobre a mesma transação, com o estado esperado
`Confirmed`, e ela termina `Reversed`, sem transação de estorno ligada. A resposta é o erro do pós seguido de
`Infrastructure` `50205`, `BksErrorCodes.CriticalPostProcessingFailed`. Se o desfazer falha, entra também o
`50204`, e a transação fica `CompensationFailed`. A chave, que estava concluída com sucesso, passa a concluída
com erro, e o reenvio devolve os mesmos dois erros. A `spt` precisa dos dois ramos do `Cancel`, como descreve o
README do SQL. O token cancelado durante o crítico também desfaz, com um token vivo, e a
`OperationCanceledException` segue, como na compensação.

**A decisão da pendente pelo pós.** No `ExecutePendingAsync`, o crítico com o executor em sucesso recebe um
`BksPendingDecision<TOut>` que decide a pendente na mesma requisição, com `ConfirmAsync(ct)` ou
`CancelAsync(cause, ct)`. Serve ao commit em duas fases: a perna externa concluiu, e a pendente é decidida. A
resposta passa a ser a da decisão. Sem decisão e sem falha, a pendente segue aguardando.

**Exemplo.** O pagamento da API de exemplo registra as duas etapas, com o pós não crítico:

```csharp
services.AddBksTransaction<PaymentInput, PaymentEnvelope, PaymentReserved>("WALLET.PAYMENT", transaction => transaction
    .Envelope((seed, input) => new PaymentEnvelope(seed, PaymentOrder.From(input)), PaymentEnvelope.Rehydrate)
    .Executor<PaymentExecutor>()
    .Validation<PaymentValidation>()
    .PostProcessing<PaymentNotification>(critical: false));

public sealed class PaymentValidation : BksValidationStep<PaymentInput>
{
    protected override Task<BksResult<bool>> ValidateAsync(PaymentInput input, CancellationToken ct) =>
        Task.FromResult(input.Amount > 0
            ? BksResult<bool>.Success(true)
            : BksResult<bool>.Failure(new BksError(
                BksErrorType.Business, BksErrorOrigin.Application, 62106, "O pagamento precisa de valor positivo.")));
}
```

**Limite.** A validação é pura: não lê o banco nem chama sistema externo, porque roda também na avaliação.
Só a falha recusa: a validação que devolve `BksResult<bool>.Success(false)` aceita a entrada. Registrar a mesma etapa duas vezes recusa na subida com `BksCompositionException`.

**O motor não garante que o não crítico termine** quando o processo para: o que não pode se perder vai num
crítico ou numa fila do consumidor. A exceção lançada no pós vira `50002`, e o cancelamento também, a menos
que venha do token da chamada. O tempo limite de um cliente HTTP dentro do pós é falha da etapa, e o crítico
desfaz a transação.

Fora do crítico do `ExecutePendingAsync` com o executor em sucesso, ou numa segunda chamada, o `decision`
recusa com `Contract` `40014`, `BksErrorCodes.PendingDecisionNotAllowed`, sem chamar a `spt`.

### Executar agora, decidir depois

**Situação.** A transação só pode efetivar depois de outra confirmação, como a reserva de um pagamento que
debita só quando a outra perna conclui: o commit em duas fases.

**O que fazer.** Chame `ExecutePendingAsync` e guarde o NSU do resultado. Depois, decida com
`ConfirmPendingAsync` ou `CancelPendingAsync`, pela mesma sessão ou por outra com o mesmo cabeçalho e a mesma
chave da execução. Para remontar o envelope a partir do gravado, registre `Envelope(create, rehydrate)`.

**O que o motor faz.** `ExecutePendingAsync` valida, aplica a regra e executa, e para antes do `Confirm`. O
sucesso traz a saída do `Execute` e o NSU, e com idempotência a chave fica aguardando decisão: o reenvio dela
devolve a mesma saída.

Para remontar o envelope, a decisão usa a fábrica do registro. Com `Envelope(create, rehydrate)`, chama
`rehydrate` com a semente e um `BksRecordedExecution`, que lê a entrada e a saída gravadas no `Execute`. Sem
`rehydrate`, chama `create` com a entrada gravada.

A decisão repetida devolve o desfecho da primeira vez, sem chamar a `spt`. O cancelamento pedido é sucesso
também no reenvio, mesmo sem saída. A pendente cancelada por outro motivo, como a compensação, devolve no
reenvio do cancelamento o `Business` `60999`.

**Exemplo.**

```csharp
var executed = await session.ExecutePendingAsync<PaymentInput, PaymentReserved>("WALLET.PAYMENT", input, key, ct);
var pending = new BksTransactionKey(executed.TransactionSeqLogId!.Value, "WALLET.PAYMENT");

var confirmed = await session.ConfirmPendingAsync<PaymentReserved>(pending, key, ct);
// ou
var cancelled = await session.CancelPendingAsync<PaymentReserved>(pending, key, ct);
```

O envelope do pagamento na API de exemplo reidrata pela ordem gravada:

```csharp
public static PaymentEnvelope? Rehydrate(BksEnvelopeSeed seed, BksRecordedExecution recorded) =>
    recorded.ReadInput<PaymentOrder>() is { } order ? new PaymentEnvelope(seed, order) : null;
```

**Limite.** O código precisa gravar log; sem `writes_log`, recusa com `Contract` `40011`. A falha da decisão
não compensa: a transação segue pendente, e pode ser decidida de novo.

| Situação | Resposta |
|---|---|
| pendente | confirma, ou cancela com a causa `Business` `60705` |
| cabeçalho diferente do da execução | `Business` `60700`, com o nome do campo |
| sem pendente com esse NSU e código, ou cancelar a confirmada, ou confirmar a estornada | `Business` `60701` |
| confirmar a cancelada | `Business` `60702` |
| cancelar a estornada | `Business` `60703` |
| `rehydrate` que devolve nulo | `Business` `60704` |
| código sem `writes_log` | `Contract` `40011` |

### Depois da execução: quatro rotas e um estado

**Situação.** A transação já executou, e o host precisa saber em que ponto ela está, encerrar uma execução cujo
desfecho se perdeu ou desfazer uma confirmada.

**O que fazer.** Escolha a rota da sessão pela pergunta:

| Rota | Para que serve | O que grava | Recusas próprias |
|---|---|---|---|
| `RecoverAsync` | apura o estado pelo NSU e pelo código | nada | `60706` |
| `RecoverByKeyAsync` | apura o estado pela chave de idempotência e pelo código | nada | `60706` |
| `CloseUnknownAsync` | encerra a chave presa de uma execução que nunca gravou | a chave, com a causa `60708` | `60707`, `60700`, `40007` |
| `ReverseAsync` | estorna a transação confirmada | o log e a marca na original, pela `spt` de estorno | `60600` a `60603`, `40012`, `40013` |

**O que o motor faz.** As três primeiras nunca chamam a `spt`. O estado devolvido é um `BksTransactionState`,
e o `Status` é um dos valores de `BksStatus`. As actions permitidas, em `AllowedActions`, vêm só do estado, sem
olhar o relógio nem o registro do consumidor:

| `Status` | Quando | Actions permitidas |
|---|---|---|
| `Executing` | a chave está em andamento, dentro do tempo limite do código, ou o tempo limite é zero | nenhuma |
| `ExecutionUnknown` | a chave está em andamento além do tempo limite e não há linha no log | `Close` |
| `Executed` | o `Execute` gravou e a decisão não veio | `Confirm` e `Cancel` |
| `Confirmed` | a transação foi confirmada | `Reverse` |
| `Reversed` | a confirmada foi estornada | nenhuma |
| `Cancelled` | a transação foi cancelada, ou a chave falhou antes de gravar | nenhuma |
| `CompensationFailed` | o `Cancel` da compensação ou do estorno automático falhou, e a transação segue gravada | nenhuma |

**Exemplo.**

```csharp
var state = await session.RecoverByKeyAsync("WALLET.PAYMENT", key, ct);
if (state.IsSuccess && state.Value!.AllowedActions.Contains(BksAllowedAction.Close))
{
    var closed = await session.CloseUnknownAsync("WALLET.PAYMENT", key, ct);
}
```

**Limite.** As quatro recusam com `40011` o código sem `writes_log`, porque sem log não há o que apurar,
encerrar ou estornar. As três de leitura e encerramento passam pela mesma autorização da execução do código.

O valor `Pending` existe no enum, mas a recuperação nunca o devolve: a chave aberta antes do `Execute` e a
chave durante a `spt` não se distinguem pelo que o banco grava, e as duas saem como `Executing`. A action
`Reverse` aparece na confirmada mesmo sem código de estorno registrado para ela; nesse caso, o `ReverseAsync`
recusa na hora com `40013`.

### Recuperar o estado

**Situação.** O host perdeu a resposta de uma transação, ou precisa conferir o desfecho dela antes de
decidir, encerrar ou estornar.

**O que fazer.** Chame `RecoverAsync` com o `BksTransactionKey`, o NSU e o código, ou `RecoverByKeyAsync` com o
código e a chave de idempotência.

**O que o motor faz.** A resposta traz o `Status`, o cabeçalho da execução, o gravado, os passos da trilha da
chave e as actions permitidas.

Com linha no log, o estado sai do log e da trilha. A pendente sem marca é `Executed`, e a pendente com a marca
de cancelamento é `Cancelled`. A confirmada é `Confirmed`, e a que tem a marca de estorno é `Reversed`, com o
`ReversalTransactionId` preenchido no estorno por transação e nulo no estorno automático. A pendente ou a
confirmada sem marca é `CompensationFailed` quando o último passo da trilha é um `Cancel` com `50204`.

Sem linha no log, o estado sai da chave e da idade dela, medida com o relógio do banco contra o tempo limite do
código no catálogo.

O cabeçalho traz usuário, dispositivo, aprovador, canal e chave. Sem linha no log, vem da chave, e o aprovador
fica nulo. O gravado, um `BksRecordedExecution`, lê a entrada e a saída do `Execute` só quando
`ReadInput<T>()` ou `ReadOutput<T>()` é chamado, e fica nulo sem linha no log. Cada passo da trilha traz a
action, o estado da chave depois da chamada, o código, a mensagem e o instante, sem payload.

A órfã do modo completo, que caiu entre o `Execute` e o `Confirm`, aparece como `Executed` e é decidida pelas
mesmas `ConfirmPendingAsync` e `CancelPendingAsync` da pendente.

**Exemplo.**

```csharp
var state = await session.RecoverAsync(new BksTransactionKey(nsu, "WALLET.PAYMENT"), ct);
var byKey = await session.RecoverByKeyAsync("WALLET.PAYMENT", idempotencyKey, ct);
```

**Limite.** A transação inexistente, a de outro código e a de outro tenant recusam com `Business` `60706`, sem
dizer qual dos três casos houve. A chave concluída com sucesso ou aguardando decisão, sem linha no log, também
recusa com `60706`. Na busca pela chave, a mensagem diz "chave" e nunca traz o valor dela. O código sem
`writes_log` recusa com `Contract` `40011`.

**A linha de log sem chave tem uma limitação.** O código sem `uses_idempotency` não tem trilha, e o `Cancel`
que falhou na compensação não deixa rastro. O log fica pendente e sem marca, e o estado devolvido é
`Executed`, com `Confirm` e `Cancel` permitidos, e não `CompensationFailed`. Quem precisa distinguir esse caso
tem de declarar a idempotência no código.

### Encerrar a execução desconhecida

**Situação.** Uma chamada caiu durante a `spt`, a chave ficou em andamento além do tempo limite, e o reenvio
dela recebe `40010` para sempre.

**O que fazer.** **Encerre só quando a recuperação devolve `ExecutionUnknown`.** O fluxo é do worker do host:
ele varre as chaves órfãs, chama `RecoverByKeyAsync` e, quando o estado é `ExecutionUnknown` com a action
`Close`, chama `CloseUnknownAsync`. Quando o estado é `Executed`, a execução gravou, e a saída é decidir a
pendente, não encerrar.

**O que o motor faz.** O encerramento conclui a chave em erro, com a causa `60708`, sem chamar a `spt` nem
gravar log. A resposta é o `BksTransactionState` depois de encerrar, com o status `Cancelled`. Depois de
encerrar, o reenvio da chave por `ExecuteAsync` devolve `60708`.

A `spt` atrasada, de uma aplicação que caiu mas cujo `CALL` ainda rodava no banco, não grava depois do
encerramento. A etapa 1 do `Execute` só insere a linha com a chave em andamento, e o template recusa com
`60708`. No sentido inverso, a `spt` que grava a linha antes da conclusão faz o encerramento recusar com
`60707`, porque a conclusão confere sob lock que a chave não tem linha no log.

**Exemplo.**

```csharp
var closed = await session.CloseUnknownAsync("WALLET.PAYMENT", idempotencyKey, ct);
```

**Limite.** Só a sessão do mesmo usuário e dispositivo que abriu a chave consegue encerrar. O usuário ou o
dispositivo diferente recusa com `60700`, e a chave nula ou vazia, com `40007`. Só passa a execução
desconhecida: o estado em andamento dentro do tempo limite, qualquer transação com linha no log e a chave já
encerrada recusam com `Business` `60707`, que nomeia o estado.

### Estornar uma transação confirmada

**Situação.** Uma transação confirmada precisa ser desfeita por uma transação nova, normalmente pedida por
outro operador, como a devolução de um pagamento.

**O que fazer.** Registre um código de estorno ligado ao código que ele desfaz, em quatro passos:

1. registre o código original primeiro, porque a ligação é conferida em `AddBksTransaction`;
2. registre o código de estorno com `.Reverses("{código original}")`;
3. cadastre o código de estorno no catálogo com `writes_log` ligado, e a `spt` própria dele;
4. na `spt`, leia o NSU da original em `p_context ->> 'reversal_of'`, grave a linha com o `reversal_of` e marque a
   original pela `bks.spx_reverse_transaction` no `Execute`.

Depois, chame `ReverseAsync` com o código de estorno, o `BksTransactionKey` da original, a entrada e a chave.

**O que o motor faz.** O estorno executa e confirma numa requisição. O motor confere a original antes de chamar
a `spt`, e o `BksTransactionContext.ReversalOf` traz o NSU dela ao executor. A `spt` recebe o mesmo NSU em
`reversal_of` no `p_context`.

A `spt` continua guardando sob lock: se a original mudou entre a leitura do motor e a chamada, ela recusa com as
mesmas razões, com origem `SqlBusiness`. A falha depois do `Execute` compensa com o `Cancel`, que desfaz a marca. A
linha do estorno cancelado fica no log e libera a original para um novo estorno. O reenvio da chave de um
estorno concluído devolve a primeira resposta.

**Exemplo.** O estorno do pagamento na API de exemplo:

```csharp
services
    .AddBksTransaction<PaymentInput, PaymentEnvelope, PaymentReserved>("WALLET.PAYMENT", payment => payment
        .Envelope((seed, input) => new PaymentEnvelope(seed, PaymentOrder.From(input)), PaymentEnvelope.Rehydrate)
        .Executor<PaymentExecutor>())
    .AddBksTransaction<PaymentReversalInput, PaymentReversalEnvelope, PaymentRefunded>("WALLET.PAYMENT.REVERSAL", reversal => reversal
        .Envelope((seed, input) => new PaymentReversalEnvelope(seed, input))
        .Executor<PaymentReversalExecutor>()
        .Reverses("WALLET.PAYMENT"));

var reversed = await session.ReverseAsync<PaymentReversalInput, PaymentRefunded>(
    "WALLET.PAYMENT.REVERSAL", new BksTransactionKey(nsu, "WALLET.PAYMENT"), input, idempotencyKey, ct);
```

**Limite.** Não existe estorno no modo pendente. O código de estorno só roda pelo `ReverseAsync`, e o
`ReverseAsync` só roda código de estorno. O código de estorno por `ExecuteAsync` ou `ExecutePendingAsync`, e o
`ReverseAsync` de código sem ligação, recusam com `40013`. O código do `BksTransactionKey` diferente do ligado
recusa com `40012`.

As recusas da original têm origem `Engine`: `60600` para a que não existe, é de outro código ou de outro
tenant, `60601` para a que é um estorno, `60602` para a não confirmada e `60603` para a já estornada.

O estorno exige autorização do código de estorno, e não a do original, e não exige o cabeçalho da original: é
uma transação nova. A linha de log sem chave é estornada como qualquer outra, porque a original é achada pelo
NSU.

A ligação é conferida em `AddBksTransaction`: o código ligado a si mesmo, a outro código de estorno ou a código
não registrado recusa com `BksCompositionException`. Dois códigos de estorno podem desfazer o mesmo original.

### Avaliar sem gravar

**Situação.** O host quer saber se a transação passaria antes de pedi-la de verdade, como mostrar ao usuário se
um pagamento será aceito.

**O que fazer.** Chame `EvaluateAsync<TIn>(code, input, ct)`, sem chave.

**O que o motor faz.** Devolve `BksResult<bool>`: `true`, ou a mesma coleção de erros que a execução devolveria
até a regra, na mesma ordem. O motor percorre o registro, a autorização com a máscara de `Validate`, o
catálogo, o contrato, a validação da entrada, o `Validate` da `spt` e a regra, e para aí. O contexto da
avaliação tem o modo `Evaluate` e nenhuma chave.

**Exemplo.**

```csharp
var verdict = await session.EvaluateAsync("WALLET.PAYMENT", input, ct);
```

**Limite.** Nada é gravado: não há chave, log, trilha nem pós-processamento, e a `spt` recebe só o `Validate`,
sem o bit de registro. A mesma chave pode executar de verdade depois. Um código de estorno recusa com `40013`,
porque o estorno só roda pelo `ReverseAsync`.

## Telemetria

**Situação.** O host precisa dos traces e das métricas do motor no coletor, junto dos spans e das métricas da
própria aplicação.

**O que fazer.** Chame `AddBksEngineTelemetry` depois do `AddBksEngine`, com o `ServiceName`. Acrescente a
fonte e o medidor da aplicação pelas duas ações do `BksTelemetryOptions`, `Tracing` e `Metrics`.

**O que o motor faz.** A chamada cria um provider de traces, um de métricas e um de log, com a fonte e o
medidor do motor e o que o cliente acrescentou. Ela exporta pelo protocolo do OpenTelemetry (OTLP). O recurso
leva `service.name` e `bks.tenant.id`, o tenant das options. Endereço do coletor, amostragem e fila vêm das
variáveis `OTEL_*`.

A fonte e o medidor do motor se chamam `Bks.Engine`, os dois em `BksDiagnostics`. Cada nome é uma constante de
`BksDiagnostics`, e a lista completa, com o tipo e os valores, está na seção de telemetria do
`ARCHITECTURE.md`.

A abertura da sessão emite o span `bks.session.open`, o filho `bks.session.secret` e o histograma
`bks.session.open.duration`. Cada operação pública abre o seu span:

| Operação | Span | `bks.operation` |
|---|---|---|
| `ExecuteAsync` | `bks.transaction.execute` | `execute` |
| `ExecutePendingAsync` | `bks.transaction.execute_pending` | `execute_pending` |
| `EvaluateAsync` | `bks.transaction.evaluate` | `evaluate` |
| `ConfirmPendingAsync` | `bks.transaction.confirm` | `confirm` |
| `CancelPendingAsync` | `bks.transaction.cancel` | `cancel` |
| `RecoverAsync` e `RecoverByKeyAsync` | `bks.transaction.recover` | `recover` |
| `CloseUnknownAsync` | `bks.transaction.close` | `close` |
| `ReverseAsync` | `bks.transaction.reverse` | `reverse` |

O span da operação leva o código, o canal e, quando a operação acha ou gera a transação, o NSU em
`bks.transaction.id`. A falha termina o span em erro, com um evento `bks.error` por erro. Abaixo dele vêm a
leitura do catálogo, as etapas `step.10`, `step.20`, `step.40` e `step.50` e a leitura do log,
`bks.transaction.read`, nas operações que leem a transação. O `step.50` diz se o pós-processamento é crítico.
Quando o crítico falha e o motor desfaz a transação, o span da operação ganha o evento
`bks.reversal.automatic`, com o desfecho do desfazer.

Cada chamada de `spt` abre o span `CALL {spt}`, na convenção de banco do OpenTelemetry, com a `spt` em
`db.stored_procedure.name` e a action em `bks.transaction.action`. No código com idempotência, o
`bks.idempotency.check` traz a chave e o desfecho: `registered`, `replayed`, `in_progress` ou `key_conflict`.

Seis instrumentos medem o motor:

| Instrumento | O que mede |
|---|---|
| `bks.transaction.duration` | cada operação pública, recusa e cancelamento incluídos, em segundos |
| `bks.session.open.duration` | a abertura da sessão, em segundos, com o canal da identidade resolvida |
| `db.client.operation.duration` | cada chamada de `spt`, a do `Cancel` inclusive, em segundos |
| `bks.idempotency.outcomes` | o desfecho de cada consulta da chave |
| `bks.idempotency.cache.failures` | as falhas do cache de idempotência |
| `bks.postprocessing.reversals` | os estornos automáticos, com o desfecho do desfazer |

**Exemplo.** A API de exemplo enriquece a telemetria em `Transactions/SampleTelemetry.cs`, sem pacote além dos
que o motor traz. Ela liga a própria fonte e o próprio medidor pelas duas ações:

```csharp
public const string Name = "Bks.Engine.Sample.Api";

private static readonly ActivitySource Source = new(Name);
private static readonly Meter Meter = new(Name);
private static readonly Counter<long> Calls = Meter.CreateCounter<long>("sample.transaction.calls");

public static IServiceCollection AddSampleTelemetry(this IServiceCollection services, IConfiguration configuration) =>
    services.AddBksEngineTelemetry(telemetry =>
    {
        telemetry.ServiceName = configuration["Sample:Telemetry:ServiceName"] ?? "bks-engine-sample-api";
        telemetry.Tracing = tracing => tracing.AddSource(Name);
        telemetry.Metrics = metrics => metrics.AddMeter(Name);
    });
```

Um filtro de rota abre um span `Server` com o método e a rota, e os spans do motor nascem filhos dele. O span
leva o canal, o código, a operação e o status HTTP, e o contador conta as chamadas com os mesmos atributos. A
presença da chave entra como booleano, nunca o valor:

```csharp
using var activity = Source.StartActivity($"{http.Request.Method} {template}", ActivityKind.Server);
activity?.SetTag("sample.transaction.code", route.Code);
activity?.SetTag("sample.idempotency_key.present", http.Request.Headers.ContainsKey("Idempotency-Key"));

var result = await next(context);
var status = (result as IStatusCodeHttpResult)?.StatusCode ?? StatusCodes.Status200OK;
activity?.SetTag("http.response.status_code", status);
Calls.Add(1, new KeyValuePair<string, object?>("sample.transaction.code", route.Code),
    new KeyValuePair<string, object?>("http.response.status_code", status));
```

**Limite.** `AddBksEngineTelemetry` recusa com `BksCompositionException` a chamada sem `AddBksEngine` antes, a
segunda chamada e o `ServiceName` vazio. Não componha também por fora, com `AddOpenTelemetry` ou
`UseOtlpExporter`: a telemetria se compõe num lugar só.

Sem `AddBksEngineTelemetry`, o motor não cria provider, e nada é coletado até o host compor o dele. O
`AddBksEngine` já inscreve a fonte e o medidor `Bks.Engine` em qualquer provider do OpenTelemetry composto no
mesmo contêiner.

O span HTTP padrão do ASP.NET Core exige o pacote de instrumentação dele, que o motor não traz; quem o quer
referencia o pacote e o liga pela ação `Tracing`.

Atributo de métrica é de conjunto fechado: NSU, chave, usuário e dispositivo ficam no span, nunca na métrica.
O código sem registro entra na métrica como `unregistered`. O canal entra como o resolvedor de identidade o
devolve. O resolvedor do consumidor que repassa o canal do cliente sem conferir faz a métrica crescer sem
limite, e cabe a ele normalizar o canal a um conjunto fechado. Payload, saída, senha, mensagem de erro e
mensagem de exceção não entram em span nem em métrica.

**A chave de idempotência vai crua ao trace.** Quem lê os traces pode reenviar a chave e receber a primeira
resposta da transação. O acesso ao backend de traces é, por isso, controle de segurança: dê a ele o mesmo
cuidado que ao banco.

## As guardas de arquitetura

`dotnet test` roda, junto dos testes do motor, treze guardas que conferem a estrutura:

- cada pasta só usa o que o papel dela permite, e o driver de banco fica no adaptador;
- porta é assíncrona, e a superfície pública fica nas seis áreas, com o prefixo `Bks`;
- só entra pacote aprovado em `docs/canonical/PACOTES.md`, na versão escrita;
- todo tipo público consta de `docs/canonical/VOCABULARIO.md`, e todo membro público consta de
  `tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` e tem documentação XML;
- comentário tem até cinco linhas, sem marca de severidade nem ponteiro para documento, no C# e no SQL do
  motor;
- código de erro do motor nasce da constante de `BksErrorCodes`, nunca de número solto;
- todo `await` do motor leva `ConfigureAwait(false)`;
- tipo interno mora em `Internal/`, e a árvore de testes espelha a de código;
- todo nome de telemetria é constante de `BksDiagnostics` e consta da lista do `ARCHITECTURE.md`.

Quem acrescenta tipo, membro público ou pacote atualiza o documento ou a lista na mesma mudança; senão a
guarda reprova.

## Stack

.NET 10 · `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.14 ·
`OpenTelemetry.Api.ProviderBuilderExtensions`, `OpenTelemetry.Extensions.Hosting` e
`OpenTelemetry.Exporter.OpenTelemetryProtocol` 1.19.1 · `Npgsql` 10.0.3 · `NJsonSchema` 11.6.1 ·
`Dapper` 2.1.89 · xUnit v3 com `Assert` nativo.
