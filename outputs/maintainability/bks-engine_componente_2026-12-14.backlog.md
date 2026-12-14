# Backlog de correção — bks-engine (Componente), 2026-12-14

Parecer: `outputs/maintainability/bks-engine_componente_2026-12-14.html` (82,0, Bom). Versão `8e8931a`, árvore
`app/dotnet/src/Bks.Engine` `0239f59`. Um bloco por achado aberto que pede correção; a prioridade sai da
severidade do parecer. Os ids entre parênteses no resumo, de M16 a M35, são os achados do parecer (M de
manutenibilidade). Fica fora o achado das passagens finas do caminho, o M15: a sugestão dele é manter o teto
do caminho, sem mudar código.

```fix-1
resumo: Abertura da sessão relança toda OperationCanceledException (M28)
severidade: P2
eixo: A8
arquivos: app/dotnet/src/Bks.Engine/Internal/Session/BksSessionFactory.cs, app/dotnet/tests/Bks.Engine.Tests/Sessions/SessionOpenTests.cs, app/dotnet/README.md
local: app/dotnet/src/Bks.Engine/Internal/Session/BksSessionFactory.cs:56
descricao: |
  Uma porta da abertura que estoura o próprio tempo limite sai como exceção, e não como 50001. O
  CHANGELOG.md:34 promete que só o cancelamento do token da chamada sobe, e o pipeline já segue essa regra
  pelo CallCancellation. O teste Open_PortThatCancels_Propagates fixa o comportamento antigo.
correcao: |
  Trocar o catch por catch (OperationCanceledException) when (ct.IsCancellationRequested), mantendo o
  descarte do escopo, e deixar o resto cair no catch genérico. Reescrever o teste da linha 175 em dois.
  Fazer antes da tag 1.0.0.
verificacao: |
  Porta que lança OperationCanceledException sem o token cancelado devolve Infrastructure 50001 e descarta o
  escopo; token já cancelado continua propagando.
```

```fix-2
resumo: Estado da transação em cinco flags soltas do ActionGateway (M27)
severidade: P2
eixo: A8
arquivos: app/dotnet/src/Bks.Engine/Internal/Pipeline/ActionGateway.cs, app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs, app/dotnet/src/Bks.Engine/Sessions/Transactions/BksTransactionalExecutor.cs, app/dotnet/src/Bks.Engine/Internal/Pipeline/PostProcessing.cs
local: app/dotnet/src/Bks.Engine/Internal/Pipeline/ActionGateway.cs:149
descricao: |
  _confirmed, _cancelled, ExecutedTransactionId, ExecuteUnanswered e ExecutedOutput mudam por |= e &= dentro
  da lambda do Bind e são lidos em três classes para decidir chave, compensação e desfazer. Os bloqueantes
  R-01 e R-02 da revisão de 14/12 estavam nessas condições, e o R-22 segue sem confirmação.
correcao: |
  Um enum interno com o progresso da transação, mudado num método só do gateway; ShouldCompensate, CanUndo
  e as condições do SettleKeyAsync passam a ler o enum.
verificacao: |
  Suíte verde sem mudar teste existente; teste novo do R-22 (Execute com NSU 0) prova a chave no estado
  certo.
```

```fix-3
resumo: CompleteExecution virou hub dos outros dois núcleos (M26)
severidade: P2
eixo: A6
arquivos: app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs, app/dotnet/src/Bks.Engine/Internal/Pipeline/DecisionExecution.cs, app/dotnet/src/Bks.Engine/Internal/Pipeline/RecoveryExecution.cs, app/dotnet/src/Bks.Engine/Internal/Contract/TransactionRegistration.cs, app/dotnet/src/Bks.Engine/Internal/Session/BksSession.cs, app/dotnet/ARCHITECTURE.md
local: app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs:31
descricao: |
  O núcleo do modo completo declara nove papéis, tem 281 linhas e expõe Registry, Contract, Ports, Mark e
  quatro métodos para a decisão e a recuperação. ITransactionRegistration.EvaluateAsync recebe o núcleo, e
  Contract e Pipeline dependem um do outro. É o arquivo mais alterado do período, 15 de 31 commits.
correcao: |
  Mover o que os três núcleos compartilham (registro, autorização e leitura do catálogo, contexto, relato)
  para um tipo interno próprio em Internal/Pipeline; o CompleteExecution fica só com o modo completo, e a
  avaliação é despachada pela sessão sem o registro receber o núcleo.
verificacao: |
  ExecutionPathTests e MethodLengthTests verdes; Internal/Contract sem using de Internal.Pipeline para o
  núcleo; suíte verde.
```

