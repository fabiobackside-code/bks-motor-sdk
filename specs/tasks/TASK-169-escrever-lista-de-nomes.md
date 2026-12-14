---
relacionada: [ADR-020, ADR-022, ADR-039, ADR-048]
---
# Task — TASK-169: Escrever a lista de nomes e fechar os textos soltos

**Feature:** telemetria, `specs/features/FEAT-telemetria.md`
**Test Spec:** `specs/tests/TEST-telemetria.md`
**Índice:** `specs/tasks/INDEX-telemetria.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Build — guarda
**Agente:** desenvolvedor
**Dependências:** TASK-168
**Status:** Concluída em 2026-12-14

---

## Contexto

Regras 25 e 26.

## Instrução

- A seção de telemetria do `app/dotnet/ARCHITECTURE.md`: spans, eventos, instrumentos e atributos, com o tipo, onde aparece e o conjunto fechado de valores.
- Todo literal de nome de telemetria fora de `BksDiagnostics` passa à constante.
- Se o teste de sigilo acusou vazamento, corrigir na fonte.

## Arquivos a criar ou modificar

- app/dotnet/ARCHITECTURE.md — modificar
- app/dotnet/src/Bks.Engine/ — modificar os literais achados

## Critério de aceite

Os testes da TASK-168 passam; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 11 e 18
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos pela regra 27
- [x] Nenhum pacote NuGet além dos dois aprovados para a TASK-161
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

- `app/dotnet/ARCHITECTURE.md`: a seção 9 passou a "Telemetria", com a abertura da sessão, um span por operação pública, os spans internos, o que fica fora e a lista de nomes. A lista traz spans, eventos, instrumentos e atributos, com o tipo, onde aparecem e o conjunto fechado de valores.
- As duas menções restantes a `bks.spt.exec` no ARCHITECTURE viraram `CALL {spt}`.
- Nenhum literal de nome fora de `BksDiagnostics` foi achado no motor: o `postgresql` e o prefixo `bks.transaction.` são valor e prefixo, não nome da lista.
- O teste de sigilo não acusou vazamento; nada a corrigir na fonte.
- Build: 0 avisos, 0 erros. Suíte: 1062 testes, 0 falhas.
