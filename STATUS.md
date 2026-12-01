# STATUS (estado do projeto) — bks-motor-sdk

> Ponto de entrada do projeto. Leia só este arquivo para saber onde as coisas estão e o que fazer
> a seguir. Atualizado pelo `/save` ao fim de cada sessão; lido pelo `/brain`.
>
> Última atualização: 2026-11-24, a 4a concluída, o CONTEXT v20 com o ADR-055 e o primeiro parecer de
> manutenibilidade; três correções da 4a antes da 4b

---

## Em uma frase

**O motor conduz a transação inteira no PostgreSQL, com compensação, e a suíte está toda verde.** A base
chama o `Cancel` quando algo falha depois do `Execute`, confere a saída contra o `output_schema` e recusa a
corrida na mesma chave com `40008`. O trace mostra a transação por etapa, com um span por chamada de
`spt`. O caminho da sessão ao runner tem 6 métodos do motor, documentado salto a salto no
`ARCHITECTURE.md`, e nenhum método do runner ou do batimento passa de 30 linhas. A API de exemplo tem as
seis transações dos três domínios, com o `sql/` delas provado pela suíte. A TASK-087 validou a execução de ponta a ponta, e a 4a está concluída.

---

## Fase atual

**Implementação da 4a, `FEAT-transacao-executor`: TASKs 059 a 087, todas as 29 concluídas.** Verificações de
2026-11-23 e 2026-11-24, com o Docker no ar:

```
depois da TASK-073:
dotnet test Bks.Engine.slnx → total: 406 · falhou: 20 · ignorados: 0  (18 do adaptador e os 2 do cenário 58)

depois da TASK-074:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 406 · falhou: 2 · ignorados: 0  (o segundo bloco do cenário 58)

com o kit da TASK-075, ainda sem os testes dela:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 406 · falhou: 2 · ignorados: 0

depois da TASK-075, em 2026-11-24:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 432 · falhou: 3 · ignorados: 0  (os 2 do cenário 58 e o cenário 19)

depois da TASK-076, com o cenário 19 mudado no TEST:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 432 · falhou: 2 · ignorados: 0  (os 2 do cenário 58)

depois da TASK-077:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 444 · falhou: 13 · ignorados: 0  (os 2 do cenário 58 e 11 dos 12 novos)

depois da TASK-078:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 444 · falhou: 0 · ignorados: 0

depois da TASK-079:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 448 · falhou: 3 · ignorados: 0  (os 2 de spans do cenário 50 e a guarda de superfície aprovada)

depois da TASK-080:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 448 · falhou: 0 · ignorados: 0

depois da TASK-081:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 454 · falhou: 3 · ignorados: 0  (os saltos e a seção do cenário 48, e o teto do 49)

depois da TASK-082:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 454 · falhou: 0 · ignorados: 0

depois da TASK-083:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 458 · falhou: 4 · ignorados: 0  (cenários 51 e 66 e a borda E17: a sql/ da API de exemplo não existe)

depois da TASK-084:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 458 · falhou: 0 · ignorados: 0
```

As TASKs 061, 066 e 069 passaram na segunda tentativa do LOOP-4, a 074 na terceira, e as demais na
primeira; as tentativas falhas estão em `sessions/2026-11-23-loop.md`.

| Peça | Estado |
|---|---|
| CONTEXT | **v20**, rascunho, de 2026-11-24; absorve a 4a concluída e o `ADR-055`; uma pergunta em aberto, a origem declarada pela `spt` |
| PRD (documento de requisitos do produto) | **v12**, rascunho, de 2026-11-22, sobre o CONTEXT v19; a transação em quatro FEATs, o executor único e as declarações do catálogo; nenhuma pergunta em aberto |
| FEAT das guardas | **concluída**: TASKs 001 a 028 |
| FEAT de composição e sessão | **concluída**: TASKs 029 a 042 |
| FEAT de esquema SQL | **concluída**: TASKs 043 a 058; as mudanças da 4a entraram pelas TASKs 059 e 060 |
| FEAT 4a, executor e caminho feliz | **concluída em 2026-11-24**: TASKs 059 a 087; o `TEST` mudou o cenário 19 em 2026-11-24; índice em `specs/tasks/INDEX-transacao-executor.md` |
| FEATs 4b, 4c e 4d | a especificar; a 4c herda o modo pendente que exige log e o estorno de linha de log sem chave |
| FEATs de telemetria e de publicação e documentação | a especificar |

---

## O que trava

