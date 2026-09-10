---
projeto: bks-motor-sdk
version: 3
status: rascunho
atualizado: 2026-09-10
fontes:
  - docs/input/notas/ARQUITETURA.md
  - docs/input/notas/LEIA-ME.md
  - docs/input/notas/ENTREGAVEL-SCRIPTS-SQL.md
  - docs/input/notas/REGISTRO-IMPLICITO-NA-ACTION.md
  - docs/input/notas/PAPEL-DA-SPT-E-ERROS.md
  - docs/input/notas/COLECAO-DE-ERROS.md
  - docs/input/notas/STEPS-E-ACTIONS.md
  - docs/input/notas/VOCABULARIO-E-GUARDAS.md
  - docs/input/notas/MOTOR-EM-DUAS-PLATAFORMAS.md
  - docs/input/research/SPA2.md
  - docs/input/research/spa_lancccor.sql
  - docs/input/research/spa_bloqueiosaldo.sql
  - decisions/ADR-001.md
  - decisions/ADR-002.md
  - decisions/ADR-003.md
  - decisions/ADR-004.md
  - decisions/ADR-005.md
  - decisions/ADR-006.md
  - decisions/ADR-007.md
---

# CONTEXT — bks-motor-sdk

Contexto canônico consolidado. Fonte para o `/prd` e, depois, o `/spec`.

Este documento não introduz decisão: consolida o que já está fechado nas notas de
`docs/input/notas/` e nos ADRs 001 a 007. Onde a fonte é omissa, o ponto aparece em **Lacunas**,
nunca preenchido por inferência.

## O que mudou desde v2

**O motor passa a ser especificado em duas plataformas — .NET e Go.** É a mudança estrutural desta
versão. O documento deixa de escrever a essência em C# e passa a separar **o que o motor é** de
**como cada plataforma o expressa**. [MOTOR-EM-DUAS-PLATAFORMAS.md]

**`Register` sai da API pública.** O `[Flags]` fica com quatro valores; o motor liga o bit `16` ao
montar `@pAction`. O contrato SQL não muda. [ADR-007, supersede parcialmente ADR-003]

**O papel de cada step ganhou o detalhamento do autor.** `[10]` é também ponto de mapeamento e
transformação de contrato, não só validação de formato; `[50]` tem dois usos nomeados. E "transação"
passa a designar o **handler de um tipo de transação**. [STEPS-E-ACTIONS.md]

**A cadeia de actions é encadeada pelo cliente, não pelo motor.** `[40] Processing` chama **uma
action por vez** — a descrição anterior ("chama a `spt` com `Execute` e `Confirm`") sugeria o motor
orquestrando e foi corrigida. [COLECAO-DE-ERROS.md §5]

**O tratamento de erro fechou em três pontos que eram lacuna:** exceção sem envelope é sempre
infraestrutura; `IsExposable` não existe — política de exposição é do cliente; e o motor **não
reescreve** a classificação de quem ele chama. [COLECAO-DE-ERROS.md §7-12]

**`BksError` ganha um segundo eixo** — `Origin`, o diagnóstico de por onde o erro entrou — e o
resultado passa a carregar **coleção** de erros, não um só. [COLECAO-DE-ERROS.md §9]

**A tabela de log de negócio tem dois campos, não um.** Status ∈ `P` | `C`, mais um campo de estorno
`null` por padrão. O `E` como terceiro valor de status **não existe**. [STEPS-E-ACTIONS.md §4]

**São duas `spx`, por responsabilidade única** — log e idempotência, com a de log encapsulando a de
idempotência. [STEPS-E-ACTIONS.md §5]

**Vocabulário normativo com guardas executáveis** entra como prática do projeto, com o mecanismo
herdado do NQuantic e o léxico próprio. [VOCABULARIO-E-GUARDAS.md]

**Contagem de lacunas:** 4 na v2, 9 na v3. Nenhuma das novas bloqueia o `/prd`: são de forma
(nome de arquivo, layout, granularidade de spec), não de conceito. As 4 antigas seguem abertas.

---

## Propósito do produto

`bks-motor-sdk` é um **componente reusável** que padroniza o fluxo transacional de APIs e serviços
sobre banco relacional. Não é serviço: não tem host, interface nem ponto de entrada de produção — é
referenciado por quem executa a transação. [CLAUDE.md, ARQUITETURA.md]

O motor existe para dar, de forma reusável e verificável, o que hoje se reescreve a cada projeto:

- **fluxo padronizado** em etapas de ordem fixa, com pontos de extensão declarados
- **contrato único de acesso a dados** — toda transação fala com o banco pela mesma assinatura
- **ciclo de vida explícito da transação**, com estado durável, recuperação e compensação
- **idempotência orquestrada**, com replay barato
- **observabilidade embutida**, sem a aplicação montar span à mão

O ponto de partida foi o motor do NQuantic (`nq-sdk`), tomado como **referência consultável e não
normativa**. A consolidação de 2026-09-08 divergiu dele em quase todos os eixos, por decisão
deliberada: sai o vocabulário bancário, sai o cofre de credencial, sai a hierarquia de agência, sai
o acoplamento a um schema legado. [ARQUITETURA.md, ADR-001 a ADR-004]

> Estado do `nq-sdk` em 2026-09-07: só `Core/Domain` e `Core/Enums` implementados. O que se herdou
> foi desenho, não implementação. [`[INFERIDO]` em ARQUITETURA.md]

### O que o motor dá, e o que ele não decide

`[AUTOR]` O motor **dá autonomia ao consumidor e estabelece um padrão de estruturação através dos
steps — não orquestra a cadeia de actions.** É a frase que separa este motor de um framework de
orquestração, e ela governa várias decisões abaixo: quem encadeia `Validate → Execute →
Confirm/Cancel` é o cliente; quem compensa é a aplicação, no `catch` dela; quem decide o que fazer
com uma transação recuperada é o consumidor. [COLECAO-DE-ERROS.md §5, ADR-005]

---

## As duas plataformas

`[AUTOR]` O componente será gerado em **.NET e em Go**. O consumidor poderá ser uma API ou serviço
em qualquer das duas; o alvo real ainda não está definido, e o autor quer o motor nas duas.
[MOTOR-EM-DUAS-PLATAFORMAS.md §1]

A consequência de método é o que estrutura este documento: **a essência do motor é especificada
separada da linguagem em que é construído.** Sem isso, a segunda plataforma vira tradução de código
em vez de implementação de contrato.

| | |
|---|---|
| Fonte de verdade | a especificação neutra — este documento e o que dele deriva |
| Igualdade cobrada por | **comportamento observável**, não por forma de tipo |
| Nomes | paridade sempre que não quebrar idioma; divergência registrada, nunca silenciosa |
| Ordem de construção | **.NET primeiro, Go depois** |
| Repositório | um só, pastas por plataforma |

### A regra de paridade

`[AUTOR]` **Entender a essência do motor e implementar em Go com o padrão da linguagem. Não precisa
trazê-la para o .NET.**

