# Arquitetura do Bks.Engine 2.0

Este documento diz as regras que o código garante e por quê. O uso está no `README.md`.

| Pasta | Responsabilidade |
|---|---|
| `Configurations` | `AddBksEngine` e o builder da infraestrutura e das etapas em código |
| `Domain/Core/Sessions` | `BksEngine` abre a sessão; `BksSession` autoriza, mede e chama o serviço |
| `Domain/Core/Catalog` | `CatalogMemory` guarda a linha por banco; `Layout` confere o JSON e tira o campo sensível |
| `Domain/Core/Contracts` | o contexto da transação em JSON e a leitura da recusa da procedure |
| `Domain/Core/Pipeline` | as bases das etapas em código e a execução de [10], [20] e [50] |
| `Domain/Core/Transactions` | a resposta, o log, o contexto, o localizador e os fluxos da máquina de estados |
| `Domain/Services` | `WriteService` (fase única, validação, preparação e estorno), `DecisionService` (confirmar e desfazer), `QueryService`, `EntryLookupService` e `TemplateCall`, que monta a `CALL` e lê o `pState` |
| `Domain/Core/Ports/Outbound` | portas públicas da aplicação e a porta interna do banco |
| `Adapters/Outbound` | PostgreSQL e telemetria |
| `samples/Bks.Engine.Sample.Api` | Minimal API só para teste manual, fora do pacote; a identidade dela confia no cabeçalho |

## O motor aplica o contexto de transação

**TXC (Transaction Context)** é a forma do autor para operação que lê, decide e grava, e que precisa de rastro,
idempotência e estorno. É um conceito, sem número de versão, e o motor é uma construção concreta dele. Cada
operação é uma transação registrada no catálogo por código, executada pela sessão. O contexto da transação viaja
por parâmetro e é somente leitura. A transação de banco pertence à procedure, e o estado do log muda no mesmo
commit do efeito.

O conceito admite a regra de negócio na procedure ou na aplicação, entre chamadas ao banco, com compensação
lógica. O motor usa a primeira forma: a regra de saldo, de limite ou de horário fica no SQL, e as etapas em C#
rodam antes e depois da `CALL`, nunca com a transação aberta.

## A transação é do banco

Cada gravação é uma `CALL` só, enviada sozinha numa conexão do pool. A procedure de negócio chama
`bks.spxTransactionOpen`, faz o efeito, chama `bks.spxTransactionClose` e roda o `COMMIT`. O motor não abre
transação, não marca savepoint e não comita. Um teste de arquitetura recusa `BeginTransaction`, `SAVEPOINT`,
`COMMIT` e `ROLLBACK` no código do motor.

O comando vai sozinho porque o Npgsql põe um lote de comandos numa transação implícita, e o `COMMIT` dentro de
uma procedure chamada assim falha com `2D000`. Pelo mesmo motivo, a procedure chamada dentro de um `BEGIN` da
aplicação também falha, e nada fica gravado.

> *Decisão: a transação sai do motor para que nenhum código C# rode com a transação de banco aberta; a regra de
> saldo e de limite vai para o SQL (ADR-084).*

## A máquina de estados

O log é a máquina de estados: `Running`, e então `Succeeded` ou `Refused`. Nas duas fases, `Prepared` vem antes de
`Succeeded` ou `Undone`, e a coluna `decision` diz como a preparada saiu: `Confirm` ou `Undo`.

Cada chamada leva um fluxo, que é a lista de ações e o par de estados de partida e de chegada:

| Fluxo | Ações | De | Para |
|---|---|---|---|
| `Single` | Validate, Prepare, Confirm | — | `Succeeded` |
| `Validate` | Validate | — | — |
| `Prepare` | Validate, Prepare | — | `Prepared` |
| `Confirm` | Confirm | `Prepared` | `Succeeded` |
| `Undo` | Undo | `Prepared` | `Undone` |

`Open` recusa com `BKS09` a combinação de fase, ações e estados que não está na tabela, e a preparação de linha que
não é `TwoPhase`. A fase do cabeçalho é o nome do fluxo, e por isso a mesma chave em dois fluxos dá conflito: o
reenvio compara a fase guardada no contexto do log.

## Regras que o código garante

- A chave do catálogo é o código inteiro, maior que zero, com a versão. A tag é descrição: vai ao contexto, ao log
  e à telemetria, e não localiza linha nem entra na comparação do reenvio.
- `Open` insere a chave no log antes de conferir a versão. A chave em andamento faz a segunda chamada esperar no
  índice único até a primeira comitar, e então devolve a resposta dela.
- Quando a versão em memória não é mais a corrente, `Open` devolve `Stale` sem gravar, e o motor relê o catálogo e
  chama de novo uma vez.
