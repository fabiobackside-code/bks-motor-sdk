---
relacionada: [ADR-049, ADR-053]
---
# Task — TASK-085: Corrigir a regra 5 da especificação de composição e sessão

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Documentação
**Padrão:** `[ALT-4]` UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** nenhuma
**Status:** Concluída em 2026-11-24, na primeira tentativa do LOOP-4. A regra 5 da
`FEAT-composicao-e-sessao.md` diz agora que a leitura do catálogo, o runner e o armazenamento da chave
entram pela FEAT da 4a, e não cita mais o journal. O `writing_guard` não acusa o trecho alterado. Ele acusa
5 achados antigos no arquivo, ADR citado fora da nota de decisão, nas linhas 7, 22, 181, 202 e 223; por
escolha do autor, ficam como estão, porque a task não muda mais nada na especificação concluída.

---

## Contexto

A regra 5 de `specs/features/FEAT-composicao-e-sessao.md` diz que a leitura do "journal" entra nas
especificações seguintes. O journal saiu do esquema, e o que o substitui é a leitura do catálogo e da
chave, entregue na 4a. A correção é textual e consta da seção "Trabalho fora do motor" da especificação
de feature da 4a.

## Instrução

Trocar, na regra 5, "O runner e a leitura do journal entram nas FEATs seguintes" pela leitura do
catálogo, o runner e o armazenamento da chave, entregues pela especificação de feature da 4a. Não mudar
mais nada na especificação concluída. Rodar o `writing_guard` no arquivo.

## Arquivos a criar ou modificar

- `specs/features/FEAT-composicao-e-sessao.md` — modificar: a regra 5

## Critério de aceite

A regra 5 não cita journal, e o `writing_guard` não tem achado no arquivo.

## Definição de pronto

- [x] Arquivo modificado conforme instrução
- [x] Critério de aceite verificado
- [x] `writing_guard` sem achado
- [x] Task marcada como Concluída neste arquivo