A paridade nunca é motivo para distorcer nenhum dos dois lados — nos dois sentidos: Go não recebe
forma de .NET só para parecer com ele, **e o .NET não recebe forma de Go** porque o Go precisou
divergir. A divergência de uma plataforma fica contida nela; o que atravessa as duas é o
comportamento. [MOTOR-EM-DUAS-PLATAFORMAS.md §2]

Em caso de dúvida sobre onde a paridade custa idioma, a decisão volta ao autor com opções,
explicação e recomendação — não se resolve por conta.

### O que é essência, o que é plataforma

**Essência — não muda por plataforma:** o contrato da `spt`, o envelope de saída, as actions e a
regra de combinação, as cinco etapas e sua ordem, a máquina de estados e a guarda atômica, o log de
negócio, as `spx`, os eixos e faixas de erro, a chave de idempotência, o ciclo do NSU, a compensação
por ação inversa. Tudo isso está nas seções seguintes e vale para as duas.

**Os scripts SQL são o mesmo artefato para as duas plataformas.** É a prova mais concreta de que a
essência já era neutra: metade do produto nunca foi .NET. [MOTOR-EM-DUAS-PLATAFORMAS.md §3]

**Plataforma — expressão idiomática de cada uma:** [`[INFERIDO]` em MOTOR-EM-DUAS-PLATAFORMAS.md §4]

| Assunto | .NET | Go |
|---|---|---|
| injeção de dependência | `IServiceCollection`, escopo `Scoped`/`Singleton` | construtor explícito; escopo por valor no contexto |
| configuração | `IConfiguration` | o que o host usar |
| imutabilidade | `record` | struct com campos não exportados e construtor |
| bitmask de action | `[Flags] enum` | tipo nomeado sobre inteiro, constantes com shift |
| coleção somente leitura | `IReadOnlyList<T>` | slice devolvido por cópia |
| telemetria | `ActivitySource` / `Activity` | `otel.Tracer` / `Span` |
| acesso a dados | Dapper | `database/sql`, `pgx` |
| ciclo de vida do host | `IHostedService` | goroutine mais `context.Context` |
| cancelamento e prazo | `CancellationToken` | `context.Context` |

### O transporte do resultado — onde as duas divergem

`[AUTOR]` É o único ponto em que a paridade encostou no idioma, e foi decidido pela divergência.

O .NET usa `BksResult<T>` carregando a coleção de erros. Em Go, o equivalente idiomático de "falha
que não é exceção" é `(T, error)` — e o motor **devolve `(T, error)`, com um erro concreto agregador
que expõe a coleção**, alcançável por `errors.As`.

| | .NET | Go |
|---|---|---|
| transporte do resultado | `BksResult<T>` com `Errors` | `(T, error)` |
| tipo de erro | `BksError` | `BksError` |
| coleção de erros | `IReadOnlyList<BksError>` na própria `BksResult` | no erro agregador, por `errors.As` |
| como o chamador testa | `if (!result.IsSuccess)` | `if err != nil` |

O que o Result Pattern existe para garantir — erro de negócio não vira exceção/panic, e a coleção
chega inteira ao chamador — `(T, error)` com agregador entrega igual. `BksError` continua idêntico
nas duas **como dado**; o que difere é só o transporte. E, pela regra de paridade, **o .NET não muda
por causa disso**. [MOTOR-EM-DUAS-PLATAFORMAS.md §5]

### Layout do repositório

```
bks-motor-sdk/
  docs/canonical/     especificação neutra — a lei
  specs/              FEAT/TEST/TASK
  app/
    dotnet/           implementação .NET
    go/               implementação Go
    sql/              scripts de banco — compartilhados
```

> [!uncertain] `app/sql/` é proposta da nota, não decisão registrada. Os scripts hoje são descritos
> como parte do entregável sem lugar fixo. [MOTOR-EM-DUAS-PLATAFORMAS.md §8]

---

## Usuários

O consumidor do motor é **o próprio time de desenvolvimento**, não um usuário final. Duas formas de
uso, ambas de primeira classe: [ADR-001]

| Consumidor | Escopo de sessão | Origem da identidade |
|---|---|---|
| **API HTTP** | `Scoped` — uma sessão por requisição | header da requisição |
| **Worker / daemon** | `Singleton` — uma sessão na subida | configuração; o `UserId` é o próprio serviço |

O motor não presume qual dos dois está ativo: o acessor de sessão atende os dois com a mesma
assinatura. [ADR-001]

`[AUTOR]` Com a regra de negócio na aplicação e os steps no motor, o consumidor pode implementar
API, serviço ou qualquer aplicação — síncrona ou assíncrona, **inclusive baseada em SEDA**. O motor
não presume o modelo de hospedagem. [STEPS-E-ACTIONS.md §2]

---

## Escopo

### Dentro

- **Componente em .NET e em Go**, com a essência especificada de forma neutra
  [MOTOR-EM-DUAS-PLATAFORMAS.md]
- **Pacotes .NET**: `Bks.Engine` (Core), `Bks.Engine.SqlServer`, `Bks.Engine.PostgreSql` [ADR-004]
- **Scripts de banco**: schema do journal, tabela de log de negócio, `spx` auxiliares e o
  **template de `spt` normativo** — o motor é um combo de biblioteca **mais** scripts [ADR-002]
- Pipeline de cinco etapas com obrigatoriedade declarada [ADR-003]
- Contrato fixo de `spt`: assinatura única para toda transação do sistema [ADR-002]
- Máquina de estados da transação, com recuperação e estorno [ADR-003]
- Idempotência com guarda de replay [ADR-003, ADR-004]
- Journal transacional em duas camadas [ADR-003]
- Observabilidade por OpenTelemetry, com `TraceId` e `SpanId` no contrato [ARQUITETURA.md]
- **Vocabulário normativo com guardas executáveis** [VOCABULARIO-E-GUARDAS.md]

### Fora

| O que | Por que |
|---|---|
| Host, interface, ponto de entrada de produção | é componente, não aplicação [CLAUDE.md] |
| **Qualquer coisa de HTTP** | componente não faz HTTP; quem expõe decide o status pelo `Type` do erro [COLECAO-DE-ERROS.md, 2ª rodada] |
| ORM, SQL ad-hoc | procedure-only é premissa do processo transacional [ADR-002] |
| Cofre de credencial | configuração vem do host [ADR-001] |
| Publicação de evento (broker) | não é decisão do motor; o consumidor tem o journal e publica no próprio host [ADR-002] |
| Scheduler / varredura de transação órfã | o motor entrega a operação de recuperação; a varredura é do host [ADR-003] |
| Regra de negócio | roda na aplicação, nos steps [ADR-004, PAPEL-DA-SPT-E-ERROS.md §1] |
| **Orquestração da cadeia de actions** | quem encadeia é o cliente [COLECAO-DE-ERROS.md §5] |
| **Política de exposição de erro** | liberdade total do cliente [COLECAO-DE-ERROS.md §9] |
| Montagem do response | acontece no adapter, fora do pipeline [ADR-004] |
| Modelos de domínio prontos | não há estrutura bancária aqui [ADR-004] |
| Vocabulário e hierarquia de agência bancária | sai inteiro; quem tiver põe no payload [ADR-004] |
| Implementação do provedor de data de referência | a porta é declarada, a implementação é do consumidor [ADR-001] |

