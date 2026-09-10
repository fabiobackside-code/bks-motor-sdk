# JOURNAL — bks-motor-sdk

> Marcos e sessoes, do mais recente para o mais antigo. Acrescentado pelo `/save`; nunca
> reescrito. O `STATUS.md` diz onde o projeto esta agora; este arquivo diz como chegou ate aqui.
>
> Uma entrada por sessao que produziu algo. Sessao que nao mudou nada nao vira entrada.

---

## 2026-09-10 · Duas plataformas, erro fechado e CONTEXT v3

A sessão começou pelas três questões de erro em aberto e terminou reescrevendo o contexto canônico.
Quatro ADRs novos, três notas novas e uma consolidação.

**A decisão maior é o ADR-008:** o motor será gerado em **.NET e em Go**. A especificação neutra
passa a ser a lei e cada plataforma implementa de forma idiomática, com a regra valendo nos dois
sentidos — Go não recebe forma de .NET, e o .NET não recebe forma de Go. O único ponto em que a
paridade encostou no idioma foi o transporte do resultado: Go devolve `(T, error)` com erro
agregador, o .NET fica com `BksResult<T>`. Os scripts SQL são o mesmo artefato para as duas — metade
do produto nunca foi .NET.

**As três questões de erro fecharam no ADR-009**, sob um princípio único: o motor não prevê como o
negócio quer reportar seus erros, apenas trata o que lhe cabe. `IsExposable` deixou de existir,
`Origin` entrou como segundo eixo, exceção sem envelope é sempre infraestrutura, e o `type` declarado
pela `spt` passou a mandar sobre a faixa numérica — revogando a regra anterior. O modo de erro
HTTP foi proposto e revogado dentro da própria sessão: componente não faz HTTP.

Mais dois ADRs de contrato: **ADR-010** (log de negócio com dois campos, o `E` não existe; duas `spx`
por SRP) e **ADR-011** (`[40]` chama uma action por vez; quem encadeia é o cliente).

O `/canonize` produziu o **`CONTEXT.md` v3**, que deixou de escrever a essência em C# e passou a
separar o que o motor é de como cada plataforma o expressa. Nove lacunas, nenhuma bloqueando o
`/prd`. A v2 foi arquivada.

Isso **libera** o `/prd` e **trava** a aprovação da FEAT até o PRD reconciliar — R12/R13, NF1 e NF12
como requisitos de plataforma, e uma fase nova para o Go. A sessão não tocou em código: não houve
build nem teste a rodar.

### Consumo da sessao

| Modelo | Input | Output | Cache write | Cache read | Total | Custo |
|---|---:|---:|---:|---:|---:|---:|
| claude-opus-5 | 102 | 79.491 | 215.346 | 7.235.933 | 7.530.872 | US$ 7,7592 |
| **TOTAL** | **102** | **79.491** | **215.346** | **7.235.933** | **7.530.872** | **US$ 7,7592** |

Acumulado do processo: **58.068.059 tokens — US$ 53,1163**.

_Estimativa por token contra a tabela local de precos; nao e a fatura oficial._

---

## 2026-09-09 · Revisao de contrato: `Register` implicito e coleta do SPA2

A leitura da `FEAT-transacao-execute` nao terminou em aprovacao — abriu uma revisao de contrato. A
sessao voltou ao material bruto e produziu tres notas em `docs/input/notas/`:
`REGISTRO-IMPLICITO-NA-ACTION.md`, `PAPEL-DA-SPT-E-ERROS.md` e `COLECAO-DE-ERROS.md`.

Fechou uma decisao, o **ADR-007**: `Register` sai da API publica do `[Flags] enum`; o motor liga o
bit `16` ao montar `@pAction`, e o template de `spt` nao muda. O argumento e que um flag cuja unica
alternativa e ser recusado nao e escolha do chamador, e sim invariante — R13 existia para consertar
o erro que R12 permitia criar. Supersede parcialmente o ADR-003.

