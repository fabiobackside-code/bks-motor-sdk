# Backlog de correção — bks-engine-sample-api — 2026-12-14

Parecer: `outputs/maintainability/bks-engine-sample-api_api_2026-12-14.html` (74,5, Bom). Versão
avaliada: `8e8931a`, árvore da aplicação `50c4a5e`. Um bloco por achado aberto que pede correção no
exemplo. O achado M11 do parecer (achado de manutenibilidade número 11: executores e envelopes que só
repassam) fica fora, porque a correção é do motor.

Prioridade pela régua do kit: P0 (prioridade 0, crítico), P1 (prioridade 1, alto), P2 (prioridade 2,
médio) e P3 (prioridade 3, cosmético). Contagem: P0 0 · P1 0 · P2 4 · P3 10.

```fix-1
resumo: Validação das três transações que gravam no pagamento tipada com a saída, e nula na execução
severidade: P2
eixo: A1
arquivos: app/dotnet/samples/Bks.Engine.Sample.Api/Wallet/PaymentExecutor.cs, app/dotnet/samples/Bks.Engine.Sample.Api/Wallet/ReceiptPaymentExecutor.cs, app/dotnet/samples/Bks.Engine.Sample.Api/Wallet/PaymentReversalExecutor.cs, app/dotnet/samples/Bks.Engine.Sample.Api/README.md, app/dotnet/tests/Bks.Engine.Tests/Sql/SampleApiShapeTests.cs
local: app/dotnet/samples/Bks.Engine.Sample.Api/Wallet/PaymentExecutor.cs:9
descricao: |
  M22, resto do M01 (K-14). PaymentExecutor, ReceiptPaymentExecutor e PaymentReversalExecutor usam
  PaymentReserved e PaymentRefunded como TValidation. O Validate de 130-spt_payment.sql e de
  140-spt_payment_reversal.sql não preenche p_payload_out, e o motor entrega default! (SptReply.cs:33-36).
  Quem copiar o pagamento recebe um parâmetro não anulável que chega nulo.
correcao: |
  Criar PaymentCheck e ReversalCheck como sealed record vazios, no molde de StudentValidation, e usá-los
  como TValidation nos três executores; dizer no README que toda transação que grava tem o tipo próprio.
verificacao: |
  WritingTransactions_HaveTheirOwnValidationType cobre os cinco executores que gravam, por varredura
  dos tipos que derivam de BksTransactionalExecutor com writes_log verdadeiro, e passa.
```

```fix-2
resumo: Duas spt do pagamento fora da conferência do template
severidade: P2
eixo: A6
arquivos: app/dotnet/tests/Bks.Engine.Tests/Sql/SptTemplateTests.cs, app/dotnet/samples/Bks.Engine.Sample.Api/sql/130-spt_payment.sql, app/dotnet/samples/Bks.Engine.Sample.Api/sql/140-spt_payment_reversal.sql
local: app/dotnet/tests/Bks.Engine.Tests/Sql/SptTemplateTests.cs:174
descricao: |
  M23, resto do M05. A lista SampleApiSpts tem seis das oito spt; 140-spt_payment_reversal.sql não passa
  por nenhuma conferência do template. O ramo Confirmed do Cancel foi colado sem recuo nas duas
  (130-spt_payment.sql:124-129, 140-spt_payment_reversal.sql:124-125).
correcao: |
  Trocar a lista pela varredura de sql/*-spt_*.sql da pasta do exemplo, para a spt nova entrar sozinha;
  corrigir o recuo do ramo Confirmed nas duas spt.
verificacao: |
  SampleApiSpt_FollowsTheTemplate roda sobre as oito spt; uma spt nova copiada do template sem a linha de
  guarda do handler falha o teste sem mexer no arquivo de teste.
```

```fix-3
resumo: Endpoint resolve o cache de idempotência pelo IServiceProvider
severidade: P2
eixo: A4
arquivos: app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/InMemoryIdempotencyCache.cs, app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/TransactionEndpoints.cs
local: app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/InMemoryIdempotencyCache.cs:39
descricao: |
  M24 (K-05). WarmFrom recebe HttpContext.RequestServices, resolve IBksIdempotencyCache e testa o tipo
  concreto. A dependência do endpoint fica escondida, e trocar a implementação do cache desliga o
  aquecimento em silêncio.
correcao: |
  Registrar InMemoryIdempotencyCache como singleton, apontar IBksIdempotencyCache para ele e receber o
  cache opcional como parâmetro do handler de MapTransaction; WarmFrom sai.
verificacao: |
  Busca por IServiceProvider e GetService em app/dotnet/samples/ volta vazia;
  SampleApiCacheTests.Enabled_TheSecondStudentWithTheSameKey_IsAnsweredByTheCache segue verde.
```

