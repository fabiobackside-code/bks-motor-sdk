---
relacionada: [ADR-019, ADR-023, ADR-039, ADR-040, ADR-042, ADR-053, ADR-054]
---
# Índice — TASKs do pendente e da decisão

**Feature:** `specs/features/FEAT-pendente-decisao.md`, regras 1 a 40
**Test Spec:** `specs/tests/TEST-pendente-decisao.md`, cenários 1 a 25 e bordas `E1` a `E6`
**TASKs:** 118 a 129; a 129 roda entre a 123 e a 124 (ADR-061)
**Status:** Concluído em 2026-12-03: TASKs 118 a 129 feitas, com build sem cache com `0 Aviso(s) · 0 Erro(s)` e `total: 786 · falhou: 0 · concluído com êxito: 786 · ignorados: 0`. Aprovado em 2026-12-03

---

Cada TASK (unidade de trabalho) de comportamento anda em par: a de teste escreve o cenário em vermelho, e
a de implementação o faz passar. Os tipos públicos e os códigos vêm primeiro, porque os testes os
referenciam. O SQL vem antes das rotas, que leem a chave em 4 e a recuperação nova. O modo pendente vem
antes da decisão, que decide o que ele grava. O exemplo e a documentação fecham, sob a suíte verde.

## Ordem e dependência

| Tarefa | Título | Tipo | Cenários | Depende de |
|---|---|---|---|---|
| TASK-118 | Testar a superfície do pendente e os códigos novos | Teste | 23, na parte dos tipos | nenhuma |
| TASK-119 | Criar os tipos do pendente e as constantes | Implementação | 23, na parte dos tipos | TASK-118 |
| TASK-120 | Testar as rotinas SQL do pendente e a recusa da etapa 1 | Teste | 20, 21 | TASK-119 |
| TASK-121 | Mudar a chave, a recuperação e o template | Implementação | 20, 21 | TASK-120 |
| TASK-122 | Testar o modo pendente e reescrever o teste da chave aguardando | Teste | 1 a 7; `E4` | TASK-121 |
| TASK-123 | Fazer o modo pendente no núcleo de execução | Implementação | 1 a 7 | TASK-122 |
| TASK-129 | Renomear o NSU para `TransactionSeqLogId` e levá-lo ao contexto | Implementação | 17, 18, na semente | TASK-123 |
| TASK-124 | Testar as duas decisões, a aceitação e a reidratação | Teste | 8 a 19, 22; `E1` a `E3`, `E5`, `E6` | TASK-129 |
| TASK-125 | Fazer a decisão como tipo interno próprio | Implementação | 8 a 19, 22 | TASK-124 |
| TASK-126 | Pôr o pagamento pendente na API de exemplo | Implementação | 24 | TASK-125 |
| TASK-127 | Documentar o pendente e a decisão | Documentação | 25, na inspeção | TASK-126 |
| TASK-128 | Validar o pendente e a decisão de ponta a ponta | Validação | 25 | TASK-127 |

## Definição de pronto de toda TASK

- build com `0 Aviso(s) · 0 Erro(s)`;
- os testes que já existiam seguem verdes, exceto o vermelho previsto da TASK de teste e os reescritos
  pela regra 39 da especificação de feature;
- nenhum pacote NuGet novo;
- comentários com contrato e guarda só, até cinco linhas por bloco;
- Status da TASK com build e testes colados.
