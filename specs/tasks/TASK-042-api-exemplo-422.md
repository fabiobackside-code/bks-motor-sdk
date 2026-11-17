# Task — TASK-042: Devolver 422 com a coleção na API de exemplo

**Feature:** marco `F1` — composição e sessão
**Test Spec:** `specs/tests/TEST-composicao-e-sessao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [TXC]
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-041
**Decisão:** ADR-048
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 189 · falhou: 0`; um `.nupkg`. As nove chamadas do `.http`: `204` com usuário e dispositivo, `422` com `70001` e `60999` sem `X-User-Id`, `422` com `40001` e `60999` sem `X-Device-Id`, nos três domínios; o corpo não traz a fonte, que vai ao log

---

## Contexto

O ADR-048 troca a política de exposição da API de exemplo pela do `DebugNqSdkAPI`: toda recusa sai `422`, com a coleção de erros — código, natureza e mensagem —, e a fonte vai só ao log.

## Instrução

Trocar `FailureResults` pela resposta `422` com a coleção, registrar a fonte no log, atualizar o `.http` e o README da API de exemplo, e executar as nove chamadas.

## Arquivos a criar ou modificar

- `app/dotnet/samples/Bks.Engine.Sample.Api/Sessions/FailureResults.cs` — modificar
- `app/dotnet/samples/Bks.Engine.Sample.Api/Bks.Engine.Sample.Api.http` — modificar
- `app/dotnet/samples/Bks.Engine.Sample.Api/README.md` — modificar
- `app/dotnet/samples/Bks.Engine.Sample.Api/Sessions/SessionEndpoints.cs` — modificar: o logger chega à resposta de falha
- `app/dotnet/README.md` — modificar: o exemplo de Minimal API segue a mesma política

## Critério de aceite

As nove chamadas do `.http` devolvem `204` ou `422`, com a coleção no corpo e sem a fonte do erro.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-composicao-e-sessao.md` correspondentes passando: Cenário 20, emendado
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
