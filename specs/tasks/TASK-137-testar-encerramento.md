---
relacionada: [ADR-019, ADR-049, ADR-053]
---
# Task — TASK-137: Testar o encerramento da chave presa

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — encerramento
**Agente:** testador
**Dependências:** TASK-136
**Status:** Concluída em 2026-12-07, na primeira tentativa do LOOP-4

---

## Contexto

O encerramento só fecha a execução desconhecida de quem abriu a chave, e a `spt` atrasada não grava
depois dele. Regras 18 a 24 da especificação de feature.

## Instrução

- Escrever os cenários 10 a 12 e as bordas `E3` e `E4` contra `CloseUnknownAsync`, que ainda não existe:
  o vermelho previsto é o de compilação, isolado no arquivo novo.
- O cenário 11 cobre o usuário e o dispositivo com `60700`, e o canal com `60706`, porque a chave não é
  achada em outro canal.
- O cenário 13, no motor, encerra a chave e chama a `spt` do template direto, conferindo a recusa
  `60708` e o log sem linha. A parte só de SQL já está na TASK-133.
- A borda `E4` dispara duas chamadas simultâneas e confere uma conclusão só da chave.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/CloseUnknownTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/RecoveryTestKit.cs — modificar

## Critério de aceite

Os testes novos falham só por compilação ou pelo comportamento ausente; o resto da suíte segue verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 10 a 13; `E3`, `E4`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

16 testes novos, dos quais 15 vermelhos: a rota `CloseUnknownAsync` ainda não existe. Ela é chamada por reflexão
em `RecoveryTestKit`, para a suíte compilar antes de o método existir.

| Arquivo | Cobre |
|---|---|
| `CloseUnknownTests.cs` | cenários 10 a 13; bordas `E3` e `E4`; a chave que não existe, o código sem log e a sessão sem autorização |
| `RecoveryTestKit.cs` | a rota `CloseUnknownAsync` por reflexão |

O caso b do cenário 13, com a chave em andamento, já passa no verde: é o comportamento que a guarda da TASK-133
preserva. Não houve vermelho artificial.

Desvios da instrução:

- **`E4`:** o teste segura as duas leituras da chave até as duas chegarem, para as duas chamadas apurarem
  `ExecutionUnknown` antes de qualquer conclusão. A colisão na `bks.spx_idempotency` é determinística.
- **Cenário 11, canal:** a chave não é achada em outro canal, e o teste confere `60706` sem trocar nenhum valor.
- **Cenário 13:** a parte do motor encerra pela rota e chama a `spt` do `spt_template.sql` direto, com a etapa 1
  do `Execute` conferida também por `bks.spx_log_transaction`, que devolve `p_rows` 0.
- **Dispositivo da convenção:** a sessão de teste usa `dev-1`, e a troca de dispositivo usa `dev-2`.
- **Teste de saltos:** a rota entra no `ExecutionPathTests` na TASK-138, com a chamada direta.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 866 · falhou: 15 · concluído com êxito: 851 · ignorados: 0`, as 15 falhas com
  `IBksSession não tem CloseUnknownAsync`
