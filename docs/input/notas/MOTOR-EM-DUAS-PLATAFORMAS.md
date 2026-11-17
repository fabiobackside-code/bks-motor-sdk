# O motor em duas plataformas — .NET e Go

Assunto: o componente será gerado em **.NET e em Go**. Esta nota separa o que é essência do motor —
independente de linguagem — do que é implementação de plataforma, e fixa como as duas se relacionam.

## Estado em 2026-09-10

### 1. A decisão e o motivo [AUTOR]

O consumidor deste motor poderá ser uma API ou serviço em **.NET** ou em **Go**. O alvo real ainda
não está definido, e o autor quer o motor nas duas plataformas.

A consequência de método é o que importa: **é preciso especificar a essência do que o motor é,
separada de em que framework ou linguagem ele será construído.** Sem essa separação, a segunda
plataforma vira tradução de código em vez de implementação de contrato.

O projeto está no ponto favorável para isso — nada foi codificado. O custo de separar agora é
redação; depois seria refatoração.

### 2. Como as duas se relacionam [AUTOR]

**A spec neutra é a lei. Cada plataforma implementa de forma idiomática.**

Com uma qualificação que o autor fez questão de registrar: **buscar paridade de nomes onde ela não
custa quebrar o padrão da linguagem.** Não se força atrito numa plataforma para espelhar a outra;
mas também não se diverge por descuido. O que representa a mesma coisa deve se chamar da mesma
forma, sempre que o idioma permitir.

| | |
|---|---|
| Fonte de verdade | a spec neutra do motor |
| Igualdade cobrada por | **comportamento observável**, não por forma de tipo |
| Nomes | paridade sempre que não quebrar idioma; divergência registrada, nunca silenciosa |
| Ordem | **.NET primeiro, Go depois** — a spec neutra nasce junto do .NET e é validada por ele |
| Repositório | **um só**, pastas por plataforma |

`[AUTOR]` Em caso de dúvida sobre onde a paridade custa idioma, a decisão volta ao autor com
opções, explicação e recomendação — não se resolve por conta.

#### A regra, na forma que o autor fixou [AUTOR]

> **Entender a essência do motor e implementar em Go com o padrão da linguagem. Não precisa
> trazê-la para o .NET.**

A paridade **nunca é motivo para distorcer nenhum dos dois lados**. Ela existe para quem lê os dois
códigos se orientar, e para quando começa a custar idioma — nos dois sentidos:

- Go não recebe forma de .NET só para parecer com ele
- **e o .NET não recebe forma de Go** porque o Go precisou divergir

A divergência de uma plataforma fica contida nela. O que atravessa as duas é o comportamento, e o
dicionário de vocabulário é onde a divergência fica visível (§6).

### 3. O que é essência — neutro de linguagem [AUTOR]

Tudo abaixo já está decidido no material e **não muda por plataforma**:

| Essência | Onde está hoje |
|---|---|
| contrato fixo da `spt` — 15 entrada + `@pPayload` + 4 saída | `ARQUITETURA.md` §Contrato fixo |
| envelope de saída JSON | `ARQUITETURA.md` §Envelope de saída |
| actions como bitmask, `Register` implícito | ADR-007 |
| as cinco etapas do pipeline e a ordem fixa | `ARQUITETURA.md` §Etapas |
| máquina de estados e a guarda atômica no `UPDATE` | `ARQUITETURA.md` §Máquina de estados |
| tabela de log de negócio com status + campo de estorno | `STEPS-E-ACTIONS.md` §4 |
| as duas `spx` — log encapsulando idempotência | `STEPS-E-ACTIONS.md` §5 |
| eixos e faixas de erro; exceção sem envelope é infra | `COLECAO-DE-ERROS.md` §7-11 |
| chave de idempotência e o que `[20]` faz | `ARQUITETURA.md` §Chave de idempotência |
| ciclo do NSU | `ARQUITETURA.md` §Ciclo do NSU |
| compensação como nova alteração; estorno com referência cruzada | `STEPS-E-ACTIONS.md` §3 |

**Os scripts SQL são o mesmo artefato para as duas plataformas.** O entregável de banco — schema do
journal, `spx`, template de `spt` — não se duplica. É a prova mais concreta de que a essência já era
neutra: metade do produto nunca foi .NET.