```fix-4
resumo: Esqueleto de operação copiado em três núcleos (M25)
severidade: P2
eixo: A11
arquivos: app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs, app/dotnet/src/Bks.Engine/Internal/Pipeline/DecisionExecution.cs, app/dotnet/src/Bks.Engine/Internal/Pipeline/RecoveryExecution.cs
local: app/dotnet/src/Bks.Engine/Internal/Pipeline/DecisionExecution.cs:18
descricao: |
  Span da operação, admissão com registry.Find e marca, try com o filtro de cancelamento, Report e finally
  com Mark.Exit estão escritos três vezes; o registry.Find roda duas vezes por chamada. A correção do
  cancelamento em 14/12 precisou dos três catch.
correcao: |
  Um método interno RunOperationAsync que recebe a operação, o código, a admissão e o corpo, chamado pelos
  três núcleos; a admissão devolve o registro já achado.
verificacao: |
  Um único catch com CallCancellation.IsFailure e um único Mark.Exit nos três núcleos (busca no código);
  OperationSpanTests e suíte verdes.
```

```fix-5
resumo: Duas fontes e dois medidores de nome Bks.Engine (M17)
severidade: P3
eixo: A9
arquivos: app/dotnet/src/Bks.Engine/Internal/Session/SessionTelemetry.cs, app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionTelemetry.cs, app/dotnet/src/Bks.Engine/Internal/Pipeline/EngineMetrics.cs
local: app/dotnet/src/Bks.Engine/Internal/Session/SessionTelemetry.cs:17
correcao: Uma classe interna dona do ActivitySource e do Meter, lida pelas três telemetrias.
verificacao: Uma só ocorrência de new ActivitySource e de new Meter em src/; TelemetryNamesTests e EngineMetricsTests verdes.
```

```fix-6
resumo: Span CALL fecha sem erro quando o runner lança (M34)
severidade: P3
eixo: A9
arquivos: app/dotnet/src/Bks.Engine/Internal/Pipeline/ActionGateway.cs
local: app/dotnet/src/Bks.Engine/Internal/Pipeline/ActionGateway.cs:147
correcao: try/finally em volta do runner.RunAsync, com CloseSpt no finally e o tipo da exceção no span.
verificacao: Teste com runner que lança: span CALL com status de erro e duração registrada no histograma da spt.
```

```fix-7
resumo: Resíduos de nome — mark, CancelledAsync, Admitted (M32)
severidade: P3
eixo: A1
arquivos: app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs, app/dotnet/src/Bks.Engine/Internal/Pipeline/ActionGateway.cs, app/dotnet/src/Bks.Engine/Internal/Pipeline/DecisionExecution.cs, app/dotnet/src/Bks.Engine/Internal/Pipeline/RecoveryExecution.cs
local: app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs:25
correcao: |
  session no lugar de mark; CancelThroughExecutorAsync no lugar de CancelledAsync; RefuseByMode no lugar de
  Admitted.
verificacao: Build sem aviso e suíte verde; nenhum identificador mark para a sessão em src/.
```

```fix-8
resumo: Relógio do sistema na recuperação (M29)
severidade: P3
eixo: A7
arquivos: app/dotnet/src/Bks.Engine/Internal/Pipeline/RecoveryExecution.cs, app/dotnet/src/Bks.Engine/Internal/Session/BksSession.cs, app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.cs
local: app/dotnet/src/Bks.Engine/Internal/Pipeline/RecoveryExecution.cs:302
correcao: TimeProvider injetado no RecoveryExecution, com TimeProvider.System registrado na composição.
verificacao: Teste com FakeTimeProvider prova o CreatedAt da chave sem passos; measure_repertoire.py mostra relógio 0.
```

