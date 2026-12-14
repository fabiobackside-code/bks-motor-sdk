# Scripts SQL do motor

O motor fala com o banco só por stored procedure. Estes scripts criam no PostgreSQL o schema `bks`, com
o log de negócio, a chave de idempotência, a trilha da chave e o catálogo das transações. Os scripts vão
na mesma release do pacote, em artefato à parte.

## Estrutura

| Pasta | O que tem |
|---|---|
| `postgresql/tables/` | o schema, as tabelas, a sequência e os índices |
| `postgresql/functions/` | as consultas do motor: `bks.fcn_idempotency` e `bks.fcn_idempotency_attempt` |
| `postgresql/procedures/` | as rotinas do motor: `bks.spx_idempotency`, `bks.spx_log_transaction`, `bks.spx_recover_transaction`, `bks.spx_reverse_transaction` e `bks.spx_grant_runtime` |
| `postgresql/version/` | a linha da versão em `bks.schema_version`; roda por último |
| `postgresql/verify/` | `verify.sql`, a conferência da instalação |
| `postgresql/templates/` | `spt_template.sql`, o modelo de uma `spt`; não é aplicado na base |
| `postgresql/samples/` | a demonstração: o schema `bks_sample` e três `spt` de exemplo |
| `postgresql/migrations/` | vazia no 1.0.0; recebe só o que vier depois dele |

O prefixo numérico do arquivo dá a ordem de execução dentro da pasta.

## Instalação

Numa base nova, rode `postgresql/tables/`, `postgresql/functions/`, `postgresql/procedures/` e
`postgresql/version/`, nessa ordem, e em cada pasta os scripts em ordem de nome. O último grava a versão
`1.0.0` em `bks.schema_version`. Rodar de novo não falha: tabela, índice e sequência usam
`IF NOT EXISTS`, rotina usa `CREATE OR REPLACE`, e a versão usa `ON CONFLICT DO NOTHING`. A
`bks.fcn_idempotency` é a exceção: o script a remove com `DROP FUNCTION IF EXISTS` e a cria de novo, porque
o PostgreSQL não troca por `CREATE OR REPLACE` as colunas que uma função devolve.

Depois da instalação, rode `postgresql/verify/verify.sql`. Ele confere cada tabela, índice, sequência e
rotina do motor e a versão. Se falta alguma coisa, lança exceção com o nome do que falta; se está tudo
lá, termina sem saída. O motor não faz essa conferência ao subir: ela é do deploy.

`postgresql/samples/` e `postgresql/verify/` rodam à parte, depois da instalação; `postgresql/templates/`
nunca roda na base.

## A consulta da chave devolve o desfecho completo

A `bks.fcn_idempotency` recebe tenant, canal e chave e devolve sempre uma linha, com cinco colunas:

| Coluna | O que traz |
|---|---|
| `outcome` | o estado traduzido: `0` ausente, `1` sucesso, `2` erro, `3` em andamento, `4` aguardando decisão |
| `transaction_code` | o código da transação que registrou a chave |
| `transaction_id` | o número da transação, quando a chamada o obteve |
| `raw_data` | a saída da `spt` que a primeira chamada recebeu, gravada já no estado `4` e trocada pela da conclusão |
| `error` | o erro gravado na conclusão com erro, com a origem |

Com o `outcome` `1` ou `2`, o motor monta o reenvio a partir do `raw_data` ou do `error`. Com o `3` ou o
`4`, recusa com `40010`. O `transaction_code` serve para recusar com `40008` a chave já usada por outro
código. Na chave ausente, as quatro últimas colunas vêm nulas:

```sql
SELECT * FROM bks.fcn_idempotency('demo', 'gym', 'k-inexistente');
-- outcome | transaction_code | transaction_id | raw_data | error
--       0 |                  |                |          |
```

## A chave guarda quem a abriu e a recuperação a acha sem log

