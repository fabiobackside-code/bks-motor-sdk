---
relacionada: [ADR-020, ADR-022, ADR-025, ADR-039, ADR-040, ADR-048, ADR-054]
---
# Índice — TASKs da telemetria

**Feature:** `specs/features/FEAT-telemetria.md`, regras 1 a 28
**Test Spec:** `specs/tests/TEST-telemetria.md`, cenários 1 a 21 e bordas `B1` a `B7`
**TASKs:** 160 a 171
**Status:** Concluído em 2026-12-14

---

Cada TASK (unidade de trabalho) de comportamento anda em par: a de teste escreve o cenário em vermelho, e a
de implementação o faz passar. A composição vem primeiro, porque traz os pacotes e o SDK que os testes de
trace usam. Depois vêm os spans das operações, o span da `spt` com o desfecho da chave e as métricas, que
medem nos mesmos pontos dos spans. O sigilo e a lista de nomes vêm depois de todos os nomes existirem. A
documentação e a validação fecham, sob a suíte verde.

## Ordem e dependência

| Tarefa | Título | Tipo | Cenários | Depende de |
|---|---|---|---|---|
| TASK-160 | Testar a composição da telemetria | Teste | 1 a 5, e as bordas `B1` e `B5` | nenhuma |
| TASK-161 | Compor a telemetria pelo motor | Implementação | 1 a 5, e as bordas `B1` e `B5` | TASK-160 |
| TASK-162 | Testar os spans das operações, da leitura do log, das etapas e do estorno automático | Teste | 6, 8, 9 e 10, e as bordas `B2` e `B4` | TASK-161 |
| TASK-163 | Fazer os spans das operações, da leitura do log, das etapas e do estorno automático | Implementação | 6, 8, 9 e 10, e as bordas `B2` e `B4` | TASK-162 |
| TASK-164 | Testar o span da `spt` pela convenção de banco e o desfecho da chave em texto | Teste | 7 e 14, na parte do span, e a borda `B3` | TASK-163 |
| TASK-165 | Fazer o span da `spt` pela convenção de banco e o desfecho da chave em texto | Implementação | 7 e 14, na parte do span, e a borda `B3` | TASK-164 |
| TASK-166 | Testar as métricas | Teste | 12 a 17, e a borda `B6` | TASK-165 |
| TASK-167 | Fazer as métricas | Implementação | 12 a 17, e a borda `B6` | TASK-166 |
| TASK-168 | Testar o sigilo dos spans e a lista de nomes | Teste | 11 e 18 | TASK-167 |
| TASK-169 | Escrever a lista de nomes e fechar os textos soltos | Implementação | 11 e 18 | TASK-168 |
| TASK-170 | Documentar a telemetria | Documentação | 20, na inspeção | TASK-169 |
| TASK-171 | Validar a telemetria de ponta a ponta | Validação | 19 e 21, e a conferência de todos | TASK-170 |

## Definição de pronto de toda TASK

- build com `0 Aviso(s) · 0 Erro(s)`;
- os testes que já existiam seguem verdes, exceto o vermelho previsto da TASK de teste e os reescritos
  pela regra 27 da especificação de feature;
- nenhum pacote NuGet além de `OpenTelemetry.Extensions.Hosting` e `OpenTelemetry.Exporter.OpenTelemetryProtocol`
  `1.19.1`, aprovados pelo autor em 2026-12-13, na TASK-161;
- nenhum método novo acima de 30 linhas, e cada rota com sete saltos ou menos;
- comentários com contrato e guarda só, até cinco linhas por bloco;
- Status da TASK com build e testes colados.
