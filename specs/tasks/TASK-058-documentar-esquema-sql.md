---
relacionada: [ADR-049, ADR-050, ADR-051, ADR-052]
---
# Task — TASK-058: Documentar o esquema SQL

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Documentação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-055 e TASK-057
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

O `README.md` de `app/sql/` e o `ARCHITECTURE.md` de `app/dotnet/` fecham a FEAT (especificação de feature) do esquema, pelos critérios de aceite 23 e 24. As TASKs 045 a 057 escreveram cada uma a sua parte; esta consolida. O porquê de cada tabela e rotina vai para o `README.md` de `app/sql/`, porque o `COMMENT ON` diz só o que é (regra 6). Os README não citam ADR nem código de spec.

## Instrução

Consolidar o `app/sql/README.md` com:

- a ordem de instalação, com o que roda à parte (`samples/` e `verify/`);
- a versão `1.0.0` e a regra de `migrations/`;
- a posse das tabelas: o que é do motor e o que o consumidor pode criar, como índice sobre o `context`;
- a regra que o serviço de retenção respeita, fora do motor;
- o roteiro de uma `spt` nova a partir do template, com o bloco com `EXCEPTION` cobrindo registro e negócio, e o no-op da action sem transição.

Consolidar no `app/dotnet/ARCHITECTURE.md` a seção do esquema, com o porquê de cada item:

- as tabelas e a tradução do estado da chave;
- as duas etapas do log, com a máscara inteira em `p_action` e o `p_output` como dados brutos do `Confirm`;
- a marca de estorno, com o desfazer silencioso por outro estorno e o `source` do erro;
- por que gravar numa chave concluída é exceção, e não recusa.

No `app/dotnet/README.md`, acrescentar que o `dotnet test` precisa de Docker para a suíte de `Sql/`, com a imagem `postgres:18-alpine`, e onde ficam os scripts. Rodar o `writing_guard` nos três arquivos.

## Arquivos a criar ou modificar

- `app/sql/README.md` — modificar
- `app/dotnet/ARCHITECTURE.md` — modificar
- `app/dotnet/README.md` — modificar: Docker no `dotnet test` e o lugar dos scripts

## Critério de aceite

Os três arquivos com o conteúdo listado, sem código de spec nos README e com o `writing_guard` sem achado. `dotnet build` com `0 Aviso(s)` e `0 Erro(s)`; `dotnet test` verde, com `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] `dotnet build` com `0 Aviso(s)` e `0 Erro(s)`
- [x] `dotnet test` verde, guardas e integração incluídas, `ignorados: 0`
- [x] Cenários do `TEST-esquema-sql.md` correspondentes passando: Cenário 20, e a suíte inteira dos cenários 1 a 21
- [x] Sem regressões nos testes existentes
- [x] `app/sql/README.md` consolidado
- [x] `app/dotnet/README.md` e `app/dotnet/ARCHITECTURE.md` atualizados com o que a FEAT produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 283 · falhou: 0 · concluído com êxito: 283 · ignorados: 0
writing_guard app/sql/README.md app/dotnet/ARCHITECTURE.md app/dotnet/README.md → 0 achado(s)
grep ADR-, CA-, TASK- e FEAT nos dois README → nenhuma ocorrência
```

O `app/sql/README.md` ganhou as seções de versão e migrações e de retenção, e o no-op da action sem
transição no roteiro. O `ARCHITECTURE.md` ganhou o porquê da exceção na chave concluída, da máscara
inteira, do `output` como dado bruto, do `source` e do desfazer silencioso. O `app/dotnet/README.md`
ganhou o Docker no `dotnet test` e o lugar dos scripts.