A tabela `bks.idempotency` tem duas colunas além do estado: `user_id` e `device_id`. A
`bks.spx_idempotency` as recebe em `p_user_id` e `p_device_id`, com padrão nulo, e as grava só quando a
chave nasce. É com elas que o motor confere, no encerramento, que a mesma pessoa e o mesmo dispositivo
abriram a execução.

A `bks.spx_recover_transaction` acha a transação pelo NSU (número sequencial único) ou pela chave, e
continua só lendo. Pela chave, ela acha também a execução que nunca gravou linha no log: devolve
`p_found` falso e, em `p_key_status`, `p_key_user_id`, `p_key_device_id` e `p_key_age_seconds`, o estado da
chave, quem a abriu e a idade dela em segundos. A idade sai do `now()` do banco, para o estado não depender
do relógio da aplicação. Os passos vêm da `bks.fcn_idempotency_attempt`, só com metadados.

A etapa 1 do `Execute` na `bks.spx_log_transaction` tem uma guarda. Ela lê a chave sob lock compartilhado e
só insere a linha quando a chave não existe ou está em andamento. Com a chave concluída, devolve
`p_rows = 0` sem gravar, e o template da `spt` recusa com `60708` e desfaz a transação. Assim a `spt` de uma
execução já encerrada, que ainda rodava no banco, não grava nada. A chave ausente insere como antes,
porque o motor sempre grava a chave antes de chamar a `spt`.

O encerramento usa o `p_close_unlogged` da `bks.spx_idempotency`: sob o `FOR UPDATE` da chave, ela só
conclui em 3 se a chave está em 1 e não há linha em `bks.business_log`. Senão devolve `p_rows = 0` e nada
muda.

## Versão e migrações

A versão deste esquema é a `1.0.0`. Depois dela, mudança no esquema só entra por `migrations/`: um script
novo com o número seguinte, que só acrescenta e grava a linha da versão nova em `bks.schema_version`.
Script já publicado não muda. O motor não migra a base nem confere a versão ao subir.

## Erro de programação e recusa

As rotinas separam dois tipos de falha. Recusa de regra é desfecho de negócio e volta em parâmetro, para
o motor traduzir. Chamada que o motor nunca faria quando funciona direito é erro de programação e lança
exceção com `ERRCODE` `22023`, com o nome da rotina na mensagem. Assim o defeito aparece no teste, e não
como desfecho de uma transação. Gravar estado numa chave já concluída é desse segundo tipo.

## Posse das tabelas

| Tabela | Quem escreve | O consumidor pode |
|---|---|---|
| `bks.schema_version` | os scripts de versão | ler |
| `bks.transaction_catalog` | o consumidor, uma linha por tipo de transação | inserir e desativar versões |
| `bks.business_log` | as rotinas do motor, chamadas pela `spt` | ler e criar índice, inclusive sobre o `context` |
| `bks.idempotency` | as rotinas do motor | ler |
| `bks.idempotency_attempt` | as rotinas do motor | ler |

O consumidor não altera coluna nem restrição das tabelas do motor. O catálogo é a exceção de escrita
porque é ele quem diz quais transações existem e qual `spt` executa cada uma.

## Papéis: quem é dono e quem roda

A posse acima só se impõe com dois papéis. O dono instala os scripts, é dono das tabelas e escreve o
catálogo no deploy. O papel de runtime é o da string de conexão da aplicação: ele chama a `spt` e só lê as
tabelas do motor. Depois da instalação, o dono roda:

```sql
CALL bks.spx_grant_runtime('app_runtime');
```

A procedure faz três coisas:
- passa as rotinas do motor a `SECURITY DEFINER`, com `search_path` fixo em `pg_catalog, bks, pg_temp`, para rodarem
  como o dono;
- tira de `PUBLIC` e do papel de runtime toda permissão nas tabelas e nas rotinas do motor;
- dá ao papel de runtime o uso do schema, a leitura das tabelas e a execução das rotinas, menos a dela própria.