---

## Steps — a padronização do fluxo

`[AUTOR]` Os steps são a maneira de **uniformizar e padronizar a construção de um fluxo
transacional**, e são o lugar onde a regra de negócio do consumidor roda. O motor já entrega o
esqueleto — pré-processamento, processamento e pós-processamento — e acrescenta dois steps
específicos. [STEPS-E-ACTIONS.md §2]

Cinco etapas de ordem fixa; o consumidor não reordena, só decide se registra as opcionais. [ADR-003]

| # | Etapa | Obrigatória | Papel |
|---|---|---|---|
| `[10]` | Validation | não | regras **mínimas de acionamento** da transação; e **mapeamento ou transformação de contrato**, da porta de consumo do cliente para a porta de entrada da transação atendida pelo motor. Não toca no banco |
| `[20]` | Idempotency | **sim** | guarda de replay: diminuir o custo de processar mensagem repetida. Achou a chave, encerra o pipeline |
| `[30]` | PreProcessing | não | enriquece; etapa sobrescrita onde parte da regra de negócio pode rodar. É onde a aplicação chama a `spt` com `Validate` |
| `[40]` | Processing | **sim** | **dar sentido à transação na camada de negócio**. Único ponto de escrita; chama **uma action por vez** |
| `[50]` | PostProcessing | não | (a) conclusão de alguma perna, quando se deseja two-phase commit em arquitetura baseada em eventos; (b) difundir algo que deva ser informado a partir do processamento. **Roda também em falha** |

`[AUTOR]` **A regra de negócio não mora num step só.** Pode ser feita em etapas sobrescritas de
validação e pré-processamento, ou durante o próprio processamento. Os steps ordenam; não prescrevem
em qual deles a regra cabe. [STEPS-E-ACTIONS.md §2]

`[50]` **não monta resposta** — a montagem acontece no adapter, fora do pipeline. Fire-and-forget é
suportado: a aplicação pode responder e deixar `[50]` correr fora do request. [ADR-004]

`[AUTOR]` **A telemetria e as funções comuns são do próprio step, não do consumidor.** O step base
abre o span, mede, captura erro e fecha — quem escreve um step de negócio não escreve instrumentação
de tracing. [REGISTRO-IMPLICITO-NA-ACTION.md §2]

> [!uncertain] O nome e a superfície do tipo base de step não estão fixados, nem que funções além de
> telemetria ele oferece. [REGISTRO-IMPLICITO-NA-ACTION.md §2]

### O que "transação" quer dizer neste projeto

`[AUTOR]` Quando o material diz **a transação**, refere-se ao **handler de tratamento para um tipo
de transação** — não a uma instância de execução nem à transação de banco. É a unidade que o
consumidor escreve ao implementar um tipo transacional sobre o motor. [STEPS-E-ACTIONS.md §2]

O termo é sobrecarregado e os três sentidos convivem: `bks_transaction` é a linha de journal,
`BEGIN TRAN` é a transação ACID, e o handler é a terceira coisa.

### Por que `[20]` não é redundante com a guarda da `spt`

São duas proteções distintas: a etapa `[20]` é guarda de **replay** (resposta já existe, devolve e
encerra); o `UPDATE` com guarda de status é trava de **concorrência**. Sem `[20]`, o request
duplicado atravessaria todo o pipeline para só descobrir no banco que já existe — o ganho aparece
justamente em retry em massa, quando o sistema já está sob pressão. [ARQUITETURA.md]

**Request duplicado com a primeira execução ainda em curso devolve erro de execução em andamento.**
Não há resposta a repetir ainda. Espera embutida no motor foi recusada — segurar thread dentro de
biblioteca é o tipo de comportamento que ninguém consegue ajustar depois. [ARQUITETURA.md]

---

## Actions — o fluxo como o banco o entende

`[AUTOR]` O controle ACID transacional fica no banco, por stored procedure. As actions são a relação
direta disso: cada action é uma **perna do fluxo persistida**. O SPA2 é o precedente — um motor de
controle de máquina de estados em que cada estado é gerado por uma ação nas procedures de transação.
[STEPS-E-ACTIONS.md §3, docs/input/research/]

As actions permitem criar **perna de persistência** para fluxo iniciado (`Execute`), **conclusão de
sucesso** (`Confirm`) e **perna de cancelamento**, com regras de compensação do que já foi efetivado
(`Cancel`). Daí decorrem a guarda de chamada por action, a capacidade de recuperar o estado anterior
ao efetivado, e a chamada de cancelamento de um estado.

### Valores e combinação

`Validate = 1 · Execute = 2 · Confirm = 4 · Cancel = 8` — tipo bitmask. [ADR-003, ADR-007]

- `Execute`, `Confirm` e `Cancel` são **transicionadoras**
- **`Register` não está na API pública.** O motor liga o bit `16` ao montar `@pAction` sempre que a
  action for transicionadora; **o contrato SQL não muda** — o template segue testando
  `@pAction & @cRegister` e o bit chega ligado [ADR-007]
- `Validate` combina com uma transicionadora, ou vai sozinho. `Validate` sozinho não registra;
  `Validate | Execute` registra porque `Execute` registra [ADR-007]
- **nunca duas transicionadoras** na mesma chamada
- o motor é **sempre two-phase**: `Execute` deixa em `Executed`; `Confirm` leva a `Confirmed`
- **action não implementada é no-op**, não erro

### Quem encadeia as actions

`[AUTOR]` **O cliente, não o motor.** [COLECAO-DE-ERROS.md §5]

```
cliente (API ou serviço)
  ├── Validate      → motor → spt traz dados; a aplicação aplica a regra
  └── Execute       → motor → resultado
        sucesso → o cliente aciona Confirm
        erro    → o cliente cai no catch e aciona Cancel
```

É por isso que `[40] Processing` chama **uma action por vez**. A descrição anterior do material —
`[40]` chamando `Execute` **e** `Confirm` — sugeria o motor encadeando as duas e foi corrigida nesta
versão.

### Compensação é nova alteração, não desfazimento

`[AUTOR]` Um dado já alterado e commitado não se desfaz. Guarda-se a chamada que o alterou e,
conhecendo a informação anterior, chama-se de novo para alterar **como se desfizesse** — na verdade
é uma nova alteração. [STEPS-E-ACTIONS.md §3]

Exemplo canônico: transação de débito de 100. No cancelamento, sabendo que o valor é 100 e que a
transação é de débito, o desfazimento **credita** 100.

Isso pode ficar na própria `spt` ou na camada de aplicação — o motor não obriga um dos dois.

**O mesmo mecanismo serve estorno.** Estornando um débito concluído: sabe-se que saiu valor; sendo
estorno, retorna-se o mesmo valor, **grava-se esta nova transação de estorno** e marca-se a concluída
como estornada, **com a chave da transação de estorno** — referência cruzada, para haver rastro.