- A recusa de negócio levanta `BKS01` dentro do bloco interno da procedure. O PostgreSQL desfaz o efeito até o
  início do bloco, e `Close` grava a recusa no log.
- O erro técnico desfaz tudo, inclusive a chave.
- Dois gatilhos adiados recusam o `COMMIT` que deixa o log em `Running` ou uma marca de decisão aberta. Com isso,
  a procedure que sai antes do `Close` não deixa estado pela metade.
- O layout conta como ausente o campo opcional que chega nulo, para o campo que só ganha valor numa fase seguinte.
- No reenvio, usuário, código, entrada e fase precisam ser iguais. O campo sensível entra pelo resumo dele,
  descrito em "Campo sensível", porque o log não guarda o valor.
- O reenvio compara a entrada recebida, e não a completada pelo pré-processamento. Um pré que gera valor novo não
  quebra a chave.
- A chave de idempotência tem até 200 caracteres, conferidos antes do banco.
- O JSON com chave repetida não conta como objeto, e a entrada é recusada antes de qualquer leitura dos campos.
- A validação separada roda com `transaction_read_only` ligado. A procedure que grava em `Validate` recebe
  `25006` do banco.
- O registro no catálogo recusa a linha sem procedure, de outro contrato e a procedure fora do template. A linha
  assim que sobrou de uma prévia é recusada em execução com `CATALOG.NOTSUPPORTED`.
- O pós-processamento roda depois da resposta da `CALL`, só no sucesso, e não tem garantia de entrega.
- `BksReply`, `BksLogEntry` e `BksPreparedEntry` têm construtor público sem parâmetros e propriedades `init`, para
  quem consome criar dublê e desserializar; os que a aplicação cria para o motor usam `required init`. Um campo novo
  neles não muda construtor nem `Deconstruct`.
- As etapas são criadas no escopo da sessão. Duas chamadas ao mesmo tempo na mesma sessão dividem a mesma instância.

## Contexto da transação

- A sessão guarda o que a abertura trouxe. A cada chamada, o motor monta um `BksTransactionContext` novo, com
  a fase, a versão, o trace corrente e o relógio do `TimeProvider`.
- O cabeçalho da gravação leva também `actions`, `fromStatus` e `toStatus`, tirados do fluxo.
- O número de autorização nasce no `Open` e volta em `pState`. O cabeçalho o leva só na decisão, que já o conhece
  pelo log. O pós-processamento o recebe preenchido.
- O código vai como número e a tag como texto, lida da linha do catálogo que roda.
- O mesmo JSON serve à procedure e ao log. O log grava a versão sem o espaço do cliente.
- O reenvio não compara o contexto: o trace e o momento mudam a cada chamada.
- O número sai de uma sequence, então tem lacunas: o reenvio que bate na chave existente e a transação desfeita
  por falha técnica consomem um número sem gravar linha.

## Duas fases e estorno

- A preparação é a gravação com o fluxo `Prepare`, e roda [10], [20], a `CALL` e [50].
- A decisão lê a linha pelo localizador, autoriza o código e recusa logo o que não depende da entrada: a
  transação que não é preparada e a decisão contrária à já tomada. Compara a entrada nova com a recebida na
  preparação: cada campo preenchido ali precisa vir igual, e o número vale pelo valor, não pela grafia. Depois roda
  o pré-processamento, a conferência do layout e a validação.
- A decisão manda uma `CALL`. `Open` trava a linha do log com `FOR UPDATE`, filtrando por tenant, número e código,
  e grava uma marca de decisão; `Close` remove a marca e grava a decisão. Decisões simultâneas dão um desfecho
  só: a segunda espera a trava e lê o estado que a primeira gravou.
- Na leitura travada, o banco compara a entrada, o usuário e o HMAC (Hash-based Message Authentication Code) com os
  da decisão já gravada, e a mesma decisão vira reenvio ou conflito.
- A procedure roda na versão que preparou. A memória do catálogo guarda essa versão sem prazo: versão publicada
  não muda.
- A recusa de negócio da procedure na decisão desfaz o efeito, e `Close` mantém a linha em `Prepared`. A recusa
  de [10] ou [20] volta antes da `CALL`. Nos dois casos, a recusa não vai ao log.
- A procedure lê os valores da preparação no log, e não de `pPayload`. É isso que impede a decisão de mover
  dinheiro de outra conta.
- O corpo da decisão que não é objeto JSON é recusado com `INPUT.NOTJSON` antes de qualquer leitura dele.
- A leitura do log e a lista de preparadas filtram só pelo tenant e não passam pelo autorizador. Controlar quem lê
  é da aplicação.
