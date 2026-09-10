# Arquitetura pretendida — bks-motor-sdk

## Estado em 2026-09-07

### Ponto de partida

`[AUTOR]` O `bks-motor-sdk` e um motor transacional semelhante ao motor do NQuantic
(`nq-sdk`, assembly `NQuantic.SDK`), com ajustes deliberados em tres eixos: **vocabulario**,
**parametros internos de sessao** e **modelos integrados aos dados**.

`[AUTOR]` Vocabulario em ingles.

`[AUTOR]` O `nq-sdk` e referencia consultavel, nao normativo. Divergir dele e escolha, nao erro.
Codigo-fonte e desenho em `X:/2brains/repos/w3/nquantic` — o motor em
`app/dotnet/nq-sdk/`, o desenho em `docs/input/notas/motor/`, `docs/canonical/CONTEXT-MOTOR.md`
e `decisions/ADR-013`, `ADR-014`.

`[INFERIDO]` Estado do `nq-sdk` em 2026-09-07: so `Core/Domain` e `Core/Enums` implementados
em codigo. Sessao, pipeline e persistencia existem como desenho, nao como implementacao. Portanto
nao ha implementacao pronta para copiar — o que se herda e desenho.

### Decidido

`[AUTOR]` **Channel e opcional.** No `nq-sdk`, `Channel` e invariante absoluta: sem canal nao
transaciona, sem default, fail-fast na abertura da sessao (ADR-013). No `bks-motor-sdk` o campo
e **opcional** — a sessao abre sem ele.

`[AUTOR]` **Configuracao por `IConfiguration`, restrita a Infrastructure.** Nao ha cofre neste
motor. O motor le connection string, credencial, rota e demais registros de configuracao via
`IConfiguration`, injetada apenas na camada Infrastructure/adapter. O Domain nao ve
`IConfiguration` nem `Microsoft.Extensions.*` — o adapter le a chave e passa valor primitivo para
dentro. Substitui o passo [4] do NQ (busca no cofre a cada transacao) e responde A5.

`[AUTOR]` **Vocabulario de sessao generico, nao bancario.** Os campos do header do NQ vem para
o BKS renomeados: `Operator` -> `UserId`, `Terminal` -> `DeviceId`, `Supervisor?` -> `ApproverId?`.
A estrutura e a mesma; o nome deixa de ser de agencia. Quem precisar de semantica bancaria mapeia
no proprio adapter. `ApproverId` e nullable — alcada nao e universal. Descartar os tres campos e
usar bag de atributos (`IReadOnlyDictionary`) foram recusados: o primeiro perde rastreabilidade,
o segundo mata tipagem forte.

`[AUTOR]` **Prefixo de tipo `Bks` em todos os tipos publicos**, como o NQ usa `Nq`:
`BksResult<T>`, `BksSession`, `IBksEngine`. Responde E1.

`[AUTOR]` **Sessao partida em dois tipos, com escopo configuravel.** O que hoje o NQ trata como
um objeto so vira dois, separados pelo ciclo de vida do dado:

- `BksEngineOptions` — estatico, sempre singleton. Connection string, rotas, credencial,
  `TenantId`, `Environment`. Vem de `IConfiguration` e e validado no startup.
- `BksSession` — dinamico, por requisicao. `UserId`, `DeviceId`, `ApproverId?`, `Channel?`,
  `CorrelationId`, `TimestampUtc`, `ReferenceDate?`. A chave de idempotencia nao esta aqui:
  vive na transacao, ver a secao de chave de idempotencia abaixo.

O escopo da `BksSession` e configuravel no registro: `Scoped` (default) constroi por requisicao a
partir do header, para API HTTP; `Singleton` constroi uma vez no startup a partir de
`IConfiguration`, para Worker e daemon, onde o `UserId` e o proprio servico e nao varia.

```csharp
services.AddBksMotor(config, o => o.SessionScope = BksSessionScope.Scoped);    // API
services.AddBksMotor(config, o => o.SessionScope = BksSessionScope.Singleton); // Worker
```

`IBksSessionAccessor` atende os dois modos com a mesma assinatura — o pipeline nunca sabe qual
esta ativo.

Guarda de configuracao: `Singleton` so e aceito se `UserId` vier de `IConfiguration`. Popular
sessao singleton com dado de header vaza identidade entre requisicoes concorrentes, entao o motor
recusa no startup, nao em runtime.

`[AUTOR]` **Abertura de sessao sem I/O proprio, exceto pela porta de data.** O motor nao valida
canal nem le tabela ao abrir — o passo [6] do NQ nao tem equivalente aqui, ja que `Channel` e
opcional. O unico I/O admitido na abertura vem de porta declarada, nunca de conhecimento de
schema. Responde A6.

`[AUTOR]` **Data de referencia por porta, nao por tabela.** O motor gera `TimestampUtc` sozinho e
nao traz `AccountingDate`/`PreviousDate` do NQ — data contabil bancaria tem feriado e virada, e
isso e regra do consumidor. Em lugar disso o motor declara a porta
`IBksReferenceDateProvider`, chamada no inicio da sessao: uma vez no startup se `Singleton`, uma
vez por sessao se `Scoped` — mesmo passo, momento diferente. Quem implementa decide se le tabela,
calcula ou devolve `UtcNow.Date`. Sem provider registrado, `ReferenceDate` fica nulo e a sessao
abre sem data. Responde A7 e B3.

> [!todo] `IBksReferenceDateProvider` fica declarada como porta neste motor, sem implementacao.
> A implementacao entra em spec futura, no consumidor ou em pacote separado — nao no motor.

> [!uncertain] Consequencia de `Singleton`: chamar o provider no startup amarra a subida do
> servico a disponibilidade da fonte da data. Aceito deliberadamente; quem nao quiser o
> acoplamento usa `Scoped` ou nao registra a porta.

`[AUTOR]` **Nada ocupa o lugar do canal.** No NQ o canal e validado em banco no passo [6] da
abertura e viaja no TXC para a `spt`. Sendo opcional aqui, a pergunta era o que ocuparia esse
lugar — e a resposta e nada: a abertura nao faz I/O proprio (A6) e a hierarquia bancaria sai
inteira (B1). `Channel` permanece como campo opcional da sessao, sem validacao no motor.

