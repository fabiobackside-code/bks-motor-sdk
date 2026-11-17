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
9. Telemetria da sessão

## 1. Empacotamento

Um projeto publicável, um assembly, um pacote: `Bks.Engine`. O motor é só .NET 10. O adaptador de
banco vive dentro do assembly, em `Internal/`, e o banco é escolhido por configuração. O isolamento do
driver, que antes seria garantido por pacote separado, é garantido por guarda.

> *Decisão: um pacote só, com o driver isolado por guarda e não por projeto (ADR-033).*

> *Decisão: o motor é construído só em .NET 10, sem segunda plataforma (ADR-034).*

> *Decisão: o banco é escolhido por chave nas options, com o adaptador interno (ADR-035).*

`Directory.Build.props` liga `Nullable`, desliga `ImplicitUsings` e trata warning como erro: toda
dependência fica visível no `using`, que é o que as guardas de pureza leem.

Os testes usam o xUnit v3 sobre o Microsoft Testing Platform: o `global.json` de `app/dotnet/` liga
o runner novo do `dotnet test`, que o SDK 10 exige — o modo VSTest é recusado. Os pacotes
`xunit.runner.visualstudio` e `Microsoft.NET.Test.Sdk` ficam para o Test Explorer de ambientes que
ainda usam VSTest.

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

Não há papel de cache: a idempotência vem do tipo do executor, e o motor fala com o cache só pela
porta pública. O adaptador é do consumidor.

> *Decisão: a idempotência é do motor, no banco, e o cache é só lido (ADR-040).*

## 3. Guardas de arquitetura

Dez guardas, em `tests/Bks.Engine.Tests/Architecture/`, conferem a estrutura antes do primeiro tipo
público. Uma regra sem guarda executável é intenção, e intenção não sobrevive à pressa.

| Guarda | Inspeciona | Por quê |
|---|---|---|
| pureza de domínio | `using` por papel de pasta | o código que executa transação não depende de framework nem de SDK de telemetria |
| fronteira de transporte | `using` de namespace confinado | o driver fica no adaptador do seu banco, e HTTP em nenhuma pasta |
| pureza de porta | interfaces de `Extensibility` | porta é assíncrona e não expõe transporte |
| superfície pública | tipos exportados | a superfície tem seis áreas, prefixo e nenhum material de chave |
| baseline de pacotes | `PackageReference` de todo `.csproj` | só entra pacote aprovado, na versão escrita |
| orçamento de comentário | `//` e `///` | decisão mora aqui, não no código |
| vocabulário | tipos exportados contra `VOCABULARIO.md` | o léxico é lei, e o código o segue |
| superfície aprovada | membros públicos contra a lista e o XML | toda mudança de superfície aparece na revisão |
| tipo interno no lugar | tipos de topo não públicos | o que não é superfície mora em `Internal/` |
| espelho da suíte | pastas de `tests/.../Internal/` | o teste fica onde a peça está |

> *Decisão: as guardas vivem no projeto de teste, em `Architecture/`, e entram antes do código (ADR-018).*

> *Decisão: as três guardas do release entram junto das sete, antes do código do motor (ADR-041).*

> *Decisão: a fronteira com o OpenTelemetry é por papel, API no núcleo e SDK na composição (ADR-022).*

> *Decisão: comentário sem ponteiro para documento e sem código de spec (ADR-021).*

**Como cada guarda é provada.** Um detector estático devolve a lista de violações, e três testes o
cercam: nenhuma violação no código real; a violação plantada é recusada; o legítimo parecido passa.
Sem o segundo, uma guarda quebrada passa verde para sempre; sem o terceiro, vira ruído e é desligada.
`GuardInventoryTests` confere o conjunto: dez detectores, os três testes de cada, nenhum teste pulado e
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

### Tipo interno no lugar

`InternalPlacementDetector` olha todos os tipos de `Bks.Engine` e recusa tipo de topo não público fora
de `Bks.Engine.Internal`: o que não é superfície mora em `Internal/`, e o leitor sabe onde procurar.
Tipo aninhado é do tipo que o declara. Tipo gerado pelo compilador — nome iniciado por `<` ou marcado
com `[CompilerGenerated]`, como os atributos que ele embute no assembly — não conta.

### Espelho da suíte

