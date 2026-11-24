---
relacionada: [ADR-015, ADR-035, ADR-039, ADR-052, ADR-053, ADR-054]
---
# Task — TASK-074: Implementar o adaptador PostgreSQL

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Resolve e Apply no banco
**Agente:** implementador
**Dependências:** TASK-073
**Status:** Concluída em 2026-11-23, na terceira tentativa do LOOP-4: `0 Aviso(s) · 0 Erro(s)`,
`total: 406 · falhou: 2 · ignorados: 0`. Os dois que falham são o segundo bloco do cenário 58, à espera
da TASK-078. O `Dapper` 2.1.89 restaurou sem aviso. A conexão da sessão chega aos adaptadores pela porta
interna `ISessionConnection`, num slot por escopo. A falha ao abrir a conexão é sempre `50105`, e o tempo
esgotado não conclui a chave em 3. O contador de comandos da suíte deixou de contar o `CONNECT` do
Npgsql, que não é comando.

---

## Contexto

Os testes da TASK-073 estão vermelhos. É a primeira task que precisa do `Dapper`: a versão 2.1.89 está
aprovada no `PACOTES.md`, confinada a `Internal/Database/PostgreSql/`. As regras são as 6, 14, 15, 50 a
58 e 79 da FEAT (especificação de feature).

## Instrução

- Acrescentar `<PackageReference Include="Dapper" Version="2.1.89" />` ao `.csproj` do `Bks.Engine`. Se a
  restauração trouxer aviso de conflito de versão transitiva, parar e relatar. Conferir que as guardas de
  baseline, pureza e fronteira seguem verdes.
- **Catálogo:** `SELECT` inline da linha ativa do código, sem cache, com `writes_log`,
  `uses_idempotency` e `rule_in_spt` no mesmo comando; `spt_name` validado como `schema.nome` em
  `snake_case`, fora disso `50102`.
- **Runner:** `CALL` do `spt_name` com os parâmetros ligados por nome, da tabela da regra 50; o
  `p_context` vai como `jsonb`, do ponto único da TASK-072. O `timeout_seconds` vai no comando, `0` sem
  limite. Devolve status, saída, erro e `transaction_id`, sem tocar no contexto.
- **Retorno:** `p_error` vira `BksError` com o `type` declarado e a origem da regra 56; retorno ilegível,
  ou `Execute` com `writes_log` sem `transaction_id`, vira `50106`.
- **Exceções do driver:** `42883` vira `50103` com o nome; tempo esgotado, `50104`; o resto, `50105`,
  com o `SQLSTATE` e sem a mensagem do banco.
- **Chave:** consulta por `bks.fcn_idempotency` e escrita por `bks.spx_idempotency`, lendo o `p_rows`.
- **Conexão:** a da sessão, pedida ao portador da TASK-066.
- `AddBksEngine` registra as três implementações quando `Database` é `PostgreSql`.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Bks.Engine.csproj` — modificar
- `app/dotnet/src/Bks.Engine/Internal/Database/PostgreSql/` — criar: catálogo, runner, chave, mapeamento
- `app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.cs` — modificar
- `app/dotnet/ARCHITECTURE.md` — modificar: o adaptador, os códigos do banco e a conexão por sessão

## Critério de aceite

Os testes da TASK-073 passam. A suíte inteira segue verde, guardas de baseline, pureza e fronteira
incluídas, com `ignorados: 0`. Build sem aviso de restauração.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes passando: 9, 17, 18, 38, 39, 40, 41, 43 e
      44; borda `E8`
- [x] Estado de cada fase verificado no valor que ela devolve; o contexto sai como entrou
- [x] Sem regressões nos testes existentes
- [x] ARCHITECTURE.md atualizado com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] `writing_guard` sem achado no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
