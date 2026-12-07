---
relacionada: [ADR-003, ADR-019, ADR-030, ADR-049, ADR-051]
---
# Task — TASK-136: Fazer a recuperação como tipo interno próprio

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — recuperação
**Agente:** implementador
**Dependências:** TASK-135
**Status:** Concluída em 2026-12-07, na segunda tentativa do LOOP-4

---

## Contexto

Os cenários da TASK-135. A recuperação é um tipo interno em `Internal/Pipeline/`, que o encerramento e
o estorno reusam nas TASKs 138 e 140. Regras 1 a 17 e 36.

## Instrução

- `IBksSession.RecoverAsync(BksTransactionKey, ct)` e `RecoverByKeyAsync(code, idempotencyKey, ct)`,
  pela ordem da regra 2: registro, uso concorrente, autorização do código, catálogo e leitura.
- A porta `ITransactionLogReader` ganha a leitura pela chave e a trilha, pela
  `bks.fcn_idempotency_attempt`. O adapter PostgreSQL acompanha.
- A apuração segue as tabelas das regras 11, 12 e 15. Ela usa o `timeout_seconds` da linha do catálogo e
  a idade que o banco devolve.
- `60706` com a mesma mensagem para inexistente, outro código e outro tenant; na busca pela chave, a
  mensagem diz "chave" sem o valor.
- `BksRecordedExecution` sobre o `info_execute` gravado, sem desserializar antes da chamada.
- A etapa da chave passa o usuário e o dispositivo da sessão à `bks.spx_idempotency`.
- Regra 46: quando o `Cancel` da compensação falha, o motor grava o passo `Cancel` com `50204` na trilha, sem
  mudar o estado da chave. A `bks.spx_idempotency` ganha o jeito de gravar o passo sem transição, com teste de
  esquema SQL. O cenário 3 deixa de pôr o passo à mão e passa a rodar o fluxo real.
- O caminho das duas rotas tem sete saltos ou menos; a tabela de saltos do `ARCHITECTURE.md` acompanha.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Sessions/IBksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Session/BksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/RecoveryExecution.cs — criar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionErrors.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/IdempotencyStep.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Ports/ITransactionLogReader.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Database/PostgreSql/PostgreSqlTransactionLogReader.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt — modificar
- app/sql/postgresql/procedures/200-spx_idempotency.sql — o passo sem transição
- app/dotnet/src/Bks.Engine/Internal/Pipeline/ — o caminho da compensação que falhou
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/RecoveryTests.cs — o cenário 3 pelo fluxo real
- app/dotnet/ARCHITECTURE.md — a tabela de saltos

## Critério de aceite

Os testes da TASK-135 passam; a suíte inteira fica verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 1 a 9
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

As duas rotas, `RecoverAsync` e `RecoverByKeyAsync`, e o núcleo `RecoveryExecution`, com as regras puras em
`RecoveryRules`. O núcleo reaproveita do `CompleteExecution` o registro, a marca de uso concorrente, a
autorização com a máscara da execução completa, o catálogo e o par reportável. A porta `ITransactionLogReader`
ganhou a leitura pela chave e a trilha, e o adaptador acompanha. A `bks.spx_idempotency` ganhou o
`p_attempt_only`, que grava o passo sem transição, e o `ActionGateway` grava o passo `Cancel` com `50204`
quando a compensação falha. O cenário 3 passou a rodar o fluxo real.

Desvios da instrução:

- **`CompleteExecution.cs` e `ActionGateway.cs`:** o primeiro expõe a autorização com a máscara completa e a
  recusa `40011`; o segundo recebe a etapa da chave para gravar o passo da regra 46. Ambos fora da lista.
- **`IIdempotencyStore`, `IdempotencyStep` e `PostgreSqlIdempotencyStore`:** ganharam o `RecordAttemptAsync`
  e o `RecordFailedCancelAsync`, para o passo da regra 46.
- **`TransactionErrors`:** `PendingRequiresLog` virou `OperationRequiresLog`, com a mensagem "a operação exige
  log", e nasceu o `TransactionNotFound`.
- **Código da chave sem linha no log:** lido pela `bks.fcn_idempotency` no adaptador, sem mudar a
  `bks.spx_recover_transaction`.
- **`RecordedTransaction`:** ganhou criação, conclusão, data de referência e `ReversalOf`.
- **Dublês dos testes:** `FakeLogReader`, `FakeKeyStore`, `RecordingKeyStore` e `CountingKeyStore` acompanham as
  portas novas. A `CountingKeyStore` conta o passo como chamada de chave.
- **`RecoveryTestKit`:** as rotas passaram a chamada direta, e saiu o ajudante que punha o passo à mão. O
  `RecoverySpans` ganhou construtor estático: sem ele, o inicializador da fonte de spans lia a si mesmo nulo.
- **Teste de saltos:** as duas rotas são medidas até o leitor da porta, com teto de sete, pois não chamam a `spt`.
- **Documentação:** `ARCHITECTURE.md` com a recuperação, a tabela de saltos e o passo da regra 46; `README.md`
  com a rota e a limitação do código sem chave; README do SQL com o `p_attempt_only`.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 850 · falhou: 0 · concluído com êxito: 850 · ignorados: 0`
