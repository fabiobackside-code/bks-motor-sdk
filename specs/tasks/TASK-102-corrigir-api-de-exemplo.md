---
relacionada: [ADR-037, ADR-046, ADR-054, ADR-055]
---
# Task — TASK-102: Corrigir a API de exemplo

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-101
**Status:** Concluída em 2026-12-02, na primeira tentativa do LOOP-4. O `StudentExecutor` lê a data só do
contexto, que o `CalendarReferenceDate` preenche a partir do `TimeProvider` registrado no `Program.cs` por
`AddBksReferenceDateProvider`; sem provedor, ele lança `InvalidOperationException`, porque é falha de
composição, não de negócio. Os tipos de validação são `StudentValidation` e `DoctorValidation`, registros
vazios: o `Validate` das duas `spt` não traz dado. O `CHECK` conferido contra o DDL é só o do médico,
`ck_doctor_confirmed CHECK (confirmed OR transaction_id IS NOT NULL)`. O hash fixo do `crypt` usa custo 6,
o mesmo do `gen_salt('bf')` da carga. Além da linha do template, as seis `spt` ganharam o `routine` no
`50500`, como o template da TASK-100, e a `110` também recusa com `RAISE`. A `320` recusa no `Validate`, e
o `Execute` dela não tem recusa; o teste do cenário 93 passou a conferir que todo `p_status` atribuído no
`Execute` das consultas é seguido de `RAISE`, sem `RETURN`, em vez de exigir um `RAISE` onde não há o que
recusar. O teste do `Program.cs` confere o `AddBksReferenceDateProvider<`, o nome do registro. O `.http`
não mudou: os corpos já passavam no `input_schema`. Build com `0 Aviso(s) · 0 Erro(s)`; testes com
`total: 644 · falhou: 0 · ignorados: 0`.

---

## Contexto

Regras 106 a 114 da especificação de feature (FEAT). A API de exemplo mostra o uso ideal, sem comentário, nome ou rota que diga que algo mudou.

## Instrução

- `StudentExecutor` recusa a idade com `BksErrorOrigin.Application` e lê a data do provedor de data de referência, registrado no `Program.cs` por `AddBksReferenceDateProvider<T>`.
- `PasswordInput` vira `sealed class`, sem `ToString` que imprima a senha, e a cópia do tipo na suíte segue a mesma forma.
- `110-spt_password_validate.sql` calcula o `crypt` contra um hash `bf` fixo quando a conta não existe.
- Tirar o `DEFAULT` de `confirmed` nas duas tabelas, gravar o valor explícito em todo `INSERT` das `spt` e da carga, e acrescentar o `CHECK` de cada tabela, com a expressão conferida contra o DDL e registrada no Status.
- Devolver às seis `spt` a linha do template sobre a recusa de negócio; as três consultas passam a recusar no `Execute` com `RAISE`.
- Tipo de validação próprio nas duas transações que gravam; nas consultas, a documentação XML diz que o `Validate` não traz dado.
- `RequestHeaders.Optional` passa a `internal`, e o `KeyOf` o chama.
- Ajustar o `.http` se algum corpo falhar no `input_schema`, e o README do exemplo sobre a data de referência.

## Arquivos a criar ou modificar

- app/dotnet/samples/Bks.Engine.Sample.Api/Gym/StudentExecutor.cs, Program.cs, Wallet/PasswordInput.cs — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/os seis executores e os tipos de validação — modificar ou criar
- app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/RequestHeaders.cs e TransactionEndpoints.cs — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/sql/ (110, 120, 200, 210, 220, 300, 310, 320 e 900) — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/README.md e Bks.Engine.Sample.Api.http — modificar

## Critério de aceite

Os cenários 70, 89 a 93 passam. A suíte segue verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes: 70 (exemplo), 89, 90, 91, 92 e 93
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