---

## O papel da `spt`

`[AUTOR]` **A `spt` trabalha só a transação de banco: controle ACID na persistência.** É a diferença
central para o SPA de origem, onde a procedure implementava validação e regra de negócio.
[PAPEL-DA-SPT-E-ERROS.md §1]

A regra de negócio é implementada na camada de aplicação — e é para isso que existem os steps. O
motor não traz regra; ele dá o lugar onde a regra do consumidor roda com telemetria, idempotência e
journal em volta.

O que se herda do SPA é a **mecânica**: bitmask de action, blocos `IF @pAction & @cXxx`, um único
`BEGIN TRAN`, `COMMIT` no fim, `ROLLBACK` em cada guarda. O que não se herda é a **decisão dentro da
procedure**.

> **Ausência de proibição, não volta do SPA.** Quem escreve a `spt` **pode** precisar manter alguma
> regra ali e reportá-la como erro de negócio — o motor aceita e repassa sem questionar. O que se
> abandonou é a `spt` como lugar natural da regra, não a liberdade de quem a implementa.
> [COLECAO-DE-ERROS.md §7, §10]

### Estrutura dos blocos

`[AUTOR]` As `spt`, nas ações específicas, **abrem `BEGIN`**, fazem as alterações necessárias e
**commitam**, sempre com tratamento de erro que permita `ROLLBACK`. **Exceto validações**, que devem
ser blocos **apenas de consulta** — sem escrita, sem transação. [STEPS-E-ACTIONS.md §5]

A estrutura verificada em `docs/input/research/spa_lancccor.sql`, que é a base do template:
[`[PESQUISA]` em REGISTRO-IMPLICITO-NA-ACTION.md §4]

| O que acontece | Onde, no arquivo de referência |
|---|---|
| as cinco constantes de action com os valores `1 · 2 · 4 · 8 · 16` | linhas 90-100 |
| bloco `Validar` — **fora** da transação, com saída antecipada quando a action é só `Validate` | 167, 203 |
| `IF @@TRANCOUNT = 0 BEGIN TRANSACTION` — abre só se ninguém abriu antes | 218-223 |
| blocos `Registrar`, `Executar`, `Confirmar`, `Cancelar`, nessa ordem | 226, 331, 360, 430 |
| `COMMIT` único no fim, condicionado à flag | 459 |

Cada bloco termina com a mesma guarda: erro dispara `ROLLBACK` e retorno imediato.

> [!uncertain] **A guarda de `@@TRANCOUNT` fica ou sai?** O motor chama a `spt` diretamente, sem
> transação aberta por fora, então na prática seria sempre `0`. Manter é barato e protege quem
> aninhar; se a decisão for que `spt` nunca aninha, o template fica mais simples sem ela.
> [`[INFERIDO]` em REGISTRO-IMPLICITO-NA-ACTION.md §4]

### As duas `spx`

`[AUTOR]` **Uma para log, uma para idempotência** — princípio da responsabilidade única. A de **log
encapsula** a de idempotência: no caminho normal a `spt` chama a de log e a de idempotência é
acionada por dentro. A de **idempotência continua chamável por fora**, o que permite à etapa `[20]`
consultar sem passar pelo log. [STEPS-E-ACTIONS.md §5]

Os blocos de persistência chamam a `spx` de auditoria, que é **transparente**: a `spt` não sabe se
ela insere ou atualiza — para a transação tanto faz. A `spt` só precisa saber **se foi feita**, a
**chave** do que foi alterado e o **retorno** que deve devolver.

---

## Acesso a dados

| Decisão | Fonte |
|---|---|
| Procedure-only; sem ORM, sem SQL ad-hoc | ADR-002 |
| O núcleo declara a porta de execução de procedure e não referencia driver | ADR-002 |
| Assinatura única para toda `spt`: **15 entrada + `@pPayload` + 4 saída** | ADR-002, ADR-004 |
| Saída por `OUTPUT` (SQL Server) e `INOUT` (PostgreSQL); entrada idêntica nos dois | ADR-002 |
| Payload como JSON único — sem parâmetros próprios por negócio | ADR-002 |
| Nomenclatura sem underscore: `sptCreateUser`, `spxLogTransaction` | ADR-002 |
| Objetos de banco em inglês — o schema é novo, não há legado a respeitar | ADR-002 |

**O entregável inclui os scripts SQL, não só a biblioteca.** Sem eles o pacote compila e falha em
execução. Os scripts cobrem o schema do journal, a tabela de log de negócio, as `spx` auxiliares e o
template de `spt` normativo. Há um conjunto **por dialeto**, e o template de `spt` também varia com
o dialeto. [ADR-002, ENTREGAVEL-SCRIPTS-SQL.md]

> [!uncertain] **Como os scripts chegam ao consumidor** — embutidos no pacote como recurso,
> publicados em artefato separado, ou versionados só no repositório? Nenhuma fonte decide.
> [ENTREGAVEL-SCRIPTS-SQL.md]

> [!uncertain] **Versionamento dos scripts em relação ao pacote.** Se o schema do journal mudar numa
> versão do motor, como o consumidor migra o banco dele? [ENTREGAVEL-SCRIPTS-SQL.md]

---

## Ciclo de vida da transação

```
Pending -> Executing -> Executed -> Confirmed -> Reversed
   |           |            |
   +-----------+------------+--> Cancelled
               |
               +--> ExecutionUnknown (após ExecutionTimeout)

qualquer compensação que falhe -> CompensationFailed
```

| Estado | O cliente pode |
|---|---|
| `Pending` | `Execute`, `Cancel` |
| `Executing` | nada — travado até o timeout de execução |
| `ExecutionUnknown` | `Cancel` ou `Confirm`, sob decisão explícita |
| `Executed` | `Confirm`, `Cancel` |
| `Confirmed` | estornar, levando a `Reversed` |
| `Cancelled` / `Reversed` | nada — terminal |
| `CompensationFailed` | nada — intervenção humana |

A transição é validada de forma **atômica no `UPDATE`** com guarda de status, nunca num `IF`
anterior — o que resolve concorrência sem lock explícito: em dois `Confirm` simultâneos só um
encontra o estado esperado. `@pExpectedStatus` permite forçar a guarda em retomada e estorno.
[ADR-003]

`Executing` não trava para sempre: passado o timeout de execução, o estado apurado vira
`ExecutionUnknown` — o motor não sabe se o `Execute` commitou e diz que não sabe. [ADR-003]

---

## Registro em duas camadas

| Camada | Onde | O que guarda | Quem escreve |
|---|---|---|---|
| Journal do motor | `bks_transaction`, `bks_transaction_step`, `bks_idempotency` | máquina de estados, payload e result por chamada | `spx` do motor |
| Log de negócio | tabela de log da solução | NSU sequencial, status e marca de estorno | a `spx` de log, na action de registro |

