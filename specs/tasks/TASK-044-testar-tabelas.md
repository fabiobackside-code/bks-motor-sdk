---
relacionada: [ADR-049]
---
# Task — TASK-044: Testar as tabelas do esquema

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-043
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

O esquema é provado por teste de integração no `dotnet test`, com um contêiner PostgreSQL por execução da suíte, a instalação aplicada na ordem e as chamadas por `Npgsql`. É a regra 25 da FEAT (especificação de feature) do esquema; as tabelas e as restrições estão nas regras 7 a 11. Sem Docker, o teste falha com a mensagem do Testcontainers e nunca é pulado.

A imagem do contêiner é `postgres:18-alpine`, tag fixa, aprovada pelo autor em 2026-11-17.

## Instrução

Escrever o kit da base e, em vermelho, os testes das restrições das tabelas e da suíte.

O kit:

- sobe um contêiner `postgres:18-alpine` por execução da suíte, como fixture de assembly do xunit v3; a imagem fica numa constante só, na fixture;
- não captura a falha de subida: a exceção do Testcontainers chega ao teste;
- acha `app/sql/postgresql/` a partir de `SourceTree.FindDotnetRoot`, no diretório pai de `app/dotnet/`;
- cria uma base nova dentro do contêiner para cada teste que precisa de base limpa, e devolve a conexão;
- aplica a instalação: `tables/`, `functions/`, `procedures/` e `version/`, nessa ordem, e em cada pasta os arquivos pela ordem do prefixo numérico;
- aceita pasta sem arquivo, porque as rotinas entram nas tasks seguintes;
- aplica, a pedido, `samples/` depois da instalação;
- abre a conexão sem transação, porque a `spt` é `PROCEDURE` com `COMMIT`, chamada por `CALL` fora de transação aberta (regra 22).

Os testes de restrição inserem direto nas tabelas, com tenant próprio por teste. O de estorno ativo monta a original `C` e o estorno `P` com `reversal_of` por `INSERT`, sem rotina.

O teste da suíte confere, por reflexão, que nenhum `[Fact]` nem `[Theory]` do namespace `Bks.Engine.Tests.Sql` declara `Skip`, `SkipUnless` ou `SkipWhen`. Confere também que nenhum arquivo de `Sql/` chama `Assert.Skip`.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Sql/PostgreSqlFixture.cs` — criar: o contêiner da suíte, a imagem e a fixture de assembly
- `app/dotnet/tests/Bks.Engine.Tests/Sql/SqlTestKit.cs` — criar: base nova, aplicação dos scripts, conexão sem transação
- `app/dotnet/tests/Bks.Engine.Tests/Sql/SqlSuiteTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Sql/TableConstraintTests.cs` — criar

## Critério de aceite

Ter um teste por linha da tabela do cenário 6, os dois do cenário 7, o da borda `E9` e o da suíte. Os de tabela falham porque `app/sql/postgresql/tables/` não existe. Com o Docker parado, o primeiro teste de `Sql/` falha com a mensagem do Testcontainers, conferido à mão e registrado no Status desta task.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes escritos como teste, em vermelho: Cenários 1, 6 e 7; bordas `E9` e `E12`
- [x] Os testes que já existiam seguem verdes; os novos de tabela falham por falta dos scripts até a TASK-045
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 199 · falhou: 8 · concluído com êxito: 191 · ignorados: 0
```

Os 8 que falham são os de tabela, todos com `DirectoryNotFoundException: app/sql/postgresql not found`:
o vermelho esperado até a TASK-045. As duas guardas da suíte passam.

Borda `E12`, conferida à mão em 2026-11-17 com o Docker Desktop encerrado: o teste
`TransactionCatalog_AcceptsZeroTimeout` falhou com `DockerUnavailableException: Docker is either not
running or misconfigured`, sem ser pulado. Apontar o `DOCKER_HOST` para um endpoint inexistente não
simula a falta de Docker: o Testcontainers descarta o endpoint que não responde e cai no do Docker Desktop.

## Desvio da instrução

O contêiner é compartilhado por *collection fixture* (`PostgreSqlCollection`), não por fixture de
assembly. Uma fixture de assembly que não sobe derrubaria a suíte inteira, guardas de arquitetura
incluídas; com a collection, só os testes de `Sql/` falham, que é o que a borda `E12` pede.
