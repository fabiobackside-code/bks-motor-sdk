# Registro implícito na action e composição do fluxo

Assunto: o consumidor do motor não compõe `Register` na chamada — o registro está subentendido em
`Execute`, `Confirm` e `Cancel`. A nota também fixa como a arquitetura do motor se apoia na do
NQuantic e no SPA de referência: pipeline de steps com telemetria embutida, actions bitmask, e
`spt` construída em blocos dentro de um único `BEGIN TRAN`.

## 1. Registro implícito [AUTOR]

O cliente do motor chama `Execute`, `Confirm` ou `Cancel`. O registro acontece porque a action é
transicionadora — não porque o chamador pediu. Isso já foi tratado assim no motor do NQuantic.

### Conflito com decisão já fechada

> Esta seção contradiz material canônico. Declarado aqui em vez de mudado em silêncio.

| Onde | O que diz hoje |
|---|---|
| `decisions/ADR-003.md`, linha 34 | transicionadoras "sempre acompanhadas de `Register`"; `Validate` herda o `Register` da transicionadora |
| `docs/canonical/CONTEXT.md`, linhas 213-216 | `Register = 16` é flag do `[Flags] enum` que o chamador compõe |
| `docs/canonical/PRD-bks-motor-sdk.md`, R12 e R13 | R13 manda o motor **recusar** transicionadora sem `Register` |
| `specs/features/FEAT-transacao-execute.md`, regra 7 | a FEAT herdou a composição explícita, com o critério "`Execute \| Register` é aceita" |

O argumento: se `Register` é obrigatório em toda transicionadora e o motor recusa a combinação sem
ele, então `Register` não é escolha do chamador — é invariante. Pedir ao consumidor um flag cuja
única alternativa é ser recusado transfere para ele a chance de errar sem lhe dar poder de decidir.
R13 existe para consertar o erro que R12 permite criar.

### Formas de implementar [EM ABERTO]

A decisão de produto está tomada; a forma não.

1. **`Register` some da API pública.** O `[Flags] enum` do C# fica `Validate`, `Execute`, `Confirm`,
   `Cancel`. O motor liga o bit `16` ao montar `@pAction` para a `spt`. O template de `spt` não muda
   — segue testando `@pAction & @cRegister`. R13 perde a metade que recusa transicionadora sem
   `Register`; sobrevive a que recusa duas transicionadoras juntas.
2. **`Register` continua no enum, e o motor o adiciona quando ausente**, sem recusar. Mantém a flag
   visível para quem lê os dois lados. Custo: a API aceita um valor que não muda nada.

> [!uncertain] `[INFERIDO]` — a opção 1 fecha o buraco de verdade, mas muda o contrato público do
> `enum`. Sem versão publicada, o custo é zero hoje e alto depois. Precisa da escolha do autor
> antes de mexer na FEAT.

Ponto adjacente: hoje o CONTEXT diz que `Validate` "herda o `Register`" da transicionadora que o
acompanha. Se `Register` deixa de ser componível, a frase perde objeto — `Validate` sozinho não
registra; `Validate | Execute` registra porque `Execute` registra. A redação muda junto.

## 2. Pipeline de steps [AUTOR]

Não é novidade desta nota — já está em `ARQUITETURA.md`, seção "Etapas do pipeline", respondendo D1
e D2. Repetido aqui só como contexto do ponto 3; a fonte continua sendo aquela seção.

Cinco etapas de ordem fixa: `[10] Validation` (opcional), `[20] Idempotency` (obrigatória),
`[30] PreProcessing` (opcional), `[40] Processing` (obrigatória), `[50] PostProcessing` (opcional).

O que esta nota acrescenta: **a telemetria e as funções comuns são do próprio step, não do
consumidor.** O step base abre o span, mede, captura erro e fecha — quem escreve um step de negócio
não escreve `Activity` nem `try/catch` de tracing. Mesmo princípio do `BaseStep` da stack do autor.

> [!uncertain] `[EM ABERTO]` — a nota não fixa o nome nem a superfície do tipo base (`BksStep`?
> `BksBaseStep`?), nem que "algumas funções" além de telemetria ele oferece. Precisa da lista.

## 3. Actions bitmask e composição [AUTOR]

Cinco valores, os mesmos do SPA: `Validate=1 · Execute=2 · Confirm=4 · Cancel=8 · Register=16`.

Regra de composição:

- `Validate` combina com uma transicionadora — `Validate | Execute` é válido
- `Execute`, `Confirm` e `Cancel` **já compõem com `Register`** — o motor liga o bit, o chamador não
- duas transicionadoras na mesma chamada continuam recusadas