O `pg_temp` vai no fim do caminho de busca. Sem ele ali, o PostgreSQL procura antes no esquema temporário, e
uma tabela temporária do papel de runtime poderia tomar o lugar de uma tabela do motor.

Assim a `spt` do consumidor, rodando como o papel de runtime, grava o log e a chave pelas rotinas, mas um
`UPDATE` direto em `bks.idempotency` ou em `bks.business_log` recusa com `42501`. Sem essa separação, quem
escreve direto na chave forja o reenvio, e quem apaga `reversed_at` libera um estorno em dobro. Papel
inexistente lança `22023`. Rodar de novo não falha. As permissões do schema e das `spt` do consumidor são
dele.

## Retenção

O motor não apaga nada e não entrega rotina de limpeza. A limpeza da chave de idempotência e da trilha é
de um serviço à parte, do consumidor. Esse serviço precisa respeitar uma regra: não apagar a chave de uma
transação que não chegou a estado terminal, ou seja, chave com estado 1, pendente, ou 4, aguardando
decisão. Apagar essa chave permitiria executar a mesma transação duas vezes. O log de negócio é
histórico permanente e não entra na limpeza.

A chave e a trilha dela saem juntas, na mesma transação de banco, nunca uma sem a outra. A trilha não tem
chave estrangeira para a chave, para que a escrita dela não pague uma busca no índice da chave em toda
transação com idempotência. Por isso o banco não impede a trilha órfã, e a chave reusada depois de apagada
sem a trilha continuaria a sequência antiga, misturando as duas na recuperação.

## Recusas do estorno

A `bks.spx_reverse_transaction` recusa em `p_error`, com `type` `Business` e `source` igual ao nome
dela, sem mudar nada:

| Código | Motivo |
|---|---|
| `60600` | a transação original não existe |
| `60601` | a original é ela mesma um estorno |
| `60602` | a original não está confirmada |
| `60603` | a original já foi estornada |
| `60604` | no desfazer, o estorno já foi confirmado |

Desfazer com um estorno que não marcou a original não é recusa: devolve `p_rows = 0` e nada muda.

## O que o esquema da versão 1.0.0 traz para a transação

O esquema `1.0.0` é o que o executor do motor espera. Os pontos desta tabela mexem com quem escreve uma
`spt` ou preenche o catálogo:

