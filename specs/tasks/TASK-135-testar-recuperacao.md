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
**Status:** Concluída em 2026-12-04, na primeira tentativa do LOOP-4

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 1 a 9; `E1`, `E2`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

23 testes novos, dos quais 22 vermelhos: as duas rotas ainda não existem. As rotas são chamadas por reflexão
em `RecoveryTestKit`, para a suíte compilar antes de `RecoverAsync` e `RecoverByKeyAsync` existirem.

| Arquivo | Cobre |
|---|---|
| `RecoveryTests.cs` | cenários 1 a 9; bordas `E1` e `E2`; o tipo `Recovery*` em `Internal/Pipeline/` |
| `RecoveryTestKit.cs` | as rotas por reflexão, o preparo dos estados, a trilha lida do banco e os spans do teste |

O cenário 9 já passa no verde: a chave grava o usuário e o dispositivo desde a TASK-134. Não houve vermelho
artificial.

Desvios da instrução:

- **`PipelineTestKit.cs` não mudou:** o dublê da porta precisa dos tipos da leitura pela chave, que nascem na
  TASK-136. Ele e o teste de saltos das duas rotas entram lá.
- **Dispositivo da convenção:** a sessão de teste usa `dev-1`, que é o do `SessionTestKit`, e não `d-1`.
- **`E2`:** confere só a recuperação do estorno, preparado no banco pelas rotinas SQL. A recusa `40013` ao
  estornar o estorno fica na TASK-139, que cria o `ReverseAsync`.
- **Cenário 2, estornada por transação:** o estorno também é preparado pelas rotinas SQL, pelo mesmo motivo.
- **Cenário 3, `CompensationFailed`:** nada grava hoje o `Cancel` que falhou na trilha. A rodada real com a
  `spt` que recusa o `Cancel` deixa só o passo `2:1` da chave. O teste roda o cenário real e acrescenta à mão o
  passo `Cancel`, estado 1, código `50204`. Decisão pendente do autor: quem grava esse passo.
- **Isolamento dos spans:** o cenário 8 filtra os spans pelo span raiz do teste, para não ler os de outros
  testes em paralelo.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 846 · falhou: 22 · concluído com êxito: 824 · ignorados: 0`, as 22 falhas com
  `IBksSession não tem RecoverAsync`, `IBksSession não tem RecoverByKeyAsync` ou, no tipo da recuperação,
  `Assert.NotEmpty() Failure`
