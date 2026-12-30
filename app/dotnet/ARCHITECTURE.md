# Arquitetura do Bks.Engine 2.0

| Pasta | Responsabilidade |
|---|---|
| `Configurations` | `AddBksEngine` e o builder da infraestrutura |
| `Domain/Core/Sessions` | `BksEngine` abre a sessão; `BksSession` autoriza, mede e chama o serviço |
| `Domain/Core/Catalog` | `CatalogMemory` guarda a linha por banco; `Layout` confere o JSON e tira o campo sensível |
| `Domain/Core/Contracts` | O contrato BKS (o do próprio motor), o do cliente, o registro dos dois e o contexto da transação em JSON |
| `Domain/Core/Pipeline` | As bases das etapas em código e a execução de [10], [20] e [50] |
| `Domain/Core/Transactions` | A resposta, o log, o contexto da transação e o localizador |
| `Domain/Services` | `WriteService` (fase única, preparação e estorno), `DecisionService` (confirmar e desfazer), `ProcessingService` (a etapa [40] nas duas), `QueryService` e `EntryLookupService` |
| `Domain/Core/Ports/Outbound` | Portas públicas da aplicação e a porta interna do banco |
| `Adapters/Outbound` | PostgreSQL e telemetria |
| `samples/Bks.Engine.Sample.Api` | Minimal API só para teste manual, fora do pacote; a identidade dela confia no cabeçalho |

## Regras que o código garante

- A chave do catálogo é o código inteiro, maior que zero, com a versão. A tag é descrição: vai ao contexto, ao log
  e à telemetria, e não localiza linha nem entra na comparação do reenvio.
- O registro insere a chave antes de conferir a versão. A chave em andamento faz a segunda chamada esperar no índice único.
- A versão em memória é conferida no registro. Se mudou, a transação é desfeita e a chamada recomeça uma vez, com o catálogo relido.
- A recusa de negócio volta ao savepoint antes de concluir o log: o efeito da procedure some, e o log fica.
- A falha técnica desfaz tudo, inclusive a chave.
- O layout conta como ausente o campo opcional que chega nulo, para o campo que só ganha valor numa fase seguinte.
- No reenvio, usuário, código e entrada precisam ser iguais. O campo sensível entra pelo resumo dele, descrito em "Campo sensível", porque o log não guarda o valor.
- A chave de idempotência tem até 200 caracteres, conferidos antes do banco.
- O JSON com chave repetida não conta como objeto, e a entrada é recusada antes de qualquer leitura dos campos.
- O reenvio compara a entrada recebida, e não a completada pelo pré-processamento. Um pré que gera valor novo não quebra a chave.
- Um gatilho adiado recusa qualquer commit com a transação em andamento, inclusive o que uma etapa em código fizer.
  A decisão não insere linha no log, então `bks.spxTransactionDecide` grava uma marca em
  `bks.transactionDecisionMark`, com o mesmo tipo de gatilho, e `bks.spxTransactionConclude` a remove. A conclusão
  sem a marca falha, mesmo que a etapa engula o erro do commit.
- O pós-processamento não tem garantia de entrega: se o processo cair entre o commit e ele, a etapa não roda no reenvio.
- Depois da etapa de processamento em código, o motor libera um savepoint criado no registro ou na trava. Se ele não
  existe mais, a etapa encerrou a transação: a chamada devolve `STEP.TRANSACTIONENDED` e o span leva o evento
  `bks.transaction.ended`. A conferência pergunta ao banco, e por isso pega também o `ROLLBACK` seguido de um `BEGIN`.
  A chamada à procedure depois do encerramento dá o mesmo erro. A exceção que sai da etapa passa pela mesma
  conferência: com a transação encerrada, inclusive pelo `COMMIT` barrado, vira `STEP.TRANSACTIONENDED`; aberta, segue.
- `BksReply`, `BksLogEntry` e `BksPreparedEntry` têm construtor público sem parâmetros e propriedades `init`, para
  quem consome criar dublê e desserializar; os que a aplicação cria para o motor usam `required init`. Um campo novo
  neles não muda construtor nem `Deconstruct`.
- A conferência da transação só conclui que a etapa a encerrou com a conexão aberta. Com a conexão quebrada, sai o
  erro de Infraestrutura que a etapa recebeu ou `DATABASE.FAILURE`, sem o evento `bks.transaction.ended`.
- O `STEP.TRANSACTIONENDED` nascido de exceção leva o stack trace dela, o que marca o span como erro.
- As etapas são criadas no escopo da sessão. Duas chamadas ao mesmo tempo na mesma sessão dividem a mesma instância.

## Contexto da transação

- A sessão guarda o que a abertura trouxe. A cada chamada, o motor monta um `BksTransactionContext` novo, com
  a fase, a versão, o trace corrente e o relógio do `TimeProvider`.
- O número de autorização entra no contexto depois do registro. A validação e o pré-processamento da
  gravação o veem nulo; o processamento e o pós-processamento o veem preenchido. Na decisão, ele já vem do log.
- O código vai como número e a tag como texto, lida da linha do catálogo que roda.
- O mesmo JSON serve à procedure e ao log. O log grava a versão sem o espaço do cliente.
- O reenvio não compara o contexto: o trace e o momento mudam a cada chamada.
- A coluna `context` guarda o contexto do momento do registro, antes de o número existir; o número é a própria
  chave da linha.
- O número sai de uma sequence, então tem lacunas: o reenvio que bate na chave existente e a transação desfeita
  por falha técnica consomem um número sem gravar linha.

## Duas fases e estorno

