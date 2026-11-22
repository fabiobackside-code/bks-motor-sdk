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
**Status:** Pendente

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

- [ ] Arquivo modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] `writing_guard` sem achado
- [ ] Task marcada como Concluída neste arquivo
