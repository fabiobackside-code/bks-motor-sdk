---
relacionada: [ADR-038, ADR-055, ADR-056, ADR-058]
---
# Task — TASK-093: Testar a origem `Application`, a fonte da `spt` e o `From<T>`

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — `BksError` e `BksActionMessage`
**Agente:** implementador
**Dependências:** TASK-090
**Status:** Pendente

---

## Contexto

`BksErrorOrigin` ganha `Application = 5`, para o erro que o código do consumidor produz. O erro que a `spt` declara leva o `source` dela, por uma fábrica `internal` nomeada do `BksError`. `BksActionMessage.From<T>`, com `T : notnull`, substitui o `From(object)`. Regras 87 a 89 e 105 da especificação de feature (FEAT).

## Instrução

- **Cenário 70:** o valor do enum e a inspeção dos dublês de consumidor da suíte e dos executores do exemplo.
- **Cenário 71:** integração, com a `spt_test_source` nova no `bks_test`, que recusa no `Execute` com o `source` recebido no payload, e um `ActivityListener`.
- **Cenário 72:** reflexão sobre os construtores de `BksError`.
- **Cenário 73:** os três corpos, a reflexão sobre `BksActionMessage` e um envelope de teste com `TOut` sem restrição que usa o `ToConfirmMessage` padrão.
- **Cenário 88:** a parte da superfície e do vocabulário; as notas de redação ficam para a TASK-104.
- **Bordas `E24`, `E25` e `E26`.**
- Trocar o `ActionMessageTests` existente para o `From<T>`.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Sql/Scripts/bks_test.sql — modificar, com a `spt_test_source` e a linha de catálogo dela
- app/dotnet/tests/Bks.Engine.Tests/Sessions/Results/BksErrorTests.cs — criar ou modificar
- app/dotnet/tests/Bks.Engine.Tests/Sessions/Transactions/ActionMessageTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/SptSourceTests.cs — criar

## Critério de aceite

Os testes novos falham: `Application` não existe, a fonte sai como `SptReply.ErrorOf` e `From<T>` não existe. O cenário 72 já passa. Se a falta de um membro impedir a compilação, a task registra no Status o que foi deixado de fora.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes: 70, 71, 72, 73 e a parte de superfície do 88; bordas `E24`, `E25` e `E26`
- [ ] Os testes que já existiam seguem verdes; os novos falham pelo motivo previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