| No esquema | Para quem escreve a `spt` | Para quem preenche o catálogo |
|---|---|---|
| o catálogo tem `writes_log`, `uses_idempotency` e `rule_in_spt`, obrigatórias e sem padrão | o bit de registro chega só nos códigos com `writes_log`; a `spt` não lê o catálogo | toda linha declara as três; idempotência sem log é recusada pela restrição do catálogo |
| o motor manda `{"bks": {"rule_in_spt": …}}` em `p_context` | os dois pontos de regra do template agem só com o valor verdadeiro | `rule_in_spt` verdadeira faz o motor pular o `ApplyRuleAsync` do executor |
| a `bks.spx_idempotency` devolve `p_rows = 0` quando o estado 1 é pedido numa chave que já existe, a corrida inclusive | nada muda: a `spt` não chama a rotina da chave | a corrida de duas chamadas com a mesma chave recusa com `40008`, sem falha de banco |
| a etapa 2 do `Confirm` grava em `raw_data` a saída do `Confirm` ou, vazia, a do `Execute` | o `Confirm` pode devolver `p_payload_out` nulo | nenhum efeito |
| a `bks.spx_idempotency` grava `transaction_id` e `raw_data` também no estado 4, aguardando decisão; a passagem para 2 troca o `raw_data` | nada muda | nenhum efeito |
| a `bks.spx_recover_transaction` devolve `p_info_execute`, `p_info_confirm` e `p_info_cancel`, cada um com a entrada e a saída gravadas, e só lê | nada muda | nenhum efeito |
| a etapa 1 do `Confirm` e do `Cancel` que não acha linha recusa com `60701`, `Business` | o template devolve a recusa sem gravar; copie o bloco como está | nenhum efeito |
| a `bks.idempotency` tem `user_id` e `device_id`, e a `bks.spx_idempotency` recebe `p_user_id` e `p_device_id` e os grava só quando a chave nasce | nada muda: a `spt` não chama a rotina da chave | a chave guarda quem a abriu, e o motor confere isso no encerramento |
| a `bks.spx_recover_transaction` acha pela chave mesmo sem linha no log: `p_found` falso, e devolve `p_key_status`, `p_key_user_id`, `p_key_device_id` e `p_key_age_seconds`, a idade em segundos pelo `now()` do banco | nada muda | o estado da execução sem log sai da chave e da idade dela |
| a `bks.spx_idempotency` aceita `p_attempt_only`, que só acrescenta o passo da action à trilha com o estado atual da chave, sem mudar a chave; chave ausente não grava nada | nada muda: a `spt` não chama a rotina da chave | a compensação que falhou deixa o passo `Cancel` com `50204` na trilha |
| a `bks.spx_idempotency` aceita `p_close_unlogged`, que só conclui a chave em 3 se ela está em 1 e não há linha em `bks.business_log` para o tenant, o canal e a chave, conferido sob o lock da chave; senão devolve `p_rows = 0` sem mudar nada | nada muda: a `spt` não chama a rotina da chave | o encerramento da execução desconhecida não alcança a chave de uma `spt` atrasada que acabou de gravar a linha |
| a etapa 1 do `Execute` com chave só insere se a chave não existe ou está em andamento, e lê a chave sob lock compartilhado; com a chave concluída devolve `p_rows = 0` | o template, a nota e o estorno recusam com `60708`, `Business`, e desfazem; copie o bloco como está | a `spt` atrasada, de uma execução já encerrada, não grava nada |
| a `spt` de estorno lê o NSU da original de `p_context ->> 'reversal_of'` | leia a original do contexto, não do payload | nenhum efeito |
| a `bks.spx_log_transaction` recebe `p_expected_status`, com padrão nulo: na etapa 1 do `Cancel`, `Executed` ou nulo marcam só a linha `P` sem marca, `Confirmed` marca só a `C` sem marca, e outro valor lança `22023` | o template repassa `p_expected_status => p_expected_status` à etapa 1; copie a chamada como está | o estorno automático desfaz a confirmada pelo mesmo `Cancel`, sem transação de estorno |
| a etapa 2 do `Cancel` sobre a confirmada grava a saída e os erros em `info_cancel`, mantém o `completed_at` da confirmação e conclui em erro a chave já concluída com sucesso | nada muda | o reenvio da chave devolve a falha que o cliente recebeu |
| a `bks.spx_idempotency` aceita `p_fail_completed`, o pedido explícito que passa a erro a chave concluída com sucesso; a concluída com erro segue recusada com `22023`. O erro pode ser uma lista: a chave a guarda na ordem, e a trilha leva o código e a mensagem do último item | nada muda: a `spt` não chama a rotina da chave | a chave do estorno automático guarda o erro do pós-processamento e o `50205`, e a trilha ganha o passo `Cancel` com `50205` |
| as etapas 2 do `Confirm` e do `Cancel` só tocam a chave quando há chave | a `spt` com log e sem idempotência funciona com a chave nula | o código com `writes_log` e sem `uses_idempotency` grava o log sem linha em `bks.idempotency` |

A assinatura da `bks.spx_idempotency` tem `p_user_id`, `p_device_id` e o `p_rows` no fim, todos com padrão
nulo. O script apaga as assinaturas antigas antes de criar a nova, para não ficarem instaladas lado a
lado. A `bks.spx_recover_transaction` faz o mesmo com as assinaturas sem os parâmetros `p_key_*`.

## Uma `spt` nova a partir do template

A `spt` é a procedure do consumidor que faz o negócio de uma transação. O motor a chama sempre com a
mesma assinatura e conduz o resto: validação, idempotência, registro e decisão.

