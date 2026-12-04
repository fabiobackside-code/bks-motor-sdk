---
relacionada: [ADR-003, ADR-026, ADR-049, ADR-054]
---
# Task — TASK-139: Testar o estorno e a ligação

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — estorno
**Agente:** testador
**Dependências:** TASK-138
**Status:** Pendente

---

## Contexto

O estorno confere a original antes da `spt`, entrega o NSU (número sequencial único) dela pelo contexto e reusa a marca e o
desfazer do esquema SQL. Regras 25 a 35 da especificação de feature.

## Instrução

- O kit de teste ganha `SAMPLE.NOTE.REVERSAL` no catálogo, sobre a `spt_sample_note_reversal`, e um
  código de estorno ligado a `SAMPLE.NOTE.NOKEY`.
- Escrever os cenários 14 a 20 e as bordas `E5` e `E6` contra `ReverseAsync`, que ainda não existe: o
  vermelho previsto é o de compilação, isolado no arquivo novo.
- O cenário 17 fica nos testes de composição, sem banco.
- O cenário 20 usa um gatilho só do teste, ligado entre a leitura da original e a chamada da `spt`, que
  marca a original como estornada.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/ReversalTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Hosting/AddBksTransactionTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PipelineTestKit.cs — modificar

## Critério de aceite

Os testes novos falham só por compilação ou pelo comportamento ausente; o resto da suíte segue verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 14 a 20; `E5`, `E6`
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
