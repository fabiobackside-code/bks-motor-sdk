---
relacionada: [ADR-037, ADR-041, ADR-053]
---
# Task — TASK-087: Validar a execução de ponta a ponta

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Validação
**Padrão:** `[ALT-4]` UtilityScript
**Método semântico alvo:** n/a
**Agente:** validador
**Dependências:** TASK-086
**Status:** Concluída em 2026-11-24, na primeira tentativa do LOOP-4, sem mudança de código. A saída de
cada item:

- **Cenário 1:**

  ```
  dotnet build Bks.Engine.slnx --no-incremental → 0 Aviso(s) · 0 Erro(s)
  dotnet test Bks.Engine.slnx → total: 458 · falhou: 0 · ignorados: 0
  ```

- **Cenário 2:** `dotnet pack Bks.Engine.slnx` gerou um pacote só, `Bks.Engine.1.0.0.nupkg`, com um
  assembly, `lib/net10.0/Bks.Engine.dll`. A API de exemplo tem `<IsPackable>false</IsPackable>` e nenhum
  `PackageReference`, e o `InternalsVisibleTo` do motor nomeia só `Bks.Engine.Tests`.
- **Cenário 52:** um `postgres:18-alpine` local recebeu a instalação, o `verify.sql`, sem saída, e o
  `sql/` da API de exemplo. As doze chamadas do `.http` foram lidas do próprio arquivo e responderam:

  | Chamada | Resposta |
  |---|---|
  | senha válida | `200` `{"valid":true}` |
  | senha inválida | `422` `62101` |
  | saldo | `200` `{"account_id":"acc-002","balance":42.50}` |
  | saldo de conta que não existe | `422` `62102` |
  | cadastrar aluno | `200` `{"transaction_id":1}` |
  | aluno abaixo de 14 anos | `422` `62201` |
  | treino do dia | `200`, o treino de quarta |
  | dia sem treino | `422` `62202` |
  | cadastrar médico | `200` `{"transaction_id":2}` |
  | médico repetido | `422` `62301` |
  | agenda de todos | `200`, as duas consultas da carga |
  | agenda de médico que não existe | `422` `62302` |

  Depois das chamadas, `bks.business_log` e `bks.idempotency` têm zero linhas de
  `WALLET.PASSWORD.VALIDATE`. O log tem `GYM.STUDENT.CREATE=C` e `CLINIC.DOCTOR.CREATE=C`; as chaves estão
  em 2 nas gravações e em 3 com `62201` e `62301` nas recusas. O log da API não tem a senha.
- **Borda `E16`:** o `DOCKER_HOST` inválido não simula o Docker parado, porque o Testcontainers cai no
  pipe padrão. Com o Docker Desktop parado, por autorização do autor, o
  `SampleNoteTests.ExecuteThenConfirm_WritesTheNote_TheLogAndTheKey` falhou, sem ser pulado:

  ```
  com falha Bks.Engine.Tests.Sql.SampleNoteTests.ExecuteThenConfirm_WritesTheNote_TheLogAndTheKey
  DotNet.Testcontainers.Builders.DockerUnavailableException : Docker is either not running or misconfigured.
  total: 1 · falhou: 1
  ```

  O Docker Desktop voltou em seguida, com o contêiner do autor de pé.
- **Critério 37:** os executores dos testes de compensação, `UndoingNote` e `UndoingRead`, e o resto do
  `EndToEndTestKit.cs` não têm `try` nem `catch`: `grep` com zero ocorrências.

---

## Contexto

Os cenários que não são teste automatizado fecham aqui: a suíte e o pacote, as chamadas manuais da API de
exemplo e as conferências por inspeção. O validador roda e confere; não muda código. O que falhar volta à
task de origem.

## Instrução

- **Cenário 1:** `dotnet build` e `dotnet test` da solution, com `0 Aviso(s)`, `0 Erro(s)` e
  `ignorados: 0`.
- **Cenário 2:** `dotnet pack` da solution; um pacote, `Bks.Engine`, com um assembly; a API de exemplo com
  `IsPackable` falso, sem `PackageReference` e fora de `InternalsVisibleTo`.
- **Cenário 52:** a API de exemplo no ar sobre um PostgreSQL local, com o esquema e o `sql/` dela
  aplicados; cada chamada do `.http`, e depois a consulta ao `bks.business_log` e ao `bks.idempotency`
  sem linha de `WALLET.PASSWORD.VALIDATE`.
- **Borda `E16`:** com o Docker parado, um teste de integração falha com a mensagem do Testcontainers, sem
  ser pulado.
- **Inspeção do critério 37:** o executor do teste de compensação não tem `try` nem `catch`.
- Registrar a saída de cada comando no Status.

## Arquivos a criar ou modificar

- Nenhum, salvo o Status desta task.

## Critério de aceite

Todos os itens da instrução conferidos e registrados, sem falha em aberto.

## Definição de pronto

- [x] Cenários do `TEST-transacao-executor.md` correspondentes conferidos: 1, 2 e 52; borda `E16`
- [x] Inspeção do critério 37 registrada
- [x] Saída dos comandos registrada no Status
- [x] Task marcada como Concluída neste arquivo