**A auditoria entra no mesmo `BEGIN TRAN` do negócio.** Não há transação autônoma: se a `spt` sai
por `ROLLBACK`, a auditoria vai junto, e isso está correto — nada commitou, o banco está como
estava, e o `Execute` devolveu erro. [ADR-005, supersede ADR-003]

### A tabela de log de negócio — dois campos

`[AUTOR]` **Dois campos, e é o segundo que carrega o significado.** [STEPS-E-ACTIONS.md §4]

| Campo | Domínio | O que diz |
|---|---|---|
| status | `P` · `C` — **só esses dois** | a transação está pendente ou foi confirmada |
| estorno | `null` por padrão, ou marcado | houve estorno |

| status | estorno | Leitura |
|---|---|---|
| `P` | `null` | em curso, nada aconteceu ainda |
| `P` | marcado | **a pendente foi estornada** — cancelamento automático, ainda no fluxo |
| `C` | `null` | concluída |
| `C` | marcado | **depois de confirmada, outra transação veio e a estornou** |

**O `E` como terceiro valor de status não existe.** Estorno é o segundo campo, não um valor do
primeiro. Um status único com três valores perderia justamente a distinção entre cancelar o que
estava pendente e estornar o que já estava confirmado.

O que cada action faz no log:

| Action | No log |
|---|---|
| `Execute` | cria log **pendente**: chave, data e hora de início, e o que foi passado para se fazer |
| `Confirm` | busca pela chave e marca **confirmado** |
| `Cancel` | busca pela chave e **marca o campo de estorno**, sem tocar no status |

> [!uncertain] **Como o log de negócio e a máquina de estados do motor se correspondem.** A leitura
> provável: `Pending`/`Executing`/`Executed` → (`P`, `null`); `Confirmed` → (`C`, `null`);
> `Cancelled` → (`P`, marcado); `Reversed` → (`C`, marcado); `ExecutionUnknown` e
> `CompensationFailed` sem correspondência, por serem estados de operação do motor e não fatos de
> negócio. Falta confirmar se `Cancelled`/`Reversed` continuam existindo como nomes no motor.
> [`[INFERIDO]` em STEPS-E-ACTIONS.md §4]

### DDL do journal

Forma SQL Server; o adapter PostgreSQL usa os tipos equivalentes. [fechado em 2026-09-08]

```sql
CREATE TABLE bks_transaction (
    CorrelationId    uniqueidentifier NOT NULL PRIMARY KEY,
    TenantId         varchar(50)      NOT NULL,
    IdempotencyKey   varchar(100)     NOT NULL,
    TransactionCode  varchar(30)      NOT NULL,
    Status           varchar(20)      NOT NULL,
    Nsu              bigint           NULL,
    ExecutePayload   nvarchar(max)    NULL,
    ReversalOf       uniqueidentifier NULL,
    CreatedAt        datetime2        NOT NULL,
    UpdatedAt        datetime2        NOT NULL
);
CREATE UNIQUE INDEX UX_bks_transaction_idem     ON bks_transaction (TenantId, IdempotencyKey);
CREATE INDEX        IX_bks_transaction_recovery ON bks_transaction (Status, UpdatedAt);

CREATE TABLE bks_transaction_step (
    StepId           bigint IDENTITY  NOT NULL PRIMARY KEY,
    CorrelationId    uniqueidentifier NOT NULL,
    Action           smallint         NOT NULL,
    Payload          nvarchar(max)    NULL,
    Result           nvarchar(max)    NULL,
    ErrorCode        int              NULL,
    ErrorMessage     nvarchar(max)    NULL,
    StartedAt        datetime2        NOT NULL,
    EndedAt          datetime2        NULL
);
CREATE INDEX IX_bks_step_correlation ON bks_transaction_step (CorrelationId, StepId);

CREATE TABLE bks_idempotency (
    TenantId         varchar(50)      NOT NULL,
    IdempotencyKey   varchar(100)     NOT NULL,
    CorrelationId    uniqueidentifier NOT NULL,
    Success          bit              NOT NULL,
    RawData          nvarchar(max)    NULL,
    Nsu              bigint           NULL,
    CreatedAt        datetime2        NOT NULL,
    PRIMARY KEY (TenantId, IdempotencyKey)
);
```

Três pontos do desenho merecem nome:

- **`TenantId` compõe a chave de idempotência.** Dois tenants podem usar a mesma chave sem colidir.
- **`ExecutePayload` guarda o payload do `Execute` bem-sucedido, e só ele.** É o que a compensação
  consome: `Cancel` recebe o payload do `Execute`, não o do `Confirm`. Sem essa coluna, recuperar o
  payload exigiria varrer `bks_transaction_step` no caminho quente da compensação.
- **`ReversalOf`** liga o estorno à transação original.

**Ordem interna do template e geração do NSU:** [fechado em 2026-09-08]

- o bloco de registro roda **antes** do `Execute` dentro da `spt`
- o NSU é gerado **dentro** da transação, na `spx` de log, e **só quando a action é `Execute`** —
  `Confirm` e `Cancel` não geram, apenas atualizam o registro daquele NSU
- cada action é testada por bitmask em bloco independente, de modo que a ausência de um bloco não
  produz erro

> [!uncertain] **Retenção de `bks_transaction_step`.** A tabela retém payload e result
> indefinidamente: cresce rápido e guarda dado potencialmente sensível. Adiado deliberadamente em
> 2026-09-08. A forma provável é o motor entregar uma `spx` de purga por idade e o host agendar.

---

## Dados: o que o motor abre e o que não abre

| | Formato | Quem conhece |
|---|---|---|
| `@pPayload` (entrada) | **negociado** entre aplicação e `spt` | aplicação e procedure — o motor não abre |
| `data` dentro de `@pResult` | **negociado** | aplicação e procedure — o motor não abre |
| `success`, `nsu`, `error` | **padrão do motor** | o motor lê e roteia |

Envelope de saída — **o mesmo nas duas plataformas**: [ADR-004]

```json
{ "success": true,  "nsu": 1048576, "data": { "..." } }
{ "success": false, "error": { "type": "business", "code": 60012, "message": "...", "source": "sptCreateUser" } }
```

**O envelope permanece com `error` singular.** A `spt` não acumula: reporta no primeiro erro e sai.
O acúmulo é da camada de aplicação, onde há encadeamento — dentro da procedure o primeiro erro
dispara `ROLLBACK` e encerra, e seguir acumulando depois do rollback não produziria informação útil.
[COLECAO-DE-ERROS.md §3]

"Modelos integrados aos dados" — a expressão que abriu o projeto — significa **ausência de camada de
de-para**: sem mapeador, sem DTO de infraestrutura, sem entidade intermediária. [ADR-004]

**Herança de resultado entre actions.** O envelope tem um `data` único. Uma action que retorna
sucesso com `data` vazio herda o `data` do `Execute` da transação corrente. A fonte é o contexto em
memória da requisição — nem `bks_transaction_step` nem `bks_idempotency` são consultadas para isso.
[ADR-006]

### Replay

