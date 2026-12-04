---
relacionada: [ADR-003, ADR-019, ADR-030, ADR-049, ADR-051]
---
# Task — TASK-135: Testar a recuperação e a chave com quem a abriu

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — recuperação
**Agente:** testador
**Dependências:** TASK-134
**Status:** Pendente

---

## Contexto

A recuperação apura o estado pelo log, pela chave e pela trilha, sem gravar nada. Regras 1 a 17 da
especificação de feature.

## Instrução

- Escrever os cenários 1 a 9 e as bordas `E1` e `E2` contra `RecoverAsync` e `RecoverByKeyAsync`, que
  ainda não existem: o vermelho previsto é o de compilação, isolado no arquivo novo.
- Os estados preparados seguem as tabelas dos cenários 2 e 4. O envelhecimento da chave recua o
  `created_at` no banco de teste.
- O cenário 8 confere o retrato do banco antes e depois, e que nenhum atributo ou evento de span tem o
  gravado.
- O cenário 9 confere que o `ExecuteAsync` grava o usuário e o dispositivo da sessão na chave.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/RecoveryTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/RecoveryTestKit.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PipelineTestKit.cs — modificar

## Critério de aceite

Os testes novos falham só por compilação ou pelo comportamento ausente; o resto da suíte segue verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 1 a 9; `E1`, `E2`
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