1. Copie `postgresql/templates/spt_template.sql` para os scripts do seu projeto e troque `spt_template`
   pelo nome qualificado no seu schema, como `wallet.spt_transfer`. O mesmo nome vai em `c_source`.
2. Declare `c_persists`. A `spt` que grava fica com `true`; a de consulta fica com `false` e não registra.
3. Preencha os pontos de negócio: a validação no bloco `Validate`, que só consulta; o que grava no
   `Execute`; o que efetiva no `Confirm`; o que desfaz no `Cancel`. O `Cancel` tem dois ramos, pelo
   `p_expected_status`: o `Confirmed` desfaz primeiro o que o `Confirm` efetivou, e o `Executed` não tem
   confirmação a desfazer; depois dos dois, a `spt` desfaz o que o `Execute` gravou. Implemente os dois.
4. Não mexa no registro nem na guarda. As duas etapas do log, a recusa `50600` da chamada sem o bit de
   registro e o `COMMIT` são o contrato com o motor.
5. Para recusar, preencha `p_status` e `p_error` com o código de negócio e lance uma exceção. O bloco com
   `EXCEPTION` desfaz o que já foi escrito, log incluído, e devolve a recusa. A recusa sobrevive porque
   variável e parâmetro de `PL/pgSQL` não voltam no desfazer; só os dados voltam. Monte o `p_error` com
   `jsonb_build_object`, como o template: a montagem é uma linha, e o motor não instala função para ela.
6. Cadastre a transação em `bks.transaction_catalog`, com o nome da `spt`, os contratos, o tempo limite
   e as três declarações descritas abaixo.

A chamada sem transição, com a action `0` ou só com o bit de registro, não faz nada e devolve
`p_status` 0. A validação sozinha também não grava: o bloco `Validate` sai antes do registro. A etapa 1 do
registro que devolve `p_rows = 0` encerra a `spt` sem gravar. No `Execute`, é a chamada repetida, e ela
devolve o desfecho, e não uma recusa. No `Confirm` e no `Cancel`, não há linha pendente a decidir: a
transação já foi decidida, inclusive por outra decisão simultânea, e a `spt` recusa com `60701`, `Business`,
"não há transação N pendente a decidir". A etapa 1 do `Cancel` na `bks.spx_log_transaction` acha a linha
pelo estado esperado. Com `Executed`, ou nada, acha a `P` sem marca, como a do `Confirm`. Com `Confirmed`,
acha a `C` sem marca: é o estorno automático da confirmada cujo pós-processamento crítico falhou. A linha desfeita fica com a marca e sem estorno ligado. O estorno pedido pelo consumidor segue pela
`bks.spx_reverse_transaction`, e o desfazer da marca aceita o estorno confirmado só quando a etapa 1 do
`Cancel` já o marcou.

O bloco com `EXCEPTION` envolve do registro da etapa 1 ao da etapa 2, e o `COMMIT` fica fora dele: o
PostgreSQL não aceita `COMMIT` dentro de bloco com `EXCEPTION`. Por isso a `spt` é chamada por `CALL`,
fora de transação aberta. Falha inesperada, que não preencheu `p_status`, volta como `Infrastructure`
`50500`, com o `SQLSTATE` e sem a mensagem do banco, que pode carregar dado da transação. O campo
`routine` diz onde a falha nasceu: a primeira rotina do `PG_EXCEPTION_CONTEXT`, com nome e linha, como
`bks.spx_idempotency line N`.

### As três declarações do catálogo

Cada linha do catálogo declara três colunas `boolean`, todas obrigatórias e sem valor padrão:

| Coluna | Verdadeira quando |
|---|---|
| `writes_log` | a transação grava o log de negócio |
| `uses_idempotency` | a transação exige chave de idempotência |
| `rule_in_spt` | a regra de negócio roda dentro da `spt` |