`bks_idempotency` guarda **dados brutos** e o status de sucesso, não a resposta pronta — só a
aplicação conhece o contrato do serviço que expõe. Encontrar a chave **não é erro**: a etapa `[20]`
devolve os mesmos dados brutos com a marca de replay e encerra. Não há handler de replay: o adapter
recebe o mesmo resultado de uma execução normal. [ADR-004]

### NSU

`@pNsu` vai `0` na entrada do `Execute` e volta preenchido pela `spx` de log; em `Confirm` e `Cancel`
vai o valor obtido e ecoa igual. Só o motor o escreve, e só no retorno do `Execute`. Vive no contexto
da transação e no journal, **não na sessão**. [ADR-004]

`[AUTOR]` **NSU não é vocabulário bancário** — é regra de **identidade de transação**. Sequencial
gerado dentro da transação é o que garante ordem e unicidade em qualquer domínio. O mesmo vale para
o status do log (auditoria, não estado de conta) e para a data de referência: **todo sistema tem sua
contabilidade** e trabalha só com datas válidas. [PAPEL-DA-SPT-E-ERROS.md §2]

---

## Erros

### O princípio

`[AUTOR]` **O motor não tem como prever como o negócio quer reportar seus erros. Ele apenas orienta
e trata o que lhe cabe no próprio funcionamento.** [COLECAO-DE-ERROS.md §7]

Três consequências, e elas governam tudo nesta seção:

- **Quem decide se um erro é de negócio ou de infraestrutura é o cliente do motor**, porque a regra
  está na aplicação. O motor classifica só o que ele mesmo produz.
- **Quem o motor chama tem autonomia de report.** A `spt` classifica; o motor **aceita e repassa,
  sem questionar** — e registra que a origem foi o banco.
- **A política de exposição é do cliente, inteira.**

Exemplo do autor, que mostra a fronteira: um dado consultado **de uma transação de negócio** que não
existe é erro de negócio; um **dado auxiliar** consultado sem o qual a transação não pode seguir é
erro de infraestrutura, tratado e registrado. Quem faz essa distinção é a aplicação.

### Os dois eixos

`[AUTOR]` Herdados do SPA2, onde cada erro carregava um eixo externo (visão do cliente) e um interno
(diagnóstico técnico). O que **não** se herda é o `RAISERROR` com `RETURN 1`: era mecânica de VB6, e
severidade 11 converteria em exceção justamente o erro que o Result Pattern existe para não
converter. [COLECAO-DE-ERROS.md §1, §2]

| Eixo | Campo | Valores |
|---|---|---|
| externo — natureza do erro | `Type` | `Contract` · `Infrastructure` · `Business` |
| interno — de onde veio | `Origin` | `Engine` · `SqlRuntime` · `SqlTransaction` · `SqlBusiness` · `Network` |

O erro do motor carrega, além dos dois eixos, código, mensagem e fonte. **Não há campo de
exposição** — a política é do cliente. [COLECAO-DE-ERROS.md §9]

**O resultado carrega coleção de erros, não um só**, porque quem produz mais de um é o pipeline, não
o banco. O primeiro da lista continua acessível para quem só quer um. [COLECAO-DE-ERROS.md §3]

### Faixas de código

| Faixa | Tipo | Quem gera |
|---|---|---|
| 40000-49999 | `Contract` | motor, antes de tocar o banco |
| 50000-59999 | `Infrastructure` | motor e as `spx` |
| 60000-69999 | `Business` | a `spt` |

`[AUTOR]` **A faixa numérica é convenção de organização, não árbitro.** O `type` declarado pela
`spt` manda; o motor não reescreve a classificação de quem ele chama. [COLECAO-DE-ERROS.md §10]

> Isso **revoga** a regra anterior do material, que dizia "se o `type` vier incoerente com o `code`,
> a faixa numérica é a fonte confiável". E a faixa `Business` **não** fica restrita a invariante sob
> lock: é a faixa de negócio da `spt`, e o que se escreve nela é escolha de quem a implementa.
> Que erro de negócio vindo do banco tenda a ser raro — porque a regra roda antes, na aplicação — é
> observação, não restrição de contrato.

### Exceção sem envelope

`[AUTOR]` **Sempre infraestrutura.** Qualquer erro que dispare por mau funcionamento, ainda que
tratado, é de infraestrutura: falha de conexão por credencial errada, timeout, servidor que derruba
o cliente. **O motor nunca infere negócio de uma exceção** — erro de negócio só existe quando veio
declarado, pela `spt` no envelope ou pela aplicação nos steps. [COLECAO-DE-ERROS.md §8]

**Caso especial — timeout no `Execute` não chama `Cancel` às cegas.** Não se sabe se commitou. O
destino já existe: `Executing` acima do timeout vira `ExecutionUnknown`, e daí só sai por
recuperação, sob decisão explícita do consumidor. Cancelar o que talvez não tenha executado é pior
do que assumir o estado desconhecido.

### O par técnico + reportável

`[AUTOR]` Para o que **o motor produz**, ele mapeia o retorno da `spt` ao padrão dele. Erro de
sistema entra na coleção de dois jeitos ao mesmo tempo: o **erro técnico**, com mensagem, origem e
código reais; e um **erro de negócio padrão reportável** — "Transação não concluída".
[COLECAO-DE-ERROS.md §11]

Assim o cliente informa o erro de negócio ao usuário e grava o técnico na auditoria interna dele,
sabendo o que gerou o quê. **A mensagem padrão é do motor, fixa, sobrescrevível por configuração.**

Isso não contradiz o princípio: o motor não está classificando negócio alheio — está dizendo "a
transação não concluiu", que é fato do funcionamento dele.

### Formato de saída

`[AUTOR]` **O motor devolve sempre a coleção neutra.** Não há modo de erro configurável, e não há
nada de HTTP no componente: quem expõe por HTTP decide o status a partir do `Type`, no lado dele.
[COLECAO-DE-ERROS.md, 2ª rodada de 2026-09-10]

> Uma versão anterior desta consolidação previa dois modos — neutro e HTTP, com `400`/`500`. Foi
> revogado: componente não faz HTTP.

---

## Sessão e configuração

| Decisão | Fonte |
|---|---|
| Sessão partida: options (estático, singleton) + sessão (por requisição) | ADR-001 |
| Escopo da sessão configurável: `Scoped` (default) ou `Singleton` | ADR-001 |
| `Singleton` só aceito se o `UserId` vier da configuração — recusado no startup, não em runtime | ADR-001 |
| Vocabulário genérico: `UserId`, `DeviceId`, `ApproverId?`, `Channel?` | ADR-001 |
| Configuração pelo host, sem cofre | ADR-001 |
| Abertura de sessão sem I/O próprio | ADR-001 |
| Data de referência resolvida por porta opcional; sem provedor, fica nula | ADR-001 |
| Chave de idempotência vive **na transação**, não na sessão; obrigatória, com fallback gerado | ADR-003 |

