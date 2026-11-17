# Adoção do motor 3.2.0 do NQuantic — quarta colheita

> Material bruto para o `/bks:canonize`. O que está marcado `[AUTOR]` foi decidido em 2026-11-16 e
> virou o ADR-050; o resto é pesquisa.

## Estado em 2026-11-16

### Por que esta nota existe

`[AUTOR]` "Faça mais uma análise comparativa com a versão mais recente do motor em NQuantic e veja se
precisamos trazer mais ajustes para este motor, que será genérico para minhas aplicações backside."

`[PESQUISA]` A colheita anterior, a `ADOCAO-NQUANTIC-V3.md`, leu o 3.0.0 em `f5ad1c0`. Fontes lidas
agora, no repositório `X:/2brains/repos/w3/nquantic`, branch `docs/v3`:

| Fonte | O que traz |
|---|---|
| `app/dotnet/nq-sdk/CHANGELOG.md` | 3.1.0 (28/10), 3.1.1 (30/10) e 3.2.0 (04/11); tags `v3.1.1` e `v3.2.0` |
| `decisions/ADR-087` a `ADR-114` | o que mudou desde o 3.0.0; só a 088 e a 096 tocam o motor |
| `outputs/maintainability/nq-sdk_componente_2026-11-08.html` | parecer da 3.2.0: **79,5, Bom**, confiança alta |
| `app/dotnet/nq-sdk/src/.../NqSptParameters.cs`, `NqSptActionRunner.cs`, `NqDirectExecutor.cs` | onde o bit Registrar é montado |

Desde 04/11 nenhum código do motor NQ mudou; o último commit do componente, `e776310`, só reescreve uma
seção do `ARCHITECTURE.md`.

### O que cada versão mudou e o que o BKS faz com isso

| Versão NQ | Mudança | No BKS |
|---|---|---|
| 3.1.0 | tempo limite da `spt` por transação, no catálogo | já está: ADR-039 § 7, `timeout_seconds` |
| 3.1.0 | a confirmada não se desfaz por falha da aplicação (ADR-088 NQ) | já está: ADR-039 |
| 3.1.1 | códigos de erro saem da `sys.messages` do SPA; saem as faixas por família (ADR-096 NQ) | não entra: é o domínio de erros de um banco, não de um motor genérico |
| 3.2.0 | o log segue a coluna `GravaLog` do catálogo; `spt` que persiste sem o bit recusa com `50917` | entra adaptado: ADR-050 |

`[PESQUISA]` Ficam fora também a ADR-093 NQ, com as faixas de código de transação por produto, e as
ADR-107 a 109 NQ, que tratam só das APIs BKS do NQ.

### O bit `Register`

`[PESQUISA]` No NQ, o executor direto chama a `spt` com `Executar`, e até a 3.1.1 o bit Registrar ia
junto, como em toda transicionadora: a consulta de saldo gravava log. A 3.2.0 passou a decisão para a
`GravaLog` da `dbo.Transacao`, com `0` nas consultas `100` e `99100`.

`[PESQUISA]` No BKS o furo é o mesmo, e pior: o ADR-046 diz que a validação de senha, uma consulta pelo
executor direto, não vai ao log. Pelo ADR-007, ela iria.

`[AUTOR]` **O tipo do executor decide o bit, sem coluna no catálogo.** O transacional sempre registra;
o direto nunca. A `spt` declara `c_persists`, e a que persiste recusa a chamada sem o bit com
`Infrastructure` `50600`. A coluna do NQ foi recusada porque, no BKS, a consulta que esquece o `false`
deixa uma linha `P` órfã, e o transacional com `false` não conclui a chave. [ADR-050]

`[PESQUISA]` Divergência sem ação: o `NqSptParameters.cs:50` não liga o bit quando a action traz
`Validar`. O ADR-007 do BKS liga em `Validate | Execute`, e a borda `E2` do `TEST` do esquema prova
isso. Não foi verificado se o NQ chega a mandar a combinação.

### Lições do parecer de 08/11 para a FEAT de transação

`[PESQUISA]` Nenhuma pede ajuste agora; entram como meta na especificação da FEAT de transação.

| Achado NQ | O que é | O que o BKS faz |
|---|---|---|
| G11 | o contexto da transação tem dois estados mutáveis escritos pelo runner, `ReturnedState` e `WritesLog` | o estado de cada action fica fora do contexto, que segue imutável |
| G01 | 10 saltos de `INqSession.ExecuteAsync` até o Dapper | fixar o teto de saltos na FEAT de transação |
| G10 | `NqContractMatcher.Match` com 69 linhas, `NqSptActionRunner.RunAsync` com 60 | fixar o teto de tamanho para os dois equivalentes |
| G26 | a leitura do catálogo não é provada por teste de integração | o BKS já prova o esquema com `Testcontainers.PostgreSql` (ADR-049); a leitura do catálogo pelo motor entra na FEAT de transação |
| G22 | a 3.1.1 trocou 43 constantes públicas numa versão patch | nada a fazer: os códigos do BKS são internos, e mudança de contrato sobe a major |

### O que muda no canônico

- § Valores e combinação: o bit `16` vai só na chamada do executor transacional.
- § O executor: o executor direto chama a `spt` com `Execute`, sem o bit.
- § O papel da `spt`: a constante `c_persists` e a recusa `50600`.
- § Faixas de código: o `50600`, `Infrastructure`, gerado pela `spt`.
