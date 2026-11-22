---
relacionada: [ADR-037, ADR-041, ADR-053]
---
# Task — TASK-087: Validar a execução de ponta a ponta

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Validação
**Padrão:** `[ALT-4]` UtilityScript
**Método semântico alvo:** n/a
**Agente:** validador
**Dependências:** TASK-086
**Status:** Pendente

---

## Contexto

Os cenários que não são teste automatizado fecham aqui: a suíte e o pacote, as chamadas manuais da API de
exemplo e as conferências por inspeção. O validador roda e confere; não muda código. O que falhar volta à
task de origem.

## Instrução

- **Cenário 1:** `dotnet build` e `dotnet test` da solution, com `0 Aviso(s)`, `0 Erro(s)` e
  `ignorados: 0`.
- **Cenário 2:** `dotnet pack` da solution; um pacote, `Bks.Engine`, com um assembly; a API de exemplo com
  `IsPackable` falso, sem `PackageReference` e fora de `InternalsVisibleTo`.
- **Cenário 52:** a API de exemplo no ar sobre um PostgreSQL local, com o esquema e o `sql/` dela
  aplicados; cada chamada do `.http`, e depois a consulta ao `bks.business_log` e ao `bks.idempotency`
  sem linha de `WALLET.PASSWORD.VALIDATE`.
- **Borda `E16`:** com o Docker parado, um teste de integração falha com a mensagem do Testcontainers, sem
  ser pulado.
- **Inspeção do critério 37:** o executor do teste de compensação não tem `try` nem `catch`.
- Registrar a saída de cada comando no Status.

## Arquivos a criar ou modificar

- Nenhum, salvo o Status desta task.

## Critério de aceite

Todos os itens da instrução conferidos e registrados, sem falha em aberto.

## Definição de pronto

- [ ] Cenários do `TEST-transacao-executor.md` correspondentes conferidos: 1, 2 e 52; borda `E16`
- [ ] Inspeção do critério 37 registrada
- [ ] Saída dos comandos registrada no Status
- [ ] Task marcada como Concluída neste arquivo
