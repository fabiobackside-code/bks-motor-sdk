---
relacionada: [ADR-039, ADR-041, ADR-053]
---
# Task — TASK-069: Testar o contrato da mensagem

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Hydrate — o contrato
**Agente:** implementador
**Dependências:** TASK-068
**Status:** Concluída em 2026-11-23, em vermelho pelo motivo certo, na segunda tentativa do LOOP-4:
`0 Aviso(s)`, `total: 351 · falhou: 4`. O cenário 4 passa; os quatro casos do cenário 20 falham porque o
núcleo ainda não confere o contrato. O ponto de troca é `IContractMatcher.Match(inputSchema, bodyType)`,
em `Internal/Contract/`, que devolve os erros do batimento, vazio no sucesso. A memoização por código,
versão e tipo fica fora dele, para o contador do teste ver só as rodadas reais

---

## Contexto

O `input_schema` do catálogo confere o payload que vai à `spt`, a mensagem de `ToInputMessage`. O
batimento confere o tipo do corpo da mensagem contra o schema, uma vez por código, versão e tipo; a
validação de instância roda a cada execução, com `NJsonSchema`, no draft-07. São as regras 16 a 22 da
FEAT (especificação de feature).

A contagem das rodadas do batimento precisa de um ponto de troca interno. Esta task o define: o batimento
é um serviço interno registrado no contêiner, que o teste envolve com um contador. Não há ramo de
produção só para teste.

## Instrução

- **Cenário 4**, arquitetura: `NJsonSchema` e `Newtonsoft.Json` aparecem só em `Internal/Contract/`.
- **Cenário 20**, unitário, com o catálogo dublado: os três corpos da tabela, com `40004` nos dois
  primeiros e o batimento passando no terceiro; e a contagem de uma rodada em duas execuções.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/ContractConfinementTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Contract/ContractMatchTests.cs` — criar

## Critério de aceite

O cenário 20 falha porque o núcleo ainda não confere o contrato. O cenário 4 passa já agora, sem o
pacote no projeto, e precisa seguir verde quando ele entrar.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes escritos como teste: 4 e 20; o 20 em
      vermelho
- [x] Os testes que já existiam seguem verdes
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
