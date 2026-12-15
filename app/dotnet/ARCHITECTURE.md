# ARCHITECTURE — Bks.Engine

Onde moram as decisões de arquitetura do componente: o porquê da estrutura, as regras que as
guardas conferem e o dicionário dos tipos. O código só carrega contrato e guarda contra regressão.

## Índice

1. Empacotamento
2. Áreas e papéis de pasta
3. Guardas de arquitetura
4. Dicionário de tipos
5. Composição
6. Resultado e erro
7. Porta de segredo
8. Abertura da sessão
9. Telemetria
10. Esquema SQL

## 1. Empacotamento

Um projeto publicável, um assembly, um pacote: `Bks.Engine`. O motor é só .NET 10. O adaptador de
banco vive dentro do assembly, em `Internal/`, e o banco é escolhido por configuração. O isolamento do
driver, que antes seria garantido por pacote separado, é garantido por guarda.

> *Decisão: um pacote só, com o driver isolado por guarda e não por projeto (ADR-033).*

> *Decisão: o motor é construído só em .NET 10, sem segunda plataforma (ADR-034).*

> *Decisão: o banco é escolhido por chave nas options, com o adaptador interno (ADR-035).*

A versão mora num lugar só, a `Version` do `Bks.Engine.csproj`. Três testes de `ReleaseVersionTests`
conferem que o assembly, a linha gravada em `bks.schema_version` e o `verify.sql` têm a mesma. Na pipeline, o
job de pacote recusa a tag que difere dela. O pacote leva o `README.md` e os símbolos em `.snupkg`.

> *Decisão: o pacote vai ao GitHub Packages e os scripts saem num arquivo anexado à mesma release do GitHub (ADR-045, ADR-065).*

`Directory.Build.props` liga `Nullable`, desliga `ImplicitUsings` e trata warning como erro: toda
dependência fica visível no `using`, que é o que as guardas de pureza leem.

Os testes usam o xUnit v3 sobre o Microsoft Testing Platform: o `global.json` de `app/dotnet/` liga
o runner novo do `dotnet test`, que o SDK 10 exige — o modo VSTest é recusado. Os pacotes
`xunit.runner.visualstudio` e `Microsoft.NET.Test.Sdk` ficam para o Test Explorer de ambientes que
ainda usam VSTest.

O `Bks.Engine.csproj` declara `InternalsVisibleTo` só para `Bks.Engine.Tests`: os testes dublam as portas
internas e leem o estado interno da sessão. A API de exemplo não entra nessa lista e usa só a superfície
pública; o que ela não consegue fazer com o público é lacuna da superfície.

O `Bks.Engine.Tests` referencia o projeto da API de exemplo, sem pacote novo. Os testes `SampleApi*`
exercitam os tipos reais dela, os executores, o `PasswordInput` e o `sql/`, em vez de cópias que poderiam
divergir. Por isso esses arquivos ficam fora da guarda que proíbe a faixa `622xx` na suíte: eles conferem
os códigos da academia.

A API de exemplo mostra o cache de idempotência do lado do consumidor, com o `InMemoryIdempotencyCache`,
desligado por padrão. Quem aquece é o endpoint, depois do `ExecuteAsync`, e ele grava só o sucesso. A
recusa fica fora porque o endpoint não distingue o erro que concluiu a chave do que a deixou em andamento,
como o `40010` e o `40008`. Gravar esse erro faria o cache responder diferente do banco, e o contrato do
cache admite esquecer uma chave, nunca divergir. A recusa reenviada segue respondida pelo banco.

## 2. Áreas e papéis de pasta

Seis áreas públicas, pelo papel do consumidor. O resto é `internal`, em `Internal/`, com uma pergunta
por pasta:

- como a sessão abre: `Session/`;
- o que roda em cada etapa: `Pipeline/`;
- o que o catálogo confere: `Contract/`;
- o que a suíte dubla: `Ports/`;
- o que é puro: `Domain/`;
- todo SQL e todo driver: `Database/PostgreSql/`.

A árvore de `tests/` espelha a de `src/`.

> *Decisão: seis namespaces públicos, ordenados pelo papel do consumidor (ADR-018).*

> *Decisão: `Internal/` responde uma pergunta por pasta, para o leitor deduzir onde está cada coisa (ADR-039).*

Cada pasta tem um papel, e o papel diz o que ela pode referenciar. A lista de cada papel vive em
`docs/canonical/PACOTES.md`.

| Papel | Pastas |
|---|---|
| código que executa transação | todas, salvo as abaixo |
| composição | `Hosting/` |
| abertura da sessão | `Internal/Session/` |
| adaptador PostgreSQL | `Internal/Database/PostgreSql/` |
| contrato JSON Schema | `Internal/Contract/` |

Não há papel de cache: a idempotência vem da linha do catálogo, e o motor fala com o cache só pela
porta pública. O adaptador é do consumidor.

> *Decisão: a idempotência é do motor, no banco, e o cache é só lido (ADR-040).*

## 3. Guardas de arquitetura

Treze guardas, em `tests/Bks.Engine.Tests/Architecture/`, conferem a estrutura antes do primeiro tipo
público. Uma regra sem guarda executável é intenção, e intenção não sobrevive à pressa.

| Guarda | Inspeciona | Por quê |
|---|---|---|
| pureza de domínio | `using` por papel de pasta | o código que executa transação não depende de framework nem de SDK de telemetria |
| fronteira de transporte | `using` de namespace confinado | o driver fica no adaptador do seu banco, e HTTP em nenhuma pasta |
| pureza de porta | interfaces de `Extensibility` | porta é assíncrona e não expõe transporte |
| superfície pública | tipos exportados | a superfície tem seis áreas, prefixo e nenhum material de chave |
| baseline de pacotes | `PackageReference` de todo `.csproj` | só entra pacote aprovado, na versão escrita |
| orçamento de comentário | `//` e `///`, e o `--` do SQL do motor | decisão mora aqui, não no código |
| vocabulário | tipos exportados contra `VOCABULARIO.md` | o léxico é lei, e o código o segue |
| superfície aprovada | membros públicos contra a lista e o XML | toda mudança de superfície aparece na revisão |
| tipo interno no lugar | tipos de topo não públicos | o que não é superfície mora em `Internal/` |
| espelho da suíte | pastas de `tests/.../Internal/` | o teste fica onde a peça está |
| código de erro por constante | literais numéricos de código no motor | o código nasce de `BksErrorCodes`, e o consumidor o trata pelo mesmo nome |
| `ConfigureAwait` | todo `await` e `await using` do motor | a biblioteca não depende do contexto de sincronização do consumidor |
| lista de nomes da telemetria | constantes de `BksDiagnostics` contra a lista da seção 9, e literais do motor | quem consulta a telemetria acha cada nome documentado, e nenhum nome nasce fora da constante |

> *Decisão: as guardas vivem no projeto de teste, em `Architecture/`, e entram antes do código (ADR-018).*

> *Decisão: as três guardas do release entram junto das sete, antes do código do motor (ADR-041).*

> *Decisão: a fronteira com o OpenTelemetry é por papel, API no núcleo e SDK na composição (ADR-022).*

> *Decisão: comentário sem ponteiro para documento e sem código de spec (ADR-021).*

**Como cada guarda é provada.** Um detector estático devolve a lista de violações, e três testes o
cercam: nenhuma violação no código real; a violação plantada é recusada; o legítimo parecido passa.
Sem o segundo, uma guarda quebrada passa verde para sempre; sem o terceiro, vira ruído e é desligada.
`GuardInventoryTests` confere o conjunto: treze detectores, os três testes de cada, nenhum teste pulado e
nenhum nome de `PACOTES.md` copiado em literal nos detectores. Foi provado por mutação: com um literal
plantado e um teste renomeado, ele falha.

O que os detectores leem de fonte está em `Architecture/Sources/`, e o que leem por reflexão, em
`Architecture/Reflection/`.

### Pureza de domínio

`DomainPurityDetector` lê os `using` de cada `.cs` de `src/Bks.Engine/` — simples, `static`, alias e
`global` — e recusa o que o papel da pasta não permite. O arquivo pertence ao papel da pasta mais
específica que o contém, e todo papel soma o do código que executa transação. Arquivo fora de
`src/Bks.Engine/`, como a API de exemplo, não é inspecionado.

O leitor de `using` e a árvore de fonte ficam em `Architecture/Sources/`, porque a fronteira de
transporte e o orçamento de comentário leem os mesmos arquivos.

### Fronteira de transporte

`TransportBoundaryDetector` confina os namespaces de transporte e de driver às pastas que
`PACOTES.md` lista: HTTP em nenhuma, o driver só no adaptador do seu banco, o adaptador só nele e na
composição. A exceção nomeada do exportador OTLP (OpenTelemetry Protocol) é tratada como mais um confinamento, a `Hosting/`.
Vale o confinamento mais específico do namespace, e `using static` e alias contam como `using`.

O casamento de pasta com os padrões `**` e `Pasta/**` dos documentos está em `FolderPattern`, comum às
duas guardas.

### Pureza de porta

`PortPurityDetector` olha, por reflexão, as interfaces públicas de `Bks.Engine.Extensibility`. Todo
método devolve `Task`, `Task<T>`, `ValueTask` ou `ValueTask<T>`, e nenhum parâmetro ou retorno é de
namespace confinado pela fronteira de transporte. Argumento genérico e elemento de array contam: um
`Task<HttpClient>` é recusado.

As amostras de reflexão ficam em `Bks.Engine.Tests.Architecture.Samples`, no assembly de teste; a
guarda sobre o código real lê só o assembly `Bks.Engine`.

### Superfície pública

`PublicSurfaceDetector` olha os tipos exportados de `Bks.Engine` e recusa:

- tipo fora das seis áreas públicas, ou numa área `Internal`;
- tipo sem o prefixo `Bks`, ou interface sem `IBks`;
- membro público que expõe `byte[]`, `System.Security.Cryptography` ou namespace confinado pela
  fronteira de transporte.

Tipo aninhado é julgado pelo tipo que o declara.

As seis áreas são constante do detector, e não lista de documento: a regra 6 da especificação das guardas
as fixa, e acrescentar área muda a superfície do pacote. O que a reflexão lê de assinatura fica em
`Architecture/Reflection/SignatureTypes`, comum à pureza de porta.

As amostras que dependem de namespace ficam em `Bks.Engine.Internal.Sample`, `Bks.Engine.Other`,
`Bks.Engine.Sessions` e `Bks.Engine.Extensibility`, dentro do assembly de teste. Nenhuma guarda sobre
o código real lê o assembly de teste.

### Baseline de pacotes

`PackageBaselineDetector` lê como XML todo `.csproj` de `app/dotnet/`, a API de exemplo inclusive, e
confere cada `PackageReference` contra a lista do projeto em `PACOTES.md`. O projeto é o nome do arquivo.
Recusa pacote fora da lista, com a marca de proibido quando ele está na seção de proibidos, e versão
diferente da escrita. Pacote com versão "a fixar" no documento não entra no `.csproj` em versão nenhuma:
a versão é escrita no documento antes.

### Orçamento de comentário

`CommentBudgetDetector` agrupa as linhas que começam por `//` ou `///`, depois de espaço, em blocos:
linha em branco ou de código fecha o bloco. Recusa bloco acima de cinco linhas e linha com marca de
severidade, ponteiro para documento ("Ver ARCHITECTURE", "See README") ou código de spec (`ADR-`, `CA-`,
`TASK-`, `FEAT-` e `TEST-` numerados, nome de fase). Texto em string literal não é comentário.

As marcas, os ponteiros e os códigos são as únicas listas de regra dentro de um detector: são regra fixa
do perfil e não variam por projeto.

### Vocabulário