O padrão de uso é o `try/catch` fixado em D3 de `ARQUITETURA.md`: `Validate` → `try { Execute;
Confirm } catch { Cancel }` — sempre two-phase.

> [!uncertain] `[EM ABERTO]` — quem roda esse `try/catch` ainda não está fixado. `ARQUITETURA.md`
> diz que `[40] Processing` "chama a `spt` com `Execute` e `Confirm`", o que coloca a cadeia dentro
> do motor. `[30] PreProcessing` é onde cabe o `Validate`. Falta dizer se `Cancel` é disparado pelo
> `[40]` no `catch`, ou se é do `[50] PostProcessing` — que já "roda também em falha". ADR-005 trata
> de responsabilidade pela compensação e precisa ser lido antes de fechar isso.

## 4. Estrutura da `spt` — blocos dentro de um `BEGIN TRAN` [PESQUISA]

O template normativo de `spt` copia a estrutura de `docs/input/research/spa_lancccor.sql`, que é a
base de onde o modelo saiu. A estrutura verificada no arquivo:

| Linha | O que acontece |
|---|---|
| 90-100 | as cinco constantes de action declaradas com os mesmos valores `1 · 2 · 4 · 8 · 16` |
| 167 | bloco `Validar` — **fora** da transação, e com saída antecipada em 203 quando a action é só `Validate` |
| 218-223 | `IF @@TRANCOUNT = 0 BEGIN TRANSACTION` — abre só se ninguém abriu antes, e marca com uma flag |
| 226 | bloco `Registrar` |
| 331 | bloco `Executar` |
| 360 | bloco `Confirmar` |
| 430 | bloco `Cancelar` |
| 459 | `IF @bitTrancount = 1 COMMIT TRANSACTION` — commit único no fim |

Cada bloco é `IF @ptinAcao & @ctinXxx = @ctinXxx BEGIN ... END`, e cada um termina com a mesma
guarda de erro: `IF @@ERROR <> 0 OR @intRetCode <> 0 BEGIN IF @bitTrancount = 1 ROLLBACK
TRANSACTION; RETURN 1 END`.

Três traços que valem herdar e que hoje não estão explícitos no material canônico:

1. **`Validate` roda fora da transação.** Faz sentido — validar não escreve. O CONTEXT não diz isso.
2. **A transação é aberta condicionalmente**, com `@@TRANCOUNT` e uma flag local, para a `spt` poder
   ser chamada de dentro de outra que já abriu. Isso muda `COMMIT`/`ROLLBACK` de "sempre" para
   "só se fui eu quem abriu".
3. **`Register` vem antes de `Executar`** no arquivo — o que confirma a regra já fixada no CONTEXT,
   linha 307, agora com o precedente localizável.

> [!uncertain] `[INFERIDO]` — o item 2 é o mais consequente. O motor chama a `spt` diretamente, sem
> transação aberta por fora, então na prática `@@TRANCOUNT` seria sempre `0`. Manter a guarda é
> barato e protege quem aninhar; mas se a decisão for que `spt` nunca aninha, o template fica mais
> simples sem ela. Não decidi.

`docs/input/research/spa_bloqueiosaldo.sql` é o segundo exemplar e não foi lido nesta rodada.

## Impacto se as mudanças forem aceitas

| Artefato | O que muda |
|---|---|
| `decisions/ADR-003.md` | ADR nova que o supersede na parte de composição de action |
| `docs/canonical/CONTEXT.md` | §Actions e ciclo de vida, linha do glossário, e onde couber `Validate` fora da transação |
| `docs/canonical/PRD-bks-motor-sdk.md` | R12, R13 e o critério de aceite de combinação inválida |
| `specs/features/FEAT-transacao-execute.md` | regra 7, tabela de `BksAction`, diagrama do pipeline, critérios com `Execute \| Register` |
| template de `spt` | ganha a estrutura verificada acima; o contrato de parâmetros não muda |

---

## Estado em 2026-09-10 — pontos fechados depois [AUTOR]

- §1 "Formas de implementar" `[EM ABERTO]`: **opção 1 escolhida** — `Register` sai da API pública.
  Virou o **ADR-007**.
- §3 `[EM ABERTO]` "quem roda o `try/catch`": **fechado** — é o **cliente**. `[40] Processing` chama
  **uma action por vez**; o encadeamento `Validate → Execute → Confirm/Cancel` é da aplicação. Ver
  `COLECAO-DE-ERROS.md` §5.
- §2 `[EM ABERTO]` (nome e superfície do step base) e §4 `[INFERIDO]` (guarda de `@@TRANCOUNT`)
  **continuam abertos**.

O detalhamento do papel de cada step e de cada action, com o que o autor espera deles, está em
`STEPS-E-ACTIONS.md` — que é a fonte para o assunto.