`SuiteMirrorDetector` compara as pastas de `tests/Bks.Engine.Tests/Internal/` com as de
`src/Bks.Engine/Internal/` e recusa a pasta de teste sem par em `src/`. O teste de uma peça interna fica
onde a peça está, e quem procura um sabe onde achar o outro. Sem `Internal/` de teste, a guarda passa.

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
| `IBksSecretProvider` | `Extensibility` | porta de segredo |
| `BksSecret` | `Extensibility` | segredo que não se revela no texto |
| `IBksSessionFactory` | `Sessions` | abre a sessão |
| `IBksSession` | `Sessions` | sessão de uma unidade de trabalho |
| `BksRequestHeader` | `Sessions` | o que o host entrega para abrir a sessão |
| `BksIdentity` | `Sessions` | identidade resolvida |
| `IBksIdentityResolver` | `Extensibility` | porta de identidade |
| `IBksReferenceDateProvider` | `Extensibility` | porta de data de referência |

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
do OpenTelemetry, que só vale quando o host cria o provider. O motor não cria provider.

Cada porta tem um adaptador padrão, registrado com `TryAdd`, e uma troca explícita, encadeada em
`AddBksEngine`. A troca remove o registro anterior e aceita o tempo de vida que o consumidor declarar,
`Scoped` por padrão. Como o padrão entra com `TryAdd`, a troca feita antes de `AddBksEngine` também
vale.

## 6. Resultado e erro

Toda saída pública devolve `BksResult<T>`: o valor, no sucesso, ou a coleção de erros, na falha.
Falha de validação, de identidade ou de infraestrutura volta como resultado, nunca como exceção. A
exceção fica para erro de programação, como a composição recusada.

> *Decisão: erro em dois eixos, natureza e origem, numa coleção (ADR-009, ADR-023).*

`BksError` tem a natureza (`Contract`, `Infrastructure`, `Business`, `Security`), a origem (`Engine` e
as do banco), o código, a mensagem e a fonte. Na falha da sessão, a coleção traz o erro técnico e, em
seguida, o `Business` reportável com o código e a mensagem padrão das options. O cliente vê o
reportável; o técnico vai ao span.

A fonte é preenchida por `CallerMemberName` e `CallerFilePath` no construtor de `BksError`, no formato
`Arquivo.Membro`. Ela vai ao span e nunca ao cliente.

`BksResult<T>` não tem construtor público: nasce por `Success` ou por `Failure`, e falha sem erro é
recusada. Não há marca de replay: o replay devolve o resultado da primeira execução, intacto, e
aparece na telemetria da idempotência.

> *Decisão: sem flag de replay no resultado, como no motor NQuantic 3.x (ADR-048).*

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
o `Business` reportável. Porta que lança exceção vira `Infrastructure` `50001`; cancelamento propaga.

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

## 9. Telemetria da sessão

A abertura nasce instrumentada, pela fonte e pelo medidor `Bks.Engine`:

| Nome | Tipo | Atributos |
|---|---|---|
| `bks.session.open` | span, a abertura inteira | `bks.channel` |
| `bks.session.secret` | span filho, a ida à porta de segredo | — |
| `bks.session.open.duration` | histograma, em segundos | `bks.channel`, `bks.outcome`, `error.type` |

Na falha, o span termina com status de erro e ganha um evento `bks.error` por erro da coleção, com
`error.type`, `bks.error.code` e `bks.error.source`; a mensagem não entra. O desfecho do histograma é
`Success` ou `Failure`. A recusa de identidade leva ao span o motivo real, sem valor:
`resolver_refused` ou `tenant_mismatch`. A falha inesperada leva só o tipo da exceção, porque a mensagem
do adaptador pode carregar dado sensível.

Atributo de métrica é de conjunto fechado: usuário, dispositivo e aprovador não entram em atributo
nenhum, nem a credencial, nem o segredo. Sem ouvinte, a fonte não cria span.

Os nomes são constantes públicas de `BksDiagnostics`: a fonte, o medidor, os spans, o instrumento e os
atributos. O host liga a fonte e o medidor por elas, e quem filtra ou consulta a telemetria usa os mesmos
nomes. A composição da telemetria completa a lista, nas convenções semânticas do OpenTelemetry.

> *Decisão: nomes públicos, `error.type` no evento e `Success`/`Failure` no desfecho, como no motor
> NQuantic 3.x (ADR-048).*