### Acesso a dados e ciclo de vida da transacao

`[AUTOR]` **Procedure-only com Dapper, sobre banco relacional.** Todo I/O do motor passa por
stored procedure — nao ha SQL ad-hoc, nao ha EF Core, nao ha ORM. Isto e premissa do processo
transacional do autor, nao heranca do dominio Banpara: da superficie de ataque menor, plano de
execucao estavel e mantem o SQL sob controle do DBA. Responde C1 e C2.

A divisao entre Core e adapter preserva o dominio agnostico: `Core` declara
`IBksProcedureExecutor` e nao referencia Dapper nem driver; os pacotes `Bks.Engine.SqlServer` e
`Bks.Engine.PostgreSql` trazem Dapper, o driver e a implementacao. Quem usa PostgreSQL nao arrasta
`Microsoft.Data.SqlClient` no build.

`[AUTOR]` **Nomenclatura `spt`.** Toda procedure transacional tem prefixo `spt` colado ao nome do
negocio que contempla, sem underscore — `sptCreateUser`, `sptDeleteProfile`, `sptCreateAccount`.
Ver a secao de nomenclatura de objetos de banco abaixo.

#### Contrato fixo da `spt`

`[AUTOR]` Toda `spt` do sistema tem **a mesma assinatura**: 15 parametros de entrada, mais o
payload, mais 4 de saida (`@pNsu` de entrada e de saida entram na secao de NSU abaixo). O que varia entre negocios e o conteudo de `@pPayload`, nunca a
assinatura. Isso e verificavel por consulta ao catalogo do banco.

**Entrada — identidade e rastreio (o TXC serializado):**

| Parametro | SQL Server | PostgreSQL | Origem |
|---|---|---|---|
| `@pCorrelationId` | `uniqueidentifier` | `uuid` | sessao |
| `@pTenantId` | `varchar(50)` | `varchar(50)` | options |
| `@pUserId` | `varchar(50)` | `varchar(50)` | sessao |
| `@pDeviceId` | `varchar(50)` | `varchar(50)` | sessao |
| `@pApproverId` | `varchar(50)` NULL | `varchar(50)` NULL | sessao |
| `@pChannel` | `varchar(20)` NULL | `varchar(20)` NULL | sessao |
| `@pIdempotencyKey` | `varchar(100)` | `varchar(100)` | transacao |
| `@pTransactionCode` | `varchar(30)` | `varchar(30)` | transacao |
| `@pAction` | `smallint` | `smallint` | pipeline (bitmask) |
| `@pExpectedStatus` | `varchar(20)` NULL | `varchar(20)` NULL | motor ou cliente |
| `@pNsu` | `bigint` | `bigint` | `0` no `Execute`; o valor obtido em `Confirm`/`Cancel` |
| `@pTimestampUtc` | `datetime2` | `timestamptz` | motor |
| `@pReferenceDate` | `date` NULL | `date` NULL | porta |
| `@pTraceId` | `varchar(50)` | `varchar(50)` | OpenTelemetry |
| `@pSpanId` | `varchar(50)` | `varchar(50)` | OpenTelemetry |

**Entrada — carga:**

| Parametro | SQL Server | PostgreSQL | Conteudo |
|---|---|---|---|
| `@pPayload` | `nvarchar(max)` | `jsonb` | JSON da transacao especifica |

**Saida:**

| Parametro | Conteudo |
|---|---|
| `@pNsu` | `bigint` OUTPUT — preenchido no `Execute`, ecoado em `Confirm`/`Cancel` |
| `@pResult` | JSON do payload de resposta |
| `@pErrorCode` | `int`, 0 = sucesso |
| `@pErrorMessage` | JSON com `type`, `code`, `message`, `source` |

Saida por `OUTPUT` no SQL Server e `INOUT` no PostgreSQL — nao por `refcursor`, que forcaria dois
adapters divergentes. A entrada e identica nos dois bancos.

`[AUTOR]` **Payload como JSON unico, nao parametros proprios por negocio.** Alternativa recusada:
parametros especificos por procedure obrigariam o motor a manter camada de mapeamento (reflexao ou
atributos), fariam a assinatura variar a cada negocio — e o contrato fixo passaria a valer so para
o prefixo — e acoplariam o motor ao vocabulario de cada transacao. O custo aceito e perder
validacao de tipo na borda do banco; a tipagem forte existe em C#, no `record` de request, validada
na etapa `[10] Validation` antes da chamada. Negocio que precise de indice sobre campo do payload
cria coluna computada persistida na propria procedure — excecao local, o contrato nao muda.

#### Action como discriminador dentro da `spt`

`[AUTOR]` `@pAction` roteia o comportamento dentro da propria `spt`, que abre e fecha transacao de
banco no escopo da action:

- `Validate` — so le. Devolve em `@pResult` o JSON de estado que a aplicacao precisa para validar.
  A regra de negocio roda em C#, na camada de aplicacao do consumidor; a `spt` busca, nao decide.
- `Execute` / `Confirm` / `Cancel` — recebem em `@pPayload` o JSON ja no formato de persistencia.
- `Register` — registro sem transicao de estado.

#### Journal e auditoria

`[AUTOR]` Toda chamada de `spt` grava entrada e saida. Tres tabelas no schema do motor, instaladas
pelo pacote de adapter:

| Tabela | O que guarda |
|---|---|
| `bks_transaction` | uma linha por transacao logica: `CorrelationId`, `IdempotencyKey`, `TransactionCode`, `Status` |
| `bks_transaction_step` | uma linha por chamada de action: `TransactionId`, `Action`, `Payload`, `Result`, `ErrorCode`, `ErrorMessage`, `StartedAt`, `EndedAt` |
| `bks_idempotency` | `IdempotencyKey` para a resposta original, usada em replay |

`[AUTOR]` **A auditoria e gravada dentro do mesmo `BEGIN TRAN` do negocio.** Nao ha transacao
autonoma, e nao ha par `AuditIn`/`AuditOut` envolvendo a transacao. Se a `spt` sai por `ROLLBACK`, a
auditoria vai junto — e isso esta correto: nada aconteceu, o banco esta como estava, e o `Execute`
devolveu erro a aplicacao.

