---
relacionada: [ADR-021, ADR-041, ADR-052, ADR-053, ADR-054]
---
# Task — TASK-086: Documentar a execução

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Documentação
**Padrão:** `[ALT-4]` UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-082, TASK-084 e TASK-085
**Status:** Concluída em 2026-11-24, na primeira tentativa do LOOP-4. Build com `0 Aviso(s) · 0 Erro(s)`;
testes com `total: 458 · falhou: 0 · ignorados: 0`; `writing_guard` com `0 achado(s) em 4 arquivo(s)`.

O cenário 53 foi conferido por inspeção. O `README.md` de `app/dotnet/` já trazia o registro, o executor que
grava, a consulta, as três colunas, o `ExecuteAsync` e a compensação, das TASKs anteriores, e não mudou. O
`ARCHITECTURE.md` ganhou a tabela dos códigos da transação, com causa e onde olhar, e o porquê da
configuração pelo catálogo e da chave antes do `Execute`. O caminho salto a salto já estava lá, conferido
pelo `ExecutionPathTests`, e o contexto imutável e a compensação já tinham o porquê. O `README.md` de
`app/sql/` ganhou a seção do que o esquema `1.0.0` traz para a transação. O da API de exemplo é o da
TASK-084. Nenhum README cita ADR nem código de spec.

---

## Contexto

As TASKs 060 a 084 escreveram cada uma a sua parte do `README.md` e do `ARCHITECTURE.md` de `app/dotnet/`
e do `README.md` de `app/sql/`. Esta consolida, pelos critérios de aceite 69 a 72 da FEAT (especificação
de feature). Os README não citam ADR nem código de spec; o `ARCHITECTURE.md` cita.

## Instrução

- **`app/dotnet/README.md`:** o registro por código; um executor que grava só com `ApplyRuleAsync`; uma
  consulta cujo `ApplyRuleAsync` só devolve a validação; as três colunas do catálogo e o que cada uma
  muda; a chamada de `ExecuteAsync`, com a chave quando o código tem idempotência; e a compensação feita
  pela base. Cada um no roteiro situação, o que fazer, o que o motor faz, exemplo e limite.
- **`app/dotnet/ARCHITECTURE.md`:** o caminho de `ExecuteAsync` ao driver, conferido contra o código; a
  tabela dos códigos da 4a com causa e onde olhar; e o porquê do contexto imutável, da base única, do
  bit, da `[20]` e da regra pela linha do catálogo, da chave antes do `Execute` e da compensação.
- **`app/sql/README.md`:** as mudanças do esquema e o que elas mudam para quem escreve uma `spt` e para
  quem preenche o catálogo.
- **Cenário 53**, inspeção: ler os quatro documentos contra a lista do cenário e rodar o `writing_guard`.

## Arquivos a criar ou modificar

- `app/dotnet/README.md` — modificar
- `app/dotnet/ARCHITECTURE.md` — modificar
- `app/sql/README.md` — modificar

## Critério de aceite

Os quatro documentos do cenário 53 com o conteúdo listado, sem ADR nem código de spec nos README, e o
`writing_guard` sem achado nos quatro. `dotnet build` sem aviso; `dotnet test` verde, com
`ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes conferidos por inspeção: 53
- [x] Sem regressões nos testes existentes
- [x] README.md e ARCHITECTURE.md atualizados com o que a especificação de feature produziu
- [x] `writing_guard` sem achado nos quatro documentos
- [x] Task marcada como Concluída neste arquivo