```fix-4
resumo: Testes do exemplo provam cópias dos tipos, não os tipos reais
severidade: P2
eixo: A7
arquivos: app/dotnet/tests/Bks.Engine.Tests/Sql/SampleApiSqlTests.cs, app/dotnet/tests/Bks.Engine.Tests/Sql/SampleDoctorRaceTests.cs
local: app/dotnet/tests/Bks.Engine.Tests/Sql/SampleApiSqlTests.cs:126
descricao: |
  M28 (K-71). SampleApiSqlTests declara cópias de PasswordInput, PasswordEnvelope e PasswordExecutor, e a
  prova da senha fora do span usa a cópia. SampleDoctorRaceTests copia os tipos do médico com a
  validação tipada pela saída, a forma que o M01 corrigiu. app/dotnet/ARCHITECTURE.md:49-50 afirma que os
  testes usam os tipos reais.
correcao: |
  Usar os tipos de Bks.Engine.Sample.Api.Wallet e Bks.Engine.Sample.Api.Clinic nos dois testes e apagar
  as cópias; se a corrida precisar de executor próprio, uma linha de guarda dizendo por quê.
verificacao: |
  Nenhuma declaração de PasswordInput, PasswordEnvelope, PasswordExecutor, DoctorEnvelope nem
  DoctorExecutor em app/dotnet/tests/; PasswordValidation_KeepsThePasswordOutOfEverySpan e
  TwoSessions_HeldAfterValidate_OneCreates_TheOtherIsRefusedByTheExecute verdes com os tipos reais.
```

```fix-5
resumo: Cache de idempotência em memória sem expiração
severidade: P3
eixo: A4
arquivos: app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/InMemoryIdempotencyCache.cs, app/dotnet/samples/Bks.Engine.Sample.Api/appsettings.json, app/dotnet/samples/Bks.Engine.Sample.Api/README.md
local: app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/InMemoryIdempotencyCache.cs:34
descricao: |
  M25 (K-52). A entrada não expira e o dicionário não tem limite. Depois da limpeza da chave no banco,
  que é do consumidor, o cache segue respondendo a chave esquecida.
correcao: |
  Prazo da entrada em Sample:IdempotencyCache, menor que a retenção da chave, lido pelo TimeProvider
  registrado; a regra no README.
verificacao: |
  Teste com FakeTimeProvider: a entrada aquecida some depois do prazo, e o reenvio passa a ser respondido
  pelo banco.
```

```fix-6
resumo: Regra do valor positivo repetida em duas validações
severidade: P3
eixo: A11
arquivos: app/dotnet/samples/Bks.Engine.Sample.Api/Wallet/PaymentValidation.cs, app/dotnet/samples/Bks.Engine.Sample.Api/Wallet/ReceiptPaymentValidation.cs
local: app/dotnet/samples/Bks.Engine.Sample.Api/Wallet/ReceiptPaymentValidation.cs:13
descricao: |
  M26 (K-09, K-16). PaymentValidation e ReceiptPaymentValidation têm a mesma condição e a mesma mensagem;
  a regra está ainda na spt (62103) e no CHECK da tabela. Mudar o limite exige quatro lugares.
correcao: |
  Uma função estática da regra, usada pelas duas validações; a barreira da spt e o CHECK ficam, com o
  porquê no fix-9.
verificacao: |
  A condição Amount > 0 aparece uma vez no C# do exemplo; SampleApiPostProcessingTests segue verde.
```

```fix-7
resumo: ExecuteAsync repete o RunAsync do endpoint
severidade: P3
eixo: A11
arquivos: app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/TransactionEndpoints.cs
local: app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/TransactionEndpoints.cs:28
descricao: |
  M27 (K-09). ExecuteAsync abre a sessão, traduz a recusa e devolve o resultado como o RunAsync; a
  diferença é a linha do aquecimento do cache.
correcao: |
  MapTransaction chama RunAsync com uma função que executa e aquece; ExecuteAsync e TransactionCall saem
  se ficarem sem uso.
verificacao: |
  TransactionEndpoints tem um só método que abre sessão; o .http roda igual e SampleApiCacheTests segue
  verde.
```

```fix-8
resumo: Corpo ilegível sai 400 fora do formato da recusa e fora da telemetria
severidade: P3
eixo: A8
arquivos: app/dotnet/samples/Bks.Engine.Sample.Api/Program.cs, app/dotnet/samples/Bks.Engine.Sample.Api/README.md
local: app/dotnet/samples/Bks.Engine.Sample.Api/README.md:227
descricao: |
  M29. A falha de binding devolve o 400 do ASP.NET, sem o corpo de FailureResults, e acontece antes do
  filtro de rota: o span e o contador da API não veem a chamada.
correcao: |
  Tratar a falha de binding num ponto, com o mesmo corpo de FailureBody, ou dizer no README que o 400
  fica fora da política de exposição e da telemetria.
verificacao: |
  Chamada do .http com corpo inválido devolve o formato documentado, e o README descreve o que ela gera
  em resposta, span e contador.
```