> Uma versao anterior desta nota registrava auditoria em transacao autonoma como requisito, para que
> o registro de entrada sobrevivesse ao rollback. Foi premissa incorreta, corrigida em 2026-09-08: o
> processo e todo dentro do SQL, a `spt` controla o proprio escopo transacional, e tentativa que deu
> rollback nao precisa deixar rastro.

`[AUTOR]` O journal habilita recuperar estado por `CorrelationId`, retomar de onde parou, replay
idempotente e compensar com o payload original. Nao habilita desfazer commit: **commit e
irreversivel**. O motor garante que da para compensar; a logica de compensacao e da `spt` de cada
negocio, na action `Cancel`. Compensacao tambem nao restaura o estado anterior se outra transacao
leu e alterou o dado no intervalo — por isso `Confirm` e `Cancel` existem separados de `Execute`.

#### Maquina de estados

`[AUTOR]` A maquina de estados e **fixa e vive no motor**, nao viaja como parametro livre. A SPA2
passava `estado0` e `estado1` na chamada; aqui o motor sabe qual action esta executando e deriva a
transicao, o que impede o chamador de mentir sobre o estado de origem.

```
Pending -> Executing -> Executed -> Confirmed -> Reversed
   |           |            |
   +-----------+------------+--> Cancelled
               |
               +--> ExecutionUnknown (apos ExecutionTimeout)

qualquer compensacao que falhe -> CompensationFailed
```

| Estado | O cliente pode |
|---|---|
| `Pending` | `Execute`, `Cancel` |
| `Executing` | nada — travado ate `ExecutionTimeout` |
| `ExecutionUnknown` | `Cancel` ou `Confirm`, sob decisao explicita |
| `Executed` | `Confirm`, `Cancel` |
| `Confirmed` | estornar, levando a `Reversed` |
| `Cancelled` / `Reversed` | nada — terminal |
| `CompensationFailed` | nada — intervencao humana |

`[AUTOR]` **A transicao e validada de forma atomica, no `UPDATE`, nunca num `IF` anterior:**

```sql
UPDATE bks_transaction
   SET Status = 'Confirmed', UpdatedAt = SYSUTCDATETIME()
 WHERE CorrelationId = @pCorrelationId
   AND Status = 'Executed';

IF @@ROWCOUNT = 0
BEGIN
    SET @pErrorCode = 50001;
    RETURN;
END
```

Isso resolve concorrencia sem lock explicito: em dois `Confirm` simultaneos so um encontra
`Status = 'Executed'`; o segundo sai com erro de transicao em vez de confirmar duas vezes.

`[AUTOR]` `Executing` **nao trava para sempre.** Passado o `ExecutionTimeout` das options, o estado
apurado vira `ExecutionUnknown` — o motor nao sabe se o `Execute` commitou e diz que nao sabe. O
cliente verifica no proprio negocio e decide: `Cancel` ou `Confirm`. Sem isso, um processo que
morre no meio do `Execute` deixaria a transacao zumbi, sem saida pelo motor.

`[AUTOR]` `@pExpectedStatus` e o parametro que permite forcar a guarda a um estado especifico. Fica
nulo no uso normal — o motor deriva da action — e e preenchido em retomada e estorno, onde o
chamador sabe de onde parte.

#### Quem compensa, e quando

`[AUTOR]` **O motor nao orquestra compensacao.** Ha dois desfechos de falha, e nenhum deles e
orquestracao do motor:

| Onde falhou | Quem desfaz |
|---|---|
| dentro do `Execute` | o proprio `ROLLBACK` da `spt`. Nada foi commitado, nao ha o que compensar |
| depois do `Execute` bem-sucedido, na regra da aplicacao | a aplicacao cai no `catch` e chama `Cancel` |

`[AUTOR]` **A aplicacao decide chamar `Cancel`, e informa o erro.** O motivo da falha vai no
`@pPayload` do `Cancel`, num formato conhecido — `{ "error": { ... } }` — sem parametro novo. A `spt`
grava esse erro junto com a compensacao, de modo que um replay posterior devolva ao cliente o mesmo
erro, caso a primeira resposta nao tenha chegado.

`[AUTOR]` Nos dois desfechos o banco fica consistente e a idempotencia tem o que devolver: ou o
sucesso, ou o erro. A aplicacao sempre responde ao cliente uma das duas coisas, com o banco ja
resolvido.

**Compensacao pode falhar** — nesse caso a transacao termina em `CompensationFailed`, o processamento
para e o caso exige intervencao humana. Nao ha saida automatica, e fingir que sempre compensa seria
pior do que admitir que nao.

> Uma versao anterior desta nota descrevia compensacao em pilha orquestrada pelo motor, em ordem
> inversa, a partir do journal. Corrigido em 2026-09-08: a compensacao e decisao da aplicacao, no
> `catch` dela.

`[AUTOR]` Action `Cancel` e **obrigatoria** para toda `spt` que implementa `Execute`, verificada
pelo motor no startup por consulta ao catalogo.

#### Recuperacao e estorno

`[AUTOR]` Recuperar **nao e action da `spt`** — e operacao publica do motor. As actions sao de
negocio e cada `spt` implementa a sua; recuperacao seria identica em todas.

```csharp
Task<BksTransactionState> GetStateAsync(Guid correlationId);
Task<BksTransactionState> RecoverAsync(Guid correlationId);
```

`RecoverAsync` **devolve a transacao montada e o estado atual — nao decide nada.** Quem decide
cancelar ou confirmar e o cliente que usa o motor, porque a escolha depende do negocio. Politica de
recuperacao em configuracao (`ConfirmOnTimeout` / `CancelOnTimeout`) chegou a ser proposta e foi
descartada: adivinha o negocio, e adivinha errado.

`[AUTOR]` A **varredura e do host**, nao do motor: um Worker do consumidor varre transacoes
`Executed` e `Executing` acima do timeout e chama `RecoverAsync`. O motor entrega a operacao e a
consulta, nunca um scheduler.

`[AUTOR]` **Estorno de transacao confirmada e transacao nova, nao mutacao da original.** A
confirmada permanece confirmada e integra; o estorno nasce com `CorrelationId` proprio, referencia
a original e a marca como `Reversed`. Ficam os dois registros e a trilha completa — mutar a
original destruiria o historico.

