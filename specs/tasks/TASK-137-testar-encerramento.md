---
relacionada: [ADR-019, ADR-049, ADR-053]
---
# Task — TASK-137: Testar o encerramento da chave presa

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — encerramento
**Agente:** testador
**Dependências:** TASK-136
**Status:** Pendente

---

## Contexto

O encerramento só fecha a execução desconhecida de quem abriu a chave, e a `spt` atrasada não grava
depois dele. Regras 18 a 24 da especificação de feature.

## Instrução

- Escrever os cenários 10 a 12 e as bordas `E3` e `E4` contra `CloseUnknownAsync`, que ainda não existe:
  o vermelho previsto é o de compilação, isolado no arquivo novo.
- O cenário 11 cobre o usuário e o dispositivo com `60700`, e o canal com `60706`, porque a chave não é
  achada em outro canal.
- O cenário 13, no motor, encerra a chave e chama a `spt` do template direto, conferindo a recusa
  `60708` e o log sem linha. A parte só de SQL já está na TASK-133.
- A borda `E4` dispara duas chamadas simultâneas e confere uma conclusão só da chave.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/CloseUnknownTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/RecoveryTestKit.cs — modificar

## Critério de aceite

Os testes novos falham só por compilação ou pelo comportamento ausente; o resto da suíte segue verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 10 a 13; `E3`, `E4`
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