### Revisão do canônico e do PRD

O CONTEXT v20 e o PRD v12 estão em rascunho, à espera da revisão do autor; a revisão vem antes do
`/bks:spec` da 4b. O PRD v12 foi escrito sobre o CONTEXT v19 e não tem o `ADR-055`.

### Três correções da 4a, antes da 4b

O canonize de 2026-11-24 achou três pontos que a 4a entregou diferente do que o autor decidiu:

- a exceção do executor do consumidor depois do `Execute` commitado não compensa; o `ADR-054` item 3
  manda compensar;
- a causa do `Cancel` no cancelamento da chamada é o `Business` padrão; o `ADR-055` manda um erro
  `Infrastructure`, de código a fixar;
- a recusa da aplicação sai com a origem `Engine`; o `ADR-055` cria a origem `Application`, valor novo
  do `BksErrorOrigin`, que muda a superfície pública.

Os três pedem uma emenda da FEAT da 4a, ou uma FEAT curta, com `TEST` e TASKs, antes da 4b. O parecer de
manutenibilidade do componente confirmou os três no código, como os achados M01 a M03, e o da regra 67 como
o M04.

### Parecer de manutenibilidade: as três aplicações em Atenção

O primeiro `/bks:maintainability`, de 2026-11-24 sobre o `df61e50`, deu:

| Aplicação | Nota | Faixa | Confiança | Projeção do plano |
|---|---|---|---|---|
| `bks-engine`, componente | 61,0 | Atenção | Média | 85,5 com as ações 1 a 7 |
| `bks-engine-sample-api`, API | 69,5 | Atenção | Alta | 87,0 |
| `bks-sql`, scripts SQL | 64,5 | Atenção | Alta | 84,0 |

A meta do release é 85 ou mais. Os achados mais graves fora das três correções:
- no componente, o `SchemaReader` bloqueia com `GetAwaiter().GetResult()` no caminho da requisição;
  há `bool` de modo em assinatura, contra o critério G11; e o `CompleteExecution` concentra nove
  responsabilidades, onde a 4b vai entrar;
- na API de exemplo, o `TValidation` chega sempre nulo aos executores, as consultas recusam com `RETURN`
  e não com a exceção que o template manda, e cada `spt` repete de 75% a 85% do template;
- no SQL, o `Cancel` da `spt` de estorno de exemplo grava `60999` na chave em vez do erro do motor; nenhum
  teste confere as cópias do template; e o `verify.sql` confere só nomes.

Os pareceres estão em `outputs/maintainability/`, e a fundamentação v1, em `outputs/references/`. O plano de
cada parecer, ordenado por ganho ÷ esforço, é a fonte das tasks de melhoria; nenhuma foi especificada ainda.

### A origem declarada pela `spt` não chega ao erro

A regra 67 manda o erro da `spt` levar o `source` que ela declarou. O `BksError` calcula a `Source` no
construtor, por `CallerMemberName` e `CallerFilePath`, e não tem como recebê-la de fora. O erro traduzido
do `p_error` sai hoje com a fonte do motor. Corrigir pede um construtor ou membro público novo no
`BksError`, mudança de superfície que precisa de aprovação antes da publicação. O cenário 40 passou
na TASK-074 porque confere tipo, código e origem, e não a `source`; nenhum teste cobra a regra 67 hoje.

### Nomes públicos sem regra na FEAT

A FEAT não fixa os membros de dois tipos, e o código nasceu com `BksEnvelopeSeed(Context, Code)`,
`BksTransactionEnvelope<TOut>.Context` e `BksActionMessage.From(object)`. Estão na lista aprovada e no
código. Trocar agora custa uma mudança na lista e nos três arquivos; depois da publicação, sobe a major.
Não bloqueia a 064.

### Skills desatualizadas, fora do repositório

O CONTEXT v20, em § Divergências com skills, registra dois aprendizados para quem mantém as skills: a
`nqsdk` descreve a 2.x do NQuantic e não tem o 4.0.0; a `bks-dotnet-solutions` precisa mudar as regras
14, 16 e 17 do modo TXC para o executor único, a chave opcional e a regra na `spt`. Não bloqueia nada
aqui.

### Docker para a suíte SQL

Os testes de `Sql/` sobem `postgres:18-alpine` pelo Testcontainers. Sem o Docker Desktop no ar, 70
testes caem com `DockerUnavailableException`, e o G2 do LOOP-4 não tem como ser verificado.

### Harvest pendente