As options têm **cinco campos**, e só eles — `ConnectionString`, `TenantId`, `SessionScope`,
`ExecutionTimeout`, `UserId?` — **mais um sexto** acrescentado nesta versão: a mensagem/código
padrão de falha (§ O par técnico + reportável). [A8 confirmado em 2026-09-08; COLECAO-DE-ERROS.md]

Forma em .NET: [ADR-001]

```csharp
public sealed record BksEngineOptions
{
    public required string ConnectionString { get; init; }
    public required string TenantId { get; init; }
    public BksSessionScope SessionScope { get; init; } = BksSessionScope.Scoped;
    public TimeSpan ExecutionTimeout { get; init; } = TimeSpan.FromMinutes(5);
    public string? UserId { get; init; }   // obrigatório quando SessionScope = Singleton
}
```

Três candidatos foram descartados: `Environment`, rotas e credencial, e `ProductCode`. [ADR-001]

---

## Portas outbound

| Porta | Papel | Obrigatória |
|---|---|---|
| execução de procedure | executar a `spt` | sim — é o eixo do motor |
| provedor de data de referência | resolver a data de referência | não |
| leitura de journal | consultar o journal | **interna ao adapter**, não pública |

Não há porta de idempotência (vive em `bks_idempotency`, orquestrada pela `spt`) nem de publicação
de evento. [ADR-002]

---

## Recuperação e estorno

As operações de consulta de estado e recuperação são **do motor, não actions da `spt`**. A
recuperação devolve a transação montada e o estado atual — **não decide nada**; quem decide cancelar
ou confirmar é o consumidor. A varredura de transação órfã é do host. [ADR-003]

O estado devolvido traz identidade, status, tempos, NSU, o payload do `Execute`, a referência de
estorno, os passos e as **actions permitidas**, derivadas do status pela máquina de estados — o motor
já é dono da máquina, e devolver o que ela permite evita que cada consumidor reescreva a tabela de
transições. Os passos trazem **só metadados** (ação, tempos, erro), não payload nem result: podem ser
grandes e conter dado sensível. [fechado em 2026-09-08]

**`CorrelationId` e `IdempotencyKey` respondem a perguntas diferentes:**

| | `CorrelationId` | `IdempotencyKey` |
|---|---|---|
| Quem gera | o motor, ao abrir a sessão | o cliente da aplicação; fallback gerado pelo motor |
| Responde | "qual transação é esta?" | "esta requisição já foi processada antes?" |
| Único por | execução — cada tentativa tem o seu | intenção do cliente — tentativas da mesma intenção compartilham |

Num replay o `CorrelationId` é outro e a `IdempotencyKey` é a mesma. No estorno os dois são novos, e
o vínculo com a original é o `ReversalOf`.

Estorno de transação confirmada é **transação nova**, com identidade própria, referenciando a
original e marcando-a `Reversed`. Reusa a action `Cancel` da própria `spt` com `@pExpectedStatus`
igual a `Confirmed` — não há procedure separada de estorno. [ADR-003]

---

## Escopo transacional e quem compensa

**O processo transacional é todo dentro do SQL.** A `spt` controla o próprio escopo — abre
`BEGIN TRAN`, persiste, grava log e auditoria, testa, e sai por `COMMIT` ou `ROLLBACK`. O motor fica
com o controle de estado, a orquestração do pipeline e a interface para os consumidores, não com o
controle transacional do banco. [ADR-005]

**O motor não orquestra compensação.** [ADR-005, supersede ADR-003]

| Onde falhou | Estado do banco | Quem desfaz |
|---|---|---|
| dentro do `Execute`, com envelope de erro | o `ROLLBACK` da `spt` já desfez; nada commitou | não há o que compensar |
| depois do `Execute` bem-sucedido | commitado | a aplicação cai no `catch` e chama `Cancel` |

O segundo caso é o que justifica o two-phase: o `Execute` commitou, a transação ficou `Executed`, e
a aplicação encontrou problema próprio que a impede de chamar `Confirm`.

**A aplicação informa o erro no `Cancel`**, dentro do `@pPayload`, em formato conhecido, sem
parâmetro novo. A `spt` grava esse erro com a compensação, para que um replay devolva ao cliente o
mesmo erro caso a primeira resposta não tenha chegado.

**Fluxo de referência completo:**

```
[10] Validation      contrato do request e mapeamento para a porta de entrada
[20] Idempotency     guarda de replay
[30] PreProcessing   spt Validate -> traz os objetos; a aplicação aplica a regra de negócio
                     até aqui NADA foi persistido: sem estado, sem auditoria
[40] Processing      aplicação monta o payload alterado -> spt Execute
                          BEGIN TRAN
                            persiste + log + auditoria
                          COMMIT   (ou ROLLBACK, e devolve erro)

              sucesso? --- não --> devolve erro. Banco intacto.
                  |
                 sim --> a aplicação segue seu fluxo
                             |
              +--------------+--------------+
           tudo ok                    erro na aplicação
              |                             |
        spt Confirm                  catch -> spt Cancel
        BEGIN TRAN                   BEGIN TRAN
          log + auditoria              compensa + log + registra o erro
        COMMIT                       COMMIT
              |                             |
        responde sucesso            responde erro ao cliente
```

Nos dois desfechos o banco fica consistente e a idempotência tem o que devolver num replay —
inclusive o erro.

> **Contrato de uso:** a aplicação envolve a chamada em `try`/`catch` e chama `Cancel` quando falha
> após um `Execute` bem-sucedido. É obrigação do consumidor e precisa constar do `README.md` e do
> template de `spt`. [ADR-005]

---

## O que o motor deliberadamente NÃO garante

Registrado como decisão, não como limitação a corrigir: [ADR-003]

- **Commit é irreversível.** O motor garante que dá para compensar; a lógica de compensação é da
  `spt` de cada negócio, na action `Cancel`.
- **Compensação pode falhar.** Termina em `CompensationFailed`, o processamento para, e o caso exige
  intervenção humana. Não há saída automática.
- **Action não implementada é no-op**, não erro. Se a `spt` não tem o bloco daquela action, ela
  retorna sucesso com mensagem em branco e o motor segue. O bitmask só executa o bloco que existe.
  [fechado em 2026-09-08]
- **Compensação não restaura o estado anterior** se outra transação leu e alterou o dado no
  intervalo. É por isso que `Confirm` e `Cancel` existem separados de `Execute`.

---

## Vocabulário normativo e guardas

`[AUTOR]` O projeto adota **um léxico fixo mais guardas executáveis que barram violação** — mecanismo
herdado do NQuantic, léxico próprio. Herdar nome sem herdar semântica produziria o pior dos dois: o
motor daqui difere do NQ em pontos já decididos. [VOCABULARIO-E-GUARDAS.md]

Dois traços do desenho valem tal qual:

1. **Cada guarda tem caso positivo e caso negativo.** Não basta "nenhuma violação existe"; há também
   "a guarda detecta uma violação plantada" e "a guarda aceita o que é legítimo". Sem isso, uma
   guarda quebrada passa verde para sempre.
2. **A fonte da verdade é o documento, não o teste.** A guarda lê o documento normativo e compara
   com o que o código expõe.

