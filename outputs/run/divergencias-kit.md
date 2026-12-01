# Divergências entre as skills do kit e o motor

Lista onde as skills que este projeto cita dizem outra coisa do que o motor concretizou, e o texto que cada
uma ganharia. É a T-06 do plano `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md` e a fonte da
T-07, que altera as skills no `prj-bks-kit`.

**Siglas.** TXC (Transaction Context, o contexto somente leitura da transação) · NQ (NQuantic, o motor de
referência) · ADR (registro de decisão) · FEAT (especificação de funcionalidade) · `spt` (a stored
procedure de transação) · D1 a D5 (as divergências da tabela abaixo) · E1 (a exceção que segue).

- **Fontes:** `docs/canonical/CONTEXT.md` v21, § Divergências com skills; `bks-dotnet-solutions` 3.0 no
  `prj-bks-kit` 1.2.0 (`SKILL.md` e `references/txc-base.md`); `nqsdk` 3.2.0, em `X:/Claude/skills/nqsdk/`.
- **Estado:** fechado e aplicado em 2026-12-01. O autor escolheu a opção (b): o modo `base` fica, e o
  modo `motor` ganha regras e templates próprios.
  - `prj-bks-kit` 1.3.0, commit `077b427`, branch `feat/txc-motor`; o plugin `bks` instalado foi
    atualizado de 1.1.1 para 1.3.0.
  - `bks-harness`, commit `24dafd9`, branch `dev-v1`, com o mesmo conteúdo; ali as restrições do modo
    `motor` são as 43 a 50.
  - A cópia solta de `X:/Claude/skills/bks-dotnet-solutions`, retrato antigo do `bks-harness`, foi
    movida para `X:/Claude/skills-archive/2026-12-01/`. A de `X:/Claude/skills/bks-sdd` foi
    sincronizada com o `bks-harness`.
  - A D5, da `nqsdk`, foi tratada à parte, com cópia anterior no mesmo arquivo morto.

---

## O ponto que muda a proposta

O CONTEXT registra a divergência como aprendizado: as regras 14, 16 e 17 da `bks-dotnet-solutions`
deveriam seguir o motor. Lendo a skill inteira, as três regras não descrevem o motor. Elas descrevem
o modo `txc: "base"`, em que a skill **gera** um pipeline local em `Application/Pipeline/`, a partir do
`references/txc-base.md`, e o executor grava por repositório, sem `spt` e sem catálogo no banco.

O motor é outro modo. A própria skill o nomeia e o deixa de fora:

> O `txc: "motor"` (pacote do motor de transações, biblioteca .NET fora do kit) não é gerado por esta
> skill; é o caminho de migração.

A diferença decide o texto:
- **Válido nos dois modos:** a chave da regra 14, opcional e da transação.
- **Só no modo `motor`:** o `rule_in_spt` da regra 16 e a coluna `uses_idempotency` da regra 17 vêm do
  catálogo no banco, e a `spt` não existe no `base`.
- **Hoje:** o modo `motor` não tem nenhuma regra na skill. Quem gera um consumidor do `Bks.Engine` lê as
  regras do `base` e escreve código que o motor não aceita, como `BksQueryExecutor`, `ApplyRule`
  síncrono e `ExecuteAsync(code, input, ct)` sem a chave.

## As divergências

<!-- bks-escrita: ignorar -->

| # | Skill e regra | Texto atual | O que o motor concretizou | Texto proposto | Vale para | Origem |
|---|---|---|---|---|---|---|
| D1 | `bks-dotnet-solutions`, regra 14 | "toda operação é transação registrada por código; o adapter só chama `IBksSession.ExecuteAsync(code, input)`" | `ExecuteAsync<TIn, TOut>(code, input, idempotencyKey, ct)`; a chave é opcional, da transação, e só o código com idempotência a exige, depois do catálogo | "toda operação é transação registrada por código; o adapter só chama `IBksSession.ExecuteAsync(code, input, idempotencyKey, ct)`. A chave é da transação, não da sessão: opcional na chamada e exigida só pelo código que usa idempotência" | `motor`; no `base`, só se o autor quiser trocar o `IBksIdempotentInput` pelo parâmetro | ADR-053, ADR-054 |
| D2 | `bks-dotnet-solutions`, regra 16 | "regra de negócio só no `ApplyRule`; a `[10]` valida só a entrada, sem I/O" | a regra mora no `ApplyRuleAsync` ou na `spt`, conforme a coluna `rule_in_spt` do catálogo; com a regra na `spt`, o motor não chama o `ApplyRuleAsync` | "regra de negócio no `ApplyRuleAsync`, ou na `spt` quando o catálogo declara `rule_in_spt`; nunca nos dois. A `[10]` valida só a entrada, sem I/O" | só `motor` | ADR-054 |
| D3 | `bks-dotnet-solutions`, regra 17 | "toda escrita é `BksTransactionalExecutor`, com `[20]`; consulta é `BksQueryExecutor`, uma por código" | uma base só, `BksTransactionalExecutor<TEnvelope, TValidation, TOut>`, para escrita e consulta; a consulta é transação completa sem log nem idempotência; a `[20]` existe pela coluna `uses_idempotency`, e idempotência exige log | "toda transação, escrita ou consulta, é `BksTransactionalExecutor`, uma por código. O catálogo declara, por código, se grava log, se usa idempotência, o que liga a `[20]`, e onde mora a regra. Não existe `BksQueryExecutor`" | só `motor` | ADR-054 |
| D4 | `bks-dotnet-solutions`, templates 3 a 6 | `BksTransactionSeed`, `ApplyRule` síncrono, `BksQueryExecutor`, `AddBksQuery`, `ExecuteAsync(code, input, ct)` | `BksEnvelopeSeed(Context, Code)`, `ApplyRuleAsync`, base única, só `AddBksTransaction<TIn, TEnvelope, TOut>`, chave no `ExecuteAsync`, `ToInputMessage` com `BksActionMessage.From<T>` | templates do modo `motor`, ao lado dos do `base`, tirados da API de exemplo do projeto: `samples/Bks.Engine.Sample.Api/` | só `motor` | ADR-053, ADR-054, ADR-058 |
| D5 | `nqsdk`, a skill inteira | frontmatter `version: 3.2.0`, mas o corpo descreve a 2.x: 46 tipos; o mapeador `INqTransactionMapper`; `INqIdempotencyStore` e `INqActionRunner` públicos em `Extensibility`; a `[30]` de resolução de conta; as pastas antigas de `Internal/`; as métricas com `nq.modo` e `nq.desfecho` | o NQ 3.0.0 tirou o runner e o store do público e tirou o mapeador; chegou a 40 tipos; trocou a telemetria pelas Semantic Conventions. Faltam também os itens das versões seguintes, listados abaixo da tabela | reescrever o corpo a partir do `CHANGELOG.md` e do `ARCHITECTURE.md` do `nq-sdk` na tag `v4.0.0` | o NQuantic, não este projeto | CONTEXT § Divergências com skills; `docs/input/notas/ADOCAO-NQUANTIC-V3-2.md` |

