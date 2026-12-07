---
relacionada: [ADR-003, ADR-019, ADR-026, ADR-030, ADR-049, ADR-051, ADR-054, ADR-061]
---
# Índice — TASKs da recuperação, do encerramento e do estorno

**Feature:** `specs/features/FEAT-recuperacao-estorno.md`, regras 1 a 46
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`, cenários 1 a 25 e bordas `E1` a `E6`
**TASKs:** 130 a 143
**Status:** Concluído em 2026-12-07: TASKs 130 a 143 feitas, com build sem cache com `0 Aviso(s) · 0 Erro(s)` e `total: 897 · falhou: 0 · concluído com êxito: 897 · ignorados: 0`. Aprovado em 2026-12-04

---

Cada TASK (unidade de trabalho) de comportamento anda em par: a de teste escreve o cenário em vermelho, e
a de implementação o faz passar. Os dois renomes vêm primeiro, sozinhos e com a suíte verde, para que
nenhuma TASK seguinte misture troca de nome com comportamento. Depois vêm os tipos públicos e os códigos,
que os testes referenciam. O SQL vem antes das rotas, que leem a chave com o usuário e o dispositivo. A
recuperação vem antes do encerramento, que apura o estado com ela, e do estorno, que confere a original
com a mesma leitura. O exemplo e a documentação fecham, sob a suíte verde.

## Ordem e dependência

| Tarefa | Título | Tipo | Cenários | Depende de |
|---|---|---|---|---|
| TASK-130 | Renomear `BksPendingKey` e `PendingModeRequiresLog` | Implementação | 23, na parte dos nomes | nenhuma |
| TASK-131 | Testar a superfície da recuperação e do estorno e os códigos novos | Teste | 23 | TASK-130 |
| TASK-132 | Criar os tipos, o modo, a ligação e as constantes | Implementação | 23 | TASK-131 |
| TASK-133 | Testar as rotinas SQL da chave, da recuperação, da guarda e do estorno | Teste | 9 e 13, no SQL; 21 | TASK-132 |
| TASK-134 | Mudar a chave, a recuperação, a etapa 1 do `Execute`, o template e as `spt` de exemplo | Implementação | 9 e 13, no SQL; 21 | TASK-133 |
| TASK-135 | Testar a recuperação e a chave com quem a abriu | Teste | 1 a 9; `E1`, `E2` | TASK-134 |
| TASK-136 | Fazer a recuperação como tipo interno próprio | Implementação | 1 a 9 | TASK-135 |
| TASK-137 | Testar o encerramento da chave presa | Teste | 10 a 13; `E3`, `E4` | TASK-136 |
| TASK-138 | Fazer o encerramento | Implementação | 10 a 13 | TASK-137 |
| TASK-139 | Testar o estorno e a ligação | Teste | 14 a 20; `E5`, `E6` | TASK-138 |
| TASK-140 | Fazer o estorno no núcleo de execução | Implementação | 14 a 20, 22 | TASK-139 |
| TASK-141 | Pôr a recuperação e o estorno na API de exemplo | Implementação | 24 | TASK-140 |
| TASK-142 | Documentar a recuperação, o encerramento e o estorno | Documentação | 25, na inspeção | TASK-141 |
| TASK-143 | Validar a 4c-2 de ponta a ponta | Validação | 25 | TASK-142 |

## Definição de pronto de toda TASK

- build com `0 Aviso(s) · 0 Erro(s)`;
- os testes que já existiam seguem verdes, exceto o vermelho previsto da TASK de teste e os reescritos
  pela regra 43 da especificação de feature;
- nenhum pacote NuGet novo;
- comentários com contrato e guarda só, até cinco linhas por bloco;
- Status da TASK com build e testes colados.
