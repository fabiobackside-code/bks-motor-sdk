---
relacionada: [ADR-049, ADR-050, ADR-052]
---
# Task — TASK-056: Testar a spt de demonstração

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-051 e TASK-053; paralelizável com as TASKs 054 e 055
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

A demonstração trabalha sobre `bks_sample.note` e segue o template (regra 23 da FEAT (especificação de feature) do esquema). A `spt_sample_note` grava, com `c_persists := true`; a `spt_sample_note_reversal` estorna pela `spx_reverse_transaction`; a `spt_sample_note_read` consulta, com `c_persists := false`. A `spt` que persiste recusa `Execute`, `Confirm` ou `Cancel` sem o bit `16` com `50600` (regra 21). O bloco com `EXCEPTION` cobre o registro e o negócio: uma falha não deixa nota, log nem chave escritos (regra 22).

Os campos do `p_payload`: `text` na `spt_sample_note`; `original_transaction_id` na `spt_sample_note_reversal`; `transaction_id` na `spt_sample_note_read`.

## Instrução

Escrever, em vermelho, os testes da `spt` de demonstração, com o kit da TASK-044 aplicando também `samples/`. A chave de partida com estado 1 é registrada pelo teste com `spx_idempotency`. As chamadas são por `CALL`, com a conexão sem transação aberta. Cada teste confere a nota, o log e a chave depois da chamada; os de recusa conferem que ficaram como estavam, trilha incluída.

Entradas que as decisões de 2026-11-17 fixam:

- cenário 16, terceiro caso: `Execute | Register`, sem `Validate`, e `p_payload` sem o campo `text`. O não nulo da nota falha dentro do bloco com `EXCEPTION`. O teste confere `p_status` diferente de 0 e que nem nota, nem log, nem mudança na chave ficaram;
- borda `E3`: dois casos, action `0` e action `16` sozinha; nos dois, `p_status` 0 e nada gravado;
- cenário 18: a original vai em `original_transaction_id`;
- cenário 21, segundo caso: a nota vai em `transaction_id`.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Sql/SampleNoteTests.cs` — criar: cenários 16 e 17; bordas `E2`, `E3` e `E13`
- `app/dotnet/tests/Bks.Engine.Tests/Sql/SampleReversalTests.cs` — criar: cenário 18
- `app/dotnet/tests/Bks.Engine.Tests/Sql/RegisterBitTests.cs` — criar: cenário 21; borda `E14`

## Critério de aceite

Ter os três casos do cenário 16, os dos cenários 17, 18 e 21, os dois da borda `E3` e um por borda restante, todos falhando porque `samples/` não existe.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes escritos como teste, em vermelho: Cenários 16, 17, 18 e 21; bordas `E2`, `E3`, `E13` e `E14`
- [x] Os testes que já existiam seguem verdes; os novos falham por falta dos scripts até a TASK-057
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 283 · falhou: 12 · concluído com êxito: 271 · ignorados: 0
```

Os 12 que falham são os desta TASK: oito em `SampleNoteTests`, um em `SampleReversalTests` e três em
`RegisterBitTests`. Todos caem em `3F000` ou `42P01`, porque o schema `bks_sample` não existe. Os testes
de "nada gravado" comparam a nota, o log, a chave e a trilha inteiros antes e depois da chamada.

## O que os testes fixam para a TASK-057

- A `spt` é chamada com a assinatura do template, por nome, e a linha de saída traz `p_transaction_id`,
  `p_payload_out`, `p_error` e `p_status`.
- A `spt_sample_note_read` devolve em `p_payload_out` um objeto com o campo `text` da nota.
- A `spt_sample_note_reversal` recebe a original em `original_transaction_id` também no `Cancel`, e o
  estorno é achado pelo `p_transaction_id`.
