---
relacionada: [ADR-049]
---
# Task — TASK-043: Fixar os pacotes do esquema SQL

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Configuração
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** nenhuma: a especificação de feature da composição e sessão está concluída
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

A FEAT (especificação de feature) do esquema pede `Testcontainers.PostgreSql` no `Bks.Engine.Tests`, com a versão escrita no `PACOTES.md` antes do `.csproj` (regra 25 e seção "Entidades e Value Objects"). Os testes chamam as rotinas por `Npgsql`. O autor aprovou em 2026-11-17 as duas referências diretas no `Bks.Engine.Tests`: `Testcontainers.PostgreSql` 4.16.0 e `Npgsql` 10.0.3, a mesma versão do `Bks.Engine`. A guarda de baseline recusa pacote no `.csproj` que não esteja no `PACOTES.md` com a mesma versão.

## Instrução

Na tabela do `Bks.Engine.Tests` do `PACOTES.md`:

- trocar "a fixar" por `4.16.0` na linha do `Testcontainers.PostgreSql` e completar a coluna Fonte com a decisão do esquema e "versão aprovada pelo autor em 2026-11-17";
- acrescentar a linha do `Npgsql`, versão `10.0.3`, com a mesma fonte e "versão aprovada pelo autor em 2026-11-17".

Acrescentar as duas referências ao `.csproj` de testes. Nenhum código novo.

Se a restauração trouxer aviso de conflito de versão transitiva (`NU1605`, `NU1608` ou equivalente), parar e relatar: corrigir exigiria pacote novo, que precisa de aprovação.

## Arquivos a criar ou modificar

- `docs/canonical/PACOTES.md` — modificar: a linha do `Testcontainers.PostgreSql` e a linha nova do `Npgsql` em `Bks.Engine.Tests`
- `app/dotnet/tests/Bks.Engine.Tests/Bks.Engine.Tests.csproj` — modificar: `<PackageReference Include="Testcontainers.PostgreSql" Version="4.16.0" />` e `<PackageReference Include="Npgsql" Version="10.0.3" />`

## Critério de aceite

Build com `0 Aviso(s)` e `0 Erro(s)`, a suíte inteira verde com `ignorados: 0` e a guarda de baseline aceitando as duas referências novas.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes passando: Cenário 1, na parte do pacote
- [x] Sem regressões nos testes existentes
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo

Nota de decisão: o esquema é provado por teste de integração com `Testcontainers.PostgreSql`, e a versão do pacote vai ao `PACOTES.md` antes do `.csproj`.

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s), sem NU1605 nem NU1608
dotnet test Bks.Engine.slnx  → total: 189 · falhou: 0 · concluído com êxito: 189 · ignorados: 0
```

A guarda de baseline aceitou as duas referências novas.
