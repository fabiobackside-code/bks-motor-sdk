---
relacionada: [ADR-049, ADR-050, ADR-052]
---
# Task — TASK-053: Escrever o template da spt

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-052
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

Os testes da TASK-052 estão vermelhos. Entra o template normativo das regras 18 a 22 da FEAT (especificação de feature) do esquema, com o objeto `spt_template`.

O bloco com `EXCEPTION` cobre a etapa 1 do registro, o negócio e a etapa 2, e desfaz até o começo dele: falha em qualquer ponto não deixa log nem mudança na chave. O `COMMIT` fica fora, porque o PostgreSQL não aceita `COMMIT` dentro de bloco com `EXCEPTION` (regra 22).

Com `c_persists` verdadeiro, `Execute`, `Confirm` ou `Cancel` sem o bit `16` recusam com `Infrastructure` `50600`, "A transação persiste, mas a chamada não traz o registro.", e nada é gravado; `Validate` sozinho passa (regra 21). O registro só roda com o bit `16` e um bit de transição. A action `0` e o bit `16` sozinho são no-op: `p_status` 0, nada gravado (regra 20).

## Instrução

Escrever `templates/spt_template.sql` como `PROCEDURE spt_template`, com a assinatura da regra 19 ligada por nome e os blocos da regra 20 na ordem, cada um aberto pelo marcador que a TASK-052 lê. O bloco com `EXCEPTION` envolve do registro, etapa 1, ao registro, etapa 2; o `COMMIT` vem depois dele. Marcar com comentário curto os pontos onde quem escreve a `spt` põe o negócio.

O arquivo fica fora da instalação: o kit da TASK-044 não lê `templates/`. Trazer ao `app/sql/README.md` o roteiro de uma `spt` nova a partir do template.

## Arquivos a criar ou modificar

- `app/sql/postgresql/templates/spt_template.sql` — criar
- `app/sql/README.md` — modificar: o roteiro de uma `spt` nova

## Critério de aceite

Fazer passar os testes da TASK-052, com a suíte inteira verde e `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes passando: Cenário 19
- [x] Sem regressões nos testes existentes
- [x] `app/sql/README.md` e `app/dotnet/ARCHITECTURE.md` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção, também nos `--` do SQL: contrato e guarda, até cinco linhas por bloco, sem marca de severidade; o porquê no `README.md` de `app/sql/`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 253 · falhou: 0 · concluído com êxito: 253 · ignorados: 0
writing_guard app/sql/README.md app/dotnet/ARCHITECTURE.md → 0 achado(s)
```

Conferido à mão num `postgres:18-alpine` temporário, com a instalação e o template aplicados: o template
compila; `Execute | Register` grava a linha `P` e faz o `COMMIT`; `Execute` sem o bit `16` devolve `50600`.

## Decisões de forma tomadas aqui

- A recusa de negócio preenche `p_status` e `p_error` e lança exceção; o `EXCEPTION` desfaz o bloco e
  mantém a recusa, porque variável de PL/pgSQL não volta no desfazer.
- A falha que não preencheu `p_status` vira `Infrastructure` `50500`, com o `SQLSTATE` e sem a mensagem do
  banco. O código `50500` foi aprovado pelo autor em 2026-11-17 e está no item 8 do ADR-052.
- A guarda da etapa 1 que devolve `p_rows = 0` encerra a `spt` sem erro e sem gravar: a chamada repetida
  devolve o desfecho, não uma recusa.
