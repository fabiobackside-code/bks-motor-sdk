# Task — TASK-036: Testar a telemetria da sessão

**Feature:** marco `F1` — composição e sessão
**Test Spec:** `specs/tests/TEST-composicao-e-sessao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [TXC]
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-035
**Status:** Concluída em 2026-10-28 — vermelho por asserção, sem span nem medição: `total: 188 · falhou: 5`, todas em `SessionTelemetryTests` (`Assert.Single() Failure: The collection did not contain any matching items`); o teste sem ouvinte já passa e fica como guarda contra regressão. A classe roda numa coleção sem paralelismo, porque os ouvintes são globais

---

## Contexto

A abertura emite `bks.session.open`, o filho `bks.session.secret` e o histograma `bks.session.open.duration`, com atributos de conjunto fechado; nada do segredo, do usuário, do dispositivo ou do aprovador vaza (regras 19, 22 e 23 da FEAT).

## Instrução

Escrever, em vermelho, os testes com `ActivityListener` e `MeterListener` sobre `Bks.Engine`.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Diagnostics/SessionTelemetryTests.cs` — criar

## Critério de aceite

Ter os testes listados falhando porque a sessão ainda não emite span nem métrica.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-composicao-e-sessao.md` correspondentes escritos como teste, em vermelho: Cenários 12, na parte de span e métrica, 18 e 19; E7 e E8, na parte de telemetria
- [x] Os testes que já existiam seguem verdes
- [x] Task marcada como Concluída neste arquivo