Ficou registrado tambem, sem virar ADR: o acumulo de erros e da camada de aplicacao (a `spt` reporta
o primeiro e sai, entao o envelope de saida **nao muda**); a cadeia `Validate -> Execute ->
Confirm/Cancel` e encadeada pelo cliente, nao pelo motor; NSU, status `P`/`C`/`E` e data contabil
ficam, por serem identidade de transacao, auditoria de log e calendario de dias validos — nao
vocabulario bancario. Do SPA2 vem a colecao de erros e os dois eixos de classificacao; nao vem o
`RAISERROR` que fazia o VB6 cair no `On Error`.

Tres questoes de erro ficaram abertas por decisao do autor — `IsExposable` explicito ou inferido,
quem preenche `Origin`, e como classificar excecao que chega sem envelope. A FEAT segue em Rascunho
e agora precisa de ajuste ao ADR-007 antes de ser aprovada. A sessao nao tocou em codigo: nao houve
build nem teste a rodar.

### Consumo da sessao

| Modelo | Input | Output | Cache write | Cache read | Total | Custo |
|---|---:|---:|---:|---:|---:|---:|
| claude-opus-5 | 94 | 38.794 | 229.781 | 4.827.608 | 5.096.277 | US$ 5,6819 |
| **TOTAL** | **94** | **38.794** | **229.781** | **4.827.608** | **5.096.277** | **US$ 5,6819** |

Acumulado do processo: **50.537.187 tokens — US$ 45,3571**.

_Estimativa por token contra a tabela local de precos; nao e a fatura oficial._

---

## 2026-09-09 · PRD v1 e primeira FEAT em rascunho

O `/prd` consumiu o `CONTEXT.md` v2 e produziu `docs/canonical/PRD-bks-motor-sdk.md`: 41 requisitos
funcionais e 14 não-funcionais, cada um rastreando para a seção de origem do contexto, mais seis
fases de entrega derivadas — o contexto não tinha plano de entrega. Duas restrições que só viviam no
`CLAUDE.md` entraram como não-funcionais explícitas: alvo `net10.0` sem multi-targeting (NF1) e
xUnit com `Assert` nativo, sem FluentAssertions (NF12).

O `/spec` recortou a fase F1 numa fatia vertical mínima — só `Execute | Register` — e gerou
`specs/features/FEAT-transacao-execute.md`, com 36 critérios de aceite. A FEAT está em **Rascunho**;
o `TEST` só nasce após aprovação.

Três escolhas de escopo ficaram registradas no `STATUS.md` em vez de virarem ADR, porque são
recorte de spec e não decisão de arquitetura. A terceira merece destaque: a verificação desta FEAT é
**só unitária**, com fake do executor. A gravação real no banco, o NSU sequencial e o par
`COMMIT`/`ROLLBACK` não são verificados — R21, R22, R24 e R37 ficam implementados e revisados, não
testados. Limite assumido conscientemente pelo autor; a verificação integrada com Testcontainers vai
para FEAT própria.

A sessão também corrigiu um defeito meu: a FEAT saiu escrita em PT-BR sem acentuação, imitando o
padrão dos arquivos já existentes do repositório. Foi reescrita, e a regra passou a constar do
`CLAUDE.md` global e dos dois arquivos do comando `/spec` — o global e o do kit. O material anterior
segue sem acento; convertê-lo é decisão do autor.

Libera a aprovação da FEAT e, em seguida, o `TEST-transacao-execute.md`.

## 2026-09-09 · L7 fechada e contexto canonico promovido a v2

A ultima lacuna de contrato do `CONTEXT.md` fechou. O two-phase se esclareceu: `Execute` e `Confirm`
nao sao requisicoes HTTP separadas — correm dentro do mesmo `[40] Processing`, na transacao criada
pelo request, e o `Cancel` sai do `catch` da aplicacao. Isso dissolveu a pergunta sobre buscar em
`bks_transaction_step` ou `bks_idempotency`: a heranca le o contexto em memoria, e nenhuma das duas
tabelas participa.