O estorno reusa a action `Cancel` da propria `spt` do negocio, com `@pExpectedStatus` igual a
`Confirmed`. Nao ha procedure separada de estorno: se a compensacao de `Confirmed` for diferente da
de `Executed`, a `spt` ramifica internamente por `@pExpectedStatus` — e um `IF`, nao uma procedure
a mais por negocio.

#### Chave de idempotencia

`[AUTOR]` **A chave de idempotencia vive na transacao, nao na sessao.** Sai do `BksSession` nos dois
escopos e entra na chamada:

```csharp
ExecuteAsync<TRequest, TResponse>(procedure, request, idempotencyKey, action)
```

Responde A4. No NQ ela e campo obrigatorio do header da sessao, mas la a sessao tem escopo por
transacao — o que fez as duas coisas parecerem a mesma. Aqui a sessao `Singleton` atende milhares
de transacoes, e uma chave por sessao nao teria sentido.

Alternativa recusada: manter a chave na sessao quando `Scoped` e na transacao quando `Singleton`.
Obrigaria o pipeline a saber qual escopo esta ativo para localizar a chave, vazando o modo de
configuracao para dentro do motor. Em `Scoped` o dado continua vindo do header HTTP — o adapter le
e passa na chamada, so nao guarda na sessao.

`[AUTOR]` **A chave e obrigatoria.** A etapa `[20] Idempotency` e obrigatoria, e chave nula
significaria pular a guarda. Consumidor sem chave natural recebe uma gerada pelo motor (`Guid`) —
aquela transacao nunca sera replay, o que e o comportamento correto e fica explicito.

#### Actions e combinacao

`[AUTOR]` Cinco actions, com os mesmos valores do NQ. O tipo e `[Flags]` e a combinacao e
permitida. Responde D3.

```
Validate = 1 · Execute = 2 · Confirm = 4 · Cancel = 8 · Register = 16
```

`Execute`, `Confirm` e `Cancel` sao **transicionadoras** — mudam o estado da transacao. `Validate` e
`Register` nao transicionam.

**Regra de combinacao:**

- `Execute`, `Confirm` e `Cancel` **sempre** vao acompanhadas de `Register`. Nao ha `Execute` puro;
  o motor liga `Register` sozinho.
- `Validate` pode combinar com uma transicionadora, e nesse caso herda o `Register` dela.
- `Validate` sozinho e o unico caso sem `Register`.
- **Nunca duas transicionadoras na mesma chamada** — duas transicoes numa ida ao banco anulariam o
  two-phase.

| Combinacao | Valor | Permitida |
|---|---|---|
| `Validate` | 1 | sim — unico caso sem `Register` |
| `Execute \| Register` | 18 | sim |
| `Confirm \| Register` | 20 | sim |
| `Cancel \| Register` | 24 | sim |
| `Validate \| Execute \| Register` | 19 | sim |
| `Validate \| Confirm \| Register` | 21 | sim |
| `Validate \| Cancel \| Register` | 25 | sim |
| `Execute \| Confirm` | 6 | nao |
| `Execute \| Cancel` | 10 | nao |
| `Confirm \| Cancel` | 12 | nao |

O motor valida a combinacao antes de enviar e recusa mais de uma transicionadora.

`[AUTOR]` **O motor e sempre two-phase.** `Execute` deixa a transacao em `Executed`; `Confirm`
leva a `Confirmed`. Modo single-phase — `Execute` fechando direto em `Confirmed` — foi
considerado e recusado: e a janela entre os dois estados que da recuperacao, estorno e compensacao.

#### Register e o log de negocio

`[AUTOR]` `Register` **nao e auditoria do motor** — e o ponto onde o negocio registra a si mesmo.
Ha duas camadas de registro, de naturezas diferentes:

| Camada | Onde | O que guarda | Quem escreve |
|---|---|---|---|
| Journal do motor | `bks_transaction`, `bks_transaction_step` | maquina de estados, payload e result por chamada, telemetria | `spx` do motor |
| Log de negocio | tabela de log da solucao | NSU sequencial, status `P` / `C`, `StatusEstorno` `E` | `spxLogTransaction`, pela action `Register` |

O journal e infraestrutura; o log de negocio e o registro que a auditoria do negocio reconhece. O
NSU nao e do motor — e o identificador pelo qual o negocio se refere aquela transacao.

`[AUTOR]` `spxLogTransaction` e auxiliar do motor e tem comportamento derivado da transicionadora
que acompanha o `Register`:

| Action combinada | O que `spxLogTransaction` faz |
|---|---|
| `Execute \| Register` | `INSERT` no log com status `P` e gera o NSU sequencial |
| `Confirm \| Register` | `UPDATE` do status para `C` naquele NSU |
| `Cancel \| Register` | `UPDATE` de `StatusEstorno` para `E` naquele NSU |

`[AUTOR]` **`spxLogTransaction` tambem alimenta a idempotencia.** Grava a chave de idempotencia na
tabela de log e na tabela de controle, junto com a mensagem de sucesso a devolver ao cliente — ou
com os dados brutos a partir dos quais essa mensagem sera montada. E isso que fecha o ciclo com a
etapa `[20] Idempotency`, que le dali e responde sem tocar no negocio.

`[AUTOR]` As demais auditorias de maquina de estado tem `spx` proprias e sao posicionadas em outros
momentos da `spt` — `Register` centraliza o log de negocio, nao todo registro do motor.

#### NSU no contrato

`[AUTOR]` O NSU e gerado dentro da `spt`, no `Execute`, e volta ao motor como **parametro proprio**,
nao dentro de `@pResult`. E identidade da transacao, nao conteudo de resposta: enterra-lo no JSON
obrigaria o motor a fazer parse para achar algo de que precisa estruturalmente. Como parametro, o
motor o trata como chave, guarda no journal e reenvia em `Confirm` e `Cancel` sem interpretar
payload.

O contrato fica em **15 entrada + payload + 4 saida**:

- entrada ganha `@pNsu` opcional, preenchido em `Confirm` e `Cancel`
- saida ganha `@pNsu` OUTPUT, devolvido pelo `Execute`

#### Identidade dos pacotes

`[AUTOR]` **`Bks.Engine`.** Responde E2.

