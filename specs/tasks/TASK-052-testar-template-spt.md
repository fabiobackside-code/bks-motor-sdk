---
relacionada: [ADR-049, ADR-050, ADR-052]
---
# Task — TASK-052: Testar o template da spt

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-043; paralelizável com as TASKs 044 a 051, porque lê o arquivo e não sobe contêiner
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

O `templates/spt_template.sql` é normativo e não executa (regra 18 da FEAT (especificação de feature) do esquema). Declara o objeto `spt_template` e traz a assinatura da regra 19, os blocos da regra 20 na ordem dela e a guarda do registro da regra 21, com `c_persists`.

## Instrução

Escrever, em vermelho, os testes que leem o arquivo como texto, achado a partir de `SourceTree.FindDotnetRoot`. Um confere cada parâmetro da regra 19 com o tipo e a direção dela. Outro confere as constantes `1`, `2`, `4`, `8`, `16` e `c_persists`. O terceiro confere a ordem dos blocos: `Validate`, guarda do registro, registro, `Execute`, `Confirm`, `Cancel`, registro e `COMMIT`. A ordem é lida pela posição de marcadores que o template declara; os marcadores são o texto de comentário de cada bloco, escrito no template pela TASK-053 e lido daqui pela mesma lista.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Sql/SptTemplateTests.cs` — criar

## Critério de aceite

Ter um teste por parâmetro da regra 19, o das constantes e o da ordem dos blocos, todos falhando porque o arquivo não existe.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes escritos como teste, em vermelho: Cenário 19
- [x] Os testes que já existiam seguem verdes; os novos falham por falta do arquivo até a TASK-053
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 253 · falhou: 22 · concluído com êxito: 231 · ignorados: 0
```

Os 22 que falham são os desta TASK: 20 parâmetros, as constantes e a ordem dos blocos, todos com
`DirectoryNotFoundException`, porque `app/sql/postgresql/templates/` não existe.

## O que os testes fixam para a TASK-053

- As constantes se chamam `c_validate`, `c_execute`, `c_confirm`, `c_cancel` e `c_register`, declaradas
  como `constant smallint`, e `c_persists`, como `constant boolean`.
- Cada parâmetro começa a linha dele; os de saída vêm com `INOUT` na frente.
- Os blocos são marcados pelos comentários da lista `SptTemplateTests.BlockMarkers`, de `-- [bloco] Validate`
  a `-- [bloco] COMMIT`, nessa ordem.
