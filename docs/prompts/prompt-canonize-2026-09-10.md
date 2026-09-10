# Critério de consolidação — CONTEXT v3

> Registro de auditoria do `/canonize` de 2026-09-10. Existe para permitir regerar ou contestar a
> v3 sem reconstituir a sessão.

## Entrada

| Fonte | Estado |
|---|---|
| `docs/input/notas/ARQUITETURA.md` | lido — base da v1 e v2, inalterado nesta sessão |
| `docs/input/notas/LEIA-ME.md` | lido — índice e marcação de procedência |
| `docs/input/notas/ENTREGAVEL-SCRIPTS-SQL.md` | lido — inalterado |
| `docs/input/notas/REGISTRO-IMPLICITO-NA-ACTION.md` | lido — **com seção nova de 2026-09-10** |
| `docs/input/notas/PAPEL-DA-SPT-E-ERROS.md` | lido — **com seção de revogação de 2026-09-10** |
| `docs/input/notas/COLECAO-DE-ERROS.md` | lido — **duas seções novas de 2026-09-10** |
| `docs/input/notas/STEPS-E-ACTIONS.md` | **nota nova** desta sessão |
| `docs/input/notas/VOCABULARIO-E-GUARDAS.md` | **nota nova** desta sessão |
| `docs/input/notas/MOTOR-EM-DUAS-PLATAFORMAS.md` | **nota nova** desta sessão |
| `docs/input/research/SPA2.md`, `spa_lancccor.sql`, `spa_bloqueiosaldo.sql` | consultados via as notas que os citam com linha |
| `decisions/ADR-001` a `ADR-007` | lidos; ADR-007 é novo desde a v2 |
| `docs/canonical/CONTEXT.md` v2 | lido inteiro antes de reescrever; arquivado em `docs/history/CONTEXT-v2-2026-09-10.md` |

`docs/input/scope/`, `docs/input/interviews/`, `docs/input/assets/` e `docs/design/` estão vazias.
`brain/` e `app/` não foram lidos, conforme o comando.

## Critério

### 1. A mudança estrutural: essência × plataforma

A v2 escrevia a essência do motor **em C#** — tipos, `record`, `System.*`. Com a decisão de gerar o
componente também em Go, isso deixou de ser descrição e virou confusão de níveis.

Critério aplicado: **cada afirmação foi classificada em essência (vale para as duas plataformas) ou
plataforma (expressão idiomática de uma)**. Onde a v2 dizia `IBksProcedureExecutor`, a v3 diz "a
porta de execução de procedure" e mostra o nome .NET onde o nome importa. Onde a forma em C# é
ilustrativa e útil — as options, o DDL — ela ficou, marcada como forma de uma plataforma.

Nenhuma decisão foi alterada por essa reclassificação. O que mudou foi o **nível de abstração da
redação**, não o conteúdo.

### 2. O que entrou como decisão nova

Só o que uma nota marca `[AUTOR]` ou um ADR fecha:

| Entrou | De onde |
|---|---|
| duas plataformas, spec neutra como lei, .NET primeiro, um repositório | MOTOR-EM-DUAS-PLATAFORMAS §1-2 |
| regra de paridade nos dois sentidos | MOTOR-EM-DUAS-PLATAFORMAS §2 |
| `(T, error)` em Go, `BksResult<T>` no .NET | MOTOR-EM-DUAS-PLATAFORMAS §5 |
| `Register` fora da API pública | ADR-007 |
| `[10]` como ponto de mapeamento de contrato; dois usos de `[50]` | STEPS-E-ACTIONS §2 |
| "transação" = handler de um tipo de transação | STEPS-E-ACTIONS §2 |
| `[40]` chama uma action por vez; o cliente encadeia | COLECAO-DE-ERROS §5 |
| compensação como nova alteração; estorno com referência cruzada | STEPS-E-ACTIONS §3 |
| log de negócio com dois campos; o `E` não existe | STEPS-E-ACTIONS §4 |
| duas `spx` por SRP, log encapsulando idempotência | STEPS-E-ACTIONS §5 |
| validação em bloco só de consulta, sem transação | STEPS-E-ACTIONS §5 |
| o motor não classifica o negócio de quem o usa | COLECAO-DE-ERROS §7 |
| exceção sem envelope é sempre infraestrutura | COLECAO-DE-ERROS §8 |
| `IsExposable` não existe; `Origin` é o segundo eixo | COLECAO-DE-ERROS §9 |
| a faixa não arbitra; o `type` da `spt` manda | COLECAO-DE-ERROS §10 |
| par técnico + reportável, mensagem padrão configurável | COLECAO-DE-ERROS §11 |
| coleção neutra sempre; nada de HTTP no componente | COLECAO-DE-ERROS 2ª rodada |
| vocabulário normativo com guardas de caso positivo e negativo | VOCABULARIO-E-GUARDAS |
| documento incremental de conhecimento de Go | MOTOR-EM-DUAS-PLATAFORMAS §7 |