| Pacote | Conteudo |
|---|---|
| `Bks.Engine` | Core — dominio puro, portas, pipeline. Sem driver, sem Dapper |
| `Bks.Engine.SqlServer` | adapter Dapper + `Microsoft.Data.SqlClient`, mais os scripts de banco |
| `Bks.Engine.PostgreSql` | adapter Dapper + Npgsql, mais os scripts de banco |

Namespace raiz `Bks.Engine`, alinhado ao prefixo `Bks` dos tipos.

`Motor` foi descartado como nome de pacote por ser portugues no meio de codigo em ingles;
`BackSide.Motor` foi descartado por desalinhar do prefixo `Bks` ja fixado para os tipos.

> O repositorio continua `bks-motor-sdk` enquanto o pacote e `Bks.Engine`. Divergencia conhecida e
> aceita — o nome do repositorio nao entra no contrato publico.

#### Hierarquia de fontes

`[AUTOR]` Confirmada a proposta do `LEIA-ME.md`. Responde E3.

1. **o autor** — decisao de produto e arquitetura
2. **`decisions/ADR-NNN.md`** deste repositorio — o que ja fechou aqui
3. **desenho do `nq-sdk`** (`X:/2brains/repos/w3/nquantic`) — referencia consultavel, nunca lei;
   divergir dele e escolha, nao erro
4. **pesquisa tecnica** — insumo

`[AUTOR]` Quando decisao nova do autor contradiz ADR fechado, **o ADR e atualizado ou marcado como
superseded** — nunca ignorado em silencio. Caso contrario o log de decisoes deixa de refletir o
estado real.

#### Dominio puro, Result e Error

`[AUTOR]` **Core com dominio puro — `System.*` apenas.** Sem `Microsoft.Extensions.*`, sem driver de
banco, sem Dapper, sem cliente de mensageria. Responde C5.

`[AUTOR]` **`BksResult<T>` e `BksError` sao tipos proprios do motor.** Nao ha excecao de negocio
escapando: falha vira `BksError` dentro do `BksResult`.

```csharp
public sealed record BksError(BksErrorType Type, int Code, string Message, string Source);

public enum BksErrorType { Contract, Infrastructure, Business }
```

O formato espelha o `error` do envelope de saida da `spt` — o mesmo desenho dos dois lados da
fronteira.

`[AUTOR]` **Tres faixas de codigo**, herdando as duas do NQ e acrescentando a de contrato:

| Faixa | Tipo | Quem gera | Exemplo |
|---|---|---|---|
| 40000-49999 | `Contract` | motor, antes de tocar o banco | combinacao de action invalida, payload malformado, `spt` sem `Cancel` |
| 50000-59999 | `Infrastructure` | motor e as `spx` | conexao, timeout, transicao de estado invalida (`50001`) |
| 60000-69999 | `Business` | a `spt` do negocio | regra recusou |

A separacao por faixa permite ao consumidor distinguir "o motor falhou" de "a regra recusou" sem
interpretar mensagem.

#### Modelos integrados aos dados

`[AUTOR]` A expressao que abriu o projeto — "modelos integrados aos dados" — significa **ausencia de
camada de de-para**. Nao ha AutoMapper, DTO de infraestrutura nem entidade intermediaria: o modelo
que a aplicacao define e o que chega ao banco. Responde C4.

Duas leituras alternativas caem: o motor **nao** entrega modelos de dominio prontos (`Account`,
`Ledger`, `Entry`) — nao ha estrutura bancaria aqui; e o dominio do motor **nao** espelha schema
nenhum — o motor nao tem dominio de negocio.

**O formato do `@pPayload` e contrato bilateral entre a aplicacao e a `spt`.** A aplicacao serializa;
a procedure desserializa porque conhece o mesmo formato. **O motor transporta sem abrir.**

#### Fluxo de referencia

`[AUTOR]` Cenario que exercita o desenho inteiro — API expondo cadastro que envolve usuario, perfil
e contato:

1. A API chama a `spt` com action `Validate`. Recebe em `@pResult` o estado atual de usuario, perfil
   e contato.
2. **A API aplica toda a regra de negocio** — valida os tres, altera um dado de contato, atualiza
   informacao de usuario, modifica o perfil.
3. A API serializa os tres objetos num payload unico, no formato que ela e a `spt` negociaram, e
   chama com `Execute`.
4. A `spt` desserializa o payload. Como validacao e regra ja rodaram na aplicacao, ela **abre
   transacao e persiste** — nao decide. `Register` grava o log de negocio e o NSU.
5. A `spt` devolve **dados brutos** no envelope padrao do motor, que carrega tambem o que a
   idempotencia precisa guardar.
6. O motor valida o envelope, roteia por sucesso ou erro e devolve `BksResult`.
7. **O adapter da API mapeia os dados brutos para o response do contrato dela** e responde.

#### Envelope de saida — padrao do motor

`[AUTOR]` A entrada e opaca ao motor; **a saida nao**. O motor precisa reconhecer o envelope para
saber se houve sucesso, decidir a transicao de estado e gravar em idempotencia.

```json
{
  "success": true,
  "nsu": 1048576,
  "data": { "...conteudo que so a aplicacao conhece..." }
}
```

```json
{
  "success": false,
  "error": { "type": "business", "code": 60012, "message": "...", "source": "sptCreateUser" }
}
```

O motor le `success`, `nsu` e `error`. **Nunca abre `data`.**

#### Replay devolve dados brutos, nao resposta pronta

`[AUTOR]` `bks_idempotency` guarda os **dados brutos** e o status de sucesso — nao a mensagem de
resposta final. Motivo: so a aplicacao conhece o contrato do servico que ela expoe; guardar o
response pronto colocaria o formato do contrato HTTP dentro da procedure.

`[AUTOR]` **Encontrar a chave nao e erro.** A etapa `[20]` nao reporta falha ao achar chave ja
respondida com sucesso — ela devolve os mesmos dados brutos daquela execucao, com `IsReplay` ligado,
e encerra o pipeline. O adapter mapeia como mapearia qualquer resultado.

```
[10] Validation -> [20] Idempotency achou -> BksResult (IsReplay = true)
                                             [30], [40] e [50] nao rodam
```

