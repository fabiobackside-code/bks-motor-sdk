# STATUS (estado do projeto) — bks-motor-sdk

> Ponto de entrada do projeto. Leia só este arquivo para saber onde as coisas estão e o que fazer
> a seguir. Atualizado pelo `/save` ao fim de cada sessão; lido pelo `/brain`.
>
> Última atualização: 2026-12-03, T-13 em curso: a 4c-1 especificada e aprovada, TASKs 118 e 119
> concluídas, suíte verde com 726 testes
---

## Em uma frase

**O motor conduz a transação inteira no PostgreSQL, com compensação e reenvio; a 4c-1, executar agora e
decidir depois, está especificada e em implementação.** A FEAT `FEAT-pendente-decisao` foi aprovada em
2026-12-03 e saiu em 11 TASKs, 118 a 128. As duas primeiras já criaram a superfície: `BksPendingKey`,
`BksRecordedExecution`, os modos `Pending`, `ConfirmPending` e `CancelPending`, a sobrecarga
`Envelope(create, rehydrate)` e os códigos `40011` e `60700` a `60705`. Nenhuma rota nova funciona ainda.

---

## Fase atual

**T-13 em curso: LOOP da 4c-1. TASKs 118 e 119 concluídas; build com `0 Aviso(s) · 0 Erro(s)` e
`total: 726 · falhou: 0 · concluído com êxito: 726 · ignorados: 0`. Próxima: a TASK-120.**

| TASK | Entrega | Testes ao fim |
|---|---|---|
| 118 | testes de forma da superfície do pendente, por reflexão; sete constantes no teste de códigos; 18 linhas na lista aprovada | 726 · 17 previstas |
| 119 | os tipos, os modos, a sobrecarga e as constantes; `VOCABULARIO.md` | 726 · 0 |
| 120 a 128 | SQL, modo pendente, decisão, exemplo, documentação e validação | pendentes |

| Peça | Estado |
|---|---|
| CONTEXT | **v25**, rascunho, de 2026-12-03, com a 4b; defasado pela FEAT da 4c-1, que só entra no canônico depois de entregue |
| Plano de fechamento | `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md`; T-00 a T-11 concluídas, T-12 feita para a 4c-1, T-13 em curso. A tabela do plano ainda marca T-08 a T-11 como pendentes |
| PRD (documento de requisitos do produto) | **v14**, rascunho, de 2026-12-01, sobre o CONTEXT v22 |
| FEATs das guardas, composição, esquema SQL, 4a e reenvio e cache | **concluídas**: TASKs 001 a 117 |
| FEAT 4c-1, pendente e decisão | **aprovada em 2026-12-03**, com o TEST; índice em `specs/tasks/INDEX-pendente-decisao.md` |
| FEAT 4c-2 | a especificar depois da 4c-1: recuperação pública, estorno e linha de log sem chave |
| FEATs 4d, telemetria, publicação e documentação | a especificar |

---

## O que trava

O autor pediu para concluir o motor antes de qualquer acerto de consistência de documentação. Os
desalinhamentos conhecidos ficam registrados aqui, sem trabalho: o `CLAUDE.md` aponta para
`outputs/ARCH-bks-motor-sdk.md`, que não existe, e a tabela do plano está atrasada.

### Parecer de manutenibilidade: as três aplicações em Atenção

O `/bks:maintainability` de 2026-12-01, sobre o `23d1ffc`, deu `bks-engine` 58,5,
`bks-engine-sample-api` 65,0 e `bks-sql` 64,5, os três na faixa Atenção. O backlog aprovado,
`outputs/maintainability/backlog-1.0.0.md`, põe cada ação numa classe. A coluna "antes da 4b" entrou na
emenda da 4a, e as ações `C11` e `C13`, na FEAT de reenvio e cache. Quem confirma as projeções é a
avaliação final, a T-21.

### Fora do repositório, com o autor