Ficou decidido: envelope com `data` unico, action com sucesso e `data` vazio herda o `data` do
`Execute` — nao do ultimo nao-vazio, porque o `Execute` e quem efetivou a transacao. ADR-006 escrito,
`CONTEXT.md` atualizado.

Libera o `/prd`. As tres pendencias que restam sao de infra (registro de publicacao), de operacao
(retencao do journal) e de artefato (template de `spt`) — nenhuma de escopo.

Na sequencia, o `/canonize` rodou de novo. A v1 foi arquivada em
`docs/history/CONTEXT-v1-2026-09-08.md` e a v2 incorporou o ADR-006 mais a nota nova
`ENTREGAVEL-SCRIPTS-SQL.md` — que detalhou o entregavel de scripts SQL (schema do journal, log de
negocio, `spx` auxiliares, template de `spt`, um conjunto por dialeto) e trouxe duas incertezas que
nenhuma fonte anterior registrava: como os scripts chegam ao consumidor e como versionam em relacao
ao pacote. Nao foram resolvidas por inferencia — foram para as lacunas.

Saldo: quatro lacunas abertas, todas de empacotamento, infra ou artefato. O contexto esta pronto
para o `/prd`.

### Consumo da sessao

| Modelo | Input | Output | Cache write | Cache read | Total | Custo |
|---|---:|---:|---:|---:|---:|---:|
| claude-opus-5 | 86 | 20.714 | 85.468 | 3.941.767 | 4.048.035 | US$ 3,3438 |
| **TOTAL** | **86** | **20.714** | **85.468** | **3.941.767** | **4.048.035** | **US$ 3,3438** |

Dois checkpoints nesta sessao (US$ 1,6789 no primeiro `/save`, US$ 1,6649 no segundo); a tabela e
cumulativa da sessao inteira.

Acumulado do processo: **39.067.518 tokens — US$ 31,5140** (5 checkpoints). Estimativa por token
contra a tabela de precos local, nao a fatura.

---

## 2026-09-08 · Contrato publico desenhado — sessao, pipeline, contrato de `spt` e ciclo de vida

Entrevista de arquitetura fechou 18 dos 22 itens do questionario, mais um eixo que a nota original
nao previa. Tres ADRs escritos.

O motor deixou de ser "o `nq-sdk` com ajustes" e ganhou desenho proprio: sessao partida em
`BksEngineOptions` (estatico) e `BksSession` (por requisicao, com escopo `Scoped`/`Singleton`
configuravel), configuracao por `IConfiguration` sem cofre, e todo o vocabulario de agencia
bancaria removido.

O nucleo transacional ficou: procedure-only com Dapper, assinatura unica para toda `spt`
(15 entrada + payload + 4 saida), pipeline de cinco etapas com idempotencia obrigatoria como
guarda de replay, actions com regra de combinacao, sempre two-phase, e maquina de estados fixa no
motor validada por `UPDATE` com guarda — nao pelo `estado0`/`estado1` da SPA2.

Duas coisas que o motor deliberadamente **nao** garante ficaram registradas: commit e irreversivel
(o motor garante que da para compensar, a compensacao e da `spt`), e compensacao pode falhar,
terminando em `CompensationFailed` com intervencao humana.

O entregavel mudou de forma: nao e so a biblioteca, e um combo de SDK mais scripts de banco, com
um template de `spt` normativo.

### Segunda metade da sessao — pendencias, `/canonize` e correcao de rumo

As quatro questoes restantes do questionario fecharam (B2 desambiguada, C4, C5, E2, E3), o
`/canonize` rodou e produziu `docs/canonical/CONTEXT.md` v1, e as lacunas do canonico foram revistas
uma a uma com o autor.