`[AUTOR]` **Nao ha handler de replay nem mapeamento duplicado.** O replay devolve o mesmo
`BksResult` que uma execucao normal devolveria, e o adapter que o consome nao precisa saber se houve
replay. `IsReplay` e informativo — serve a header, log ou metrica, e nao altera o fluxo.

#### O que `[50] PostProcessing` e, e o que nao e

`[AUTOR]` `[50]` **nao monta a resposta.** E efeito colateral pos-conclusao: publicar evento num
broker para arquitetura orientada a eventos, disparar gatilho, tratar erro. E opcional e pode nem
existir.

`[AUTOR]` **`[50]` roda tambem quando o pipeline falha**, com o resultado disponivel para inspecao —
e por isso que tratamento de erro cabe nele.

`[AUTOR]` **A montagem do response acontece fora do pipeline**, no adapter, a partir do
`BksResult`. O motor nao tem etapa de resposta.

`[AUTOR]` **Fire-and-forget e suportado.** A execucao e sincrona por padrao, mas a aplicacao pode
devolver `202` e deixar `[50]` correr fora do request.

#### Campos do TXC que nao vem do NQ

`[AUTOR]` **A hierarquia de agencia sai inteira.** `Agency`, `PostCode`, `AuthorizerInstitution`,
`AuthorizerAgency` e `AuthorizerPostCode` sao cinco campos de estrutura bancaria. Quem tiver
hierarquia propria a coloca no `@pPayload`, onde e dado de negocio. Responde B1.

`[AUTOR]` **`InstitutionId` sai** — `TenantId` ja cobre o papel dele de forma generica.

`[AUTOR]` **`SourceSystem` nao entra.** Chegou a ser proposto como campo de rastreio para separar,
no journal, qual servico originou a transacao. Ficou de fora porque `DeviceId` ja cobre a
identificacao de origem neste contexto — o equipamento e o sistema originario sao a mesma
informacao aqui. O contrato permanece em 15 entrada + payload + 4 saida.

`[AUTOR]` **O bloco de rastreio vem inteiro:** `CorrelationId`, `TraceId`, `SpanId` e
`TimestampUtc`. Responde B4.

#### Ciclo do NSU

`[AUTOR]` **O NSU permanece; `NsuGrupo` sai.** Responde B2. `NsuGrupo` e agrupamento de lancamentos
contabeis — contabilidade bancaria, nao generalizavel. O NSU fica porque e o identificador pelo
qual a auditoria de negocio se refere a transacao: `CorrelationId` e `Guid` e serve a rastreio
tecnico, nao a referencia de negocio, que quer sequencial numerico.

**Ciclo de vida do valor:**

| Momento | `@pNsu` entrada | `@pNsu` saida |
|---|---|---|
| `Execute` | `0` | preenchido por `spxLogTransaction` |
| `Confirm` | o NSU obtido no `Execute` | ecoa o mesmo |
| `Cancel` | o NSU obtido no `Execute` | ecoa o mesmo |

`[AUTOR]` **So o motor escreve o NSU, e so no retorno do `Execute`.** A partir dai o valor e
somente-leitura para o consumidor.

`[AUTOR]` **O NSU vive no contexto da transacao, nao na `BksSession`.** Depois do `Execute` ele fica
no resultado daquela transacao e no journal; `Confirm` e `Cancel` o recuperam de la. Guarda-lo na
sessao quebraria em modo `Singleton`, onde uma sessao atende milhares de transacoes e a seguinte
sobrescreveria o NSU da anterior — o mesmo motivo que tirou a chave de idempotencia da sessao.

#### Nomenclatura de objetos de banco

`[AUTOR]` **Sem underscore.** Prefixo colado ao nome do negocio, em ingles:

- `spt` — procedure transacional de negocio: `sptCreateUser`, `sptDeleteProfile`, `sptCreateAccount`
- `spx` — procedure auxiliar do motor: `spxLogTransaction` entre elas

Responde C3: objetos de banco em ingles. O schema aqui e novo — nao ha legado em portugues a
respeitar, como havia no NQ.

#### O entregavel: SDK mais scripts de banco

`[AUTOR]` O motor **nao e so a biblioteca**. E um combo de duas partes que se pressupoem:

1. **SDK .NET** — `Bks.Engine` (Core, sem driver) mais `Bks.Engine.SqlServer` e
   `Bks.Engine.PostgreSql`
2. **Conjunto de scripts de banco** — schema do journal (`bks_transaction`,
   `bks_transaction_step`, `bks_idempotency`), tabela de log de negocio, as `spx` auxiliares
   (`spxLogTransaction` entre elas) e o **template de `spt`**

`[AUTOR]` **O template de `spt` e normativo.** Qualquer procedure de negocio que queira ser
transacionada por este motor obedece a ele: a assinatura fixa, o roteamento por `@pAction`, a
chamada as `spx` auxiliares nos pontos definidos e a guarda de transicao no `UPDATE`. O template
sai no proprio pacote de scripts, para ser copiado e preenchido com o negocio.

Tudo em ingles — nome de tabela, coluna, procedure e parametro.

#### Etapas do pipeline

`[AUTOR]` **Cinco etapas de ordem fixa.** Responde D1 e D2.

| Etapa | Obrigatoria | O que faz |
|---|---|---|
| `[10] Validation` | opcional | valida o contrato do request em C# — formato, campo obrigatorio, faixa |
| `[20] Idempotency` | **obrigatoria** | guarda de replay: consulta `bks_idempotency` pela chave e encerra antes de processar |
| `[30] PreProcessing` | opcional | enriquece o request; e aqui que cabe chamar a `spt` com action `Validate` para buscar estado e aplicar regra de negocio na aplicacao |
| `[40] Processing` | **obrigatoria** | chama a `spt` com `Execute` e `Confirm` |
| `[50] PostProcessing` | opcional | efeito colateral pos-conclusao: evento em broker, gatilho, tratamento de erro. Roda tambem em falha. Nao monta resposta |

`[AUTOR]` **`[20] Idempotency` protege o motor e informa o estado de execucao ao cliente.** E um
`SELECT` por chave, antes de qualquer custo: se o cliente reenvia o mesmo request porque a primeira
resposta nao chegou ao destino, o motor devolve a resposta original — de sucesso ou de erro,
indiferente — sem montar TXC, sem abrir conexao de escrita e sem reprocessar no banco. O ganho
aparece justamente em retry em massa, quando o sistema ja esta sob pressao.