- **`prj-bks-kit`:** o merge de `feat/repertorio-bks` e `feat/txc-motor` na `main` e o push; o eval
  `claude plugin eval . --case 'dotnet-*'` roda pelo terminal do autor.
- **Limpeza:** apagar `X:\pip-tmp2\claude-eval-scH8Wl` e
  `prj-bks-kit\evals\results\2026-12-01T13-23-29-496Z`.
- **`bks-harness`:** o commit `24dafd9` está em `dev-v1`, na versão 3.1.0; o push é do autor.
- **NQuantic:** o `app/dotnet/nq-sdk/ARCHITECTURE.md` corrigido ficou sem commit, ao lado de mudanças do
  autor no `STATUS.md` e no `JOURNAL.md` dele.
- **claude.ai:** a cópia sincronizada da `bks-dotnet-solutions` foi movida para
  `X:/Claude/skills-archive/2026-12-01/synced/`; volta se continuar nas configurações do claude.ai.

### Docker para a suíte SQL

Os testes de `Sql/`, do adaptador e de ponta a ponta sobem `postgres:18-alpine` pelo Testcontainers. Sem o
Docker Desktop no ar, eles caem com `DockerUnavailableException`, e o G2 do LOOP-4 não tem como ser
verificado. O Docker Desktop não sobe sozinho com o Windows.

### Hooks do kit

- O `dod_docs.py` procura README e ARCHITECTURE pelo nome no `git status --porcelain`, e uma pasta inteira
  fora do git aparece como uma linha só. A correção no kit é `git status --porcelain -uall`.
- O guarda de escrita recusa tipo público novo enquanto o README e o ARCHITECTURE não forem tocados na
  mesma entrega; documente antes de criar o arquivo.
- O guarda de segredo recusa comando de shell que contém um ponto seguido de `Key` ou `key`, como o nome
  do atributo de span da chave, porque lê isso como arquivo de chave. Passe código assim por script num
  arquivo.

### Harvest pendente

O projeto tem ADR ou caso mais novo que o último `/bkhar:harvest`, de 2026-11-17. Não bloqueia nada.

## Próximo passo

1. **T-13:** `/bks:loop` da TASK-120 em diante, até a TASK-128. Docker Desktop no ar antes.
2. **T-12 da 4c-2:** `/bks:spec` da recuperação pública, do estorno e da linha de log sem chave.
3. **T-14 e T-15:** 4d e telemetria; depois revisão, refatoração e publicação (T-16 a T-18).

## Decisões desta sessão

Nenhum ADR novo: as decisões dão forma aos ADR-019, 042, 053 e 054 e ficaram na FEAT da 4c-1.

| Decisão | Onde ficou |
|---|---|
| A 4c sai em duas FEATs: 4c-1, pendente e decisão; 4c-2, recuperação, estorno e linha sem chave (autor) | FEAT, cabeçalho e fora de escopo |
| Códigos `40011` para pendente sem log e `60700` a `60705` para as recusas de decisão (autor) | FEAT, tabela de erros; `BksErrorCodes` |
| O pendente roda sem idempotência quando o catálogo não a declara (autor) | FEAT, regra 5 |
| Cancelar a confirmada e confirmar a estornada recusam com `60701` (autor) | FEAT, regra 17 |
| O cancelamento pedido usa a causa `60705` e devolve sucesso com a saída (autor) | FEAT, regras 26 e 27 |
| A falha da decisão não compensa; a transação segue pendente (autor) | FEAT, regra 28 |
| A chave "aguardando decisão" passa a devolver a saída gravada no reenvio, como manda o ADR-042 | FEAT, regras 8 e 9 |
| A etapa 1 da `spt` que não acha a linha recusa com `60701`, para a decisão concorrente | FEAT, regra 31 |
| O estorno entra no motor e na API de exemplo, na 4c-2 (autor) | FEAT, fora de escopo |