<!-- /bks-escrita -->

Os itens que faltam na `nqsdk`, além do 3.0.0, são estes:
- **3.1.0:** o tempo limite.
- **3.1.1:** os códigos novos.
- **3.2.0:** o bit Registrar pela `GravaLog`.
- **3.3.0:** a `NqAccount.AccountTypeDescription` e a recusa `60166`.
- **4.0.0:** a base única de executor e o log, a idempotência e a regra na `spt` decididos pelo catálogo.

## A exceção que segue

<!-- bks-escrita: ignorar -->

| # | Skill e regra | O que diz | O que o motor faz | Por quê | Origem |
|---|---|---|---|---|---|
| E1 | `bks-dotnet-solutions`, `references/worker-patterns.md` | configuração por `IOptions<T>`, com `AddOptions<T>()` e `ValidateOnStart()` | recebe a `BksEngineOptions` pronta, `record` imutável, validada na hora pelo `AddBksEngine` | é o padrão de biblioteca que recebe options imutáveis; a skill continua valendo para API e Worker | ADR-047 |

<!-- /bks-escrita -->

A exceção não muda a skill. Ela pode ganhar uma linha que admita a forma para biblioteca, se o autor quiser.

## Onde o motor diverge e a skill está certa

Não são aprendizado: são defeitos do motor que o parecer de 2026-12-01 apontou, e o backlog aprovado já os
corrige antes da 4b.

<!-- bks-escrita: ignorar -->

| Regra da skill | O que o motor faz | Ação do backlog |
|---|---|---|
| 21, proibido `.GetAwaiter().GetResult()` | o `SchemaReader` bloqueia assim na primeira leitura de cada schema | C3 |
| 23, `ConfigureAwait(false)` em todo `await` de biblioteca | nenhum dos 45 `await` o usa | C4 |

<!-- /bks-escrita -->

## Duas observações para a T-07

1. **Há duas cópias da `bks-dotnet-solutions`.** A do `prj-bks-kit` e a de `X:/Claude/skills/`, e elas
   diferem. A T-07 altera a do kit; a outra deve ser removida ou sincronizada, senão a sessão pode carregar
   a versão velha.
2. **A `nqsdk` não está no `prj-bks-kit`.** Ela mora em `X:/Claude/skills/nqsdk/`, fora do kit. A T-07, que
   trabalha num branch do kit, não a alcança. A reescrita dela é tarefa à parte, de quem mantém o NQuantic.

## A pergunta

Onde entram a D1 a D4?

- **(a) Reescrever o modo `base` à imagem do motor.** As regras 14, 16 e 17 mudam no lugar, e o
  `txc-base.md` e os templates 3 a 6 também. O `base` passaria a ter catálogo, regra na `spt` e base
  única, coisas que hoje ele não tem, porque grava por repositório.
- **(b) Manter o modo `base` e escrever o modo `motor`.** As regras 14, 16 e 17 do `base` ficam. O modo
  `motor` ganha regras próprias, com o texto proposto da D1 à D3, e templates tirados da API de exemplo, na
  D4. A frase "não é gerado por esta skill" vira "não gera o motor; gera o consumidor dele".
- **(c) Como a (b), e o `base` adota só a chave opcional da D1.** No `base`, a consulta não precisaria
  mais declarar chave.

**Recomendação: (b).** O motor resolve com a `spt` e o catálogo o que o `base` resolve com repositório.
Levar as regras 16 e 17 para o `base` lhe daria conceitos que ele não tem. Hoje a falta está do outro
lado: o modo `motor` não tem regra nenhuma, e é ali que o gerador erra.