### 3. O que foi revogado, e como isso ficou visível

Três afirmações da v2 deixaram de valer. Nenhuma foi apagada em silêncio — cada uma aparece na v3
com nota do que a substituiu:

| Revogado na v2 | Substituto |
|---|---|
| `Register` como flag componível pelo chamador | ADR-007 — o motor liga o bit |
| "se o `type` vier incoerente com o `code`, a faixa numérica é a fonte confiável" | o `type` da `spt` manda |
| `[40] Processing` "chama a `spt` com `Execute` e `Confirm`" | `[40]` chama uma action por vez |

Um quarto item foi revogado **dentro desta mesma sessão**, antes de chegar ao canônico: o modo de
erro configurável (neutro × HTTP). A v3 registra a revogação porque o raciocínio é instrutivo —
componente não faz HTTP.

### 4. O que não entrou

- **`IsExposable`** — proposto em COLECAO-DE-ERROS §4 como `[INFERIDO]`, revogado por decisão do
  autor em §9. Não aparece na v3 nem como possibilidade.
- **A faixa `Business` restrita a "invariante que exige lock"** — proposta em PAPEL-DA-SPT §3,
  revogada em COLECAO-DE-ERROS §10.
- **Caminhos B e C para o Result em Go** — descartados; ficam só na nota.
- **O `RAISERROR` do SPA2** — decisão explícita de não herdar.
- **Nome de arquivo, layout de pasta e granularidade de spec** — são `[EM ABERTO]` nas notas e
  entraram como lacuna 9, não como decisão.

### 5. Tratamento das lacunas

Passaram de 4 para 9. As 4 antigas seguem abertas e inalteradas. As 5 novas vieram todas de
`[EM ABERTO]` ou `[INFERIDO]` explícito nas notas — **nenhuma foi inventada para parecer completo, e
nenhuma foi fechada por inferência.**

Agrupadas por natureza (empacotamento / contrato / forma) porque a v2 as listava em bloco único e a
distinção importa: as de empacotamento bloqueiam só a fase final; as de contrato precisam fechar
antes da implementação.

Duas foram promovidas de observação a lacuna formal por consequência da decisão de duas plataformas:
a granularidade das specs (lacuna 9) e a correspondência entre log e máquina de estados (lacuna 5),
que na v2 não existia porque o modelo de dois campos não existia.

## O que a v3 obriga a revisar fora dela

Registrado aqui porque é consequência da consolidação, não parte dela:

| Artefato | Por quê |
|---|---|
| `docs/canonical/PRD-bks-motor-sdk.md` | R12/R13 pelo ADR-007; NF1 (`net10.0`) e NF12 (xUnit) viram requisitos **de plataforma**; requisitos novos de erro; fase para o Go; requisito de paridade comportamental |
| `specs/features/FEAT-transacao-execute.md` | regra 7, critérios com `Execute \| Register`, tipo do erro — e a decisão da lacuna 9 sobre ser neutra ou por plataforma |
| `decisions/ADR-003.md` | já marcado como superseded parcial pelo ADR-007 |
| ADR novo | a decisão de duas plataformas não tem ADR. É a maior decisão de arquitetura desde o ADR-001 e está registrada só em nota |

## Método

Ordem: ler o canônico anterior inteiro → ler as notas novas e as seções novas das antigas → arquivar
a v2 → escrever a v3 de uma vez, não por emenda.

Escrever de uma vez foi escolha: a reclassificação essência × plataforma toca quase toda seção, e
emendar produziria um documento com dois níveis de abstração convivendo — exatamente o defeito que a
v3 existe para corrigir.
