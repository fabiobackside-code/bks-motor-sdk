---
relacionada: [ADR-003, ADR-049, ADR-051]
---
# Task — TASK-142: Documentar a recuperação, o encerramento e o estorno

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Documentação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Document
**Agente:** documentador
**Dependências:** TASK-141
**Status:** Pendente

---

## Contexto

`README.md` e `ARCHITECTURE.md` são item de pronto. Regra 39 e critério `CA-26` da especificação de
feature.

## Instrução

- `README.md` do motor: as quatro rotas, o estado devolvido, as actions permitidas, quando encerrar uma
  chave, como registrar um código de estorno e a limitação da linha sem chave.
- `ARCHITECTURE.md` do motor: a apuração do estado, a guarda contra a `spt` atrasada, a conferência da
  original antes da `spt`, os cinco códigos na tabela de códigos e a tabela de saltos conferida.
- README do SQL: as colunas da chave, a recuperação pela chave, a guarda da etapa 1 e o NSU (número sequencial único) no contexto.
- Rodar a guarda de escrita nos quatro arquivos e colar o resultado no Status.

## Arquivos a criar ou modificar

- app/dotnet/README.md — modificar
- app/dotnet/ARCHITECTURE.md — modificar
- app/sql/README.md — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/README.md — conferir

## Critério de aceite

Os quatro arquivos cobrem o que a instrução lista; a guarda de escrita não acha nada; a suíte segue verde.

## Definição de pronto

- [ ] Documentação criada/modificada conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 25, na inspeção
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Task marcada como Concluída neste arquivo, com a guarda de escrita e os testes