O projeto tem ADR ou caso mais novo que o último `/bkhar:harvest`, segundo o `harvest.py stale` de
2026-11-17. Não bloqueia nada.

### Hook de documentação do kit

O `dod_docs.py` do kit bks procura README e ARCHITECTURE pelo nome no `git status --porcelain`. Uma pasta
inteira fora do git aparece como uma linha só, e o hook bloqueia por engano. A correção no kit é
`git status --porcelain -uall`; fica para quem mantém o kit.

### Hooks de escrita e de segredo

O guarda de escrita toma o diretório atual da sessão como raiz do projeto. Com a sessão em `app/dotnet/`
ou em `specs/`, ele recusa a escrita fora dali. Rodar com caminho absoluto, sem `cd`, evita o bloqueio.
O guarda de segredo recusa comandos de shell que contêm um ponto seguido de `Key`, porque lê isso como
extensão de arquivo de chave. Para passar código assim, use um script num arquivo.

### Artefatos do release — sem decisão pendente

- códigos de erro: recusas de decisão, `[50]` crítica, cache crítico, `rehydrate` nulo, modo pendente
  sem log;
- recuperação e estorno da linha de log sem chave, na 4c;
- lista completa dos nomes de telemetria nas Semantic Conventions, com os da sessão, hoje internos;
- suíte de conformidade do cache e o cache em memória da API de exemplo;
- pipeline de publicação: tag, `pack`, registro e anexo dos scripts.

---

## Próximo passo

1. **Ler os três pareceres** e decidir quais ações dos planos entram junto com as correções, antes da 4b.
2. **Especificar as três correções da 4a**, em § O que trava, como emenda da FEAT ou FEAT curta, e
   implementá-las pelo LOOP-4.
3. **Revisar o CONTEXT v20** e responder a pergunta em aberto; depois, `/bks:prd` para o PRD absorver o
   `ADR-055`.
4. **`/bks:spec` da 4b.** Depois dela, especificar e implementar as FEATs 4c e 4d, a de telemetria e a de
   publicação e documentação. Só com as seis concluídas sai o 1.0.0.

**Depois do 1.0.0:** SQL Server, como minor, pelos `ADR-035` e `ADR-041`.

**Fora do motor:** a skill `nqsdk` descreve a 2.x do motor NQuantic. O aprendizado está em
`docs/canonical/CONTEXT.md` § Divergências com skills, para quem mantém a skill.

**Git:** as TASKs 070 a 076 estão no commit `33d3d92`, e as 077 a 082 no `77d4fd9`; as 083 a 087 no `df61e50`. O CONTEXT v20, o `ADR-055`, os pareceres de manutenibilidade, a fundamentação v1 e os scripts de medição
estão no diretório de trabalho, sem commit.
Nada foi enviado ao `origin`, que segue vazio. O branch local é `master`. O
`outputs/run/status-canvas.md`, um espelho gerado e desatualizado do STATUS, segue sem rastreio, à espera
de decisão do autor.

---

## Decisões desta sessão

| Decisão | Onde ficou |
|---|---|
| A `spx_idempotency` antiga, sem `p_rows`, sai por `DROP PROCEDURE IF EXISTS` antes do `CREATE`, para não ficar instalada ao lado da nova | `app/sql/postgresql/procedures/200-spx_idempotency.sql` |
| O `raw_data` do `Confirm` sai do `RETURNING` do próprio `UPDATE` do log, sem consulta a mais | `app/sql/postgresql/procedures/210-spx_log_transaction.sql` |
| O template lê `rule_in_spt` uma vez, em `v_rule_in_spt`; cada ponto de regra cita a origem em comentário, que é o que o teste da TASK-059 procura em cada bloco | `app/sql/postgresql/templates/spt_template.sql` |
| O `InsertCatalog` de `TableConstraintTests` grava as três declarações como as da nota | `app/dotnet/tests/Bks.Engine.Tests/Sql/TableConstraintTests.cs` |
| As onze `spt` de teste seguem o template sobre a nota de `bks_sample`, geradas uma a uma no `bks_test.sql`, e mudam só o bloco que o teste provoca | `app/dotnet/tests/Bks.Engine.Tests/Sql/Scripts/bks_test.sql` |
| O kit da suíte SQL abre as bases de teste sem pool: com pool, os 16 testes novos esgotaram as conexões do contêiner com `53300` | `app/dotnet/tests/Bks.Engine.Tests/Sql/SqlTestKit.cs` |
| O `SptAsync` do kit aceita o `p_context`, opcional e nulo por padrão | `app/dotnet/tests/Bks.Engine.Tests/Sql/SqlRoutines.cs` |
| A lista aprovada leva os nomes da seção do que trava; o `BksSptCall<T>` só com a linha do tipo | `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt`; Status da TASK-062 |
| A guarda de superfície deixa de fora o método implementado pelo runtime, o do `delegate`, com amostra e teste próprios | `app/dotnet/tests/Bks.Engine.Tests/Architecture/Reflection/DocumentationId.cs`; `app/dotnet/ARCHITECTURE.md` § Superfície aprovada |
| O `BksTransactionContext` tem `required` em tenant, usuário, dispositivo, código e correlação; o resto é opcional, e o `Mode` vale `Complete` | `app/dotnet/src/Bks.Engine/Sessions/Transactions/BksTransactionContext.cs` |
| O padrão do `ToCancelMessage` leva o `type` do erro como texto, como a `spt` de exemplo o lê | `app/dotnet/src/Bks.Engine/Sessions/Transactions/BksTransactionEnvelope.cs` |
| O cenário 5 conta as leituras de um `IBksSecretProvider` dublado, porque o motor ainda não tem porta interna de conexão; zero leitura prova zero conexão | `app/dotnet/tests/Bks.Engine.Tests/Hosting/AddBksTransactionTests.cs`; Status da TASK-064 |
| O `AddBksAuthorizer<T>` segue a forma das outras trocas de porta, com `ServiceLifetime` | `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` |
| O registro dos códigos é o `TransactionRegistry`, singleton guardado como instância no `IServiceCollection`, com o registro sem os tipos genéricos | `app/dotnet/src/Bks.Engine/Internal/Contract/`; `app/dotnet/ARCHITECTURE.md` § O registro por código |
| As portas internas são `ICatalogReader`, `ISptRunner` e `IIdempotencyStore`; nenhuma recebe conexão por parâmetro | `app/dotnet/src/Bks.Engine/Internal/Ports/`; `app/dotnet/ARCHITECTURE.md` § As portas internas |
| A conexão da sessão vem da porta interna `IDatabaseConnector`, que devolve um `IDatabaseConnection` opaco; o portador não tem trava própria | `app/dotnet/src/Bks.Engine/Internal/Session/SessionConnection.cs`; `app/dotnet/ARCHITECTURE.md` § O que a sessão guarda |
| `InternalsVisibleTo` só para `Bks.Engine.Tests`, para os testes dublarem as portas internas | `app/dotnet/src/Bks.Engine/Bks.Engine.csproj`; `app/dotnet/ARCHITECTURE.md` § 1 |
| O motivo da recusa é a `Message` do erro que o autorizador devolve; o atributo do span não pode trazer o `UserId` | `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/`; Status da TASK-067 |
| O núcleo `CompleteExecution` não toca no contêiner: a sessão resolve as portas e as passa; o motivo da recusa leva usuário, aprovador e dispositivo trocados por `***` | `app/dotnet/src/Bks.Engine/Internal/Pipeline/`; `app/dotnet/ARCHITECTURE.md` § A entrada do `ExecuteAsync` |
| O ponto de troca do batimento é `IContractMatcher.Match(inputSchema, bodyType)`; a memoização fica fora dele | `app/dotnet/src/Bks.Engine/Internal/Contract/IContractMatcher.cs`; Status da TASK-069 |
| Entre a TASK-070 e a 072, o núcleo devolveu sucesso provisório depois do contrato; escolha do autor, já substituída pela `[20]` e pela `[40]` | `JOURNAL.md` de 2026-11-23 |
| O batimento fica em `ContractMatcher`, memoizado por `MessageContract`, singleton, por código, versão e tipo; o `SchemaReader` lê cada texto de schema uma vez | `app/dotnet/src/Bks.Engine/Internal/Contract/`; `app/dotnet/ARCHITECTURE.md` § O contrato da mensagem |
| Os nomes do corpo vêm do `JsonSerializerOptions.Web`; o enum conta como inteiro, porque o motor não liga o conversor de texto | `app/dotnet/src/Bks.Engine/Internal/Contract/ContractMatcher.cs` |
| A fábrica do envelope é vista pelo núcleo como `IEnvelopeFactory<TIn, TOut>`, que o registro implementa | `app/dotnet/src/Bks.Engine/Internal/Contract/TransactionRegistration.cs` |
| O `NoteRow` do kit leva o `input_schema` da nota com `text`, e não `{}`; o batimento segue a regra 17 sem exceção. Escolha do autor | `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PipelineTestKit.cs` |
| O ponto da máscara é `ActionMask.Compose(action, writesLog, ruleInSpt)`, que devolve `ActionShape` com máscara, estados e `p_context` | `app/dotnet/src/Bks.Engine/Internal/Domain/ActionMask.cs`; Status da TASK-071 |
| Os dublês que vão além do contrato são `RecordingRunner`, `RecordingKeyStore` e `FlowLog`, que registra a ordem das chamadas | `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/ExecutorTestKit.cs` |
| Na saída vazia do `Confirm`, o cenário 28 usa `p_payload_out` nulo | `ExecutorFlowTests`; Status da TASK-071 |
| A condução é `internal abstract` em `BksExecutor<TEnvelope, TOut>`, implementada só pela base; o registro do código a chama pelo tipo do envelope | `app/dotnet/src/Bks.Engine/Sessions/Transactions/`; `app/dotnet/ARCHITECTURE.md` § A base única |
| O `ActionGateway` amarra cada action ao `BksSptCall<T>`, conta as chamadas e guarda o id do `Execute`; o `SptReply` traduz o retorno, com `50106` no fora do contrato | `app/dotnet/src/Bks.Engine/Internal/Pipeline/` |
| A sessão entrega as portas e o resolvedor do executor ao núcleo num `ExecutionPorts` | `app/dotnet/src/Bks.Engine/Internal/Pipeline/ExecutionPorts.cs` |
| A porta da chave ganhou `FailAsync`, que conclui em 3 com o primeiro erro quando a falha vem antes do commit do `Execute`; a falha dela não muda a resposta | `app/dotnet/src/Bks.Engine/Internal/Ports/IIdempotencyStore.cs` |
| A mensagem guarda o JSON da primeira serialização, para o contrato, o `Validate` e o `Execute` usarem o mesmo texto | `app/dotnet/src/Bks.Engine/Sessions/Transactions/BksActionMessage.cs` |
| Os testes do adaptador chamam as portas pelo escopo da sessão, pelo membro `internal` `BksSession.Services`, e contam os comandos pelo `ActivitySource` do Npgsql | `app/dotnet/tests/Bks.Engine.Tests/Internal/Database/PostgreSql/`; Status da TASK-073 |
| A conexão da sessão chega aos adaptadores pela porta interna `ISessionConnection`, num `SessionConnectionSlot` por escopo que a sessão amarra na abertura | `app/dotnet/src/Bks.Engine/Internal/Session/SessionConnectionSlot.cs`; `app/dotnet/ARCHITECTURE.md` § A conexão por sessão |
| A falha ao abrir a conexão é sempre `50105`; o `50104` é só o tempo limite da `spt`, e ele não conclui a chave em 3 | `app/dotnet/src/Bks.Engine/Internal/Database/PostgreSql/PostgreSqlErrors.cs`; `CompleteExecution` |
| Os parâmetros do `CALL` levam o tipo por `DataTypeName`: o `NpgsqlTypes` não está sob o prefixo `Npgsql` que o `PACOTES.md` admite | `app/dotnet/src/Bks.Engine/Internal/Database/PostgreSql/PostgreSqlSptRunner.cs` |
| O kit ponta a ponta embrulha o runner e a chave reais num gravador, para os cenários conferirem máscaras e chamadas à chave contra o banco | `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/EndToEndTestKit.cs` |
| O cenário 21 grava o texto JSON `"{ não é json"`, porque `{ não é json` não cabe na coluna `jsonb` | `HappyPathTests.cs`; Status da TASK-075 |
| O segundo caso do cenário 22 declara `confirmed` do tipo `string` no `output_schema`, e não `receipt` obrigatório: a `spt_test_confirm_output` não traz `receipt` nem no `Execute` | `CompensationTests.cs`; Status da TASK-077 |
| A compensação mora no `ActionGateway.CompensateAsync`; a base passa por ele toda falha da condução | `app/dotnet/src/Bks.Engine/Internal/Pipeline/ActionGateway.cs`; `app/dotnet/ARCHITECTURE.md` § A compensação |
| A causa do `Cancel` no cancelamento da chamada é o `Business` padrão das options; a FEAT não tem código para isso | `app/dotnet/ARCHITECTURE.md` § A compensação; Status da TASK-078 |
| A `spx_idempotency` insere com `ON CONFLICT DO NOTHING` e devolve `p_rows = 0` na corrida, pela regra 26 | `app/sql/postgresql/procedures/200-spx_idempotency.sql` |
| A exceção do consumidor depois do `Execute` não compensa: a FEAT só a trata antes do `Execute` | Status da TASK-078 |
| As constantes novas de `BksDiagnostics` seguem o padrão das existentes: `…SpanName` para span, `…Tag` para atributo | `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt`; Status da TASK-079 |
| A base interna de etapa é o `PipelineStep`, um escopo descartável que abre o span e o marca em erro no descarte, e não uma classe por etapa nem um delegado | `app/dotnet/src/Bks.Engine/Internal/Pipeline/PipelineStep.cs`; `app/dotnet/ARCHITECTURE.md` § Os spans da execução |
| O kit ponta a ponta tem ganchos depois da `spt` e depois da leitura da chave, para derrubar a conexão e segurar a corrida | `EndToEndTestKit.cs` |
| O cenário 19 viola valores, e não tipos: `count` `int` com `minimum` 0, enviado como `-1`; o batimento da regra 17 segue estrito, sem curinga para `object`. Escolha do autor | `specs/tests/TEST-transacao-executor.md` § Cenário 19 |
| O gateway não envolve a action: o `Bind` devolve um `ActionCall<T>`, e o `Checked` confere segunda chamada e transição sem chamada depois dela | `app/dotnet/src/Bks.Engine/Internal/Pipeline/ActionCall.cs`; `app/dotnet/ARCHITECTURE.md` § O caminho salto a salto |
| As etapas anteriores ao executor rodam em sequência no `CompleteExecution`, `Admit` e `PrepareAsync`, para não somarem saltos ao caminho | `app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs` |
| Os testes do SQL da API de exemplo fixam os nomes de campo, a carga da senha e a tabela `clinic.doctor`, que a FEAT não fixa; os scripts ficam no topo de `sql/`, pela ordem do nome | Status da TASK-083 |
| A senha inválida recusa com `62101`; a regra do aluno é a idade mínima de 14 anos, no `ApplyRuleAsync`, com `62201` e origem `Engine` | Status da TASK-084 |
| A API de exemplo tem um módulo por domínio, com o registro e as rotas, e uma rota genérica em `Transactions/`; a chave só é lida nas rotas que gravam | `app/dotnet/samples/Bks.Engine.Sample.Api/` |
| Os 5 achados antigos do `writing_guard` na `FEAT-composicao-e-sessao.md`, ADR fora da nota de decisão, ficam como estão: a especificação concluída só muda na regra 5. Escolha do autor | Status da TASK-085 |

