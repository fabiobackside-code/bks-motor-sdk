---
relacionada: [ADR-039, ADR-041, ADR-053]
---
# Task — TASK-082: Cumprir as metas do parecer NQuantic

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-081
**Status:** Pendente

---

## Contexto

Os testes da TASK-081 estão vermelhos. Esta task escreve o caminho salto a salto e corrige o que passar
dos tetos, pelas regras 70 e 71 da FEAT (especificação de feature). O comportamento não muda.

## Instrução

- Escrever no `ARCHITECTURE.md` a seção do caminho de `ExecuteAsync` ao driver, um salto por linha, com
  o que cada salto acrescenta. Nenhum salto só repassa.
- Se houver mais de sete saltos, ou um salto que só repassa, juntar ou reorganizar até cumprir.
- Partir o método do runner ou do batimento que passar de 30 linhas, sem mudar o comportamento.

## Arquivos a criar ou modificar

- `app/dotnet/ARCHITECTURE.md` — modificar: o caminho salto a salto
- `app/dotnet/src/Bks.Engine/Internal/` — modificar, se algum teto for passado

## Critério de aceite

Os testes da TASK-081 passam. A suíte inteira segue verde, com `ignorados: 0`.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes passando: 48 e 49
- [ ] Sem regressões nos testes existentes
- [ ] ARCHITECTURE.md atualizado com o que esta task produziu
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] `writing_guard` sem achado no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo
