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
**Status:** Concluída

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

- [x] Documentação criada/modificada conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 25, na inspeção
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Task marcada como Concluída neste arquivo, com a guarda de escrita e os testes

---

## Status

Concluída. Guarda de escrita: `writing_guard.py`, do plugin `bks` (`hooks/scripts/`), rodada nos quatro arquivos
antes e depois da edição. O repositório não tem script próprio; o `.claude/` só traz `settings.local.json`.

```
python writing_guard.py app/dotnet/README.md app/dotnet/ARCHITECTURE.md app/sql/README.md app/dotnet/samples/Bks.Engine.Sample.Api/README.md
0 achado(s) em 4 arquivo(s).
```

Na linha de base havia três achados, os três corrigidos: duas frases acima de 40 palavras (`ARCHITECTURE.md` e README do
exemplo) e a sigla FEAT sem definição no `ARCHITECTURE.md`.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 897 · falhou: 0 · concluído com êxito: 897 · ignorados: 0`

## Resultado

- `app/dotnet/README.md`: nova seção com as quatro rotas, a tabela de estados com as actions permitidas, o que
  cada estado significa e o `Pending` que nunca volta. A recuperação ganhou a apuração, o cabeçalho, o gravado e os
  passos, e a limitação da linha sem chave em destaque. O encerramento ganhou o quando encerrar, o fluxo do worker e a
  `spt` atrasada. O estorno ganhou os quatro passos para registrar um código de estorno e a autorização.
- `app/dotnet/ARCHITECTURE.md`: tabela de códigos com `40011` ampliado e `60706`, `60707` e `60708` (os `60600` a
  `60603` foram para antes dos `607xx`); as três tabelas da apuração do estado e a das actions; a guarda contra a `spt`
  atrasada em duas metades; a limitação sem chave sem apelo à FEAT.
- `app/sql/README.md`: seção nova sobre as colunas da chave, a recuperação pela chave, a guarda da etapa 1 e o
  `p_close_unlogged`; o NSU definido no primeiro uso; a tabela de pontos deixou de dizer "oito".
- `app/dotnet/samples/Bks.Engine.Sample.Api/README.md`: conferido, já cobria o fluxo; só uma frase longa foi partida.

Tabela de saltos conferida contra o `ExecutionPathTests`: o teste compara só a tabela do `ExecuteAsync`. As das
rotas novas foram conferidas imprimindo a pilha de cada rota, com o teste alterado e depois restaurado: recuperação
com cinco métodos, encerramento com seis, estorno com seis e decisões com sete, iguais às tabelas do documento.