- O estorno grava `reversesAuthorizationCode`. Um índice único parcial, só sobre estorno em andamento ou
  concluído, deixa um por original; o segundo espera o primeiro e recebe a recusa.
- A gravação faz uma ida ao banco depois que o catálogo está em memória. A decisão faz duas: a leitura do log e a
  `CALL`.

## Tempo limite e dúvida

- `Open` põe o `lock_timeout` no tempo limite da linha do catálogo. A espera por linha travada além dele desfaz
  tudo e sai como `55P03`, que o motor devolve como `50102` `DATABASE.TIMEOUT`.
- O comando da gravação tem o tempo limite da linha mais 5 segundos, para o limite de trava do banco vencer antes.
  O da consulta tem só o tempo limite da linha.
- Depois do envio da `CALL`, a queda da conexão e o tempo do comando esgotado não dizem se o `COMMIT` aconteceu.
  Os dois saem como `50103` `DATABASE.OUTCOMEUNKNOWN`, e quem chama reenvia com a mesma chave.
- O cancelamento pelo `CancellationToken` de quem chama sai como `OperationCanceledException`, sem `BksResult`.
  Depois do envio, o desfecho é igualmente incerto, e o reenvio com a mesma chave diz o que aconteceu.
- A dúvida inclui o corte que chega logo depois do `COMMIT`: a transação está gravada e a chamada devolve erro.
  Por isso o motor não trata o tempo esgotado da `CALL` como desfeito.

## Erros

- O tipo do erro sai da faixa do código: 40000 a 49999 é Sistema, 50000 a 59999 é Infraestrutura e 60000 a 69999 é
  Negócio. A tabela de `BksErrorCodes` fixa a tag e o tipo de cada código do motor.
- Os SQLSTATE do template viram erro do motor: `BKS07` e `BKS08` são `40407` `CATALOG.REFUSALINVALID`, `BKS09` é
  `40408` `PROCEDURE.FAILURE` e `BKS10` é `40410` `CATALOG.OUTPUTINVALID`.
- A procedure que volta sem o `pState` do `Close` é `40413` `PROCEDURE.STATEMISSING`.
- Fora da `CALL`, o erro do banco com SQLSTATE das classes 08, 53, 57 e 58 é Infraestrutura, e o `57014` é o tempo
  esgotado. O resto é Sistema: `PROCEDURE.FAILURE` quando veio da procedure, `DATABASE.ERROR` nos comandos do motor.
- A origem do erro do banco leva o SQLSTATE e a tabela, a coluna e a restrição, quando há. O texto da mensagem, o
  `DETAIL` e o `HINT` não saem, porque podem levar valor de campo.
- `CATALOG.OUTPUTINVALID` quer dizer que nada foi gravado. Na chamada tipada, a saída que não converte para o tipo
  pedido é `CATALOG.RESPONSEUNREADABLE`, com a origem no nome do tipo e o número de autorização em
  `BksError.AuthorizationCode`: a conversão acontece depois do `COMMIT`, então a transação já está gravada.
- O número de autorização no erro é propriedade `init`, fora do construtor posicional de `BksError`.
- A chave ausente ou longa demais é recusada antes de o span ser aberto.
- O evento do erro de campo desconhecido não leva o nome do campo, que vem de quem chama.
- O log guarda o erro com o código, a tag, o tipo, a descrição, o campo e a origem, para auditoria. A telemetria
  leva o código e a tag no evento, e marca o span como erro só em Infraestrutura e no erro nascido de exceção.

## Campo sensível

- O HMAC SHA-256 dos campos sensíveis da entrada recebida, em ordem de nome, vai à coluna `sensitiveDigest`. O
  valor do campo nunca vai ao log.
- A entrada do HMAC começa pelo tenant, pelo canal, pela chave de idempotência, pelo usuário e pelo código, cada
  um com o tamanho na frente. O mesmo valor sensível em transações diferentes não dá o mesmo resumo.
- A chave do HMAC é do tenant e só se revela na hora do cálculo. Tenants diferentes dão HMAC diferentes para o
  mesmo valor.
- O reenvio compara o HMAC além de usuário, código e entrada sem o campo sensível.
- Na decisão, o HMAC vai à coluna `decisionSensitiveDigest`, e a entrada dele começa pelo tenant, pelo número de
  autorização, pela decisão, pelo usuário e pelo código. A linha com campo sensível pede a chave do tenant também
  na decisão.
- A saída perde no banco os campos marcados `sensitive` no layout de saída, antes de ir ao log. A conferência conta
  as marcas que alcança pelas propriedades e pelos itens; o layout com `$ref`, `$dynamicRef` ou `$recursiveRef`
  falha, porque a referência esconderia uma marca.