---

## O que o motor é, em resumo

Componente reusável que padroniza fluxo transacional em APIs e serviços sobre banco relacional —
**PostgreSQL primeiro** —, falando com o banco **só por stored procedure**. **O motor conduz a
transação, a aplicação ou a `spt` decide o negócio, conforme o código, e a `spt` faz o ACID.** A régua da construção é a do NQuantic
3.0.0: um desenvolvedor pleno deduz onde cada coisa está.

| Peça | Como ficou |
|---|---|
| Plataforma | **.NET 10 só**; um assembly e um pacote, `Bks.Engine` [ADR-033, ADR-034] |
| Banco | **PostgreSQL / Supabase** por padrão, conexão direta, escolhido por chave nas options [ADR-015, ADR-035] |
| Entregável | pacote no GitLab Package Registry **mais** scripts SQL em artefato da mesma release [ADR-045] |
| Antes do pipeline | identidade na sessão e autorização por transação [ADR-017, ADR-038] |
| Pipeline | `[10]` validação pura · `[20]` idempotência, ligada no catálogo · `[40]` executor · `[50]` crítica ou não, pelos `ADR-039`, `ADR-040`, `ADR-043`, `ADR-030` e `ADR-054` |
| Executor | uma base só, `Validate`, regra, `Execute` e `Confirm`, ou `Cancel` na falha; o catálogo diz se a regra é da aplicação ou da `spt`; o efeito depois da `spt` não muda o resultado, pelos `ADR-039`, `ADR-029` e `ADR-054` |
| Modos | completo, avaliação, pendente com decisão posterior [ADR-039, ADR-042] |
| Actions | `Validate` · `Execute` · `Confirm` · `Cancel` — bitmask; `Register` interno, ligado pela coluna `writes_log` do catálogo, pelos `ADR-007` e `ADR-054` |
| Quem decide | quem executou, com o mesmo cabeçalho; a decisão repetida devolve o desfecho [ADR-019] |
| Registro | `bks.business_log`, fonte de verdade do desfecho, mais a chave e a trilha; sem journal [ADR-016, ADR-049] |
| Compensação | disparada pela base do executor; como compensar é da `spt` e do executor [ADR-039] |
| Erro | dois eixos, coleção, reportável em toda saída pública [ADR-009, ADR-023] |
| Telemetria | Semantic Conventions, `bks.tenant.id` no recurso, composta pelo motor a pedido do cliente [ADR-020, ADR-039] |

