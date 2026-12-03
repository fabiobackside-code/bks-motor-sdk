---
relacionada: [ADR-040, ADR-041, ADR-048, ADR-053, ADR-054, ADR-059]
---
# Índice — TASKs do reenvio e do cache

**Feature:** `specs/features/FEAT-idempotencia-replay-cache.md`, regras 1 a 41
**Test Spec:** `specs/tests/TEST-idempotencia-replay-cache.md`, cenários 1 a 28 e bordas `E1` a `E6`
**TASKs:** 106 a 117
**Status:** Concluído em 2026-12-03: TASKs 106 a 117 feitas, com build sem cache com `0 Aviso(s) · 0 Erro(s)` e `total: 711 · falhou: 0 · concluído com êxito: 711 · ignorados: 0`. Aprovado em 2026-12-02

---

Cada TASK (unidade de trabalho) de comportamento anda em par: a de teste escreve o cenário em vermelho, e
a de implementação o faz passar. A ordem põe primeiro o que as outras usam. Os tipos públicos e os
códigos vêm antes, porque os testes do reenvio e do cache os referenciam. A leitura completa da chave
no banco vem antes do reenvio, que depende dela. O cache vem depois do reenvio pelo banco, porque
reusa a montagem da resposta. A saída da `IInFlightMark` fica para depois do comportamento, sob a
suíte já verde.

## Ordem e dependência

| Tarefa | Título | Tipo | Regras | Cenários | Depende de |
|---|---|---|---|---|---|
| TASK-106 | Testar a superfície do cache e os códigos novos | Teste | 16 a 20, 30, 33 | 18, 19, 24, 25, 27 | nenhuma |
| TASK-107 | Criar os tipos do cache, o registro e as constantes | Implementação | 16 a 20, 30, 33 | 18, 19, 24, 25, 27 | TASK-106 |
| TASK-108 | Testar o código na função da chave e a origem gravada | Teste | 14, 29, 39, 40 | 9, 11 | TASK-107 |
| TASK-109 | Devolver o código e o desfecho completo da chave e gravar a origem | Implementação | 14, 29, 39, 40 | 9, 11 | TASK-108 |
| TASK-110 | Testar o reenvio pelo banco e reescrever os dois testes do `40008` | Teste | 5 a 15, 37, 39 | 1 a 8, 10; `E1` a `E3`, `E6` | TASK-109 |
| TASK-111 | Extrair a etapa da chave e fazer o reenvio pelo banco | Implementação | 5 a 15, 27, 39 | 1 a 8, 10, 22 | TASK-110 |
| TASK-112 | Testar o cache, a telemetria e a conformidade | Teste | 16, 21 a 26, 31, 32, 41 | 12 a 17, 20, 21; `E4`, `E5` | TASK-111 |
| TASK-113 | Consultar o cache na etapa, com telemetria, e escrever a suíte de conformidade | Implementação | 16, 21 a 26, 31, 32, 41 | 12 a 17, 20, 21 | TASK-112 |
| TASK-114 | Tirar a `IInFlightMark` | Refatoração | 28 | 23 | TASK-113 |
| TASK-115 | Pôr o cache em memória na API de exemplo | Implementação | 34 a 36 | 26 | TASK-113 |
| TASK-116 | Documentar o reenvio e o cache | Documentação | 30, 37 | 27, 28 na inspeção | TASK-114 e TASK-115 |
| TASK-117 | Validar o reenvio e o cache de ponta a ponta | Validação | todas | 28 | TASK-116 |

## O que cada TASK entrega

- **TASK-106.** Testes vermelhos de forma: a interface do cache com um membro só, os tipos `sealed
  record` e as fábricas, o lookup sem construtor público, o registro duplicado falhando, e a lista
  aprovada com os tipos novos. Não compila sem os tipos; o vermelho previsto é o de compilação dos
  testes novos, isolados num arquivo.
- **TASK-107.** `IBksIdempotencyCache`, `BksIdempotencyLookup`, `BksIdempotencyEntry`,
  `AddBksIdempotencyCache<TCache>(critical)`, as constantes `ExecutionInProgress` (`40010`) e
  `CriticalIdempotencyCacheFailed` (`50301`) e os nomes de telemetria em `BksDiagnostics`. Ainda sem
  uso na etapa.
- **TASK-108.** Testes da função que devolve o `transaction_code` e do `origin` gravado pelo
  `FailAsync` e pelo `ToCancelMessage` padrão.
- **TASK-109.** O script da `bks.fcn_idempotency` com o código no retorno, removendo a função antes de
  criá-la; a leitura interna da chave devolvendo estado, código, `TransactionId`, dados brutos e erro;
  o `origin` no erro gravado.
- **TASK-110.** Os cenários do reenvio pelo banco e as bordas, mais os dois testes existentes
  reescritos: o reenvio do sucesso no lugar do `40008` e o `40010` no tempo limite.
- **TASK-111.** A etapa da chave como tipo interno próprio, com o reenvio do sucesso e do erro, o
  `40010` e o `40008` da chave de outro código; o `CompleteExecution` só a chama; a tabela de saltos
  do `ARCHITECTURE.md` atualizada junto do teste de saltos.
- **TASK-112.** O cache de teste com os quatro modos, os cenários do cache e da telemetria e a classe
  `IdempotencyCacheConformance` rodando contra o cache em memória de teste.
- **TASK-113.** A consulta ao cache na etapa, crítico e não crítico, a exceção tratada como falha, o
  cancelamento relançado, os atributos e o evento sem mensagem no span.
- **TASK-114.** A interface sai, o `CompleteExecution` recebe a marca da sessão sem interface, e o
  teste de arquitetura confere que o tipo não existe. Suíte verde antes e depois.
- **TASK-115.** `InMemoryIdempotencyCache` no exemplo, desligado por padrão, aquecido pelo endpoint
  depois do `ExecuteAsync`; o `.http` com os reenvios; o README do exemplo.
- **TASK-116.** `README.md` e `ARCHITECTURE.md` do motor: o reenvio, a divisão entre chave e log, o
  cache, os códigos `40010` e `50301` na tabela, os atributos de telemetria; o `VOCABULARIO.md` com o
  cache entregue.
- **TASK-117.** `dotnet build` e `dotnet test` da solução, com a linha que comprova; o Status da especificação de feature,
  da especificação de teste e deste índice.

## Definição de pronto de toda TASK

- build com `0 Aviso(s) · 0 Erro(s)`;
- os testes que já existiam seguem verdes, exceto o vermelho previsto da TASK de teste e os dois
  reescritos da TASK-110;
- nenhum pacote NuGet novo;
- comentários com contrato e guarda só, até cinco linhas por bloco;
- Status da TASK com build e testes colados.