```fix-9
resumo: Sessão de 12 membros sem exemplo de dublê para o consumidor (M31)
severidade: P3
eixo: A12
arquivos: app/dotnet/README.md
local: app/dotnet/src/Bks.Engine/Sessions/IBksSession.cs:10
correcao: |
  Seção curta no README com um dublê de IBksSessionFactory e IBksSession que implementa só o ExecuteAsync, e
  o teste de endpoint que o usa. Sem tipo novo no pacote.
verificacao: O exemplo do README compila num teste da suíte da API de exemplo.
```

```fix-10
resumo: Nomes de teste sem as três partes (M24)
severidade: P3
eixo: A7
arquivos: app/dotnet/tests/Bks.Engine.Tests/Architecture/ApprovedSurfaceTests.cs
local: app/dotnet/tests/Bks.Engine.Tests/Architecture/ApprovedSurfaceTests.cs:20
descricao: |
  396 de 665 métodos de teste sem Método_Condição_Resultado. O autor deixou as renomeações antigas como
  dívida; o risco é a dívida crescer.
correcao: |
  Guarda que recuse nome de teste novo sem as três partes, com a lista atual como linha de base; renomear ao
  tocar o arquivo.
verificacao: A guarda recusa um teste plantado com nome em duas partes; a linha de base só diminui.
```

```fix-11
resumo: Evento de erro e reportável em dois lugares (M16)
severidade: P3
eixo: A11
arquivos: app/dotnet/src/Bks.Engine/Internal/Session/SessionTelemetry.cs, app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs
local: app/dotnet/src/Bks.Engine/Internal/Session/SessionTelemetry.cs:48
correcao: SessionTelemetry.MarkFailed chama TransactionTelemetry.RecordFailure; o CompleteExecution usa SessionErrors.Reportable(options).
verificacao: SessionTelemetryTests e ExecutionTelemetryTests verdes; um só laço de evento de erro em src/.
```

```fix-12
resumo: Interfaces internas de um uso sem o papel escrito (M30)
severidade: P3
eixo: A11
arquivos: app/dotnet/ARCHITECTURE.md
local: app/dotnet/src/Bks.Engine/Internal/Ports/IConnectionPolicy.cs:4
descricao: |
  IConnectionPolicy e ISessionConnection têm uma implementação e nenhum dublê; as quatro interfaces de
  TransactionRegistration.cs escondem os tipos genéricos do núcleo, mas o ARCHITECTURE.md não o diz.
correcao: Uma linha por interface no ARCHITECTURE.md § 2 com o papel de cada uma.
verificacao: measure_repertoire.py lista cada interface interna de um uso com menção no ARCHITECTURE.md.
```

```fix-13
resumo: bool critical como literal posicional dentro do motor (M33)
severidade: P3
eixo: A2
arquivos: app/dotnet/src/Bks.Engine/Internal/Pipeline/PostProcessing.cs
local: app/dotnet/src/Bks.Engine/Internal/Pipeline/PostProcessing.cs:41
correcao: Argumento nomeado critical: true e critical: false nas duas chamadas do RunStepAsync.
verificacao: Busca por RunStepAsync( sem critical: em src/ volta vazia.
```

```fix-14
resumo: ARCHITECTURE diz que o núcleo não toca no contêiner (M35)
severidade: P3
eixo: A10
arquivos: app/dotnet/ARCHITECTURE.md
local: app/dotnet/ARCHITECTURE.md:600
correcao: Trocar a frase: o núcleo resolve só o executor e a etapa, pelo delegado que a sessão entrega em ExecutionPorts.
verificacao: A frase confere com ExecutionPorts.cs:14,16; guarda de escrita sem achado.
```

```fix-15
resumo: Escolha do banco em dois pontos da composição (M21)
severidade: P3
eixo: A6
arquivos: app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.cs
local: app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.cs:199
correcao: Um método por banco que registra adaptador e política juntos, chamado de um switch só, na entrada do SQL Server.
verificacao: Um só switch sobre BksDatabase em Hosting/; testes de composição verdes.
```