```fix-9
resumo: Exemplo sem ARCHITECTURE.md com os porquês que ficaram no README
severidade: P3
eixo: A10
arquivos: app/dotnet/ARCHITECTURE.md, app/dotnet/samples/Bks.Engine.Sample.Api/README.md
local: app/dotnet/ARCHITECTURE.md:45
descricao: |
  M19 (K-77), resolvido em parte. Ficam fora do ARCHITECTURE.md: a política de 422 para toda recusa, a
  validação na aplicação com a spt como segunda barreira, a razão do = sobre a saída do crypt e o tipo de
  validação nas transações que gravam.
correcao: |
  Seção da API de exemplo no app/dotnet/ARCHITECTURE.md, ou ARCHITECTURE.md próprio na pasta do exemplo,
  aberto dizendo que guarda o porquê, com os quatro pontos.
verificacao: |
  Cada um dos quatro porquês está no ARCHITECTURE.md e o README não repete a justificativa.
```

```fix-10
resumo: README sem a spt de cada código e sem a recusa 62203
severidade: P3
eixo: A10
arquivos: app/dotnet/samples/Bks.Engine.Sample.Api/README.md
local: app/dotnet/samples/Bks.Engine.Sample.Api/README.md:9
descricao: |
  M09. A tabela de rotas liga rota a código, mas não código a spt; a recusa 62203 do Validate do aluno
  não aparece no README.
correcao: Coluna spt na tabela de rotas e o 62203 na lista de recusas.
verificacao: As nove spt e as recusas 62xxx de sql/ aparecem no README.
```

```fix-11
resumo: README não diz que as rotas são abertas e a identidade é aceita como chega
severidade: P3
eixo: A10
arquivos: app/dotnet/samples/Bks.Engine.Sample.Api/README.md
local: app/dotnet/samples/Bks.Engine.Sample.Api/Wallet/WalletModule.cs:48
descricao: |
  M21 (K-54, K-53). Nenhum grupo pede autorização, a conta vem do corpo e o usuário do cabeçalho, sem
  credencial. A decisão do pagamento confere o X-User-Id, que qualquer um escreve.
correcao: |
  Parágrafo no README: rotas abertas, identidade aceita como chega, só localhost; em produção, o titular
  vem da credencial e o grupo exige autorização.
verificacao: O README tem o parágrafo, perto de "Como subir".
```

```fix-12
resumo: Recusa 422 marcada como erro no span Server e exceção sem status nem contagem
severidade: P3
eixo: A9
arquivos: app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/SampleTelemetry.cs, app/dotnet/tests/Bks.Engine.Tests/Sql/SampleApiTelemetryTests.cs
local: app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/SampleTelemetry.cs:58
descricao: |
  M30. O span marca Error para todo status a partir de 400; a convenção HTTP do OpenTelemetry deixa o 4xx
  sem status de erro no span Server. Sem finally, a exceção sai sem status e sem contagem.
correcao: |
  Error só para 5xx e exceção, com error.type; status e contagem num finally.
verificacao: |
  SampleApiTelemetryTests prova 422 com status Unset, 500 com Error, e a exceção contada com error.type.
```

```fix-13
resumo: Classes de integração do exemplo sem Trait
severidade: P3
eixo: A7
arquivos: app/dotnet/tests/Bks.Engine.Tests/Sql/SampleApiSqlTests.cs, app/dotnet/tests/Bks.Engine.Tests/Sql/SampleDoctorRaceTests.cs, app/dotnet/tests/Bks.Engine.Tests/Sql/SamplePaymentTests.cs, app/dotnet/tests/Bks.Engine.Tests/Sql/SamplePaymentReversalTests.cs, app/dotnet/samples/Bks.Engine.Sample.Api/README.md
local: app/dotnet/tests/Bks.Engine.Tests/Sql/SampleApiSqlTests.cs:21
descricao: |
  M20 (K-68). Nenhuma classe de integração leva [Trait]; o dotnet test de um clone limpo exige Docker.
  As demais classes Sample* com Testcontainers (Cache, PostProcessing, Refusal, Shape) entram no mesmo
  item.
correcao: |
  [Trait("Category", "Integration")] nas classes Sample* que usam o PostgreSqlFixture, com o filtro no
  README do exemplo.
verificacao: |
  dotnet test com o filtro Category!=Integration passa sem Docker e não roda nenhuma classe Sample* de
  integração.
```

```fix-14
resumo: Sem roteiro de remoção nem de evolução do sql do exemplo
severidade: P3
eixo: A9
arquivos: app/dotnet/samples/Bks.Engine.Sample.Api/README.md
local: app/dotnet/samples/Bks.Engine.Sample.Api/sql/800-catalog.sql:42
descricao: |
  M10 (K-35 em parte). O ON CONFLICT DO NOTHING do catálogo não reaplica linha alterada, e o CREATE TABLE
  IF NOT EXISTS não leva restrição nova à base existente; não há roteiro de remoção.
correcao: |
  Seção no README: como remover o sql/ e como evoluir uma linha do catálogo ou uma restrição, por script
  novo, nunca editando o publicado.
verificacao: O README traz os dois roteiros, e eles rodam numa base com o sql/ aplicado.
```