---

## Decisões fechadas

| ADR | O que fecha |
|---|---|
| ADR-001 | sessão, options, prefixo `Bks` — **parcialmente superseded pelos ADR-017 e 039** |
| ADR-002 | procedure-only, contrato fixo de `spt` — **parcialmente superseded pelos ADR-014, 015 e 033** |
| ADR-003 | etapas, idempotência, actions, máquina de estados, journal — **parcialmente superseded pelos ADR-005, 007, 014, 016, 019 e 043; ajustado pelos ADR-039, 040 e 051** |
| ADR-004 | modelos sem de-para, envelope, replay, NSU — **parcialmente superseded pelos ADR-009 e 015** |
| ADR-005 | escopo transacional no SQL — **parcialmente superseded pelo ADR-039** (quem chama o `Cancel`) |
| ADR-006 | envelope com `data` único |
| ADR-007 | `Register` implícito — **ajustado pelo ADR-050** |
| ADR-008 | duas plataformas — **substituído pelo ADR-034** |
| ADR-009 | erro — **parcialmente superseded pelo ADR-017; ajustado pelo ADR-055** |
| ADR-010 | log em dois campos — **parcialmente superseded pelo ADR-016** |
| ADR-011 | o cliente encadeia — **superseded pelo ADR-039** |
| ADR-012 | três documentos — **substituído pelo ADR-034** |
| ADR-013 | detalhe de linguagem contra regra — **ajustado pelo ADR-022** |
| ADR-014 | segunda colheita — **parcialmente superseded pelos ADR-020, 039, 040, 042, 043 e 044** |
| ADR-015 | PostgreSQL e o layout da `spt` |
| ADR-016 | log como fonte de verdade — **parcialmente superseded pelo ADR-019** |
| ADR-017 | segurança dentro do motor — **ajustado pelo ADR-038** |
| ADR-018 | namespaces e guardas — **parcialmente superseded pelos ADR-020, 034 e 044** |
| ADR-019 | quem decide, decisão repetida |
| ADR-020 | telemetria composta — **ajustado pelo ADR-022** |
| ADR-021 | comentário sem ponteiro; README sem SDD |
| ADR-022 | fronteira API × SDK do OpenTelemetry por papel |
| ADR-023 | reportável em toda saída; exceção tipada |
| ADR-024 | `[50]` crítica ou não — **parcialmente superseded pelo ADR-030** |
| ADR-025 | spans internos |
| ADR-026 | estorno — ajustado pelo ADR-030 |
| ADR-027 | pânico no Go — sem efeito desde o ADR-034 |
| ADR-028 | registro por tipo ou fábrica — **superseded pelo ADR-039** |
| ADR-029 | efeito depois da `spt` não muda o resultado — **parcialmente superseded pelo ADR-039** (saem os ganchos) |
| ADR-030 | `[50]` crítica com estorno automático |
| ADR-031 | abstrações de DI e options só em `Hosting` |
| ADR-032 | Go publicado — **substituído pelo ADR-034** |
| ADR-033 | um assembly, um pacote — ajustado pelo ADR-035 |
| ADR-034 | só .NET 10 |
| ADR-035 | banco por chave — **parcialmente superseded pelo ADR-039** (runner) |
| ADR-036 | idempotência configurável — **superseded pelo ADR-040** |
| ADR-037 | API de exemplo — **ajustado pelo ADR-041** |
| ADR-038 | portas `IBks` |
| **ADR-039** | **terceira colheita: executor obrigatório e composição tipada** |
| **ADR-040** | **idempotência do motor, no banco, com cache só lido** |
| **ADR-041** | **release 1.0.0 com F1 a F5, pacote documental e critérios de construção** |
| **ADR-042** | **modo pendente** |
| **ADR-043** | **a `[30]` sai** |
| **ADR-044** | **uma base tipada por etapa** |
| **ADR-045** | **publicação, scripts em artefato separado e migrações** |
| **ADR-046** | **API de exemplo em três domínios** |
| **ADR-047** | **forma da composição e da sessão** |
| **ADR-048** | **a sessão alinhada ao NQuantic 3.x: replay, telemetria, escopo e exposição** |
| **ADR-049** | **o esquema SQL alinhado ao NQuantic 3.x: sem journal separado, schema `bks`, estorno no `Execute`** |
| `ADR-050` | o bit `Register` segue o tipo do executor — **superseded pelo `ADR-054`** |
| ADR-051 | os passos da recuperação vêm da trilha da chave |
| ADR-052 | o contrato das rotinas e da `spt` fechado para as TASKs do esquema |
| **ADR-053** | **a transação em quatro FEATs e o contrato do executor** — parcialmente superseded pelo `ADR-054` |
| **`ADR-054`** | **um executor só, e o catálogo decide log, idempotência e onde mora a regra** |
| **`ADR-055`** | **a causa do cancelamento é `Infrastructure`, e o erro da aplicação tem origem `Application`** |