`VocabularyDetector` confronta os tipos exportados de `Bks.Engine` com `docs/canonical/VOCABULARIO.md`
e recusa: tipo ausente do dicionário; linha `entregue` sem tipo no código; linha `planejado` com o tipo
já no código; tipo em namespace diferente do da linha. A comparação usa o nome mais a aridade genérica,
e por isso `` BksResult`1 `` bate com `BksResult<T>`.

A linha passa a `entregue` na mesma entrega que cria o tipo: a especificação que entrega um tipo público
muda o dicionário junto.

### Superfície aprovada

`ApprovedSurfaceDetector` confronta a superfície de `Bks.Engine` com
`tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` e com o XML de documentação, que o
`Bks.Engine.csproj` gera. Recusa membro fora da lista, linha sem membro e membro sem documentação. A
lista muda à mão, na entrega que muda a superfície, para a diferença aparecer na revisão.

Cada linha é o ID de documentação do C#, gerado por `Reflection/DocumentationId`: `T:`, `M:`, `P:`,
`F:` e `E:`, com namespace, tipo e assinatura. É a mesma chave do XML, e por isso uma chave só serve às
três recusas. Entram os membros públicos e protegidos; os gerados pelo compilador ficam fora.

O ID gerado foi confrontado com o XML do compilador na primeira entrega com tipo público, e os dois
batem. O confronto achou duas diferenças, resolvidas assim:

- o campo `value__` do enum é do runtime e nunca vai ao XML: campo de nome especial fica fora da
  superfície;
- o construtor implícito de um `record` é superfície sem documentação: o tipo público declara o
  construtor sem parâmetros e o documenta.

O primeiro `delegate` público, o `BksSptCall<T>`, trouxe uma terceira. O construtor, o `Invoke`, o
`BeginInvoke` e o `EndInvoke` dele são implementados pelo runtime e não vão ao XML. Método marcado como
implementado pelo runtime fica fora da superfície, e o `delegate` entra na lista só pela linha do tipo.

### Tipo interno no lugar

`InternalPlacementDetector` olha todos os tipos de `Bks.Engine` e recusa tipo de topo não público fora
de `Bks.Engine.Internal`: o que não é superfície mora em `Internal/`, e o leitor sabe onde procurar.
Tipo aninhado é do tipo que o declara. Tipo gerado pelo compilador — nome iniciado por `<` ou marcado
com `[CompilerGenerated]`, como os atributos que ele embute no assembly — não conta.

### Espelho da suíte

`SuiteMirrorDetector` compara as pastas de `tests/Bks.Engine.Tests/Internal/` com as de
`src/Bks.Engine/Internal/` e recusa a pasta de teste sem par em `src/`. O teste de uma peça interna fica
onde a peça está, e quem procura um sabe onde achar o outro. Sem `Internal/` de teste, a guarda passa.

### Lista de nomes da telemetria

`TelemetryNamesDetector` lê a tabela de "A lista de nomes", na seção 9, e a compara com as constantes
públicas de `BksDiagnostics` nos dois sentidos. Toda constante aparece na lista, como nome ou como valor
de conjunto fechado, e todo nome da lista é constante. A mesma guarda recusa, no motor fora de
`BksDiagnostics`, o texto solto igual a um nome da lista. O prefixo `CALL ` do span da `spt` é a exceção,
porque o nome completo leva a `spt` chamada.

As listas que as guardas usam vêm só dos documentos normativos (NF19). O leitor em
`Architecture/Documents/` sobe a partir da saída do teste até `docs/canonical/` e lê `PACOTES.md` e
`VOCABULARIO.md`; documento ausente faz a guarda falhar, nunca a pula. O leitor depende dos títulos de
seção e das colunas dos dois documentos, que por isso têm forma fixa.

## 4. Dicionário de tipos

O dicionário normativo é `docs/canonical/VOCABULARIO.md`. Os tipos entregues até aqui:

| Tipo | Área | Papel |
|---|---|---|
| `BksEngineOptions` | `Hosting` | configuração estática do motor |
| `BksDatabase` | `Hosting` | chave que escolhe o banco |
| `BksCompositionException` | `Hosting` | composição recusada na subida |
| `BksEngineServiceCollectionExtensions` | `Hosting` | `AddBksEngine` |
| `BksDiagnostics` | `Diagnostics` | nomes da fonte e do medidor |
| `BksResult<T>` | `Sessions.Results` | valor ou coleção de erros |
| `BksError` | `Sessions.Results` | natureza, origem, código, mensagem e fonte |
| `BksErrorType` | `Sessions.Results` | natureza do erro |
| `BksErrorOrigin` | `Sessions.Results` | origem do erro |
| `BksErrorCodes` | `Sessions.Results` | os códigos do motor como constantes, pelo significado |
| `IBksSecretProvider` | `Extensibility` | porta de segredo |
| `BksSecret` | `Extensibility` | segredo que não se revela no texto |
| `IBksSessionFactory` | `Sessions` | abre a sessão |
| `IBksSession` | `Sessions` | sessão de uma unidade de trabalho |
| `BksRequestHeader` | `Sessions` | o que o host entrega para abrir a sessão |
| `BksIdentity` | `Sessions` | identidade resolvida |
| `IBksIdentityResolver` | `Extensibility` | porta de identidade |
| `IBksReferenceDateProvider` | `Extensibility` | porta de data de referência |
| `IBksAuthorizer` | `Extensibility` | porta de autorização, antes do catálogo |
| `BksAction` | `Sessions.Transactions` | actions por bitmask: `Validate`, `Execute`, `Confirm`, `Cancel` |
| `BksExecutionMode` | `Sessions.Transactions` | modo da execução: `Complete`, `Pending`, `ConfirmPending`, `CancelPending`, `Reverse` e `Evaluate` |
| `BksTransactionContext` | `Sessions.Transactions` | contexto da transação, imutável |
| `BksEnvelopeSeed` | `Sessions.Transactions` | o contexto e o código, entregues à fábrica do envelope |
| `BksTransactionEnvelope<TOut>` | `Sessions.Transactions` | a mensagem de cada action |
| `BksActionMessage` | `Sessions.Transactions` | mensagem de uma action, criada por `From` |
| `BksSptCall<T>` | `Sessions.Transactions` | a chamada à `spt` amarrada à action |
| `BksExecutor<TEnvelope, TOut>` | `Sessions.Transactions` | base comum, que o consumidor não deriva |
| `BksTransactionalExecutor<TEnvelope, TValidation, TOut>` | `Sessions.Transactions` | a base de toda transação |
| `BksValidationStep<TIn>` | `Sessions.Transactions` | a validação pura da entrada, antes da chave |
| `BksPostProcessingStep<TEnvelope, TOut>` | `Sessions.Transactions` | o pós-processamento, depois do executor |
| `BksPendingDecision<TOut>` | `Sessions.Transactions` | a decisão da pendente pelo pós crítico, uma vez |

### Uma base de executor só

O consumidor deriva de `BksTransactionalExecutor<TEnvelope, TValidation, TOut>`, para gravação e para
consulta. O que muda entre uma e outra é a linha do catálogo, que diz se há log, se há idempotência e se
a regra mora na `spt`. O tipo do executor não muda nada disso. `BksExecutor<TEnvelope, TOut>` existe para
o registro restringir o executor a um tipo só. O construtor dela é `private protected`, e por isso nenhum
tipo de fora do assembly a deriva direto.

Só `ApplyRuleAsync` é abstrato. As demais ações chamam, por padrão, o `BksSptCall<T>` que recebem.
Assim, o executor de uma transação comum tem um método só.

> *Decisão: um executor só, e o catálogo decide log, idempotência e onde mora a regra (ADR-054).*

### O contexto não guarda o que a `spt` devolve

`BksTransactionContext` é um `record` com todas as propriedades `init`. O motor o monta uma vez, depois
do catálogo e antes da fábrica do envelope, e o passa por parâmetro, sem `AsyncLocal`. Status, saída e
erro de cada action voltam no resultado do runner, e o `TransactionSeqLogId` volta no `BksResult<T>`. Um
contexto que mudasse no meio da execução faria o envelope e o executor lerem estados diferentes da mesma
transação.

> *Decisão: o `TransactionSeqLogId` volta no resultado, e o contexto segue imutável e sem retorno da `spt` (ADR-053).*

O `TransactionSeqLogId` é o NSU (número sequencial único) do log: o número que a sequência `bks.transaction_id_seq` dá à transação
na etapa 1 do `Execute`. O contexto também tem o campo, mas só na decisão sobre uma pendente ele vem
preenchido, com o número que quem decide passou no `BksTransactionKey`. Na execução ele fica nulo, porque o
número ainda não existe quando a fábrica do envelope roda. Assim o contexto nunca recebe o que a `spt`
devolveu, e a fábrica da decisão sabe qual transação está remontando.

> *Decisão: o NSU do log se chama `TransactionSeqLogId` em toda a API e entra no contexto só na decisão, vindo de quem chama (ADR-061).*

## 5. Composição

`AddBksEngine(BksEngineOptions options)` recebe as options prontas. O host as liga do `IConfiguration`
com `GetSection("Bks").Get<BksEngineOptions>()`; a ligação é do host, e o motor não depende de
configuração.

> *Decisão: options prontas em vez de `Action<BksEngineOptions>` (ADR-047).*

`BksEngineOptions` é `record` com `init`, e um `Action<T>` recebe a instância já criada, onde
propriedade `init` não se atribui. A forma da chamada cede para a imutabilidade ficar. As options entram
no contêiner como instância, sem `IOptions<T>`, porque não mudam depois da subida.

A composição valida as options na hora e recusa com `BksCompositionException`, nomeando a propriedade.
Recusa também a segunda chamada no mesmo `IServiceCollection`. A exceção é erro de programação e nunca
vira resultado.

A composição não faz I/O. Ela declara a fonte de spans e o medidor de nome `Bks.Engine` pelo registro
do OpenTelemetry, que só vale quando o host cria o provider. O `AddBksEngine` não cria provider.

`AddBksEngineTelemetry`, encadeado depois, é quem cria: chama `AddOpenTelemetry` com o recurso
`service.name` e `bks.tenant.id`, a fonte e o medidor do motor, o `Tracing` e o `Metrics` de
`BksTelemetryOptions`, o log e o `UseOtlpExporter`. É o único ponto do motor que toca o SDK e o exportador,
dentro de `Hosting/`. Recusa sem o `AddBksEngine`, na segunda chamada e com `ServiceName` vazio. Um
processo serve um tenant, e por isso o tenant é atributo do recurso, não de cada span.

Cada porta tem um adaptador padrão, registrado com `TryAdd`, e uma troca explícita, encadeada em
`AddBksEngine`. A troca remove o registro anterior e aceita o tempo de vida que o consumidor declarar,
`Scoped` por padrão. Como o padrão entra com `TryAdd`, a troca feita antes de `AddBksEngine` também
vale. A porta de autorização segue a mesma forma: o padrão é o host confiável, `TrustedHostAuthorizer`,
que autoriza tudo, e `AddBksAuthorizer<T>()` o troca.

### O registro por código

`AddBksTransaction<TIn, TEnvelope, TOut>(code, configure)` roda o `configure` na hora sobre um
`BksTransactionBuilder<TIn, TEnvelope, TOut>`. O builder guarda a fábrica do envelope e o tipo do
executor; o construtor dele é interno, e o consumidor só o recebe. A restrição de `.Executor<T>()` é
`BksExecutor<TEnvelope, TOut>`: um executor de outro envelope ou de outra saída não compila.

O registro de cada código vai para o `TransactionRegistry`, em `Internal/Contract/`, um singleton
guardado como instância no `IServiceCollection` e consultado por código na execução. Ele guarda o
registro sem os tipos genéricos, com os tipos de entrada, de saída e do executor à mão. Assim a sessão
confere `TIn` e `TOut` sem reflexão sobre o builder. O executor entra como `Scoped`.

Falta de envelope, falta de executor e código repetido recusam com `BksCompositionException`, com o
código na mensagem. O registro não abre conexão e não lê o catálogo. Log, idempotência e onde mora a
regra ficam na linha do catálogo, lida na execução.

> *Decisão: o registro é tipado, com fábrica de envelope e sem mapeador, e o executor é `Scoped` (ADR-039, ADR-053).*

### As portas internas

Quatro portas em `Internal/Ports/` separam o pipeline do banco, e a suíte as dubla:

| Porta | O que faz |
|---|---|
| `ICatalogReader` | lê a linha ativa do código, sem cache |
| `ISptRunner` | chama a `spt` e devolve status, saída, erro e `transaction_id` |
| `IIdempotencyStore` | consulta o desfecho da chave, pede o estado 1, grava a chave em 4 e em 3, encerra a chave sem log e acrescenta o passo à trilha |
| `ITransactionLogReader` | lê a linha do log, pelo NSU ou pela chave, a chave sem linha e a trilha |

A linha do catálogo, `CatalogEntry`, é tipo de domínio, em `Internal/Domain/`: a máscara e o tradutor
da `spt` a recebem inteira, em vez de um `bool` por declaração, e o domínio não depende da porta que a lê.

A implementação das quatro é o adaptador PostgreSQL, em `Internal/Database/PostgreSql/`, que o
`AddBksEngine` registra quando `Database` é `PostgreSql`. Nenhuma recebe conexão por parâmetro: a conexão
é da sessão.

### O adaptador PostgreSQL

As quatro portas, o conector e o mapeamento de erro do driver moram em `Internal/Database/PostgreSql/`, a
única pasta que referencia `Npgsql` e `Dapper`.

- **O catálogo** é um `SELECT` inline da linha ativa do código, pelo `Dapper`, com as três colunas no
  mesmo comando e sem cache. Sem linha ativa, recusa com `50101`. O `spt_name` fora da forma
  `schema.nome`, os dois em `snake_case` minúsculo, recusa com `50102`, antes de qualquer `CALL`.
- **O runner** monta o `CALL` com o `spt_name` já validado e liga cada parâmetro por nome, com o tipo do
  banco declarado. O `p_context` e o `p_payload` vão como `jsonb`. O `timeout_seconds` da linha vai ao
  comando, e `0` é sem limite. O runner devolve `p_status`, `p_payload_out`, `p_error` e
  `p_transaction_id`, e não toca no contexto.
- **A chave** consulta o desfecho por `bks.fcn_idempotency`, com `0` quando ela não existe, e escreve por
  `bks.spx_idempotency`, lendo o `p_rows`. O estado 1 é o pedido da `[20]`; o 3, a conclusão com erro.

A exceção do driver vira erro de infraestrutura num ponto só, `PostgreSqlErrors`, e a mensagem do banco
nunca sai:

| Caso | Código | Origem |
|---|---|---|
| `SQLSTATE` `42883`, procedure inexistente | `50103`, com o nome da `spt`; vazio quando falta rotina do motor | `SqlRuntime` |
| tempo do comando esgotado | `50104` | `SqlRuntime` ou `Network` |
| outro `SQLSTATE` | `50105`, com o `SQLSTATE` | `SqlRuntime` |
| conexão recusada ou que não abre | `50105` | `Network` |

A falha ao abrir a conexão é sempre `50105`, mesmo quando o driver a reporta como tempo esgotado: o
`50104` é o tempo limite da `spt`, que o catálogo declara, e não o da conexão. O tempo esgotado também não
conclui a chave em 3. O motor não sabe se a `spt` commitou, e a chave fica em 1 para a apuração.

### A conexão por sessão

A sessão amarra a sua conexão a um `SessionConnectionSlot`, registrado por escopo, e os adaptadores a
pedem pela porta interna `ISessionConnection`. Assim o catálogo, a chave e o runner do mesmo escopo usam a
mesma conexão sem recebê-la por parâmetro. A conexão abre no primeiro pedido, pelo `PostgreSqlConnector`,
e o descarte da sessão a fecha, o que a devolve ao pool do Npgsql.

## 6. Resultado e erro

Toda saída pública devolve `BksResult<T>`: o valor, no sucesso, ou a coleção de erros, na falha.
Falha de validação, de identidade ou de infraestrutura volta como resultado, nunca como exceção. A
exceção fica para erro de programação, como a composição recusada.

> *Decisão: erro em dois eixos, natureza e origem, numa coleção (ADR-009, ADR-023).*

`BksError` tem a natureza (`Contract`, `Infrastructure`, `Business`, `Security`), a origem (`Engine`, as do banco,
`Network` e `Application`), o código, a mensagem e a fonte. Na falha da sessão, a coleção traz o erro técnico e, em
seguida, o `Business` reportável com o código e a mensagem padrão das options. O cliente vê o
reportável; o técnico vai ao span. O motor não atribui origem ao erro do consumidor: quem cria o
`BksError` escolhe, e o código do consumidor usa `Application`.

A fonte é preenchida por `CallerMemberName` e `CallerFilePath` no construtor de `BksError`, no formato
`Arquivo.Membro`. Ela vai ao span e nunca ao cliente.

`BksResult<T>` não tem construtor público: nasce por `Success` ou por `Failure`, e falha sem erro é
recusada. Não há marca de replay: o replay devolve o resultado da primeira execução, intacto, e
aparece na telemetria da idempotência.

> *Decisão: sem flag de replay no resultado, como no motor NQuantic 3.x (ADR-048).*

### Os códigos da transação

Cada recusa do `ExecuteAsync`, do `ExecutePendingAsync`, das duas decisões, da recuperação, do encerramento
e do estorno tem um código fixo, e o código diz onde procurar a causa. A coluna do meio é o que provoca o erro, e a última, o que conferir primeiro:

| Código | Constante em `BksErrorCodes` | Natureza | Causa | Onde olhar |
|---|---|---|---|---|
| `40001` | `InvalidSessionHeader` | `Contract` | `DeviceId` vazio ou só com espaços no cabeçalho da sessão | o `BksRequestHeader` que o host montou |
| `40002` | `TransactionNotRegistered` | `Contract` | o código não tem registro na composição | o `AddBksTransaction` do host |
| `40003` | `TransactionTypesMismatch` | `Contract` | `TIn` ou `TOut` diferentes dos do registro | a chamada de `ExecuteAsync` contra o registro |
| `40004` | `BodyTypeMismatch` | `Contract` | o tipo do corpo da mensagem não bate com o `input_schema` | o `ToInputMessage` do envelope e o `input_schema` do catálogo |
| `40005` | `PayloadViolatesInputSchema` | `Contract` | o payload viola o `input_schema`, um erro por violação | o valor enviado; a mensagem nomeia a violação |
| `40006` | `TwoTransitionsInMask` | `Contract` | duas transicionadoras na mesma máscara | o `ActionMask.Compose`; o executor do consumidor não provoca |
| `40007` | `IdempotencyKeyRequired` | `Contract` | chave nula, vazia ou só com espaços no código com `uses_idempotency` | a chave passada ao `ExecuteAsync` |
| `40008` | `IdempotencyKeyAlreadyRegistered` | `Contract` | a corrida de duas sessões na mesma chave, ou a chave já usada por outro código | `bks.idempotency`, coluna `transaction_code`, e o span `bks.idempotency.check` |
| `40009` | `ConcurrentSessionUse` | `Contract` | a mesma sessão usada por duas chamadas ao mesmo tempo | o host, que compartilhou a sessão |
| `40010` | `ExecutionInProgress` | `Contract` | a chave em andamento | a chamada original ainda rodando, ou a chave em 1 depois de um tempo esgotado |
| `40011` | `OperationRequiresLog` | `Contract` | o modo pendente, a decisão, a recuperação, o encerramento ou o estorno num código sem `writes_log` | a coluna `writes_log` do catálogo |
| `40012` | `ReversalOfOtherCode` | `Contract` | o `BksTransactionKey` da original tem código diferente do que o estorno desfaz | o `.Reverses` do registro contra o código da chave |
| `40013` | `ReversalRouteMismatch` | `Contract` | o código de estorno por `ExecuteAsync` ou `ExecutePendingAsync`, ou o `ReverseAsync` com código sem ligação | o `.Reverses` do registro |
| `40014` | `PendingDecisionNotAllowed` | `Contract` | o pós decide a pendente fora do crítico do `ExecutePendingAsync` com o executor em sucesso, ou decide duas vezes | o registro do pós e a chamada ao `decision` |
| `50001` | `UnexpectedSessionFailure` | `Infrastructure` | uma porta lançou exceção na abertura da sessão | `bks.exception.type` no `bks.session.open` |
| `50002` | `UnexpectedExecutionFailure` | `Infrastructure` | exceção inesperada de porta, fábrica ou executor | o tipo da exceção no span `bks.transaction.execute` |
| `50101` | `CatalogEntryNotFound` | `Infrastructure` | o código sem linha ativa no catálogo | `bks.transaction_catalog`, coluna `active` |
| `50102` | `CatalogEntryUnreadable` | `Infrastructure` | schema ilegível ou `spt_name` fora do formato | os schemas e o `spt_name` da linha do catálogo |
| `50103` | `SptNotFound` | `Infrastructure` | a `spt` do catálogo não existe no banco | o `spt_name` contra as procedures instaladas |
| `50104` | `SptTimeout` | `Infrastructure` | o tempo limite da `spt` esgotou | o `timeout_seconds` do catálogo; a chave fica em 1 para a apuração |
| `50105` | `DatabaseFailure` | `Infrastructure` | falha do banco sem envelope, a conexão inclusive | o log do banco; a mensagem dele não chega ao resultado |
| `50106` | `SptReplyOutOfContract` | `Infrastructure` | o retorno da `spt` fora do contrato | o `p_error` e o `transaction_id` que a `spt` devolveu |
| `50107` | `OutputViolatesOutputSchema` | `Infrastructure` | a saída da `spt` fora do `output_schema` | o `p_payload_out` contra o `output_schema` |
| `50201` | `TransitionWithoutSptCall` | `Infrastructure` | a transicionadora devolveu sucesso sem chamar a `spt` | a action sobrescrita no executor |
| `50202` | `SecondSptCall` | `Infrastructure` | a action chamou a `spt` duas vezes | a action sobrescrita no executor |
| `50203` | `CallCancelledBeforeConfirm` | `Infrastructure` | o token da chamada cancelado entre o `Execute` e o `Confirm`; é a causa do `Cancel` | quem cancelou o token; a chave em 3 e o `info_cancel` do log com o código |
| `50204` | `CompensationFailed` | `Infrastructure` | o `Cancel` da compensação falhou | o span `CALL {spt}` do `Cancel` e a linha do log |
| `50205` | `CriticalPostProcessingFailed` | `Infrastructure` | o pós crítico falhou, e o motor tentou desfazer a transação; é também a causa do estorno automático; com o `50204` depois dele, o desfazer falhou | o erro do pós antes dele na coleção, a chave em 3 e o `info_cancel` do log |
| `50301` | `CriticalIdempotencyCacheFailed` | `Infrastructure` | o cache declarado crítico falhou ou lançou | o evento `bks.error` do span `bks.idempotency.check` e o próprio cache |
| `50500` | `SptUnexpectedFailure` | `Infrastructure` | falha inesperada dentro da `spt`, capturada pelo bloco `EXCEPTION` do template | `bks.error.source` com a `spt`; o `sqlstate` fica no `p_error` |
| `50600` | `SptCalledWithoutLog` | `Infrastructure` | uma `spt` que grava foi chamada sem o bit de registro | o `writes_log` do catálogo |
| `52001` | `SecretUnavailable` | `Infrastructure` | a string de conexão não está na porta de segredo | o `ConnectionSecretName` das options e o `IBksSecretProvider` |
| `52002` | `ConnectionStringRefused` | `Infrastructure` | a string de conexão recusada pela política do banco | `Host`, `Database` e `SSL Mode` da string |
| `52003` | `ReferenceDateUnavailable` | `Infrastructure` | o provedor da data de referência falhou | o `IBksReferenceDateProvider` do host |
| `60600` | `ReversalOriginalNotFound` | `Business` | a original do estorno não existe, é de outro código ou de outro tenant | o NSU e o código no `business_log` do tenant |
| `60601` | `ReversalOriginalIsReversal` | `Business` | a original é, ela mesma, um estorno | o `reversal_of` da linha do log |
| `60602` | `ReversalOriginalNotConfirmed` | `Business` | a original não está confirmada | o `status` da linha do log |
| `60603` | `ReversalOriginalAlreadyReversed` | `Business` | a original já foi estornada; vem do motor, ou da `spt` quando a original mudou depois da leitura | o `reversed_at` da linha do log |
| `60604` | `ReversalAlreadyConfirmed` | `Business` | o desfazer de um estorno já confirmado, recusado pela `bks.spx_reverse_transaction` | a linha do estorno no log |
| `60700` | `DecisionHeaderMismatch` | `Business` | o cabeçalho da decisão difere do da execução; a mensagem nomeia o campo | a sessão que decide contra o usuário, o dispositivo, o canal, a chave e o aprovador gravados no log |
| `60701` | `NoPendingTransaction` | `Business` | não há pendente com esse NSU e código no tenant, ou a decisão não cabe no estado | o `BksTransactionKey` e o `status` e o `reversed_at` da linha do log |
| `60702` | `ConfirmOfCancelledTransaction` | `Business` | confirmar a pendente já cancelada | a linha do log, com `status` P e marca |
| `60703` | `CancelOfReversedTransaction` | `Business` | cancelar a transação já estornada; a mensagem traz o estorno | o `reversal_transaction_id` da linha do log |
| `60704` | `RehydrationReturnedNull` | `Business` | o `rehydrate` do registro devolveu nulo | a fábrica de reidratação contra a entrada gravada no `info_execute` |
| `60705` | `CancelledByDecision` | `Business` | a causa do cancelamento pedido; o reenvio da chave cancelada o devolve | o `info_cancel` do log e a chave em 3 |
| `60706` | `TransactionNotFound` | `Business` | a recuperação não acha a transação com esse identificador e código; a mensagem não diz se faltou a transação, o código ou o tenant | o NSU ou a chave, o código e o tenant da sessão; a chave concluída sem linha no log também recusa |
| `60707` | `CloseRequiresUnknownExecution` | `Business` | o encerramento de estado que não é `ExecutionUnknown`; a mensagem nomeia o estado apurado | a recuperação da mesma chave, o `timeout_seconds` do catálogo e a linha do log |
| `60708` | `ExecutionClosed` | `Business` | a causa gravada na chave encerrada; o reenvio da chave a devolve, e a etapa 1 do `Execute` da `spt` atrasada recusa com ela | a trilha da chave, com o passo `Execute` em estado 3 |
| `60999` | `TransactionNotCompleted` | `Business` | o reportável padrão que o motor acrescenta a toda falha; muda com o `DefaultFailureCode` | os erros antes dele na coleção |
| `70001` | `IdentityRefused` | `Security` | usuário ausente, credencial recusada ou tenant diferente do das options | `bks.identity.refusal` no `bks.session.open` |
| `70002` | `NotAuthorized` | `Security` | a autorização negou o código | o `IBksAuthorizer` e o motivo no span |

O consumidor trata um código pela constante, e não pelo número, como no `README.md`. O erro que a `spt`
declara no `p_error` chega com o código dela, como o `60100` da nota de exemplo, e com a
origem `SqlBusiness` ou `SqlTransaction`. Os blocos do template devolvem dois códigos. O `50500`,
`SptUnexpectedFailure`, vem da falha inesperada dentro da `spt`. O `p_error` traz o `sqlstate` e o `routine`, a rotina e
a linha que falharam, sem a mensagem do banco; o motor não os repassa ao resultado nem ao span. O `50600`, `SptCalledWithoutLog`, vem da chamada sem o bit
de log a uma `spt` que grava.

> *Decisão: os códigos da transação e a origem de cada erro foram aprovados junto com o contrato do executor (ADR-053).*

## 7. Porta de segredo

A string de conexão vem só da porta de segredo, `IBksSecretProvider`. O motor nunca a lê da
configuração direto, e o consumidor que usa cofre troca a porta.

> *Decisão: segredo por porta, com repositório em memória como padrão (ADR-047).*

O padrão é o repositório em memória, preenchido com `Secrets` das options. A string de conexão é o
segredo de nome `ConnectionSecretName`. Segredo ausente devolve `Infrastructure` `52001`; a composição
não recusa, porque não sabe se o consumidor trocará a porta depois.

`BksSecret` guarda o valor e devolve `***` em `ToString()`, para o valor não chegar a log, mensagem ou
span por descuido. O valor sai só por `Reveal()`. A mensagem de erro nomeia o segredo, nunca o valor.

## 8. Abertura da sessão

Uma sessão por unidade de trabalho: `IBksSessionFactory.OpenAsync(header, ct)` devolve
`BksResult<IBksSession>`, e a sessão é descartada com `await using`. A abertura é uma cascata, e o
primeiro passo que recusa encerra:

| # | Passo | Recusa com |
|---|---|---|
| 1 | `DeviceId` não vazio | `Contract` `40001` |
| 2 | abre o escopo do contêiner | — |
| 3 | resolve a identidade pela porta | `Security` `70001` |
| 4 | o tenant da identidade é o das options | `Security` `70001` |
| 5 | pede a string de conexão pela porta de segredo | `Infrastructure` `52001` |
| 6 | aplica a política de conexão do banco da chave | `Infrastructure` `52002` |
| 7 | resolve a data de referência, se houver provedor | `Infrastructure` `52003` |
| 8 | gera o `CorrelationId` | — |

Em qualquer recusa, o escopo é descartado antes de o resultado voltar. A coleção traz o erro técnico e
o `Business` reportável. Porta que lança exceção vira `Infrastructure` `50001`, o cancelamento que nasce dentro dela incluído; só o
cancelamento do token da chamada propaga, e o escopo da abertura é descartado nos dois casos.
A métrica da abertura leva o canal da identidade resolvida, e vazio quando a abertura recusa antes dela: o
canal do cabeçalho vem do chamador e, livre, faria a métrica crescer sem limite. O span leva o do cabeçalho.

Usuário ausente, credencial recusada e tenant divergente dão o mesmo `70001`, com a mesma mensagem: um
código por capacidade, para a resposta não dizer qual verificação falhou. O código que o resolver do
consumidor devolve não chega ao resultado.

> *Decisão: um código por capacidade na recusa de identidade (ADR-017).*

O estado da abertura vive num contexto interno, `SessionOpening`, que cada passo lê e completa. Cada
passo é um método curto que devolve o erro ou nada; a cascata os encadeia com `??`.

### O escopo pelo contêiner

A fábrica de sessão abre o escopo com `IServiceScopeFactory.CreateAsyncScope()` e resolve as portas
pelo `ServiceProvider` dele, como o motor NQuantic. Por isso `Internal/Session/` tem papel próprio, que
acrescenta `Microsoft.Extensions.DependencyInjection` ao do código que executa transação. Fora de
`Hosting/` e de `Internal/Session/`, a guarda de pureza segue recusando as abstrações de DI.

> *Decisão: abstrações de DI em `Hosting` e na abertura da sessão (ADR-031, ajustado pelo ADR-048).*

### Identidade padrão

O padrão é o host confiável: aceita o `UserId` que o host já resolveu como `Subject`, com `Channel` e
`ApproverId` do cabeçalho e o tenant das options. Sem `UserId`, recusa. A `Credential` e os `Headers`
ficam para um resolver do consumidor, trocado por `AddBksIdentityResolver<T>()`.

### Política de conexão

A chave `Database` escolhe a política na composição. A do PostgreSQL lê a string com o
`NpgsqlConnectionStringBuilder` e recusa a string que não se lê, ou que não tem `Host` ou `Database`.
Exige SSL (Secure Sockets Layer), com `SSL Mode` `Require`, `VerifyCA` ou `VerifyFull`, salvo quando todo host da lista é `localhost` ou
`127.0.0.1`. Um host remoto na lista basta para exigir SSL.

> *Decisão: SSL exigido, com exceção só para host local (ADR-047).*

### Data de referência

A data de referência é resolvida uma vez, na abertura, pela porta `IBksReferenceDateProvider`, que
recebe a identidade resolvida. Sem provedor registrado, a data fica nula. Todas as transações da sessão
usam a mesma data.

### A entrada do `ExecuteAsync`

`IBksSession.ExecuteAsync<TIn, TOut>(code, input, idempotencyKey, ct)` entrega a chamada ao núcleo do modo
completo, `CompleteExecution`, em `Internal/Pipeline/`. A sessão resolve do escopo as options, o registro,
o autorizador, a leitura do catálogo e o contrato da mensagem, e o núcleo não toca no contêiner. A ordem é fixa, e cada passo que
recusa encerra a chamada:

| Passo | Recusa |
|---|---|
| o código tem registro | `Contract` `40002` |
| `TIn` e `TOut` são os do registro | `Contract` `40003` |
| a marca de chamada em curso está livre | `Contract` `40009` |
| a porta de autorização aceita a máscara `7` | `Security` `70002` |
| a linha ativa do catálogo | o erro da porta |
| a chave, no código com `uses_idempotency` | `Contract` `40007` |
| o batimento do corpo da mensagem com o `input_schema` | `Contract` `40004` |
| a instância do payload contra o `input_schema` | `Contract` `40005`, um por violação |
| a `[20]`, no código com `uses_idempotency` | `Contract` `40008` |
| a condução do executor | o erro da action |

O token já cancelado lança `OperationCanceledException` antes do primeiro passo. Exceção de qualquer
porta vira `Infrastructure` `50002`, com o tipo da exceção no span. Só o cancelamento do token da chamada
propaga: o que nasce dentro de uma porta, como o tempo limite de um `HttpClient`, é exceção como as outras. A marca é
solta no `finally`, com sucesso, falha ou exceção.

A chave é conferida depois do catálogo porque é a linha do catálogo que diz se o código usa
idempotência. No código sem idempotência, a chave informada não entra no contexto da transação.

Toda falha ganha o `Business` padrão das options no fim da coleção, salvo quando já traz um `Business`.
O span `bks.transaction.execute` leva o código e o canal, um evento `bks.error` por erro e, na recusa de
autorização, o motivo que a porta deu. O motivo é a mensagem do erro que o autorizador devolve, com o
usuário, o aprovador e o dispositivo trocados por `***`.

Depois da chave, o núcleo monta o `BksTransactionContext`, chama a fábrica do envelope com ele e confere
o contrato da mensagem de `ToInputMessage`. A exceção da fábrica vira `50002`, como a das portas. A
sessão resolve do seu escopo as portas da chave e do runner e o executor do código, e as entrega ao
núcleo num `ExecutionPorts`.

> *Decisão: a autorização vem antes do catálogo, sem tocar no banco, e recebe a identidade, o código e a máscara (ADR-053).*

### O contrato da mensagem

O `input_schema` da linha do catálogo descreve o payload que vai à `spt`, e o motor o confere em dois
tempos, com o `NJsonSchema` no draft-07. Os dois vivem em `Internal/Contract/`, a única pasta que
referencia o pacote; o `Newtonsoft.Json`, que ele traz, não aparece no código do motor.

- **O batimento** compara o tipo do corpo da mensagem com o schema. Cada propriedade do schema tem de
  existir no tipo, com tipo JSON compatível, e o tipo não pode ter propriedade a mais. O nome comparado é
  o que o `JsonSerializerDefaults.Web` escreve, `[JsonPropertyName]` incluído, por comparação ordinal. O
  motor cria uma instância só dessas opções, `EngineJson.Web`, e a mensagem da action, o tradutor da `spt`
  e o batimento usam a mesma; um teste de arquitetura recusa uma segunda.
  Qualquer divergência vira um `40004`, com a lista do que falta, do que sobra e do tipo que não bate.
- **A validação da instância** roda a cada execução sobre o JSON que a mensagem vai levar. Cada violação
  vira um `40005`.

Schema que não se lê recusa com `Infrastructure` `50102`, nos dois tempos. O schema `{}` não declara
propriedade nenhuma, e o batimento o trata ao pé da letra: o corpo com qualquer propriedade sobra.

O batimento é memoizado no processo por código, versão e tipo do corpo. O tipo não muda entre execuções
e a versão muda junto com o schema, então a resposta da primeira rodada vale para as seguintes; refazer a
reflexão a cada chamada seria custo sem informação nova. A versão só serve de chave da memória. O texto do
schema também é lido uma vez por conteúdo, pelo `SchemaReader`, e a validação da instância reaproveita
o schema lido.

A leitura do schema é assíncrona e não bloqueia a thread. Cem execuções simultâneas com o cache vazio
disparam uma leitura só por texto, e as demais esperam por ela. O token da chamada interrompe a espera
sem cancelar a leitura que as outras execuções aguardam. Quando o texto não se lê, o tipo da exceção do
leitor vai para o span em `bks.exception.type`, e a resposta segue `50102`. Todo `await` do motor leva
`ConfigureAwait(false)`, porque a biblioteca não sabe em que contexto de sincronização o consumidor roda;
um teste de arquitetura recusa o `await` sem ele.

`MessageContract` é o serviço registrado no contêiner que o núcleo chama. O batimento em si fica atrás de
`IContractMatcher`, o ponto de troca que a suíte usa para contar as rodadas.

> *Decisão: o contrato é conferido com `NJsonSchema`, no draft-07, e o `input_schema` descreve o payload da `spt` (ADR-053).*

### A chave antes do `Execute`

**A chave e o log respondem perguntas diferentes.** O log diz em que ponto a transação está, e cada
action chega à `spt` com o estado de que precisa e o estado que deixa. A chave diz só o que a chamada com
aquela chave devolveu. Por isso o reenvio é resolvido inteiro pela chave, sem ler o log.

A `[20]` existe só no código com `uses_idempotency` e mora no `IdempotencyStep`, em `Internal/Pipeline/`.
Ela consulta o cache, quando há cache registrado, e depois o banco. Conforme o desfecho, ela segue ou
encerra a chamada:

| Desfecho | A etapa |
|---|---|
| ausente | pede o estado 1 e segue para o executor |
| concluída com sucesso | devolve o sucesso da primeira chamada pelo `KeyReplay` |
| concluída com erro | devolve o erro gravado, com a origem gravada |
| em andamento | recusa com `40010` |
| aguardando decisão | devolve a saída gravada do `Execute` e o `TransactionSeqLogId`, como o sucesso |
| registrada por outro código | recusa com `40008` |

O reenvio não chama o executor nem a `spt` e não grava log, chave nem trilha. O sucesso reenviado não passa
de novo pelo `output_schema`: os dados brutos já passaram na primeira chamada. Quando eles não desserializam
no `TOut`, a resposta é `50106`. Todas as recusas vêm antes do `Validate`, e nada do negócio foi tocado.

O cache entra pelo `IdempotencyCacheProbe`, que a sessão monta só quando há `IBksIdempotencyCache` no
contêiner. Ele monta a consulta com tenant, canal, chave e código e trata a exceção do cache como falha. O
cancelamento da chamada é a única exceção relançada. Na falha, o cache não crítico devolve "sem entrada", e
a etapa segue pelo banco. O crítico devolve `50301` antes de qualquer pedido à chave. O motor nunca grava
no cache, e a porta não tem operação de escrita.

> *Decisão: a idempotência é do motor, no banco, com um cache opcional que o motor só lê; quem aquece é o consumidor (ADR-054).*

A chave vem antes do `Execute` porque é ela que impede o efeito duplo. Se a conferência viesse depois,
duas chamadas com a mesma chave chegariam juntas à `spt` e gravariam duas vezes. Com o pedido do estado
1 antes, só uma passa, e a outra recusa sem chamar a `spt`.

A corrida também cai nessa resposta `0`. Duas sessões podem achar a chave ausente ao mesmo tempo, e as
duas tentam o `INSERT`. A `spx_idempotency` insere com `ON CONFLICT DO NOTHING`, e a que chega depois
recebe `p_rows = 0` em vez da violação de chave primária. A recusa da corrida é `40008`, e não uma falha
de banco. Sem as duas leituras simultâneas, a segunda chamada lê a chave já em andamento e recebe
`40010`, ou já concluída e recebe o reenvio. Nos três casos, a `spt` roda uma vez só.

A chave fica em 1 enquanto a base conduz. Se a transação falha antes de a `spt` do `Execute` responder com
sucesso, o núcleo conclui a chave em 3, com o primeiro erro, pela porta da chave. A exceção nesse trecho, na
regra ou na validação do consumidor, vira `50002` antes disso e também conclui a chave. A exceção do runner
no `Execute` é a exceção: a `spt` foi chamada e não respondeu, o motor não sabe se ela commitou, e a chave
fica em 1, como no tempo esgotado. A falha depois desse ponto é da compensação: quem conclui a chave então
é a etapa 2 do log, no `Cancel`.

A escrita que conclui a chave em 3 tem o mesmo invólucro das outras escritas da chave: a falha dela vai ao
span da chave e não troca o erro da transação. A escrita da chave em 4, depois do `Execute` pendente, roda
sem o token da chamada, porque a pendente já está gravada.

### A base única

`BksTransactionalExecutor<TEnvelope, TValidation, TOut>` conduz `ValidateAsync`, `ApplyRuleAsync`,
`ExecuteAsync` e `ConfirmAsync`, para gravação e para consulta. A condução é um membro `internal` da
base, que o consumidor não vê nem sobrescreve. `BksExecutor<TEnvelope, TOut>` declara esse membro como
`internal abstract`: só a base o implementa, e o registro do código o chama pelo tipo do envelope, que o
núcleo não conhece.

Cada action recebe o `BksSptCall<T>` que o `ActionGateway`, em `Internal/Pipeline/`, amarra a ela. O
gateway conta as chamadas da action. A segunda não chega ao runner e falha a action com `50202`, qualquer
que seja o retorno dela. A action transicionadora que devolve sucesso sem chamar vira `50201`. O
`Validate` não transiciona e pode não chamar. O gateway guarda também o id que o `Execute` devolveu: ele
vai no `p_transaction_id` do `Confirm` e no `TransactionSeqLogId` do resultado, no código com `writes_log`.

A saída da transação é a do `Confirm`; vazia, herda a do `Execute`, lida do resultado em memória. Vazia
quer dizer a `spt` sem payload: com saída de tipo valor, o padrão do tipo não basta, e a chamada guarda se o
payload veio vazio. A decisão da pendente segue a mesma regra. O
retorno da `spt` com `p_status` diferente de `0` vira o erro que ela declarou no `p_error`, com a origem
`SqlBusiness` ou `SqlTransaction` e a fonte do campo `source`. Sem `source`, ou com ele vazio, a fonte é a
do tradutor, `SptReply.ErrorOf`. O erro nasce por uma fábrica `internal` do `BksError`, e não por uma
sobrecarga do construtor público: com os dois `string` opcionais do construtor, uma sobrecarga de cinco
argumentos seria escolhida pelo compilador sem aviso. O `p_error` ilegível, o `type` desconhecido e o `Execute` com log sem
`transaction_id` viram `50106`.

A mensagem de entrada é serializada uma vez: o mesmo JSON serve ao contrato, ao `Validate` e ao
`Execute`.

A saída da `spt` no `Execute` e no `Confirm` passa pelo `output_schema` do catálogo antes de virar o
tipo da action. A conferência é do `MessageContract`, com o mesmo `SchemaReader` do `input_schema`; a
violação vira um `50107` só, com as violações na mensagem. A saída vazia não é conferida.

### A compensação

A compensação é da base, e não do consumidor. A condução fica num bloco só, e toda falha que ela devolve
passa pelo `ActionGateway.CompensateAsync`, que decide se chama o `Cancel`. O critério é o estado da
transação no banco, que o gateway conhece pelas respostas da `spt`:

| Situação | Compensa | Por quê |
|---|---|---|
| falha antes de a `spt` do `Execute` responder com sucesso | não | nada commitou, ou o `ROLLBACK` da `spt` já desfez |
| falha depois do `Execute` commitado | sim | o efeito do `Execute` está no banco |
| `50104`, no `Execute` ou no `Confirm` | não | o motor não sabe se a `spt` commitou; a 4c apura pelo log |
| `50107` depois do `Confirm` commitado | não | não há o que desfazer |
| falha, exceção ou cancelamento no corpo do `ConfirmAsync` depois de a `spt` confirmar | não | a confirmada só se desfaz por estorno; a falha vai ao span e a resposta é sucesso |

O `Cancel` sai pela mesma amarração das outras actions: máscara de `ActionMask.Compose`, `Executed` como
esperado, `Cancelled` como alvo e o `transaction_id` do `Execute`. A causa é o primeiro erro da falha, e
a mensagem é a de `ToCancelMessage(cause)`. A resposta é a falha original. O `Cancel` que falha, ou que
lança, acrescenta o `50204`, e o log e a chave ficam como o banco os deixou. Com chave, o `ActionGateway`
grava também na trilha da chave um passo `Cancel` com o `50204`, pela `bks.spx_idempotency` com
`p_attempt_only`, que acrescenta o passo com o estado atual da chave e não a muda. A falha dessa gravação vai
ao span da chave como evento, sem a mensagem, e não altera o resultado. O código sem chave não tem trilha.

O gateway compensa em sequência, sem receber função. Ele recebe o executor e o envelope e chama o
`CancelAsync` pela entrada interna `CancelThroughAsync`, já que o `CancelAsync` é protegido. Assim o
caminho do `Cancel` se lê de cima para baixo no `CompensateAsync`, sem closure entre a base e o gateway.

No código com log e idempotência, o motor não conclui a chave depois da compensação. Quem a conclui em 3
é a etapa 2 do log, no bloco `Cancel` da `spt`, com o `error` da mensagem. Por isso a chave registra a
causa, e não o `60999`.

O cancelamento da chamada entre o `Execute` e o `Confirm` também compensa. A base confere o token logo
depois do `Execute` e captura a `OperationCanceledException` enquanto a transação está executada e não
confirmada. Ela chama o `Cancel` com um token vivo, porque o da chamada já está cancelado, e depois relança
a exceção. A causa passada ao `CancelAsync` é o `Infrastructure` `50203`, origem `Engine`, qualquer que seja o
`DefaultFailureCode` das options. A chave conclui em 3 com ele, e o log o guarda em
`info_cancel -> 'input' -> 'error' ->> 'code'`, sem coluna nova.

A exceção do executor nesse mesmo intervalo também compensa, com a causa `50002`. Vale para a exceção do
`ExecuteAsync` depois da `spt` e do `ConfirmAsync` antes da `spt` do `Confirm`. O cancelamento que não vem do
token da chamada, como o tempo limite de um cliente HTTP, conta como exceção. A resposta é o `50002` com o
par reportável. Exceção depois do commit do `Confirm` não compensa.

O resultado com falha leva o `TransactionSeqLogId` até a saída: o par reportável que o núcleo acrescenta
preserva o id.

### O caminho salto a salto

Da sessão ao runner são oito métodos, contando os dois, e cada um acrescenta alguma coisa à chamada. O teto
do projeto conta os métodos do motor entre a sessão e o runner: aqui são seis, os saltos 2 a 7, dentro do
teto de sete. O trecho do runner ao driver não entra na medida:

| Salto | Método | O que acrescenta |
|---|---|---|
| 1 | `BksSession.ExecuteAsync` | resolve do escopo as portas e o executor e monta o pedido |
| 2 | `CompleteExecution.ExecuteAsync` | o span da operação, o registro, a marca de uso concorrente, a preparação e a exceção como `50002` |
| 3 | `CompleteExecution.RunExecutorAsync` | o `step.40`, o gateway da transação, a exceção antes do commit do `Execute` como `50002`, a chave em 3 e o `TransactionSeqLogId` do resultado |
| 4 | `TransactionRegistration.RunAsync` | os tipos do envelope e do executor, que o núcleo não conhece |
| 5 | `BksTransactionalExecutor.RunAsync` | a ordem das actions e a compensação |
| 6 | `BksTransactionalExecutor.ExecuteAsync` | o `Execute` do consumidor, quando ele sobrescreve |
| 7 | `ActionGateway.Bind` | o uso único da chamada, a máscara, o `CALL {spt}`, a resposta traduzida e a saída conferida |
| 8 | `PostgreSqlSptRunner.RunAsync` | a conexão da sessão, o `CALL` e o driver |

As etapas anteriores ao `Execute` rodam em sequência, e não aninhadas. Autorização, catálogo, chave,
contexto, contrato e validação da entrada ficam no `PrepareAsync`, que já retornou quando o executor começa. O
`Validate` é chamado pela base e já respondeu quando o `Execute` começa; a regra fica no `RuleAsync`, e o `Confirm`, no
`ConfirmOrKeepAsync`. Por isso nenhum deles aparece entre a sessão e o runner.

O gateway não envolve a action. O `Bind` devolve a chamada amarrada, a base a entrega à action, e o
`Checked` confere depois a resposta contra o uso: segunda chamada, `50202`; transição sem chamada,
`50201`. O teste `ExecutionPathTests` troca o runner por um dublê, captura a pilha nele e exige este mesmo
caminho, com no máximo seis métodos do motor entre a sessão e o runner. Por isso a última linha da tabela não
é conferida, e um salto a mais dentro do adaptador não seria visto pelo teste.

### A decisão sobre a pendente é um núcleo à parte

`ExecutePendingAsync` usa o mesmo caminho do `ExecuteAsync`: o modo viaja no pedido, e o executor para
depois do `Execute`. O núcleo é um só para os modos. Num código sem `writes_log`, o `CompleteExecution`
recusa com `40011` todo modo que não é o completo. A autorização recebe a máscara do modo. No pendente, o
núcleo grava a chave em 4 com a saída do `Execute`, em vez de seguir para o `Confirm`. A falha dessa gravação não
desfaz o sucesso: a transação já está pendente no log. As duas decisões, `ConfirmPendingAsync` e `CancelPendingAsync`, têm um núcleo
próprio, `DecisionExecution`, em `Internal/Pipeline/`. Ele reaproveita do `CompleteExecution` a
autorização, o catálogo, o contexto e o par reportável, e acrescenta o que só a decisão faz:

1. lê a transação pela porta `ITransactionLogReader`, cujo adaptador chama a `bks.spx_recover_transaction`;
2. recusa com `60701` a transação ausente e a de outro código, sem dizer qual dos dois casos houve, porque a
   leitura já é feita só no tenant da sessão;
3. compara o cabeçalho da sessão com o gravado, na ordem `UserId`, `DeviceId`, `Channel`,
   `IdempotencyKey` e, quando a execução gravou um, `ApproverId`; a diferença recusa com `60700` nomeando a
   propriedade, sem os valores;
4. aplica a tabela de aceitação pelo `status` e pela marca `reversed_at`; o reenvio do desfecho sai do log,
   sem chamar a `spt`. O reenvio do cancelamento sem saída nenhuma olha o motivo gravado. Cancelada por
   decisão, a resposta é sucesso nulo, como na primeira vez; por outro motivo, como a compensação, `60999`;
5. reidrata o envelope pela fábrica do registro, `rehydrate` ou `create` com a entrada gravada, e chama a
   action pelo mesmo `ActionGateway`, retomado no NSU da pendente.

As regras puras, sem porta nem efeito, ficam em `DecisionRules`, no mesmo arquivo. A decisão não compensa: a
falha da action devolve o erro, e a transação segue pendente.

Do `ConfirmPendingAsync` ao runner são, no máximo, sete métodos do motor:

| Salto | Método |
|---|---|
| 1 | `DecisionExecution.DecideAsync` |
| 2 | `DecisionExecution.RunAsync` |
| 3 | `DecisionExecution.ActAsync` |
| 4 | `TransactionRegistration.DecideAsync` |
| 5 | `BksTransactionalExecutor.DecideAsync` |
| 6 | `BksTransactionalExecutor.ConfirmAsync` ou `CancelAsync` |
| 7 | `ActionGateway.Bind` |

A leitura do log, o cabeçalho e a tabela rodam em sequência, e já retornaram quando a action começa. O
teste `ExecutionPathTests` mede as três rotas do modo pendente, `ExecutePendingAsync` e as duas decisões, com teto de sete.

> *Decisão: a etapa 1 do `Cancel` no log só acha a linha pendente, `status = 'P'`, como a do `Confirm`.
> Duas decisões simultâneas gravam uma só, e a segunda recusa com `60701` (FEAT da 4c-1, regra 31).*

### A recuperação é um núcleo à parte

`RecoverAsync` e `RecoverByKeyAsync` têm um núcleo próprio, `RecoveryExecution`, em `Internal/Pipeline/`.
Ele reaproveita do `CompleteExecution` o registro, a marca de uso concorrente, a autorização, o catálogo e
o par reportável, e só lê. A autorização leva a máscara da execução completa, e o código sem `writes_log`
recusa com `40011` antes de ler. A porta `ITransactionLogReader` tem três leituras: pelo NSU, pela chave e
pelo canal, e a trilha da chave pela `bks.fcn_idempotency_attempt`. A transação ausente, a de outro código e
a de outro tenant recusam com o mesmo `60706`; na busca pela chave, a mensagem diz "chave".

A apuração fica em `RecoveryRules`, sem porta nem efeito. Com linha no log, o estado sai do `status`, da
marca `reversed_at` e do último passo da trilha: o `Cancel` com `50204` torna `CompensationFailed` a
transação pendente. Sem linha, sai do estado da chave e da idade que o banco devolve, medida contra o `timeout_seconds` do
catálogo. Tempo limite zero nunca vira `ExecutionUnknown`. A chave em estado 2 ou 4 sem linha no log recusa
com `60706`. As actions permitidas derivam só do estado.

Com linha no log, a tabela é esta:

| Log | Trilha | `BksStatus` |
|---|---|---|
| `P`, sem marca | o último passo não é um `Cancel` com `50204` | `Executed` |
| `P`, sem marca | o último passo é um `Cancel` com `50204` | `CompensationFailed` |
| `C`, sem marca | qualquer | `Confirmed` |
| `P`, com marca | qualquer | `Cancelled` |
| `C`, com marca | qualquer | `Reversed` |

Sem linha no log, a tabela é esta:

| Chave | Idade | `BksStatus` |
|---|---|---|
| em andamento | dentro do tempo limite, ou tempo limite zero | `Executing` |
| em andamento | além do tempo limite | `ExecutionUnknown` |
| erro | qualquer | `Cancelled` |

| `BksStatus` | Actions permitidas |
|---|---|
| `Executed` | `Confirm` e `Cancel` |
| `Confirmed` | `Reverse` |
| `ExecutionUnknown` | `Close` |
| os demais | nenhuma |

A `Reverse` da confirmada não olha o registro do consumidor: a action é da máquina de estados, e o estorno de
código sem ligação recusa na hora com `40013`.

Das duas rotas ao leitor da porta são, no máximo, sete métodos do motor:

| Salto | Método |
|---|---|
| 1 | `RecoveryExecution.RecoverAsync` |
| 2 | `RecoveryExecution.RunGuardedAsync` |
| 3 | `RecoveryExecution.RunAsync` |
| 4 | `RecoveryExecution.ReadAsync` |
| 5 | `RecoveryExecution.ReadByIdAsync` ou `ReadByKeyAsync` |
| 6 | `TracedLogReader.ReadAsync`, que abre o `bks.transaction.read` antes do leitor |

O teste `ExecutionPathTests` mede as duas rotas até o leitor, com teto de sete. No código
sem chave não há trilha: o `Cancel` que falhou deixa o log pendente e sem marca, e o estado devolvido é
`Executed`. Essa limitação está no `README.md` do motor.

### O encerramento mora no núcleo da recuperação

`CloseUnknownAsync` entra pelo mesmo `RecoveryExecution`, com o mesmo registro, a mesma marca de uso
concorrente, a mesma autorização e o mesmo catálogo. Depois do catálogo, a chave nula ou vazia recusa com
`40007`, e a leitura pela chave segue a da recuperação. A sessão é conferida contra o usuário e o
dispositivo gravados na chave, nessa ordem, e a primeira diferença recusa com `60700`, nomeando o campo e
sem os valores. O canal não é conferido à parte: a leitura já o usa, e a chave de outro canal não é achada.

Só a `ExecutionUnknown` passa. Qualquer outro estado recusa com `60707`, nomeando o estado apurado, e nada
muda. O encerramento conclui a chave em erro, com a causa `60708`, pela `IdempotencyStep.CloseUnloggedAsync`;
o passo da trilha fica com a action `Execute`, porque é ela que ficou sem desfecho. O motor não chama a
`spt` nem grava log. O resultado é o estado lido de novo depois da conclusão, `Cancelled` com a causa
`60708`.

A guarda contra a `spt` atrasada tem duas metades, uma de cada lado da conclusão. Antes dela, a etapa 1 do
`Execute` na `bks.spx_log_transaction` lê a chave sob lock compartilhado. Ela só insere a linha com a chave
em andamento ou ausente. Com a chave concluída, devolve `p_rows` 0, e o template da `spt` recusa com `60708`
e desfaz a transação. Depois dela, a conclusão confere sob lock que não há linha. Juntas, as duas fecham a
corrida em que o banco ainda roda a `spt` de uma aplicação que caiu.

A conclusão é condicional e atômica no SQL: a `bks.spx_idempotency`, com `p_close_unlogged`, confere sob o
`FOR UPDATE` da chave que ela segue em 1 e que não há linha no `bks.business_log`, e só então conclui. A
apuração do motor é uma leitura anterior e pode envelhecer: uma `spt` atrasada que grave a linha entre a
leitura e a conclusão seria encerrada por cima de um efeito já gravado. Quando a procedure recusa
(`p_rows = 0`), nada muda e o motor lê o estado de novo e devolve `60707` com ele, nunca sucesso. É o que
resolve também a corrida de duas chamadas: a segunda encontra a chave já concluída, recebe `p_rows = 0` e
devolve `60707` com `Cancelled`, sem exceção do banco.

Da rota à porta da chave são seis métodos do motor:

| Salto | Método |
|---|---|
| 1 | `RecoveryExecution.CloseUnknownAsync` |
| 2 | `RecoveryExecution.RunGuardedAsync` |
| 3 | `RecoveryExecution.RunAsync` |
| 4 | `RecoveryExecution.CloseAsync` |
| 5 | `RecoveryExecution.ConcludeAsync` |
| 6 | `IdempotencyStep.CloseUnloggedAsync` |

O teste `ExecutionPathTests` mede a rota até a porta da chave, com teto de sete.

### O estorno passa pelo núcleo da execução completa

`ReverseAsync` usa o `CompleteExecution` com o modo `Reverse`, e o caminho até o runner é o do `ExecuteAsync`. O pedido
leva a original, o `BksTransactionKey`, e o contexto leva o NSU dela em `ReversalOf`. A ordem é registro, uso
concorrente, autorização do código de estorno, catálogo, ligação, leitura da original, chave, contexto, contrato,
etapa da chave e executor. O `ReversalCheck` faz a ligação e a leitura da original, em sequência e fora do caminho
do runner.

O código de estorno por `ExecuteAsync` ou `ExecutePendingAsync` recusa com `40013` já na admissão, e o
`ReverseAsync` de código sem ligação recusa com `40013` depois do catálogo. O código do `BksTransactionKey` diferente
do ligado recusa com `40012`, antes de ler o log. A leitura usa a porta `ITransactionLogReader`, pelo NSU, e recusa
com `60600` a `60603`, origem `Engine`. Isso vem antes da chave: a chave do estorno recusado não é gravada, e a `spt`
não é chamada. Estornar o próprio estorno cai no `40012`, porque o código do estorno é diferente do que ele desfaz.

O reenvio da chave de um estorno concluído devolve a primeira resposta. A original dele já está estornada, e a
conferência recusaria com `60603`; por isso, só nesse caso, o `ReversalCheck` lê a chave e deixa passar quando a linha
dela é um estorno desta original, e a etapa da chave responde.

O `p_context` de toda chamada do estorno, inclusive o `Cancel` da compensação, é
`{"bks": {"rule_in_spt": <valor>}, "reversal_of": <NSU da original>}`. A `spt` de estorno lê o NSU dali e marca a original
no `Execute`; a compensação desfaz a marca no `Cancel`. A `spt` guarda sob lock e recusa com as mesmas razões, origem
`SqlBusiness`, se a original mudou entre a leitura e a chamada.

A composição recusa com `BksCompositionException`, nomeando o código de estorno, a ligação para código não registrado,
para outro código de estorno e para si mesmo. A conferência acontece no `AddBksTransaction`, e por isso o original é
registrado antes do estorno. Dois códigos de estorno ligados ao mesmo original compõem.

Do `ReverseAsync` ao runner são, no máximo, sete métodos do motor entre os dois:

| Salto | Método |
|---|---|
| 1 | `CompleteExecution.ExecuteAsync` |
| 2 | `CompleteExecution.RunExecutorAsync` |
| 3 | `TransactionRegistration.RunAsync` |
| 4 | `BksTransactionalExecutor.RunAsync` |
| 5 | `BksTransactionalExecutor.ExecuteAsync` |
| 6 | `ActionGateway.Bind` |

O teste `ExecutionPathTests` mede a rota, com teto de sete.

### A avaliação passa pelo mesmo núcleo

O `EvaluateAsync` monta o pedido com o modo `Evaluate`, sem chave, e o registro do código o conduz pelo núcleo com a
saída dele, que a sessão não conhece. A autorização recebe a máscara do `Validate`; não há guarda da chave; a `spt`
recebe só o `Validate`, sem o bit `16`; e o executor para depois da regra. O resultado vira `true`, ou a mesma coleção
de erros que a execução devolveria até ali. Código não registrado segue pelo núcleo e recusa como na execução.

Do `EvaluateAsync` ao runner são sete métodos do motor entre os dois:

| Salto | Método |
|---|---|
| 1 | `TransactionRegistration.EvaluateAsync` |
| 2 | `CompleteExecution.ExecuteAsync` |
| 3 | `CompleteExecution.RunExecutorAsync` |
| 4 | `TransactionRegistration.RunAsync` |
| 5 | `BksTransactionalExecutor.RunAsync` |
| 6 | `BksTransactionalExecutor.ValidateAsync` |
| 7 | `ActionGateway.Bind` |

O teste `ExecutionPathTests` mede a rota, com teto de sete.

### As etapas opcionais seguem a ordem fixa

A validação da entrada e o pós-processamento são opcionais, e a ordem não: validação, guarda da chave,
executor e pós, nos spans `step.10`, `step.20`, `step.40` e `step.50`. O registro guarda os dois tipos e a
criticidade em `TransactionSteps`; os tipos entram no escopo da sessão como `Scoped`.

| Rota | Validação | Pós-processamento |
|---|---|---|
| `ExecuteAsync` | depois do contrato | sim |
| `ExecutePendingAsync` | depois do contrato | sim |
| `ReverseAsync` | depois do contrato | sim |
| `ConfirmPendingAsync` e `CancelPendingAsync` | não há entrada nova | sim |
| `EvaluateAsync` | depois do contrato | não |

A validação fica no `CompleteExecution.CheckInputAsync`, em sequência com o contrato, e por isso não aparece
entre a sessão e o runner. Ela abre o `step.10` pelo `PipelineStep`, como as outras etapas.

O pós roda em `PostProcessing`, ao fim do `RunExecutorAsync` e do `DecisionExecution.ActAsync`, depois de
fechar o `step.40`. Ele recebe o resultado do executor e um `PostTarget`: o registro, o executor, o envelope e
o gateway, que bastam para decidir a pendente e desfazer a transação.

- O não crítico roda num `Task` à parte, sem token, num `DetachedScope` que a sessão monta da fábrica de
  escopos. A fábrica é lida na abertura da sessão, e o escopo abre dentro da tarefa; assim o descarte da
  sessão não o alcança. O `decision` dele recusa com `40014`.
- O crítico roda na sessão. A falha dele com o executor em sucesso desfaz pelo gateway, a menos que a rota seja
  o `CancelPendingAsync`, já cancelada, que responde `60705` seguido do erro do pós.

### O estorno automático passa pelo caminho da compensação

O estorno automático não abre transação de estorno nem chama a `spt` de estorno. O `ActionGateway.UndoAsync`
chama o `CancelAsync` do executor sobre o mesmo NSU, pelo mesmo trecho da compensação, o `CancelledAsync`: token
vivo, exceção como falha, `50204` na coleção e na trilha quando o `Cancel` falha. O que muda é o dado da
chamada. O gateway sabe se a `spt` já confirmou, e o `ActionMask.Compose` recebe as actions assentadas: com o
`Confirm`, o `Cancel` leva `p_expected_status` `Confirmed` e `p_target_status` `Reversed`; sem ele,
`Executed` e `Cancelled`. A pendente cujo crítico falhou recebe o cancelamento comum.

A causa é o último erro da coleção, o `50205`. A mensagem do `Cancel` leva a coleção inteira no campo
`error`, para a etapa 2 do log gravar os dois erros em `info_cancel` e reconcluir a chave. A reconclusão é
explícita: a `bks.spx_idempotency` recusa gravar em chave concluída, exceto com `p_fail_completed`, que passa a
erro a chave concluída com sucesso. A trilha ganha o passo `Cancel` com `50205`, e o reenvio devolve o erro do
pós seguido do `50205`, com o `TransactionSeqLogId`. A desfeita fica `C` com `reversed_at` e sem
`reversal_transaction_id`, e a recuperação a apura como `Reversed` sem referência. Quando o desfazer falha, a
recuperação lê o `Cancel` com `50204` também na linha confirmada e devolve `CompensationFailed`. Vale também
na decisão da pendente: o gateway do `ConfirmPendingAsync` recebe a porta da chave e grava o passo na trilha.

O pós que lança vira `50002`. O cancelamento só sobe como exceção quando vem do token da chamada; o que nasce
dentro do pós, como o tempo limite de um `HttpClient`, é falha da etapa e passa pelo desfazer. Sem essa guarda, a
transação ficaria confirmada com o crítico em falha.

O estorno automático de um estorno desfaz também a marca da original, no ramo `Confirmed` da `spt` de
estorno, e a original volta a `Confirmed`. No código sem log, o `Cancel` vai sem o bit de registro e não há
marca a gravar. O token cancelado durante o crítico desfaz com `CancellationToken.None` e relança a exceção.
A coleção leva o `50203` e o `50205`, e a causa passada ao `Cancel` é o `50205`, o último.

A decisão da pendente pelo pós usa a decisão posterior do executor: o `BksPendingDecision<TOut>` recebe um
delegado só no crítico do `ExecutePendingAsync` com o executor em sucesso, e o `Interlocked` garante uma
chamada. A resposta passa a ser a da decisão, com o NSU da execução.

Os saltos da rota pública não mudam com as etapas: a validação e o pós rodam em sequência, fora da pilha que
chega ao runner pela action principal. O caminho do desfazer, como o da compensação, não é rota pública e não
é medido pelo `ExecutionPathTests`. Lido no código, do `ExecuteAsync` da sessão ao runner, ele passa por
doze métodos do motor entre os dois:

| Salto | Método |
|---|---|
| 1 | `CompleteExecution.ExecuteAsync` |
| 2 | `CompleteExecution.RunExecutorAsync` |
| 3 | `PostProcessing.RunAsync` |
| 4 | `PostProcessing.FailedAsync` |
| 5 | `PostTarget.UndoAsync` |
| 6 | `TransactionRegistration.UndoAsync` |
| 7 | `BksTransactionalExecutor.UndoAsync` |
| 8 | `ActionGateway.UndoAsync` |
| 9 | `ActionGateway.CancelledAsync` |
| 10 | `BksTransactionalExecutor.CancelThroughAsync` |
| 11 | `BksTransactionalExecutor.CancelAsync` |
| 12 | a chamada amarrada pelo `ActionGateway.Bind` |

O teto de sete vale para as rotas públicas, que o teste mede. O desfazer, como a compensação, fica fora dele.

### A máscara e o `p_context` pelo catálogo

A máscara, os estados e o `p_context` de cada chamada saem de um ponto só, `ActionMask.Compose`, em
`Internal/Domain/`. O bit `16` entra pelo `writes_log` do catálogo, no `Execute`, no `Confirm` e no
`Cancel`, e nunca no `Validate`. Os estados seguem a action:

| Action | Máscara com log | Sem log | Esperado | Alvo |
|---|---|---|---|---|
| `Validate` | `1` | `1` | nulo | nulo |
| `Execute` | `18` | `2` | nulo | `Executed` |
| `Confirm` | `20` | `4` | `Executed` | `Confirmed` |
| `Cancel` | `24` | `8` | `Executed` | `Cancelled` |

Duas transicionadoras na mesma máscara recusam ali com `40006`, sem chamar a `spt`. O `p_context` é
`{"bks": {"rule_in_spt": <valor da coluna>}}`, igual em toda chamada da transação; no estorno, ganha `reversal_of`. Com `rule_in_spt`, a
base não chama o `ApplyRuleAsync`, e a `spt` aplica a regra. O ponto é puro, sem porta nem driver, e por
isso mora em `Internal/Domain/`.

Log, chave e regra são propriedades do código, e não do executor. Por isso o bit, a `[20]` e o lugar da
regra saem da linha do catálogo. Ligar o log de um código, ou levar a regra para a `spt`, é mudar uma
linha, sem recompilar nem trocar a base. Dois códigos sobre a mesma `spt`, um com a regra na aplicação e
outro na `spt`, chegam ao mesmo desfecho, e um teste de paridade confere isso.

> *Decisão: o bit `Register` segue o `writes_log` do catálogo, e a base é uma só (ADR-054).*

### O que a sessão guarda para a transação

A sessão guarda três coisas além da identidade e da data, todas internas.

- **O cabeçalho** com que foi aberta, o `BksRequestHeader`. O contexto da transação tira dele o
  `DeviceId`, que a identidade não tem.
- **O portador da conexão**, `SessionConnection`. Ele abre a conexão na primeira vez que alguém a pede,
  pela porta interna `IDatabaseConnector`, com a string de conexão guardada na abertura. Os pedidos
  seguintes recebem a mesma conexão. O descarte da sessão fecha a conexão antes do escopo, e ela volta
  ao pool.
- **A marca de chamada em curso**, tomada e solta por `Interlocked`. Uma segunda chamada enquanto a
  primeira corre não consegue a marca, e o pipeline a recusa.

A abertura continua sem I/O: a sessão aberta sem nenhuma `spt` não abre conexão. A porta
`IDatabaseConnector` não expõe tipo de driver. Ela devolve um `IDatabaseConnection` opaco, e só o
adaptador do banco sabe o que há dentro. Assim `Internal/Session/` não referencia `System.Data` nem
`Npgsql`, que a fronteira de transporte confina ao adaptador.

O portador não tem trava própria. A marca de chamada em curso já impede dois pedidos ao mesmo tempo, e
uma trava a mais esconderia um defeito do pipeline em vez de expô-lo.

> *Decisão: uma conexão por sessão, e o uso concorrente da mesma sessão é recusado (ADR-053).*

## 9. Telemetria

A abertura da sessão e cada operação pública nascem instrumentadas, pela fonte e pelo medidor
`Bks.Engine`. Sem ouvinte, a fonte não cria span. Com `AddBksEngineTelemetry`, o motor compõe os
providers do OpenTelemetry com o recurso e o exportador; sem ela, o host liga a fonte e o medidor no
provider dele.

### A abertura da sessão

O span `bks.session.open` cobre a abertura inteira, e o `bks.session.secret` é o filho da ida à porta de
segredo. O histograma `bks.session.open.duration` mede a abertura em segundos, com o canal, o desfecho e,
na falha, `error.type`.

Na falha, o span termina com status de erro e ganha um evento `bks.error` por erro da coleção, com
`error.type`, `bks.error.code` e `bks.error.source`; a mensagem não entra. O desfecho é `Success` ou
`Failure`. A recusa de identidade leva ao span o motivo real, sem valor: `resolver_refused` ou
`tenant_mismatch`. A falha inesperada leva só o tipo da exceção, porque a mensagem do adaptador pode
carregar dado sensível.

> *Decisão: nomes públicos, `error.type` no evento e `Success`/`Failure` no desfecho, como no motor
> NQuantic 3.x (ADR-048).*

### Um span por operação pública

Cada operação da sessão abre o seu span, `bks.transaction.{operação}`, e a duração dela entra no
`bks.transaction.duration` com o mesmo nome em `bks.operation`. O span e a medição nascem juntos no
`OperationTelemetry`, um escopo interno de `Internal/Pipeline/`. Quando a operação devolve o resultado,
ele mede o desfecho e marca o número sequencial único (NSU) da transação em `bks.transaction.id`. Quando
o token cancela a chamada e nada é relatado, o descarte fecha o span em erro e mede `Failure`.

O nome sai do modo da execução: `Complete` é `execute`, `Pending` é `execute_pending`, e assim por diante.
A recuperação passa o seu, `recover` ou `close`, porque roda no modo completo. Recusa antes de achar a
transação, como o código sem registro, também abre span e mede; só não leva o NSU.
Na métrica, o código sem registro entra como `unregistered`: o código vem do chamador, e um valor
arbitrário por chamada faria a métrica crescer sem limite. O span leva o código como veio.

Os eventos `bks.error` ficam só no span da operação, para a coleção de erros aparecer uma vez no trace.
Quando o pós-processamento crítico falha e o motor desfaz a transação, o span da operação ganha o evento
`bks.reversal.automatic`. O evento leva em `bks.outcome` o desfecho do desfazer, e o contador
`bks.postprocessing.reversals` conta o mesmo desfecho com o código.

### Os spans internos

As etapas `step.10`, `step.20`, `step.40` e `step.50` e a leitura do catálogo abrem o span pelo
`PipelineStep`. É um escopo descartável: abre o span no `Open`, recebe o resultado no `Close` e, no
descarte, marca o span em erro quando a etapa falhou ou lançou antes de fechar. Como escopo, e não como
delegado, ele não acrescenta método ao caminho da chamada. O `step.50` leva a criticidade em
`bks.postprocessing.critical`, e o da não crítica continua filho do span da operação, mesmo fechando
depois dele.

A leitura do log pela recuperação abre o `bks.transaction.read`. Ela serve às decisões, à recuperação, ao
encerramento e à conferência do estorno. O `TracedLogReader` envolve a porta interna de leitura nos três
pontos em que a sessão monta os núcleos, e assim nenhum núcleo abre o span à mão.

Cada chamada de `spt` abre o span `CALL {spt}` no `ActionGateway`, na convenção de banco do
OpenTelemetry. O span é de cliente e leva `db.system.name`, `db.operation.name`,
`db.stored_procedure.name` e a action em `bks.transaction.action`. A mesma chamada é medida no
`db.client.operation.duration`, com os mesmos atributos e, na recusa, `error.type`. A segunda chamada
recusada não chega ao runner e por isso não abre span nem mede.

O `bks.idempotency.check` diz quem respondeu à chave. O `bks.idempotency.outcome` é texto de conjunto
fechado, decidido num só ponto da etapa da chave e contado no `bks.idempotency.outcomes`. O
`bks.idempotency.replay` vale `true` quando a resposta é de uma chamada anterior, venha do cache ou do
banco. O `bks.idempotency.cache.outcome` aparece só com cache registrado. A falha do cache acrescenta ao
span um evento `bks.error` e conta no `bks.idempotency.cache.failures`, sem atributo. A mensagem do cache
fica fora, porque pode trazer o endereço do servidor e a credencial.

### O que fica fora

Payload, saída, senha, mensagem de erro e mensagem de exceção não entram em span nem em métrica. A chave
de idempotência entra crua no `bks.idempotency.check`: quem lê os traces pode reenviá-la e receber a
primeira resposta, e por isso o acesso ao backend de traces é controle de segurança. Atributo de métrica
é de conjunto fechado: NSU, chave, usuário e dispositivo ficam no span, nunca na métrica, e `error.type` é
a natureza do erro, nunca o código.

### O que o host acrescenta

O host enriquece a telemetria pelas duas ações do `BksTelemetryOptions`, `Tracing` e `Metrics`, sem pacote
além dos que o motor já traz. A API de exemplo mostra o caso: o `SampleTelemetry` liga a fonte e o
medidor `Bks.Engine.Sample.Api` e abre, por filtro de rota, um span `Server` com o método e a rota. Os spans
do motor nascem filhos dele. O span leva o canal, o código, a operação e o status HTTP, e o contador
`sample.transaction.calls` conta as chamadas com os mesmos atributos. A presença da chave entra como
booleano, nunca o valor. O span HTTP padrão do ASP.NET Core exigiria a instrumentação dele, um pacote que a
API de exemplo não referencia.

### A lista de nomes

Todo nome abaixo é constante pública de `BksDiagnostics`, e toda constante dela está aqui. Um teste de
arquitetura confere os dois sentidos e recusa nome escrito como texto solto no motor. O prefixo `CALL `
do span da `spt` é a exceção, porque o nome completo leva a `spt` chamada.

| Nome | Tipo | Onde aparece | Valores |
|---|---|---|---|
| `Bks.Engine` | fonte de spans | `BksDiagnostics.SourceName` | — |
| `Bks.Engine` | medidor | `BksDiagnostics.MeterName` | — |
| `bks.session.open` | span | a abertura da sessão | — |
| `bks.session.secret` | span | a ida à porta de segredo, filho do `bks.session.open` | — |
| `bks.transaction.execute` | span | `ExecuteAsync` | — |
| `bks.transaction.execute_pending` | span | `ExecutePendingAsync` | — |
| `bks.transaction.evaluate` | span | `EvaluateAsync` | — |
| `bks.transaction.confirm` | span | `ConfirmPendingAsync` | — |
| `bks.transaction.cancel` | span | `CancelPendingAsync` | — |
| `bks.transaction.recover` | span | `RecoverAsync` e `RecoverByKeyAsync` | — |
| `bks.transaction.close` | span | `CloseUnknownAsync` | — |
| `bks.transaction.reverse` | span | `ReverseAsync` | — |
| `bks.transaction.read` | span | a leitura do log, sob o span da operação | — |
| `bks.catalog.resolve` | span | a leitura do catálogo | — |
| `step.10` | span | a validação da entrada | — |
| `step.20` | span | a etapa da chave | — |
| `step.40` | span | o executor, com a compensação | — |
| `step.50` | span | o pós-processamento | — |
| `bks.idempotency.check` | span | a consulta ao cache e à chave, dentro do `step.20` | — |
| `CALL {spt}` | span | cada chamada de `spt` | — |
| `bks.error` | evento | o span com a falha, um por erro | — |
| `bks.reversal.automatic` | evento | o span da operação, no estorno automático | — |
| `bks.transaction.duration` | histograma, segundos | a operação pública | — |
| `bks.session.open.duration` | histograma, segundos | a abertura da sessão | — |
| `db.client.operation.duration` | histograma, segundos | cada chamada de `spt` | — |
| `bks.idempotency.outcomes` | contador | a consulta da chave | — |
| `bks.idempotency.cache.failures` | contador | a falha do cache | — |
| `bks.postprocessing.reversals` | contador | o estorno automático | — |
| `bks.operation` | atributo | `bks.transaction.duration` | `execute`, `execute_pending`, `evaluate`, `confirm`, `cancel`, `recover`, `close`, `reverse` |
| `bks.transaction.code` | atributo | o span da operação, as etapas, `bks.transaction.duration` e `bks.postprocessing.reversals` | na métrica, o código registrado ou `unregistered` |
| `bks.transaction.id` | atributo | o span da operação que acha ou gera a transação | — |
| `bks.channel` | atributo | os spans de operação e de abertura, e as durações deles | — |
| `bks.outcome` | atributo | as durações, o evento e o contador do estorno | `Success`, `Failure` |
| `error.type` | atributo | os eventos `bks.error` e as medições da falha | os nomes de `BksErrorType` |
| `bks.error.code` | atributo | o evento `bks.error` | — |
| `bks.error.source` | atributo | o evento `bks.error` | — |
| `bks.exception.type` | atributo | o span com falha inesperada | — |
| `bks.identity.refusal` | atributo | `bks.session.open` | `resolver_refused`, `tenant_mismatch` |
| `bks.authorization.refusal` | atributo | o span da operação | — |
| `bks.postprocessing.critical` | atributo | `step.50` | `true`, `false` |
| `bks.transaction.action` | atributo | `CALL {spt}` e `db.client.operation.duration` | `Validate`, `Execute`, `Confirm`, `Cancel` |
| `db.system.name` | atributo | `CALL {spt}` e `db.client.operation.duration` | `postgresql` |
| `db.operation.name` | atributo | `CALL {spt}` e `db.client.operation.duration` | `CALL` |
| `db.stored_procedure.name` | atributo | `CALL {spt}` e `db.client.operation.duration` | — |
| `bks.idempotency.key` | atributo | `bks.idempotency.check` | — |
| `bks.idempotency.outcome` | atributo | `bks.idempotency.check` e `bks.idempotency.outcomes` | `registered`, `replayed`, `in_progress`, `key_conflict` |
| `bks.idempotency.replay` | atributo | `bks.idempotency.check` | `true` |
| `bks.idempotency.cache.outcome` | atributo | `bks.idempotency.check`, só com cache | `hit`, `miss`, `failed` |

O recurso dos providers compostos pelo motor leva ainda `service.name` e `bks.tenant.id`, que são do
recurso e não de span.

## 10. Esquema SQL

O esquema do motor vive no schema `bks` do PostgreSQL, criado pelos scripts de `app/sql/postgresql/`.
O motor não cria nem migra a base: o consumidor aplica os scripts no deploy, e o `README.md` de
`app/sql/` diz a ordem.

A versão aplicada fica em `bks.schema_version`, gravada pelo último script da instalação, e o
`verify.sql` confere objeto por objeto. Os dois servem ao deploy do consumidor. O motor não lê a versão
nem verifica o esquema ao subir, para que a composição continue sem I/O.

| Tabela | Papel | Chave e restrições |
|---|---|---|
| `bks.schema_version` | versões aplicadas | `version` |
| `bks.transaction_catalog` | o código, a `spt`, os contratos, o tempo limite e as três declarações de cada transação | `(transaction_code, version)`; uma linha ativa por código; `version > 0`; `timeout_seconds >= 0`, zero é sem limite; idempotência exige log |
| `bks.business_log` | o log de negócio, fonte de verdade do desfecho | `(tenant_id, transaction_id)`; uma transação por chave, que pode ser nula; um estorno ativo por original; `status` só `P` ou `C` |
| `bks.idempotency` | o estado da chave | `(tenant_id, channel, idempotency_key)`; `status` de 1 a 4 |
| `bks.idempotency_attempt` | a trilha da chave, uma linha por chamada que mudou o estado | a chave mais `sequence` |

As três declarações do catálogo são `writes_log`, `uses_idempotency` e `rule_in_spt`, `boolean NOT NULL`
sem valor padrão: quem cadastra a transação precisa dizer as três. A restrição
`ck_transaction_catalog_idempotency_requires_log` recusa idempotência sem log. Com log e sem
idempotência, a linha do log fica com a chave nula, e o índice único não a compara com outra nula.

O `transaction_id` sai da sequência `bks.transaction_id_seq`, criada no mesmo script do log. O canal
ausente é gravado como texto vazio, para que a unicidade da chave funcione sem `NULL`.

O status do log tem dois valores. Pendente e confirmada são estados; cancelada e estornada não são: a
transação desfeita guarda o status que tinha e ganha a marca `reversed_at`. O índice único parcial sobre
`reversal_of` só olha os estornos sem marca, e por isso um estorno cancelado fica como histórico e
libera a original para um novo estorno.

### O estado da chave

A `bks.spx_idempotency` grava o estado e acrescenta uma linha na trilha a cada chamada. A
`bks.fcn_idempotency` lê o estado e o traduz no desfecho que o motor usa na etapa de idempotência:

| Estado da chave | `outcome` | O que o motor faz |
|---|---|---|
| ausente | `0` | segue e executa |
| `1` pendente | `3` | recusa com `40010`: outra execução está em andamento |
| `2` concluída | `1` | devolve o sucesso a partir do `raw_data` |
| `3` erro | `2` | devolve o erro gravado |
| `4` aguardando decisão | `4` | devolve a saída do `Execute` a partir do `raw_data`, até a decisão levar a chave a 2 ou 3 |

A função devolve também o `transaction_code` que registrou a chave, o `transaction_id`, o `raw_data` e o
`error`. Com isso o reenvio sai de uma consulta só, e a chave usada por outro código é recusada.

A rotina devolve `p_rows`. Pedir o estado 1 numa chave que já existe sai com `p_rows = 0`, sem mudar a
chave e sem linha na trilha; os demais caminhos saem com 1. É por esse 0 que quem chama sabe que outra
execução chegou antes.

> *Decisão: o motor traduz esse 0, a corrida na mesma chave, no erro `40008` (ADR-053).*

A chave só nasce com 1 ou 4 e só se conclui uma vez. Concluir chave ausente ou gravar numa chave
concluída lança `22023`. Quando o motor funciona direito, ele nunca faz essas chamadas: a consulta da
chave vem antes e decide. Se uma delas acontece, é defeito do motor, e a exceção o expõe no teste. Uma
recusa em parâmetro seria traduzida como desfecho de negócio e esconderia o defeito numa transação.

Os estados operacionais do motor, como execução desconhecida e compensação falhada, não viram coluna:
são apurados pela chave, pela trilha e pelo log.

A trilha repete a chave primária da chave, com tenant, canal e chave, e não tem chave estrangeira para
ela; o esquema não tem nenhuma. A chave estrangeira cobraria uma busca no índice da chave a cada `INSERT`
na trilha, e as duas tabelas são escritas em toda transação com idempotência, dentro da `spt`. Quem
garante a ligação são as `spx` do motor, as únicas que escrevem nas duas.

Daí vem uma regra para quem limpa: a chave e a trilha dela saem juntas, na mesma transação de banco. A
chave apagada sem a trilha, quando reusada, continuaria a sequência antiga, e a recuperação leria as duas
trilhas misturadas. O motor não entrega a limpeza; o serviço de retenção do consumidor herda essa regra.

> *Decisão: sem chave estrangeira entre a chave e a trilha, e limpeza das duas juntas (ADR-060).*

### As duas etapas do log

A `spt` escreve o log pela `bks.spx_log_transaction`, em duas chamadas por action: a etapa 1 antes do
negócio e a etapa 2 depois. As duas rodam na transação da `spt`, então uma falha no negócio desfaz também
o que a etapa 1 escreveu.

| Etapa | `Execute` | `Confirm` | `Cancel` |
|---|---|---|---|
| 1, antes do negócio | gera o `transaction_id` e insere a linha `P` com o `input` | passa de `P` a `C`, só se a linha não estiver marcada | marca `reversed_at`, só se ainda não estiver marcada |
| 2, depois do negócio | grava o `output` | grava o `output`, fecha a linha e conclui a chave com 2 | grava o `output`, fecha a linha e conclui a chave com 3 e o erro |

A etapa 2 do `Confirm` e a do `Cancel` só tocam a chave quando a chamada traz uma; sem chave, fecham a
linha do log e param ali.

A guarda que não acha a linha devolve `p_rows = 0` e não muda nada; quem decide se isso é erro é a
`spt`. O cancelamento sem erro informado grava na chave o `60999`, "A transação não foi executada".

A rotina recebe a action inteira, como a `spt` a recebeu. Ela ignora a validação e o bit de registro e
exige exatamente uma transição entre `Execute`, `Confirm` e `Cancel`; outra coisa é erro de programação.
Assim nenhuma `spt` precisa limpar bits antes de chamar, e cada uma não limpa do seu jeito.

O dado bruto do sucesso, o `raw_data` da chave, é o `output` do `Confirm`. Quando o `Confirm` não devolve
nada, é o `output` que o `Execute` gravou no log. Ele sai do próprio log, sem parâmetro próprio: um
parâmetro a mais abriria espaço para o log e a chave divergirem.

A recuperação lê pela `bks.spx_recover_transaction`, pelo id ou pela chave, e devolve o cabeçalho, o
status, a marca de estorno, o `info_execute` e o estado da chave. Pela chave, ela acha a execução mesmo
sem linha no log, e devolve o usuário e o dispositivo que abriram a chave e a idade dela em segundos,
medida pelo relógio do banco. Os passos vêm da trilha, pela `bks.fcn_idempotency_attempt`, só com
metadados.

A `bks.spx_idempotency` grava o usuário e o dispositivo só quando a chave nasce. A etapa 1 do `Execute` na
`bks.spx_log_transaction` lê a chave sob lock compartilhado e só insere a linha com a chave em andamento
ou ausente. Com a chave concluída ela devolve `p_rows` 0, e a `spt` recusa com `60708`: a execução já foi
encerrada, e a `spt` atrasada não grava.

### A marca de estorno

O estorno é uma transação própria, com linha no log e `reversal_of` apontando a original. No `Execute`
do estorno, a `bks.spx_reverse_transaction` marca a original: grava `reversed_at` e
`reversal_transaction_id`, e o status dela continua `C`. No `Cancel` do estorno, a mesma rotina desfaz a
marca, mas só quando foi aquele estorno que a fez.

Só se estorna transação confirmada, que não é ela mesma um estorno e ainda não foi estornada. Cada
motivo de recusa tem código próprio, de `60600` a `60604`, e volta em `p_error`, sem exceção, com o
`source` igual ao nome da rotina: quem lê o erro sabe de onde ele veio sem olhar a `spt`. Desfazer depois
de o estorno ser confirmado também é recusa: estorno confirmado não volta atrás.

Desfazer com um estorno que não marcou a original não é recusa. A rotina devolve `p_rows = 0` e não muda
nada: o consumidor não errou, e a marca de outro estorno continua onde está.

O cancelamento de uma transação também deixa `reversed_at`, mas sem `reversal_transaction_id`. É assim
que o log distingue o estorno feito por outra transação do desfazer da própria transação.

### O template da `spt`

Toda `spt` segue `app/sql/postgresql/templates/spt_template.sql`: a mesma assinatura e os mesmos blocos,
na ordem `Validate`, guarda do registro, registro da etapa 1, `Execute`, `Confirm`, `Cancel`, registro da
etapa 2 e `COMMIT`. O motor depende dessa forma para chamar qualquer transação do mesmo jeito.

A guarda recusa com `50600` a chamada que transita sem o bit de registro, quando a `spt` grava. A action
sem transição, a `0` ou o bit de registro sozinho, não faz nada. O registro e o negócio rodam num bloco só
com `EXCEPTION`, e a recusa de negócio é uma exceção lançada depois de preencher `p_status`: assim a
falha desfaz também o log. A recusa sobrevive ao desfazer porque variável e parâmetro de `PL/pgSQL` não
voltam no `ROLLBACK` do bloco; só os dados voltam. A falha que não preencheu `p_status` volta como
`Infrastructure` `50500`, com o `routine` tirado do `PG_EXCEPTION_CONTEXT`.

A etapa 1 do registro que devolve `p_rows = 0` encerra a `spt` sem erro e sem gravar. É a chamada
repetida, que a guarda da etapa 1 já reconheceu: ela devolve o desfecho, e não uma recusa.

O erro em `jsonb` é montado por `jsonb_build_object`, em cada ponto, sem função própria. A montagem já é
uma linha, e uma função de `PL/pgSQL` acrescentaria uma chamada por erro e mais um objeto de banco para
instalar e versionar.

O `Validate` e o `Execute` têm um ponto de regra, que só age quando o motor manda
`{"bks": {"rule_in_spt": true}}` em `p_context`. O motor tira o valor do catálogo; a `spt` não lê o
catálogo, e o valor ausente vale falso. No `Cancel`, a etapa 2 do registro conclui a chave com o `error`
do `p_payload`, quando o motor o manda, e com o `p_error` da `spt` quando não manda.

O `Cancel` tem dois ramos, pelo `p_expected_status`. `Executed` desfaz a execução da pendente ou da
compensação; `Confirmed` desfaz primeiro o que o `Confirm` efetivou, no estorno automático. O template repassa
o valor à etapa 1, que acha a linha `P` ou a `C` sem marca conforme o ramo. Quem escreve a `spt` implementa os
dois.

### A demonstração

O schema `bks_sample` traz três `spt` escritas a partir do template, sobre uma nota: a que grava, a de
estorno e a de consulta. Elas são a prova executável do template. Os testes do esquema rodam as três
contra um PostgreSQL em contêiner e conferem a nota, o log, a chave e a trilha depois de cada chamada.
Ficam fora da instalação, para que a base do consumidor não receba objeto de exemplo.

> *Decisão: sem journal separado, schema `bks` e marca de estorno no lugar de terceiro status, como no
> motor NQuantic 3.x (ADR-049). Exceção, e não recusa, na chave concluída, e a action inteira na rotina do log
> (ADR-052). Os passos da recuperação vêm da trilha (ADR-051).*
