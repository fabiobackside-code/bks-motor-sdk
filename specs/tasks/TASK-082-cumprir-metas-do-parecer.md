---
relacionada: [ADR-039, ADR-041, ADR-053]
---
# Task — TASK-082: Cumprir as metas do parecer NQuantic

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-081
**Status:** Concluída em 2026-11-24, na primeira tentativa do LOOP-4. Build com `0 Aviso(s) · 0 Erro(s)`;
testes com `total: 454 · falhou: 0 · ignorados: 0`. O caminho caiu de 14 para 6 métodos do motor entre a
sessão e o runner: `CompleteExecution.ExecuteAsync`, `CompleteExecution.RunExecutorAsync`,
`TransactionRegistration.RunAsync`, `BksTransactionalExecutor.RunAsync`,
`BksTransactionalExecutor.ExecuteAsync` e `ActionGateway.Bind`. O que mudou, sem mudar comportamento:
- as etapas anteriores ao executor rodam em sequência, no `Admit` e no `PrepareAsync`, e não aninhadas;
- o `PipelineStep` virou escopo descartável, `Open` e `Close`, no lugar do delegado;
- o `ActionGateway.RunAsync` saiu: o `Bind` devolve um `ActionCall<T>`, e o `Checked` confere o uso da
  chamada depois da action; o `CallAsync` entrou no lambda do `Bind`;
- a base conduz no próprio `RunAsync`, com o `Validate` e a regra no `RuledAsync` e o `Confirm` no
  `ConfirmedAsync`;
- o `CommandOf` do runner foi partido em `CallTextOf` e `AddContext`.

O `ARCHITECTURE.md` ganhou a seção `### O caminho salto a salto`; o `writing_guard` dá 0 achado.

---

## Contexto

Os testes da TASK-081 estão vermelhos. Esta task escreve o caminho salto a salto e corrige o que passar
dos tetos, pelas regras 70 e 71 da FEAT (especificação de feature). O comportamento não muda.

## Instrução

- Escrever no `ARCHITECTURE.md` a seção do caminho de `ExecuteAsync` ao driver, um salto por linha, com
  o que cada salto acrescenta. Nenhum salto só repassa.
- Se houver mais de sete saltos, ou um salto que só repassa, juntar ou reorganizar até cumprir.
- Partir o método do runner ou do batimento que passar de 30 linhas, sem mudar o comportamento.

## Arquivos a criar ou modificar

- `app/dotnet/ARCHITECTURE.md` — modificar: o caminho salto a salto
- `app/dotnet/src/Bks.Engine/Internal/` — modificar, se algum teto for passado

## Critério de aceite

Os testes da TASK-081 passam. A suíte inteira segue verde, com `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes passando: 48 e 49
- [x] Sem regressões nos testes existentes
- [x] ARCHITECTURE.md atualizado com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] `writing_guard` sem achado no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
