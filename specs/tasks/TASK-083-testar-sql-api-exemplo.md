---
relacionada: [ADR-037, ADR-046, ADR-053, ADR-054]
---
# Task — TASK-083: Testar o SQL da API de exemplo

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[ALT-4]` UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-060 e TASK-080
**Status:** Concluída em 2026-11-24, na primeira tentativa do LOOP-4. Escritos `SampleApiSqlTests.cs`, com o
cenário 51 em dois testes e a borda `E17`, e `SampleDoctorRaceTests.cs`, com o cenário 66; o `SqlTestKit`
ganhou `SampleApiRoot`, `CreateSampleApiDatabaseAsync` e `ApplySampleApiAsync`. Build com
`0 Aviso(s) · 0 Erro(s)`; testes com `total: 458 · falhou: 4 · ignorados: 0`. As quatro falhas são
`DirectoryNotFoundException` na `samples/Bks.Engine.Sample.Api/sql`; os testes que já existiam seguem
verdes. A compilação da API de exemplo, no cenário 51, é a do `dotnet build` da solution.

O que os testes fixam para a TASK-084:
- os scripts ficam no topo de `sql/`, sem subpasta, e rodam pela ordem do nome, sobre a base só com a
  instalação do esquema;
- `WALLET.PASSWORD.VALIDATE` recebe `account_id` e `password`; a carga traz a conta `acc-001` com a senha
  `senha-001`, e a senha válida responde com sucesso, com `valid` na saída;
- `CLINIC.DOCTOR.CREATE` recebe `registry` e `name` e grava em `clinic.doctor`, com a coluna `registry`;
- a borda `E17` confere ainda que a validação de senha não deixa linha em `bks.business_log` nem em
  `bks.idempotency`.

---

## Contexto

A API de exemplo ganha seis transações nos três domínios, com o SQL de domínio em
`samples/Bks.Engine.Sample.Api/sql/`, fora do artefato do motor. A API é só de teste manual; o SQL dela
é provado por testes de integração da suíte. São as regras 73 a 78 e 84 da FEAT (especificação de
feature).

Cada linha do catálogo declara `writes_log`, `uses_idempotency` e `rule_in_spt` como na tabela da regra
73. As quatro consultas têm as três colunas falsas. As duas que gravam têm log e idempotência; cadastrar
médico tem também a regra na `spt`, que o motor informa pelo `p_context`. O motor não tem guarda contra a
consulta de dado sensível com `writes_log` ligado, e por isso o teste lê a linha da senha.

Cadastrar médico recusa o médico já cadastrado nos dois pontos de regra, com `62301`. O do `Execute`
se apoia no índice único do tenant e do registro, e a corrida de duas chamadas prova isso.

A API de exemplo não compõe telemetria nesta FEAT; por isso a borda `E17` roda na suíte, contra a `spt`
de senha da API de exemplo, e não por chamada manual.

## Instrução

- **Cenário 51:** sobre a base só com a instalação do esquema, aplicar os scripts de `sql/` da API de
  exemplo na ordem do prefixo; nenhum falha, e o catálogo tem as seis linhas ativas dos códigos da regra
  73. Conferir as três colunas de cada linha contra a tabela, e `writes_log` e `uses_idempotency` falsos
  na linha de `WALLET.PASSWORD.VALIDATE`. A compilação da API de exemplo é a do `dotnet build` da
  solution.
- **Borda `E17`:** sobre a mesma base, um `ActivityListener` ligado à fonte do motor. O teste registra
  `WALLET.PASSWORD.VALIDATE` com entrada, envelope, saída e um executor próprios, no projeto de teste. O
  executor deriva da base única, e o `ApplyRuleAsync` só devolve a validação. O teste executa com uma
  senha válida e uma inválida. Nenhum atributo nem evento de span contém a senha.
- **Cenário 66:** sobre a mesma base, o teste registra `CLINIC.DOCTOR.CREATE` com tipos próprios, no
  projeto de teste. O runner real fica envolvido por um dublê que segura as duas sessões depois do
  `Validate` e as solta juntas. Conferir o sucesso de uma, o `62301` do `Execute` na outra, a chave dela
  em 3, a ausência de `Cancel` e de linha no log da recusada, e uma linha só na tabela de médicos.

O kit acha `sql/` a partir da raiz de `app/dotnet/`, como acha `app/sql/`.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Sql/SampleApiSqlTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Sql/SampleDoctorRaceTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Sql/SqlTestKit.cs` — modificar: aplicar o `sql/` da API de exemplo

## Critério de aceite

O cenário 51, o cenário 66 e a borda `E17` falham porque a pasta `sql/` da API de exemplo não existe.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes escritos como teste, em vermelho: 51 e 66;
      borda `E17`
- [x] Os testes que já existiam seguem verdes
- [x] O projeto de teste não referencia a API de exemplo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