### 4. O que é plataforma [INFERIDO]

| Assunto | .NET | Go |
|---|---|---|
| injeção de dependência | `IServiceCollection`, escopo `Scoped`/`Singleton` | construtor explícito; escopo por valor no contexto |
| configuração | `IConfiguration` | o que o host usar |
| imutabilidade | `record` | struct com campos não exportados e construtor |
| bitmask de action | `[Flags] enum` | tipo nomeado sobre inteiro, constantes com `iota`/shift |
| coleção somente leitura | `IReadOnlyList<T>` | slice devolvido por cópia |
| telemetria | `ActivitySource` / `Activity` | `otel.Tracer` / `Span` |
| acesso a dados | Dapper | `database/sql`, `pgx` |
| ciclo de vida do host | `IHostedService` | goroutine mais `context.Context` |
| cancelamento e prazo | `CancellationToken` | `context.Context` |

### 5. O ponto duro — Result e erro [AUTOR]

É onde a paridade encosta no idioma. **Decidido: caminho A** — o registro dos três caminhos fica
abaixo porque o descartado explica o escolhido.

O material fixou `BksResult<T>` com `IReadOnlyList<BksError> Errors` e nenhuma exceção de negócio
escapando (`ARQUITETURA.md` §Domínio puro). Em Go, o equivalente idiomático de "falha que não é
exceção" é `(T, error)` — e uma coleção de erros cabe em `errors.Join` ou num tipo de erro próprio
que agrega.

Três caminhos, com o custo de cada um:

| Caminho | Como fica em Go | Custo |
|---|---|---|
| **A** — `(T, error)` com erro agregador | `func Execute(...) (Response, error)`, onde o `error` concreto é um `*BksErrors` que expõe a lista | idiomático; o consumidor Go usa `errors.As` para chegar à coleção. Diverge na forma, preserva a semântica |
| **B** — `BksResult[T]` genérico em Go | Go tem genéricos desde 1.18; o tipo existe e compila | paridade máxima de leitura; soa estranho ao idioma e obriga quem usa Go a abandonar `if err != nil` |
| **C** — os dois: `BksResult[T]` interno e `(T, error)` na borda pública | o motor usa `BksResult` por dentro e converte na superfície | melhor dos dois; superfície dupla para manter |

#### Decidido: caminho A [AUTOR]

**Go devolve `(T, error)`, com um erro concreto agregador que expõe a coleção.** O consumidor Go
escreve `if err != nil` como escreve em qualquer biblioteca Go, e chega à coleção por `errors.As`
quando precisa do detalhe.

O que o Result Pattern existe para garantir — erro de negócio não vira panic, e a coleção chega
inteira ao chamador — `(T, error)` com agregador entrega igual. `BksError` continua idêntico nas duas
plataformas **como dado**; o que difere é só o transporte.

E, pela regra de §2: **o .NET não muda por causa disso.** `BksResult<T>` fica como está.

| | .NET | Go |
|---|---|---|
| transporte do resultado | `BksResult<T>` com `Errors` | `(T, error)` |
| tipo de erro | `BksError` | `BksError` |
| coleção de erros | `IReadOnlyList<BksError>` na própria `BksResult` | no erro agregador, alcançável por `errors.As` |
| como o chamador testa | `if (!result.IsSuccess)` | `if err != nil` |

Os caminhos B e C ficam acima como registro do que foi descartado e por quê.

### 6. O vocabulário vira dicionário [AUTOR]

O documento de vocabulário (`VOCABULARIO-E-GUARDAS.md`) passa a ter **uma coluna por plataforma**:

| Conceito | .NET | Go |
|---|---|---|
| resultado de execução | `BksResult<T>` | `(T, error)` — diverge por idioma, ver §5 |
| erro do motor | `BksError` | `BksError` |
| natureza do erro | `BksErrorType` | `BksErrorType` |
| origem do erro | `BksErrorOrigin` | `BksErrorOrigin` |
| options do motor | `BksEngineOptions` | `BksEngineOptions` |
| sessão | `BksSession` | `BksSession` |
| action | `BksAction` | `BksAction` |

