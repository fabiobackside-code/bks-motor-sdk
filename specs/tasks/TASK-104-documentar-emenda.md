---
relacionada: [ADR-041, ADR-056, ADR-057, ADR-059, ADR-060]
---
# Task — TASK-104: Documentar a emenda

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Documentação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-103
**Status:** Pendente

---

## Contexto

README e ARCHITECTURE são item de DoD. A emenda muda a superfície, a compensação e os códigos, e o backlog aponta trechos do `ARCHITECTURE.md` e do `README.md` que já divergem do código. Regras 102 a 105 da especificação de feature (FEAT).

## Instrução

- `app/dotnet/ARCHITECTURE.md`: o texto e a tabela do caminho de `ExecuteAsync` com o mesmo número de saltos, conferido no código. A causa `50203` no lugar do `Business` padrão. A tabela de códigos com o `50203` e a constante de cada código. A compensação da exceção depois do `Execute`.
- `app/dotnet/README.md`: sem o aviso de estado; a seção Stack com `NJsonSchema` 11.6.1 e `Dapper` 2.1.89; um exemplo de tratamento de código pela constante.
- A documentação XML de `TransactionTelemetry` sobre o membro que descreve, e a de `TagRefusal`.
- `ARCHITECTURE.md` e `README.md` de `app/sql/`: a ausência de chave estrangeira entre a chave e a trilha e o porquê; a limpeza conjunta; os dois porquês da TASK-053; o porquê do `jsonb_build_object` sem função própria.
- As notas de redação: na decisão da fonte da `spt`, a forma por fábrica `internal` nomeada; na do `50203`, o caminho `info_cancel -> 'input' -> 'error' ->> 'code'` onde o log guarda o código.
- Passar o `writing_guard` nos arquivos.

## Arquivos a criar ou modificar

- app/dotnet/ARCHITECTURE.md e app/dotnet/README.md — modificar
- app/sql/ARCHITECTURE.md e app/sql/README.md — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionTelemetry.cs — modificar, só a documentação XML
- as duas decisões em `decisions/`, a da fonte da `spt` e a do `50203` — modificar, só a nota de redação

## Critério de aceite

Os cenários 87 e 88 passam por inspeção, conferidos contra o código.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes: 87 e a parte das notas de redação do 88
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
