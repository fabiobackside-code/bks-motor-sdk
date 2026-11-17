---
relacionada: [ADR-049, ADR-051, ADR-052]
---
# Task — TASK-054: Testar a instalação e a verificação do esquema

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-051 e TASK-053
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

A instalação nova roda `tables/`, `functions/`, `procedures/` e `version/`, nessa ordem, e o último script grava a versão `1.0.0` (regra 2 da FEAT (especificação de feature) do esquema). Rodada duas vezes, não falha (regra 3). O `verify/verify.sql` confere cada objeto e a versão, e a falta de um lança exceção que o nomeia (regra 24). Toda tabela, coluna e rotina do schema `bks` tem `COMMENT ON` não vazio (regra 6). O template declara o objeto `spt_template` e não é aplicado.

## Instrução

Escrever, em vermelho, os testes da instalação numa base nova, da instalação repetida, da verificação com a base completa e sem `bks.spx_reverse_transaction`, e dos comentários, com o kit da TASK-044. Cada teste usa base nova. A lista de objetos esperados é a da tabela "Entidades e Value Objects" da FEAT, escrita no teste. Os comentários são lidos de `pg_description` para o schema `bks`.

No cenário 2, a asserção do template confere em `pg_proc` que nenhuma rotina chamada `spt_template` existe em nenhum schema.

O teste dos comentários já pode passar ao ser escrito, porque as TASKs 045 a 051 entregaram os `COMMENT ON`; o do template também, porque a instalação não lê `templates/`. Os de versão e de verificação ficam vermelhos.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Sql/InstallationTests.cs` — criar: cenários 2 e 3
- `app/dotnet/tests/Bks.Engine.Tests/Sql/VerifyTests.cs` — criar: cenário 4
- `app/dotnet/tests/Bks.Engine.Tests/Sql/CommentCoverageTests.cs` — criar: cenário 5

## Critério de aceite

Ter os testes dos cenários 2 a 5, com os de versão e de verificação falhando porque `version/` e `verify/` não existem.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes escritos como teste, em vermelho: Cenários 2, 3, 4 e 5
- [x] Os testes que já existiam seguem verdes; os novos de versão e verificação falham por falta dos scripts até a TASK-055
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 271 · falhou: 4 · concluído com êxito: 267 · ignorados: 0
```

São 18 testes novos. Já passam os 12 dos objetos esperados, o do template fora da base e o dos
comentários. Falham os 4 de versão e verificação: `Install_WritesVersion100` e
`Install_RunTwice_FailsNothing_AndKeepsOneVersionRow`, porque `bks.schema_version` está vazia, e os dois
de `VerifyTests`, com `DirectoryNotFoundException`, porque `verify/` não existe.

O teste da verificação lê `verify/verify.sql` pelo caminho, e não pelo kit, que aceita pasta ausente: sem
o arquivo, ele falha em vez de passar sem rodar nada.
