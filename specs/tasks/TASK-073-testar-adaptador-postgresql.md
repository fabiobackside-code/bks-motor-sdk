---
relacionada: [ADR-015, ADR-035, ADR-039, ADR-052, ADR-053, ADR-054]
---
# Task — TASK-073: Testar o adaptador PostgreSQL

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Resolve e Apply no banco
**Agente:** implementador
**Dependências:** TASK-072 e TASK-061
**Status:** Concluída em 2026-11-23, em vermelho: `0 Aviso(s) · 0 Erro(s)`,
`total: 406 · falhou: 20 · ignorados: 0`. Dezoito são os testes novos, que caem porque o `AddBksEngine` não
registra as portas PostgreSQL; os outros dois são o `Cancel` do cenário 58, à espera da TASK-078. O teste
de nome de banco em tipo público do cenário 9 já passa. Os testes chamam as portas pelo escopo da sessão,
pelo membro `internal` `BksSession.Services`; a TASK-074 precisa servir a conexão da sessão às portas
nesse escopo. O cenário 17 conta os comandos pelo `ActivitySource` do Npgsql. No cenário 39, a chave em 1
prova que o `Cancel` não rodou, porque a etapa 2 do log a levaria a 3.

---

## Contexto

O adaptador PostgreSQL implementa as três portas internas: leitura do catálogo, runner da `spt` e
armazenamento da chave. A leitura do catálogo traz `writes_log`, `uses_idempotency` e `rule_in_spt` na
mesma consulta da linha ativa. As regras são as 6, 14, 15, 50 a 58 e 79 da FEAT (especificação de
feature). Os testes são de integração, sobre a base com o esquema, a demonstração e as `spt` de teste da
TASK-061. Toda linha de catálogo que o teste grava declara as três colunas.

## Instrução

- **Cenário 9:** sem a propriedade `Database`, as portas resolvem as implementações PostgreSQL.
- **Cenário 17:** a linha ativa, inativa e ausente do catálogo, com o `50101`; e o segundo bloco, as três
  colunas lidas como gravadas, num comando só.
- **Cenário 18:** os três `spt_name` da tabela, com o `50102` e nenhum `CALL`.
- **Cenário 38:** a `spt` inexistente, com o `50103` e o nome na mensagem.
- **Cenário 39:** `spt_test_sleep` com `timeout_seconds` 1 e 0.
- **Cenário 40:** as três linhas da tabela, com tipo, código, origem e reportável.
- **Cenário 41:** `spt_test_no_confirm_block` confirma.
- **Cenário 43:** o runner chamado direto, com o resultado completo e o contexto intacto.
- **Cenário 44:** depois do `DisposeAsync`, a conexão `Closed` e ociosa no `pg_stat_activity`.
- **Borda `E8`:** catálogo com a porta do banco fechada.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Internal/Database/PostgreSql/CatalogReaderTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Database/PostgreSql/SptRunnerTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Database/PostgreSql/ErrorMappingTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Database/PostgreSql/ConnectionLifetimeTests.cs` — criar

## Critério de aceite

Os testes novos falham por falta das implementações PostgreSQL das três portas.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes escritos como teste, em vermelho: 9, 17,
      18, 38, 39, 40, 41, 43 e 44; borda `E8`
- [x] Os testes que já existiam seguem verdes
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