O dicionário é o lugar onde a divergência de §2 fica **explícita**: onde os dois nomes diferem, a
linha mostra os dois e o motivo. Sem ele, a divergência vira descoberta arqueológica.

Consequência para as guardas: cada plataforma tem a sua suíte, lendo **o mesmo documento**. A guarda
de vocabulário do .NET confere a coluna .NET; a do Go, a coluna Go.

### 7. Documento de conhecimento de Go [AUTOR]

O autor propõe criar, **ao longo do projeto**, um documento que oriente no conhecimento de Go.

O argumento: implementar este motor é boa oportunidade de aprender na prática como se constrói em
Go — de componente a serviço e API. O motor é um caso completo: tipos de domínio, tratamento de
erro, acesso a banco, telemetria, ciclo de vida, teste.

| | |
|---|---|
| Onde mora | `brain/engineering/` — é onde vivem os padrões técnicos deste projeto |
| Como nasce | **incremental**, junto da implementação. Não é tutorial escrito antes, é registro do que a construção ensinou |
| O que registra | a decisão idiomática e **o porquê** — por que `(T, error)` e não um Result; por que `context.Context` atravessa a assinatura; por que interface pequena e definida no consumidor |
| O que não é | referência de sintaxe de Go. Isso está na documentação da linguagem |

A diferença de um tutorial qualquer é que cada entrada nasce de uma decisão real tomada aqui, com o
.NET ao lado para comparar — que é justamente o que falta em material genérico de Go para quem vem
de C#.

> [!uncertain] `[EM ABERTO]` — nome do arquivo e se é um documento único ou uma pasta por assunto.
> `brain/engineering/` está vazia hoje; este seria o primeiro item dela.

### 8. Layout do repositório [AUTOR]

Um repositório, pastas por plataforma. O repositório já tem `app/`, e o `nquantic` usa
`app/dotnet/` — a convenção existe e não precisa ser inventada.

```
bks-motor-sdk/
  docs/canonical/     spec neutra — a lei
  specs/              FEAT/TEST/TASK, neutras onde couber
  app/
    dotnet/           implementação .NET
    go/               implementação Go
    sql/              scripts de banco — compartilhados
```

> [!uncertain] `[EM ABERTO]` — dois pontos de forma:
>
> 1. os scripts SQL hoje são descritos como parte do entregável sem lugar fixo. `app/sql/` é
>    proposta desta nota, não decisão registrada.
> 2. FEAT e TEST **neutras** ou **por plataforma**? Uma FEAT neutra com critérios de aceite em
>    comportamento serve às duas; mas os critérios que citam tipo (`BksResult<T>`) precisariam ser
>    reescritos em termos de comportamento. É trabalho de redação na `FEAT-transacao-execute`, que
>    já está escrita em C#.

### 9. O que isso obriga a mudar no material [INFERIDO]

O material canônico hoje escreve a essência **em C#**. Não está errado, mas confunde os dois níveis:

| Onde | O problema |
|---|---|
| `ARQUITETURA.md` §Domínio puro | "Core com `System.*` apenas" é regra .NET. A regra neutra é "o núcleo não depende de framework, driver ou transporte" |
| `CONTEXT.md`, PRD | tipos em C# como se fossem o contrato. O contrato é o comportamento; o tipo é a expressão dele numa plataforma |
| PRD NF1 | "alvo `net10.0` sem multi-targeting" vira requisito **da plataforma .NET**, não do produto |
| PRD NF12 | xUnit sem FluentAssertions, idem — e o Go precisa do equivalente |
| `FEAT-transacao-execute` | escrita em C#; ver §8 |

A separação sugerida para o `/canonize`: o `CONTEXT.md` ganha uma divisão explícita entre **o que o
motor é** e **como cada plataforma o expressa**, em vez de duas seções paralelas que repetem tudo.

## Impacto

| Artefato | O que muda |
|---|---|
| `docs/canonical/CONTEXT.md` | separação essência × plataforma; tipos deixam de ser o contrato |
| `docs/canonical/PRD-bks-motor-sdk.md` | NF1 e NF12 viram requisitos de plataforma; fase nova para o Go; requisito de paridade comportamental |
| `VOCABULARIO-E-GUARDAS.md` | vocabulário vira dicionário de duas colunas; uma suíte de guardas por plataforma |
| `specs/features/FEAT-transacao-execute.md` | critérios reescritos em comportamento, ou marcados como específicos de plataforma |
| layout do repositório | `app/dotnet/`, `app/go/`, `app/sql/` |
| `brain/engineering/` | documento incremental de conhecimento de Go, nascido da implementação |

