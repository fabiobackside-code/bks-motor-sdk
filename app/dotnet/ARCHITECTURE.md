# Arquitetura do Bks.Engine 2.0

| Pasta | Responsabilidade |
|---|---|
| `Configurations` | `AddBksEngine` e o builder da infraestrutura |
| `Domain/Core/Sessions` | `BksEngine` abre a sessão; `BksSession` autoriza, mede e chama o serviço |
| `Domain/Core/Catalog` | `CatalogMemory` guarda a linha por banco; `Layout` confere o JSON e tira o campo sensível |
| `Domain/Core/Contracts` | O contrato BKS, o do cliente, o registro dos dois e o contexto da transação em JSON |
| `Domain/Core/Pipeline` | As bases das etapas em código e a execução de [10], [20] e [50] |
| `Domain/Core/Transactions` | A resposta, o log, o contexto da transação e o localizador |
| `Domain/Services` | `WriteService` (fase única, preparação e estorno), `DecisionService` (confirmar e desfazer), `ProcessingService` (a etapa [40] nas duas), `QueryService` e `EntryLookupService` |
| `Domain/Core/Ports/Outbound` | Portas públicas da aplicação e a porta interna do banco |
| `Adapters/Outbound` | PostgreSQL e telemetria |
| `samples/Bks.Engine.Sample.Api` | Minimal API só para teste manual, fora do pacote; a identidade dela confia no cabeçalho |

## Regras que o código garante

- O registro insere a chave antes de conferir a versão. A chave em andamento faz a segunda chamada esperar no índice único.
- A versão em memória é conferida no registro. Se mudou, a transação é desfeita e a chamada recomeça uma vez, com o catálogo relido.
- A recusa de negócio volta ao savepoint antes de concluir o log: o efeito da procedure some, e o log fica.
- A falha técnica desfaz tudo, inclusive a chave.
- O layout conta como ausente o campo opcional que chega nulo, para o campo que só ganha valor numa fase seguinte.
- No reenvio, usuário, código e entrada precisam ser iguais. O campo sensível fica fora dessa comparação, porque o log não o guarda.
- O reenvio compara a entrada recebida, e não a completada pelo pré-processamento. Um pré que gera valor novo não quebra a chave.
- Um gatilho adiado recusa qualquer commit com a transação em andamento, inclusive o que uma etapa em código fizer.
- O pós-processamento não tem garantia de entrega: se o processo cair entre o commit e ele, a etapa não roda no reenvio.
- As etapas são criadas no escopo da sessão. Duas chamadas ao mesmo tempo na mesma sessão dividem a mesma instância.

## Contexto da transação

- A sessão guarda o que a abertura trouxe. A cada chamada, o motor monta um `BksTransactionContext` novo, com
  a fase, a versão, o trace corrente e o relógio do `TimeProvider`.
- O número de autorização entra no contexto depois do registro. A validação e o pré-processamento da
  gravação o veem nulo; o processamento e o pós-processamento o veem preenchido. Na decisão, ele já vem do log.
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
- O estorno grava `reversesAuthorizationCode`. Um índice único parcial, só sobre estorno em andamento ou
  concluído, deixa um por original; o segundo espera o primeiro e recebe a recusa.
- A preparação faz 4 idas e 1 commit. A decisão faz 5 idas e 1 commit: a leitura pelo localizador, o
  início com a trava, a procedure, a conclusão e o commit.

## Decisões ainda não confirmadas pelo autor

Os códigos de erro em texto (`INPUT.REQUIRED`), os nomes das colunas, `bks.spxCatalogActivate`, a chave única por tenant e canal, a coluna `completedInput`, a marca `PostProcessingFailed`, uma etapa de cada tipo por código e a recusa de etapa sem a marca `requiresCode` foram escolhidos na construção, sem decisão anterior que os fixasse. Estão no código e nos testes, à espera da confirmação item a item.
