---
relacionada: [ADR-004, ADR-024, ADR-026, ADR-029, ADR-030, ADR-039, ADR-042, ADR-043, ADR-044, ADR-053, ADR-054]
---
# Índice — TASKs da validação, do pós-processamento e da avaliação

**Feature:** `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`, regras 1 a 53
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`, cenários 1 a 31 e bordas `B1` a `B7`
**TASKs:** 144 a 159
**Status:** Concluído em 2026-12-11: TASK-144 concluída em 2026-12-10, com `total: 895 · falhou: 0`; TASK-145 concluída em 2026-12-11, com os 15 vermelhos previstos; TASK-146 concluída em 2026-12-11, com `total: 909 · falhou: 0`; TASK-147 concluída em 2026-12-11, com os 20 vermelhos previstos; TASK-148 concluída em 2026-12-11, com `total: 933 · falhou: 0`; TASK-149 concluída em 2026-12-11, com os 5 vermelhos previstos; TASK-150 concluída em 2026-12-11, com `total: 938 · falhou: 0`; TASK-151 concluída em 2026-12-11, com os 14 vermelhos previstos; TASK-152 concluída em 2026-12-11, com `total: 953 · falhou: 0`; TASK-153 concluída em 2026-12-11, com os 10 vermelhos previstos; TASK-154 concluída em 2026-12-11, com `total: 964 · falhou: 0`; TASK-155 concluída em 2026-12-11, com os 15 vermelhos previstos; TASK-156 concluída em 2026-12-11, com `total: 981 · falhou: 0`; TASK-157 concluída em 2026-12-11, com `total: 986 · falhou: 0`; TASK-158 concluída em 2026-12-11, com `total: 986 · falhou: 0` e a guarda de escrita sem achado; TASK-159 concluída em 2026-12-11, com os 31 critérios implementados. Aprovado em 2026-12-10

---

Cada TASK (unidade de trabalho) de comportamento anda em par: a de teste escreve o cenário em vermelho, e
a de implementação o faz passar. A remoção da option vem primeiro, sozinha e com a suíte verde. Depois vêm
os tipos públicos e os códigos, que os testes referenciam, e o SQL, de que o estorno automático depende. A
correção da falha depois da confirmação vem antes das etapas, porque o desfazer passa pelo mesmo gateway. A
validação e a avaliação vêm antes do pós-processamento, e o pós sem desfazer vem antes do estorno
automático. O exemplo e a documentação fecham, sob a suíte verde.

## Ordem e dependência

| Tarefa | Título | Tipo | Cenários | Depende de |
|---|---|---|---|---|
| TASK-144 | Tirar a option `ExecutionTimeout` | Implementação | 25 | nenhuma |
| TASK-145 | Testar a superfície das etapas, da avaliação e os códigos novos | Teste | 3 e 26 | TASK-144 |
| TASK-146 | Criar as bases, a decisão, o registro, o modo e as constantes | Implementação | 3 e 26 | TASK-145 |
| TASK-147 | Testar o cancelamento pelo estado esperado, a chave e os dois ramos do template | Teste | 15, 28 e 10, na parte do SQL | TASK-146 |
| TASK-148 | Mudar o cancelamento, a chave, o template e as `spt` de exemplo e de teste | Implementação | 15, 28 e 10, na parte do SQL | TASK-147 |
| TASK-149 | Testar a falha depois da confirmação e do cancelamento | Teste | 23 e 24 | TASK-148 |
| TASK-150 | Fazer a falha depois da `spt` não mudar o resultado | Implementação | 23 e 24 | TASK-149 |
| TASK-151 | Testar a validação da entrada e a avaliação | Teste | 1, 2 e 19 a 22, e a borda `B7` | TASK-150 |
| TASK-152 | Fazer a validação da entrada e a avaliação no núcleo de execução | Implementação | 1, 2 e 19 a 22 | TASK-151 |
| TASK-153 | Testar o pós-processamento não crítico e o crítico sem desfazer | Teste | 4 a 7, e as bordas `B1`, `B2` e `B3` | TASK-152 |
| TASK-154 | Fazer o pós-processamento crítico e não crítico | Implementação | 4 a 7 | TASK-153 |
| TASK-155 | Testar o estorno automático e a decisão pelo pós-processamento | Teste | 8 a 14 e 16 a 18, e as bordas `B4`, `B5` e `B6` | TASK-154 |
| TASK-156 | Fazer o estorno automático e a decisão pelo pós-processamento | Implementação | 8 a 14, 16 a 18 e 27 | TASK-155 |
| TASK-157 | Pôr a validação, o pós-processamento e a avaliação na API de exemplo | Implementação | 29 | TASK-156 |
| TASK-158 | Documentar as etapas, o estorno automático e a avaliação | Documentação | 31, na inspeção | TASK-157 |
| TASK-159 | Validar a 4d de ponta a ponta | Validação | 30, e a conferência de todos | TASK-158 |

## Definição de pronto de toda TASK

- build com `0 Aviso(s) · 0 Erro(s)`;
- os testes que já existiam seguem verdes, exceto o vermelho previsto da TASK de teste e os reescritos
  pela regra 52 da especificação de feature;
- nenhum pacote NuGet novo;
- nenhum método novo acima de 30 linhas, e cada rota com sete saltos ou menos;
- comentários com contrato e guarda só, até cinco linhas por bloco;
- Status da TASK com build e testes colados.