**O vocabulário é um dicionário de duas colunas**, uma por plataforma, e é nele que a paridade se
cobra: onde os dois nomes divergem, a linha mostra os dois e o motivo. Cada plataforma tem a sua
suíte de guardas, lendo **o mesmo documento**. [MOTOR-EM-DUAS-PLATAFORMAS.md §6]

**Onde ele mora:** nasce em `docs/input/notas/`, migra para o canônico no `/canonize`, e dali em
diante toda mudança de vocabulário atualiza o documento canônico junto. Enquanto é rascunho, nenhuma
guarda o cobra — quando a guarda existir, o documento já será canônico.

> [!uncertain] **Quando o léxico se fixa, quais guardas entram na primeira fase, e se elas vivem no
> projeto de teste único ou em projeto separado de arquitetura.**
> [VOCABULARIO-E-GUARDAS.md §6]

---

## Conhecimento de Go

`[AUTOR]` Criar, **ao longo do projeto**, um documento que oriente no conhecimento de Go. Implementar
este motor é boa oportunidade de aprender na prática como se constrói em Go — de componente a serviço
e API. O motor é um caso completo: tipos de domínio, tratamento de erro, acesso a banco, telemetria,
ciclo de vida, teste. [MOTOR-EM-DUAS-PLATAFORMAS.md §7]

| | |
|---|---|
| Onde mora | `brain/engineering/` — os padrões técnicos deste projeto |
| Como nasce | **incremental**, junto da implementação. Não é tutorial escrito antes |
| O que registra | a decisão idiomática **e o porquê** |
| O que não é | referência de sintaxe de Go |

A diferença para material genérico é que cada entrada nasce de uma decisão real tomada aqui, com o
.NET ao lado para comparar.

> [!uncertain] Nome do arquivo e se é um documento único ou uma pasta por assunto.

---

## Lacunas e perguntas em aberto

Nove, agrupadas por natureza. **Nenhuma bloqueia o `/prd`.**

### Empacotamento e operação — bloqueiam só a fase final

> [!uncertain] **1. Registro interno de publicação.** Nexus, GitLab Package Registry ou outro?
> Nenhuma fonte decide. [STATUS.md]

> [!uncertain] **2. Distribuição dos scripts SQL.** Embutidos no pacote, artefato separado, ou só no
> repositório? [ENTREGAVEL-SCRIPTS-SQL.md]

> [!uncertain] **3. Migração de schema entre versões do motor.** Como o consumidor atualiza o banco
> quando o journal mudar? [ENTREGAVEL-SCRIPTS-SQL.md]

> [!uncertain] **4. Retenção de `bks_transaction_step`.** A tabela retém payload e result
> indefinidamente. Adiado deliberadamente em 2026-09-08.

### Contrato e modelo — precisam fechar antes da implementação

> [!uncertain] **5. Correspondência entre o log de negócio e a máquina de estados.** `Cancelled` e
> `Reversed` continuam existindo como nomes no motor, ou o motor também passa a expressar o desfecho
> como par (estado, marca)? [STEPS-E-ACTIONS.md §4]

> [!uncertain] **6. A guarda de `@@TRANCOUNT` no template de `spt` fica ou sai?**
> [REGISTRO-IMPLICITO-NA-ACTION.md §4]

> [!uncertain] **7. Nome e superfície do tipo base de step**, e que funções além de telemetria ele
> oferece. [REGISTRO-IMPLICITO-NA-ACTION.md §2]

> [!uncertain] **8. Contrato do template de `spt`.** Decidido que é normativo. O arquivo em si ainda
> não existe.

### Forma e organização

> [!uncertain] **9. Granularidade das specs entre plataformas.** FEAT e TEST **neutras**, com
> critérios de aceite em comportamento, ou **por plataforma**? A `FEAT-transacao-execute` já está
> escrita em C# e precisaria ser reescrita em comportamento. Junto disso: `app/sql/` como lugar dos
> scripts, o nome do documento de Go, e onde as guardas vivem.
> [MOTOR-EM-DUAS-PLATAFORMAS.md §8, VOCABULARIO-E-GUARDAS.md §6]

---

## Glossário

| Termo | Significado neste projeto |
|---|---|
| **Transação** | conforme o contexto: o **handler de um tipo de transação** (o que o consumidor escreve), a linha de journal, ou a transação ACID do banco. O primeiro sentido é o que o autor usa por padrão |
| **`spt`** | stored procedure transacional de negócio. Prefixo colado ao nome, sem underscore: `sptCreateUser` |
| **`spx`** | stored procedure auxiliar do motor. São **duas**: log e idempotência, com a de log encapsulando a de idempotência |
| **TXC** | Transaction Context — identidade e rastreio que atravessam o fluxo e são serializados nos 15 parâmetros fixos |
| **Step** | etapa do pipeline. Padroniza a construção do fluxo e é onde a regra de negócio do consumidor roda |
| **Action** | o que a chamada faz no banco: `Validate`, `Execute`, `Confirm`, `Cancel`. Bitmask, com regra de combinação. `Register` é interno ao motor [ADR-007] |
| **Transicionadora** | action que muda o estado da transação: `Execute`, `Confirm`, `Cancel` |
| **Two-phase** | `Execute` deixa em `Executed`; `Confirm` fecha em `Confirmed`. A janela entre os dois é o que permite recuperar e compensar |
| **Journal** | `bks_transaction` + `bks_transaction_step` + `bks_idempotency` — o registro do motor |
| **Log de negócio** | a tabela da solução, com o NSU, o status (`P`/`C`) e a marca de estorno |
| **NSU** | identificador sequencial da transação no log de negócio, gerado no `Execute`. Identidade de transação, não vocabulário bancário |
| **Replay** | segunda chamada com a mesma chave de idempotência, respondida pela etapa `[20]` sem reprocessar |
| **Compensação** | desfazer por **ação inversa**, não por rollback. Commit é irreversível. Quem chama `Cancel` é a aplicação, no `catch` dela |
| **Estorno** | compensação de transação já confirmada. Nasce como transação nova e marca a original com referência cruzada |
| **Essência** | o que o motor é, independente de linguagem. Oposto de **plataforma**, a expressão idiomática em .NET ou Go |
| **`nq-sdk`** | motor do NQuantic, referência consultável e não normativa. `X:/2brains/repos/w3/nquantic` |
| **SPA2** | motor de máquina de estados de referência, em VB6 mais SQL. Dele vêm a mecânica de bitmask, a coleção de erros e os dois eixos — **não** o `RAISERROR` |

---

## Hierarquia de fontes

1. **o autor** — decisão de produto e arquitetura
2. **`decisions/ADR-NNN.md`** deste repositório
3. **desenho do `nq-sdk`** — referência consultável, nunca lei; divergir é escolha, não erro
4. **pesquisa técnica** — insumo

Decisão nova que contradiz ADR fechado **atualiza ou marca o ADR como superseded** — nunca o ignora
em silêncio. [LEIA-ME.md, ADR-004]
