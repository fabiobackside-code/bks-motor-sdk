---
relacionada: [ADR-039, ADR-047, ADR-053]
---
# Task — TASK-064: Testar a composição da transação

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-063
**Status:** Concluída em 2026-11-23, em vermelho pelo motivo certo, na primeira tentativa do LOOP-4. Sem o
teste novo, `total: 328 · falhou: 2`: só as guardas de vocabulário e de superfície aprovada. Com ele, o
build para em `CS0246`, pela falta do `BksTransactionBuilder<,,>`. O motor ainda não tem porta interna de
conexão para dublar. O cenário 5 conta as chamadas a um `IBksSecretProvider` dublado: a conexão sempre
lê o segredo antes de abrir, e zero leitura prova zero conexão. Quando a porta de conexão nascer, o
teste pode contar nela

---

## Contexto

O consumidor registra cada código com `AddBksTransaction<TIn, TEnvelope, TOut>(code, configure)`,
encadeado em `AddBksEngine`, e troca a porta de autorização com `AddBksAuthorizer<T>()`. É o que dizem as
regras 1 a 4 e 8 da FEAT (especificação de feature). Composição errada lança `BksCompositionException` na
subida, com o código; a composição não faz I/O.

## Instrução

- Acrescentar ao `docs/canonical/VOCABULARIO.md` `BksTransactionBuilder<TIn, TEnvelope, TOut>` como
  `entregue`. Acrescentar à lista aprovada os membros dele, `AddBksTransaction` e `AddBksAuthorizer<T>`.
- **Cenário 5:** com `AddBksEngine`, `AddBksTransaction` da nota e a string de conexão numa porta onde
  nada escuta, o contêiner é construído e `IBksSessionFactory` é resolvida sem exceção. Nenhuma conexão
  aberta: uma porta interna de conexão dublada não registra chamada.
- **Cenário 6:** os três registros errados da tabela do cenário, cada um lançando
  `BksCompositionException` com `"SAMPLE.NOTE"` na mensagem.

## Arquivos a criar ou modificar

- `docs/canonical/VOCABULARIO.md` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/Hosting/AddBksTransactionTests.cs` — criar

## Critério de aceite

Os testes novos e as guardas de vocabulário e de superfície aprovada falham pela ausência do builder e
dos dois métodos.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes escritos como teste, em vermelho: 5 e 6
- [x] Os testes que já existiam seguem verdes, salvo as duas guardas que leem os documentos alterados
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