Idempotência sem log é recusada pela restrição `ck_transaction_catalog_idempotency_requires_log`. A
transação com log e sem idempotência grava a linha do log com a chave nula, e nada em `bks.idempotency`.
Duas linhas sem chave convivem no mesmo tenant e canal.

### O ponto de regra

O template tem um ponto de regra no bloco `Validate` e outro no `Execute`. Preencha os dois só quando a
regra de negócio da transação vive no banco. Quando ela vive no executor .NET, deixe os dois vazios.

A `spt` não lê o catálogo. O motor lê `rule_in_spt` da linha do catálogo e o passa em
`p_context`, como `{"bks": {"rule_in_spt": true}}`. O template lê o valor uma vez, na variável
`v_rule_in_spt`, e ausente vale falso. A recusa no ponto de regra segue a do bloco onde ele está: no
`Validate`, preencha `p_status` e `p_error` e saia com `RETURN`; no `Execute`, lance a exceção.

### O erro do cancelamento

No `Cancel`, a etapa 2 do registro grava na chave o `error` do `p_payload`, quando o motor o manda. Sem
ele, vale o `p_error` da `spt`, e sem os dois a chave recebe o `60999`, "A transação não foi executada".

### Os dois ramos do `Cancel` e a reconclusão da chave

O motor chama o `Cancel` em duas situações, e o `p_expected_status` diz qual:

| `p_expected_status` | Quando | O que a `spt` desfaz | A linha do log |
|---|---|---|---|
| `Executed`, ou nulo | a compensação, o cancelamento da pendente e o crítico que falha no modo pendente | o que o `Execute` gravou | `P`, que fica com a marca |
| `Confirmed` | o estorno automático, quando o pós-processamento crítico falha depois da confirmação | primeiro o que o `Confirm` efetivou, depois o que o `Execute` gravou | `C`, que fica com a marca e sem estorno ligado |

O template repassa o valor à etapa 1 da `bks.spx_log_transaction`, que acha a linha pelo ramo. A `spt` que
só implementa o `Executed` deixa a confirmada pela metade no estorno automático: implemente os dois ramos.

A chave da transação confirmada já está concluída com sucesso, e a `bks.spx_idempotency` recusa gravar em
chave concluída. O estorno automático é a exceção, e ela é explícita. A etapa 2 do `Cancel` sobre a
confirmada pede `p_fail_completed`, que passa a chave a concluída com erro. A chave guarda a lista que o motor
mandou no `error` do `p_payload`: o erro do pós-processamento e o `50205`. A chave concluída com erro
segue recusada. A `spt` não chama a rotina da chave: a reconclusão é da etapa 2 do registro, e o bloco vai
como o template o traz.

## A demonstração

`postgresql/samples/` mostra o template em uso, sobre uma nota em `bks_sample.note`. Não faz parte da
instalação: aplique depois dela, em base de teste, rodando os scripts da pasta em ordem de nome.

| `spt` | O que mostra | Campo de entrada |
|---|---|---|
| `bks_sample.spt_sample_note` | a transação que grava: `Validate` recusa texto vazio com `60100`, `Execute` grava a nota, `Confirm` a confirma, `Cancel` a apaga | `text`, no `p_payload` |
| `bks_sample.spt_sample_note_reversal` | o estorno: marca a nota original no `Execute` e desfaz a marca no `Cancel` | `reversal_of`, no `p_context` |
| `bks_sample.spt_sample_note_read` | a consulta: devolve a nota em `p_payload_out`, sem registro e sem gravar | `transaction_id` |

A `spt_sample_note` também mostra a falha que desfaz tudo. Sem o campo `text`, o `NOT NULL` da nota
falha dentro do bloco com `EXCEPTION`, e a chamada volta com `50500`, sem nota, sem log e sem mudança na
chave. A de estorno mostra a recusa de negócio: a recusa da `bks.spx_reverse_transaction` vira o
`p_status` da `spt`, e a exceção lançada em seguida desfaz o registro já feito.

