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
**Status:** Concluída em 2026-12-02, na primeira tentativa do LOOP-4. Por decisão do autor nesta sessão, o
porquê do SQL foi para a § 10 do `app/dotnet/ARCHITECTURE.md`, onde a arquitetura do esquema já mora, e
não para um `app/sql/ARCHITECTURE.md` novo; o TEST ganhou a nota no cenário 87. No `ARCHITECTURE.md` do
motor: o texto do caminho diz oito saltos, um por método, como a tabela que o `ExecutionPathTests`
confere; a tabela de códigos ganhou a coluna da constante de `BksErrorCodes` e a linha do `50203`; a
seção 3 passou a doze guardas, com a de código por constante e a de `ConfigureAwait`. A causa `50203` e a
compensação da exceção depois do `Execute` já estavam descritas desde as TASKs 092 e 098. No `README.md`:
sem o aviso de estado, a Stack com as versões do `.csproj`, o tratamento do `40008` pela constante, o
`50203` na compensação e doze guardas. Todo membro de `TransactionTelemetry` tem a documentação XML
dele, a de `TagRefusal` inclusive. As notas de redação entraram nos `ADR-056` e `057`, e o cenário 95 do
TEST passou de `62205` a `62905`, o código que a suíte usa. O `writing_guard` dá 0 achado nos três
documentos vivos; nos dois ADRs ele acusa o número de ADR no próprio ADR, o padrão do arquivo. Build com
`0 Aviso(s) · 0 Erro(s)`; testes com `total: 644 · falhou: 0 · ignorados: 0`.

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes: 87 e a parte das notas de redação do 88
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