O log é a máquina de estados: `Running`, e então `Succeeded` ou `Refused`. Nas duas fases, `Prepared` vem
antes de `Succeeded` ou `Undone`, e a coluna `decision` diz como a preparada saiu: `Confirm` ou `Undo`.

- A preparação é a mesma escrita da fase única, com a fase `Prepare`, e roda as cinco etapas.
- A decisão lê a linha pelo localizador, autoriza o código e recusa logo o que não depende da entrada: a
  transação que não é preparada e a decisão contrária à já tomada. Compara a entrada nova com a entrada
  recebida na preparação: cada campo preenchido ali precisa vir igual, e o número vale pelo valor, não pela
  grafia. Depois roda o pré-processamento, a
  conferência do layout e a validação, antes de abrir a transação de banco.
- A decisão trava a linha (`bks.spxTransactionDecide`) e a mantém travada até o commit. Por isso decisões
  simultâneas dão um desfecho só: a segunda lê o estado que a primeira gravou. Na leitura travada, o banco
  compara a entrada com a da decisão já gravada, e a mesma decisão vira reenvio ou conflito.
- O processamento roda na transação travada, com a procedure da versão que preparou. A memória do catálogo
  guarda essa versão sem prazo: versão publicada não muda.
- Qualquer recusa na decisão desfaz a transação inteira, então a preparada fica como estava e a recusa não
  vai ao log.
- O corpo da decisão que não é objeto JSON é recusado com `INPUT.NOTJSON` antes de qualquer leitura dele.
- A leitura do log e a lista de preparadas filtram só pelo tenant e não passam pelo autorizador. Controlar quem lê
  é da aplicação.
- O estorno grava `reversesAuthorizationCode`. Um índice único parcial, só sobre estorno em andamento ou
  concluído, deixa um por original; o segundo espera o primeiro e recebe a recusa.
- A preparação faz 4 idas e 1 commit. A decisão faz 5 idas e 1 commit: a leitura pelo localizador, o
  início com a trava, a procedure, a conclusão e o commit. A etapa em código no processamento soma uma ida, a da
  conferência de que a transação continua aberta.
- A trava e a conclusão da decisão usam o tempo limite da linha do catálogo.
- A decisão repetida só é reenvio com a mesma entrada sem os campos sensíveis, o mesmo HMAC (Hash-based Message Authentication Code) deles e o mesmo
  usuário.

## Erros

- O tipo do erro sai da faixa do código: 40000 a 49999 é Sistema, 50000 a 59999 é Infraestrutura e 60000 a 69999 é
  Negócio. A tabela de `BksErrorCodes` fixa a tag e o tipo de cada código do motor.
- O erro do banco com SQLSTATE das classes 08, 53, 57 e 58 é Infraestrutura, e o `57014` é o tempo esgotado. O
  resto é Sistema: `PROCEDURE.FAILURE` quando veio da chamada da procedure, `DATABASE.ERROR` nos comandos do motor.
- A origem do erro do banco leva o SQLSTATE e a tabela, a coluna e a restrição, quando há. O texto da mensagem, o
  `DETAIL` e o `HINT` não saem, porque podem levar valor de campo.
- O tempo limite é o do comando no Npgsql, que cancela a procedure no servidor por outra conexão ao mesmo host.
- O `pError` fora do contrato vira `CATALOG.REFUSALINVALID`, que é Sistema: tudo é desfeito, como na falha técnica.
- A saída que não é objeto JSON vira `CATALOG.OUTPUTINVALID`, que é Sistema, com a origem no nome da procedure
  ou, quando quem a montou foi a etapa em código, no nome da classe. Vale na gravação, na decisão e na consulta.
  A resposta do contrato do motor sem `pOutput` ou sem `pError` segue a mesma regra.
- `CATALOG.OUTPUTINVALID` quer dizer que nada foi gravado. Na chamada tipada, a saída que não converte para o tipo
  pedido é `CATALOG.RESPONSEUNREADABLE`, com a origem no nome do tipo e o número de autorização em
  `BksError.AuthorizationCode`: a conversão acontece depois do commit, então a transação já está gravada.
- O número de autorização no erro é propriedade `init`, fora do construtor posicional de `BksError`.
- A chave ausente ou longa demais é recusada antes de o span ser aberto.
- O evento do erro de campo desconhecido não leva o nome do campo, que vem de quem chama.
- No processamento, só o erro de Negócio é recusa. Sistema e Infraestrutura desfazem tudo e liberam a chave.
- O log guarda o erro inteiro, com origem e stack trace, para auditoria. A telemetria leva o código e a tag no
  evento, e marca o span como erro só em Infraestrutura e no erro nascido de exceção.

## Campo sensível

- O HMAC (Hash-based Message Authentication Code) SHA-256 dos campos sensíveis da entrada recebida, em ordem
  de nome, vai à coluna `sensitiveDigest`. O valor do campo nunca vai ao log.
- A entrada do HMAC começa pelo tenant, pelo canal, pela chave de idempotência, pelo usuário e pelo código, cada
  um com o tamanho na frente. O mesmo valor sensível em transações diferentes não dá o mesmo resumo.
- A chave do HMAC é do tenant e só se revela na hora do cálculo. Tenants diferentes dão HMAC diferentes para o
  mesmo valor.
- O reenvio compara o HMAC além de usuário, código e entrada sem o campo sensível.
- Na decisão, o HMAC vai à coluna `decisionSensitiveDigest`, e a entrada dele começa pelo tenant, pelo número de
  autorização, pela decisão, pelo usuário e pelo código. A linha com campo sensível pede a chave do tenant também
  na decisão.