---

## Estado em 2026-09-10 (segunda rodada) — referência de idioma de Go

### A skill `samber/cc-skills-golang` [PESQUISA]

`https://github.com/samber/cc-skills-golang` — cerca de 50 skills de Go para assistente de código.
Entra na hierarquia de fontes como **referência de idioma de plataforma: consultável, nunca lei**, no
mesmo nível do `nq-sdk`.

Confirma, com regra explícita, pontos que esta nota e o `PRD-bks-motor-sdk-go.md` registravam como
proposta:

| A skill prescreve | Onde já estava como proposta |
|---|---|
| "interfaces **devem** ser definidas onde são consumidas, não onde são implementadas — aceite interfaces, devolva structs" | `RG12` |
| "dependências **devem** ser injetadas por construtores — **nunca** variáveis globais ou `init()`" | `RG18` |
| "mantenha o domínio puro — sem dependências de framework na camada de domínio" | `NF2` |
| "torne estados ilegais não-representáveis — use tipos para impor invariantes" | é o argumento do ADR-007 |
| "**deve** usar `errors.Join` para combinar erros independentes"; "**deve** usar `errors.Is` / `errors.As`" | `RG7` — o mecanismo de coleção de erros da biblioteca padrão existe e é sobre `error` |
| "nunca exponha erros técnicos ao usuário — traduza para mensagem amigável, registre os detalhes separadamente" | é o par técnico + reportável do ADR-009, por outro caminho |

Acrescenta duas coisas que o PRD-GO não tinha:

- **construtores por functional options**, com a option devolvendo erro quando a validação pode falhar
  — é como a plataforma cobra o obrigatório, já que Go não tem `required`. Aplicado em `RG4`
- **"erros devem ser ou logados ou retornados, nunca os dois"** — não conflita com o ADR-009, porque
  lá o motor retorna e o cliente loga; mas um step que logue e devolva estaria fora da regra

Não prescreve layout rígido: *"dimensione a estrutura ao problema"* e *"pergunte ao desenvolvedor qual
arquitetura ele prefere — clean, hexagonal, DDD, plana"*. Não há conflito com o hexagonal BKS.

### OpenTelemetry no núcleo — a lacuna que não existia [PESQUISA]

A tensão registrada como QG3 **não existe**. OpenTelemetry Go são dois módulos:

| Módulo | Papel | Quem depende |
|---|---|---|
| `go.opentelemetry.io/otel/trace` | **API** — abstração leve, de dependências mínimas | a **biblioteca** |
| `go.opentelemetry.io/otel/sdk` | **SDK** — processamento e export | a **aplicação**, no host |

A API funciona sem SDK: sem `TracerProvider` configurado, há no-op oficial em `otel/trace/noop`, com
overhead mínimo. **É a mesma arquitetura do .NET** — `System.Diagnostics.ActivitySource` é a API e o
SDK fica no host; a diferença é só que a Microsoft pôs a API na biblioteca base.

Logo a regra `NF2` era neutra. A fronteira, nas duas plataformas, é **API × SDK**.

> A lição de método virou regra: `PRD-bks-motor-sdk-go.md` §8, e `NF21`/`NF22` no PRD comum. O erro
> foi julgar o detalhe pela **embalagem** — nome e origem do pacote — em vez do papel que ele cumpre.

### Versão de Go [AUTOR]

**`go 1.26` no `go.mod`.** Em setembro de 2026 a mais recente é a 1.27 e a anterior a 1.26; a política
de Go é "cada release maior é suportada até haver duas mais novas", então as duas estão na janela.

Fica a 1.26 e não a 1.27 porque **isto é biblioteca, não aplicação**: fixar a mais nova obriga todo
consumidor a subir junto, e esse custo é do consumidor. Nada que o motor precisa chegou na 1.27.

> Diverge deliberadamente do default do perfil do autor para projeto novo ("a versão mais atual"),
> que vale para aplicação. Em componente publicado, a versão mínima é parte do contrato.

