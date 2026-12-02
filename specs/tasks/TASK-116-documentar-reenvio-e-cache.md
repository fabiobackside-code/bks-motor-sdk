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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 27, 28 na inspeção
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