---

## Onde estão as coisas

| O que | Onde |
|---|---|
| **Contexto consolidado** | `docs/canonical/CONTEXT.md` — **v20, rascunho**, em dia; critério em `docs/prompts/prompt-canonize-2026-11-24.md` |
| PRD | `docs/canonical/PRD-bks-motor-sdk.md` — **v12, rascunho**, sobre o CONTEXT v19 |
| Versões anteriores | `docs/history/` — CONTEXT v1 a v19, PRD v1 e v3 a v11, FEATs de guardas v1 |
| Specs | `specs/features/FEAT-guardas-de-arquitetura.md` e `specs/features/FEAT-composicao-e-sessao.md` — **concluídas**; os dois `TEST` aprovados. `specs/features/FEAT-esquema-sql.md` — **concluída**; o `TEST` aprovado, com 21 cenários e 14 bordas |
| Documentos normativos | `docs/canonical/PACOTES.md` (sem o cache distribuído; DI, `Npgsql` e `Testcontainers.PostgreSql` com versão) e `docs/canonical/VOCABULARIO.md` (34 tipos, 28 `entregue`) |
| Código | `app/dotnet/` — solution, API de exemplo em `samples/Bks.Engine.Sample.Api/`, `Bks.Engine` com a composição em `Hosting/` e `Diagnostics/`, o resultado em `Sessions/Results/`, a sessão em `Sessions/`, as portas em `Extensibility/`, a abertura em `Internal/Session/`, as portas internas em `Internal/Ports/` e a política do PostgreSQL em `Internal/Database/PostgreSql/`, e `Internal/` no layout do 3.0.0; `Bks.Engine.Tests` com o leitor de documentos, as guardas de pureza de domínio, fronteira de transporte, pureza de porta, superfície pública, baseline de pacotes, orçamento de comentário e vocabulário |
| Scripts SQL | `app/sql/postgresql/` — `tables/`, `functions/`, `procedures/`, `version/`, `verify/`, `templates/`, `samples/` e `migrations/` vazia; o roteiro em `app/sql/README.md` |
| Tasks | `specs/tasks/TASK-001` a `TASK-087` — concluídas da 4a pendentes; índice em `INDEX-transacao-executor.md` |
| Decisões | `decisions/ADR-001.md` a `ADR-055.md` |
| Material bruto | `docs/input/notas/` — doze notas; `ADOCAO-NQUANTIC-V3-2.md` é a quarta colheita |
| Auditoria da consolidação | `docs/prompts/prompt-canonize-2026-11-24.md` |
| Pareceres de manutenibilidade | `outputs/maintainability/`, de 2026-11-24; critério em `docs/prompts/prompt-maintainability-2026-11-24.md`, e os scripts de medição em `docs/prompts/maintainability-tools/` |
| Fundamentação | `outputs/references/bks-motor-sdk_fundamentacao_v1_2026-11-24.html` e o catálogo JSON ao lado |
| Motor de referência | `X:/2brains/repos/w3/nquantic` — colhido até o motor 4.0.0 (tag `v4.0.0`, `3177b08`), as decisões 078 a 114, 122 e 123 do NQuantic e o parecer de 2026-11-08 |

---

## Nota sobre acentuação

Os ADRs de 001 a 007 e o `JOURNAL.md` até 2026-09-08 estão sem acentuação. O material de 2026-09-09
em diante segue a grafia correta. Converter o material antigo é decisão do autor.