Duas afirmacoes do ADR-003 cairam nessa revisao — eram premissa introduzida na conversa, nao decisao
do autor. **ADR-005** as supersede: o escopo transacional e todo dentro do SQL, a auditoria entra no
mesmo `BEGIN TRAN` do negocio (tentativa que deu rollback nao precisa deixar rastro), e o motor nao
orquestra compensacao — quem chama `Cancel` e a aplicacao, no `catch` dela. O motor ficou menor do
que o ADR-003 descrevia.

Tambem caiu a verificacao de `Cancel` no startup: action nao implementada e no-op, retorna sucesso
com mensagem em branco. Confirmado pelas `spa` reais que o autor trouxe para
`docs/input/research/` — bitmask por bloco independente, sem erro quando o bloco nao existe.

Fechado ainda: `BksEngineOptions` com cinco campos, DDL do journal (com `ExecutePayload`, que evita
varrer `bks_transaction_step` no caminho quente da compensacao), e `BksTransactionState` devolvendo
`AllowedActions` ja preenchido pelo motor.

Trava para a proxima sessao: **L7 — heranca de resultado entre actions.** O `Confirm` costuma ser
no-op e nao produz `data`, mas e depois dele que a aplicacao responde ao cliente. A proposta e que
action com sucesso e `data` vazio herde o ultimo `data` nao-vazio da transacao. Tres pontos sem
resposta, listados no `STATUS.md`.

### Consumo da sessao

| Modelo | Input | Output | Cache write | Cache read | Total | Custo |
|---|---:|---:|---:|---:|---:|---:|
| claude-opus-5 | 310 | 138.771 | 348.869 | 26.200.883 | 26.688.833 | US$ 20,0600 |
| **TOTAL** | **310** | **138.771** | **348.869** | **26.200.883** | **26.688.833** | **US$ 20,0600** |

Snapshot cumulativo da sessao inteira, das 11h39 as 19h51 — substitui a tabela do checkpoint
anterior, nao se soma a ela.

Acumulado do processo: **35.019.483 tokens — US$ 28,1702** (3 checkpoints).

Estimativa por token contra a tabela de precos local, nao a fatura.


---

## 2026-09-07 · Levantamento do motor de referencia e questionario de escopo

Motor definido como analogo ao `nq-sdk` do NQuantic, com ajuste deliberado em vocabulario, sessao
e modelos de dados. Levantamento do desenho do NQ concluido: sessao de 7 passos, TXC de 21 campos,
pipeline de 5 etapas, acesso a dados so por stored procedure, e a separacao entre mecanismo
generico e dominio bancario Banpara.

Criado `docs/input/notas/` com `LEIA-ME.md` e a nota `ARQUITETURA.md`, que carrega o questionario
de 22 itens (blocos A a E) do que herdar do NQ. Uma resposta fechada: `Channel` e opcional aqui,
enquanto no NQ e invariante obrigatoria.

Corrigido tambem o caminho do repositorio NQuantic na skill `nqsdk` — apontava para
`D:/Fabio/2b-projects/`, agora `X:/2brains/repos/w3/nquantic`.

Libera: nada ainda. Trava: o `/canonize` depende das 21 respostas pendentes.

### Consumo da sessao

| Modelo | Input | Output | Cache write | Cache read | Total | Custo |
|---|---:|---:|---:|---:|---:|---:|
| claude-opus-5 | 38 | 12.879 | 103.654 | 1.546.455 | 1.663.026 | US$ 2,1319 |
| **TOTAL** | **38** | **12.879** | **103.654** | **1.546.455** | **1.663.026** | **US$ 2,1319** |

Acumulado do processo: **1.663.026 tokens — US$ 2,1319**

## 2026-09-07 · Projeto criado

Esqueleto canonico em `repos/backside/bks-motor-sdk`, perfil `component`, stack .NET 10 / C#,
renderer `archify`, rigor de producao.

Escopo inicial: biblioteca reusavel publicada em registro interno, sem versao anterior a manter.
O contrato publico ainda nao existe — falta material em `docs/input/`.