> Isso nao e redundante com a guarda de status dentro da `spt`. Sao duas protecoes distintas: a
> etapa `[20]` e guarda de **replay** (resposta ja existe, devolve e encerra); o `UPDATE` com
> guarda de status e trava de **concorrencia** (impede duas execucoes simultaneas chegarem ao
> mesmo estado). A segunda nao dispensa a primeira — sem `[20]`, o request duplicado atravessa
> todo o pipeline para so descobrir no banco que ja existe.

`[AUTOR]` **Request duplicado com a primeira execucao ainda em curso devolve erro `InProgress`.**
Nao ha resposta a repetir ainda, porque a primeira chamada esta em `Executing`. O motor recusa a
segunda de imediato; o cliente reenvia depois. Espera embutida no motor foi recusada — segurar
thread dentro de biblioteca e o tipo de comportamento que ninguem consegue ajustar depois. Deixar
passar e confiar na trava da `spt` tambem foi recusado: a segunda chamada pagaria o processamento
inteiro para falhar no fim.

`[AUTOR]` Duas etapas do NQ nao vem: `[30] AccountResolution` e titularidade de conta, dominio
bancario — o papel generico dela (buscar estado no banco antes de decidir) e coberto por
`[30] PreProcessing` chamando a `spt` com action `Validate`.

Os nomes das etapas seguem o vocabulario ja usado no resto da stack do autor —
`Validation`, `PreProcessing`, `Processing`, `PostProcessing` — com `Idempotency` acrescentada
entre a primeira e a terceira.

#### Portas outbound

`[AUTOR]` O motor declara **tres portas publicas**. Responde D4.

| Porta | Para que serve | Obrigatoria |
|---|---|---|
| `IBksProcedureExecutor` | executar a `spt` — implementada por `Bks.Engine.SqlServer` e `Bks.Engine.PostgreSql` | sim, e o eixo do motor |
| `IBksReferenceDateProvider` | resolver `ReferenceDate` no inicio da sessao | nao — sem registro, `ReferenceDate` fica nulo |
| `IBksJournalReader` | consultar `bks_transaction` e `bks_transaction_step` | interna ao adapter |

`[AUTOR]` `IBksJournalReader` **nao e porta publica.** O consumidor chega ao journal so por
`GetStateAsync` e `RecoverAsync`. Se fosse substituivel, o motor perderia a garantia de que journal
e maquina de estados estao coerentes — e a peca que nao pode ter implementacao alternativa.

`[AUTOR]` **Nao ha porta de idempotencia.** No NQ ela existe como `INqIdempotencyStore`; aqui a
idempotencia vive em `bks_idempotency` e e orquestrada pela propria `spt`, entao a porta perde
objeto.

`[AUTOR]` **Nao ha porta de publicacao de evento.** `INqEventPublisher` do NQ nao vem: publicar
evento nao e decisao do motor. O consumidor ja tem o journal para saber o que aconteceu e publica
como quiser, no seu proprio host. Trazer a porta obrigaria o motor a escolher entre perder evento
em falha de publicacao (best-effort) ou implementar outbox — e nenhuma das duas e problema dele.

### Questionario — todas as respostas

Perguntas levantadas em 2026-09-07 a partir do desenho do `nq-sdk`, **todas respondidas pelo autor
em 2026-09-08**. A tabela e o indice; a decisao e o argumento de cada uma estao nas secoes acima e
nos ADRs 001 a 004.

#### A — Sessao (`NqSession` → sessao do BKS)

Referencia NQ: abertura em 7 passos, escopo por transacao, sem cache. Header:
`Channel`, `Operator`, `Terminal`, `IdempotencyKey`, `Supervisor?`.

| # | Pergunta | Resposta |
|---|---|---|
| A1 | `Channel` obrigatorio, opcional ou generalizado para `TenantId`/`Origin`? | **opcional** `[AUTOR]` |
| A2 | `Operator` + `Terminal` — vocabulario de agencia bancaria. Traz, renomeia (`UserId`/`DeviceId`) ou descarta? | **renomeia: `UserId` / `DeviceId`** `[AUTOR]` |
| A3 | `Supervisor?` (alcada/aprovacao) — traz? | **traz como `ApproverId?`, nullable** `[AUTOR]` |
| A4 | `IdempotencyKey` obrigatorio no header ou opcional por transacao? | **obrigatorio, na transacao, fora da sessao** `[AUTOR]` |
| A5 | Passo [4]: NQ busca connection string no cofre a cada transacao, sem cache. BKS faz igual ou aceita connection string injetada? | **`IConfiguration` na Infrastructure, sem cofre** `[AUTOR]` |
| A6 | Passo [6]: NQ valida canal em tabela na abertura. BKS valida algo em banco ao abrir, ou abre sem I/O? | **abre sem I/O proprio; so a porta de data** `[AUTOR]` |
| A7 | Passo [7]: NQ le `DataContabil` de tabela, nunca calcula. BKS tem data de referencia equivalente, ou sessao sem data? | **`ReferenceDate?` via porta `IBksReferenceDateProvider`** `[AUTOR]` |
| A8 | Campos que o BKS precisa e o NQ nao tem — `TenantId`? `ProductCode`? `Environment`? | **`TenantId` e `Environment` nas options; sem `ProductCode`** `[AUTOR]` |

#### B — TXC (Transaction Context)

Referencia NQ: record imutavel, 21 campos, atravessa o pipeline e vai para a `spt`.
`OperatorId`, `InstitutionId`, `Agency`, `PostCode`, `AuthorizerInstitution`, `AuthorizerAgency`,
`AuthorizerPostCode`, `Channel`, `SourceSystem`, `AccountingDate`, `PreviousDate`,
`TransactionCode`, `IdempotencyKey`, `TimestampUtc`, `CorrelationId`, `TraceId`, `SpanId`,
`Nsu`, `NsuGrupo`, `SupervisorId`, `Terminal`.

