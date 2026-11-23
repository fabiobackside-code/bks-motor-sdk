---
relacionada: [ADR-017, ADR-023, ADR-053, ADR-054]
---
# Task — TASK-068: Implementar a entrada de ExecuteAsync, a autorização e a chave

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Authorize, Resolve e Hydrate — até o contexto montado
**Agente:** implementador
**Dependências:** TASK-067
**Status:** Concluída em 2026-11-23, na primeira tentativa do LOOP-4: `0 Aviso(s)`, `total: 346 · falhou: 0 ·
ignorados: 0`. O núcleo é `CompleteExecution`, em `Internal/Pipeline/`; depois do contexto, devolve
`Infrastructure` `50002` até a TASK-070 ligar a fábrica do envelope. O `AddBksEngine` ainda não registra a
leitura do catálogo: sem ela, a sessão falha ao resolver a porta, fora da guarda do núcleo, até a TASK-074
registrar o adaptador PostgreSQL

---

## Contexto

Os testes da TASK-067 estão vermelhos. Entra o núcleo de execução do modo completo até o contexto
montado, pelas regras 7 a 14, 23, 63, 65, 66 e 79 da FEAT (especificação de feature). As fases seguintes
do núcleo entram nas TASKs 070 e 072.

## Instrução

- `ExecuteAsync` em `IBksSession`, com a chave `string?`; a implementação da sessão entrega a chamada ao
  núcleo de `Internal/Pipeline/`. A resolução do executor no escopo fica em `Internal/Session/`.
- Ordem: registro do código (`40002`) e tipos (`40003`); marca de chamada em curso (`40009`);
  autorização; leitura do catálogo pela porta interna, com as três colunas; a chave; o
  `BksTransactionContext` da regra 10.
- A chave: no código com `uses_idempotency`, nula ou vazia recusa com `40007`, sem chamar a fábrica do
  envelope, a porta da chave nem o runner. No código sem idempotência, a chave informada não é lida, e o
  contexto a leva nula.
- A recusa da porta vira `Security` `70002`, um código só. Exceção do autorizador vira `50002`;
  `OperationCanceledException` propaga.
- Toda falha ganha o `Business` padrão das options, salvo quando já traz um `Business`. A fonte do erro
  vem de `CallerMemberName` e `CallerFilePath`.
- O span `bks.transaction.execute`, com `bks.transaction.code` e `bks.channel`, recebe um evento
  `bks.error` por erro da falha e o motivo da recusa de autorização, sem valor sensível. Os nomes vão a
  `BksDiagnostics`; o do motivo é `AuthorizationRefusalTag = "bks.authorization.refusal"`, no padrão de
  `IdentityRefusalTag`.
- A marca de chamada em curso é solta no fim da chamada, com sucesso, falha ou exceção.

Depois do contexto montado, o núcleo devolve, nesta task, o ponto em que a TASK-070 continua: a fábrica
do envelope.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Sessions/IBksSession.cs` — modificar
- `app/dotnet/src/Bks.Engine/Internal/Session/BksSession.cs` — modificar
- `app/dotnet/src/Bks.Engine/Internal/Pipeline/` — criar: o núcleo de execução e os erros desta fase
- `app/dotnet/src/Bks.Engine/Internal/Ports/` — modificar: a linha do catálogo com as três colunas
- `app/dotnet/src/Bks.Engine/Diagnostics/BksDiagnostics.cs` — modificar: o span da operação e o atributo
  do motivo
- `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` — modificar: as constantes novas
- `app/dotnet/README.md` — modificar: chamar `ExecuteAsync` e quando a chave é obrigatória
- `app/dotnet/ARCHITECTURE.md` — modificar: a ordem da entrada, a chave depois do catálogo e os códigos
  desta fase

## Critério de aceite

Os testes da TASK-067 passam. A suíte inteira segue verde, com `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes passando: 11, 12 e 14; bordas `E10`,
      `E11`, `E13`, `E14` e `E18`
- [x] Estado de cada fase verificado no valor que ela devolve; o contexto sai como entrou
- [x] Sem regressões nos testes existentes
- [x] `PublicApi/Bks.Engine.publicapi.txt` bate com o código
- [x] README.md e ARCHITECTURE.md atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] `writing_guard` sem achado no `README.md` e no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
