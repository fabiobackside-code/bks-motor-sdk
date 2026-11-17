# Task — TASK-020: Testar o inventário das guardas

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-007, TASK-009, TASK-011, TASK-013, TASK-015, TASK-017, TASK-019, TASK-024, TASK-026, TASK-028
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 112 · falhou: 0 · ignorados: 0`. Prova por mutação: com um literal `"Npgsql"` plantado num detector e o `NoViolation` dele renomeado, falham as duas guardas do inventário (`falhou: 2`); restaurado, `falhou: 0`

---

## Contexto

Com as dez guardas implementadas, falta a prova coletiva: exatamente dez detectores, cada um com os três testes, a suíte inteira verde sem teste pulado, e nenhuma lista de regra copiada em literal no código de teste.

Os nomes de pacote e de namespace aparecem em literal nas amostras dos testes, que são em string por
regra da FEAT. O teste de literal confere os detectores e o leitor, não os arquivos de teste.

## Instrução

Escrever o teste de inventário das guardas e o teste que procura listas de regra em literal no código de `Architecture/`.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/GuardInventoryTests.cs` — criar

## Critério de aceite

Fazer `dotnet test app/dotnet/Bks.Engine.slnx` terminar verde, sem teste pulado, com pelo menos 30 testes em `Architecture/` e o inventário conferindo dez guardas com três testes cada.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes passando: Cenários 2, 3, 8 e 23; E1
- [x] Sem regressões nos testes existentes
- [x] Task marcada como Concluída neste arquivo
