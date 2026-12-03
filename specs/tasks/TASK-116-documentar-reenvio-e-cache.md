---
relacionada: [ADR-040, ADR-048, ADR-054]
---
# Task — TASK-116: Documentar o reenvio e o cache

**Feature:** reenvio e cache, `specs/features/FEAT-idempotencia-replay-cache.md`
**Test Spec:** `specs/tests/TEST-idempotencia-replay-cache.md`
**Índice:** `specs/tasks/INDEX-idempotencia-replay-cache.md`
**Projeto:** bks-motor-sdk
**Tipo:** Documentação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Document — README e ARCHITECTURE
**Agente:** implementador
**Dependências:** TASK-114 e TASK-115
**Status:** Concluída em 2026-12-03. O README do motor ganhou a seção "Reenvio e cache": a tabela do
reenvio, o `40010`, o `40008` da corrida e do outro código, a chave como responsabilidade de quem a gera
(regra 42), o registro do cache crítico e não crítico, o contrato e a suíte de conformidade, e os atributos
novos na telemetria. O `ARCHITECTURE.md` ganhou a divisão entre chave e log, a etapa com a tabela de
desfechos, o `IdempotencyCacheProbe`, a tabela de códigos com `40010` e `50301`, os atributos do
`bks.idempotency.check` e o motivo de a mensagem do cache não ir ao span. O README do SQL descreve as cinco
colunas da `bks.fcn_idempotency` e o `DROP FUNCTION` do script. A guarda de escrita deu `0 achado(s)` nos
quatro documentos tocados. Build com `0 Aviso(s) · 0 Erro(s)`; testes com `total: 711 · falhou: 0`.

---

## Contexto

O que o consumidor precisa saber do reenvio e do cache fica nos documentos vivos. Regras 30, 37 da especificação de feature.

## Instrução

- `app/dotnet/README.md`: o reenvio, o `40010`, o `40008` da corrida e do outro código, como registrar o cache, crítico e não crítico, e a suíte de conformidade.
- `app/dotnet/ARCHITECTURE.md`: a divisão entre chave e log, a etapa da chave, a tabela de códigos com `40010` e `50301`, os atributos de telemetria e por que a mensagem do cache não vai ao span.
- `app/sql/README.md`: o código no retorno da função.
- README do motor: a chave é de quem a gera e a encaminha; ela precisa ser imprevisível e própria de quem a usa, porque o motor não a prende ao usuário (regra 42).
- Revisor de escrita com zero achados nos documentos tocados.

## Arquivos a criar ou modificar

- app/dotnet/README.md — modificar
- app/dotnet/ARCHITECTURE.md — modificar
- app/sql/README.md — modificar

## Critério de aceite

Os documentos descrevem o comportamento entregue; o revisor de escrita não acusa nada.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 27, 28 na inspeção
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
