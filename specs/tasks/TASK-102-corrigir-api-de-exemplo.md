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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes: 70 (exemplo), 89, 90, 91, 92 e 93
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