| # | Pergunta | Resposta |
|---|---|---|
| B1 | O bloco `Agency`/`PostCode`/`AuthorizerInstitution`/`AuthorizerAgency`/`AuthorizerPostCode` e hierarquia de agencia bancaria (5 campos). Sai inteiro, ou vira generico (`OriginUnit` + `AuthorizerUnit`)? | **sai inteiro; quem tiver hierarquia poe no `@pPayload`** `[AUTOR]` |
| B2 | `Nsu` / `NsuGrupo` — numeracao sequencial gerada dentro da procedure no NQ. BKS tem sequencial proprio? Quem gera: motor ou banco? | **NSU fica, gerado por `spxLogTransaction`; `NsuGrupo` sai** `[AUTOR]` |
| B3 | `AccountingDate` / `PreviousDate` — traz o par, so um, ou nenhum? | **nenhum; `TimestampUtc` + `ReferenceDate?`** `[AUTOR]` |
| B4 | Rastreio (`CorrelationId`, `TraceId`, `SpanId`, `TimestampUtc`) — traz inteiro? | **traz inteiro** `[AUTOR]` |

#### C — Modelos e dados

Referencia NQ: fala com banco **so por stored procedure**. Contrato `spt` de 19 parametros fixos,
`spxInicio` como passo [00] obrigatorio, erro como JSON em `@pMsgErro`, faixas 50000-59999
infraestrutura e 60000-69999 negocio.

| # | Pergunta | Resposta |
|---|---|---|
| C1 | BKS e procedure-only tambem, ou permite SQL/Dapper direto no adapter? | **procedure-only, Dapper, sem EF** `[AUTOR]` |
| C2 | Se procedure-only: contrato de parametros fixos (numero e nomes proprios) ou contrato menor/aberto? | **14 entrada + payload + 3 saida, assinatura unica** `[AUTOR]` |
| C3 | Objetos de banco em ingles? No NQ ficam em portugues sem acento por ser schema legado; aqui o schema e novo. | **ingles; `spt`/`spx` sem underscore** `[AUTOR]` |
| C4 | "Modelos integrados aos dados" admite tres leituras: (a) modelo de dominio espelha o schema, sem camada de de-para; (b) o motor entrega modelos de dados prontos (Account, Ledger, Entry) alem do mecanismo; (c) outra. Qual? | **ausencia de camada de de-para; payload e contrato bilateral** `[AUTOR]` |
| C5 | Dominio puro (`System.*` apenas), com `Result<T>` e `Error` proprios do motor, como no NQ? | **sim; `BksResult<T>`, `BksError`, tres faixas de codigo** `[AUTOR]` |

#### D — Pipeline e portas

Referencia NQ: 5 etapas de ordem fixa — `[10]` Validation (opcional), `[20]` Idempotency
(obrigatoria), `[30]` AccountResolution (opcional), `[40]` Processing (obrigatoria),
`[50]` PostProcessing (opcional). Cada etapa so admite certas acoes.

| # | Pergunta | Resposta |
|---|---|---|
| D1 | Mesmas 5 etapas? `[30] AccountResolution` (titularidade de conta) e bancaria: sai, ou vira etapa generica de resolucao/enriquecimento? | **5 etapas; `AccountResolution` vira `PreProcessing`** `[AUTOR]` |
| D2 | `[20] Idempotency` obrigatoria tambem no BKS, ou opt-in? | **obrigatoria; guarda de replay antes do processamento** `[AUTOR]` |
| D3 | Acoes bitmask `Validate=1 · Execute=2 · Confirm=4 · Cancel=8 · Register=16`, com padrao Validar → try{Executar; Confirmar} catch{Cancelar}. Traz inteiro? | **cinco valores; combinacao com regra; sempre two-phase** `[AUTOR]` |
| D4 | Portas outbound: NQ tem `INqAccountRepository`, `INqIdempotencyStore`, `INqEventPublisher`. A de conta e bancaria. Quais portas o BKS expoe? | **`IBksProcedureExecutor`, `IBksReferenceDateProvider`, `IBksJournalReader` (interna)** `[AUTOR]` |

#### E — Identidade

| # | Pergunta | Resposta |
|---|---|---|
| E1 | Prefixo de tipo `Bks` (`BksResult<T>`, `IBksEngine`, `BksSession`) ou sem prefixo? | **prefixo `Bks` em todo tipo publico** `[AUTOR]` |
| E2 | Nome do assembly e do pacote — `BackSide.Motor`? `Bks.Engine.Sdk`? | **`Bks.Engine`, `Bks.Engine.SqlServer`, `Bks.Engine.PostgreSql`** `[AUTOR]` |
| E3 | Hierarquia de fontes proposta no `LEIA-ME.md` — confirma? | **confirmada; ADR contrariado e atualizado, nao ignorado** `[AUTOR]` |

### Separacao herdada do levantamento

`[PESQUISA]` O levantamento do `nq-sdk` separou o que e mecanismo generico do que e dominio
bancario Banpara. Serve de filtro para as respostas acima.

**Mecanismo generico, candidato natural a vir para o BKS:**

- abertura de sessao fail-fast, escopo por transacao, sem cache de conexao
- pipeline de N etapas com ordem fixa, obrigatoriedade e acao restrita por etapa
- TXC como parameter object imutavel, mais um envelope mutavel que a aplicacao herda
- Result Pattern sem excecao de negocio vazando
- idempotencia orquestrada pelo motor, com replay espelhando a resposta original
- observabilidade automatica por `ActivitySource`, span por etapa, sem a aplicacao montar `Activity`
- separacao Domain puro / Ports (o que oferece e o que precisa) / Infrastructure
- padrao de executor Validar → Executar/Confirmar no mesmo `try` → Cancelar idempotente no `catch`

**Especifico do dominio Banpara, nao generalizavel:**

- substituicao da `SPA2.dll` (VB6) por Strangler Fig, canal a canal
- contrato de 19 parametros da `spt`, `spxInicio` como passo [00], procedures `spx*` nomeadas
- tabelas do QuanticCore: `Transacao`, `CanalAtendimento`, `ControleContabil`, `NsuControle`,
  `Idempotencia`, `ControleIdempotencia`, `LogTransacao`, `Lancamento*`, `Conta`
- campos `Agency`, `PostCode`, `AccountingDate`, `ContaCriptId`, `NsuGrupo`
- faixas de codigo de erro 50000-59999 e 60000-69999, JSON `{tipoErro, codErro, msgErro, origemErro}`
- dependencia do `nq-sec-sdk` como cofre de credencial
