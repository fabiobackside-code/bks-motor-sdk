# Coleção de erros e classificação em dois eixos

Assunto: trazer do SPA2 a coleção de erros e a classificação em dois eixos, sem trazer a mecânica de
`RAISERROR` que era do VB6. Define onde o acúmulo acontece — aplicação, não `spt`.

Origem: `docs/input/research/SPA2.md`, §`spaErro` / `spaErros`.

## 1. O que o SPA2 fazia [PESQUISA]

A classe `spaErros` era uma coleção global. Em vez de devolver um erro, o SPA acumulava vários e o
cliente decidia o que fazer com cada um.

Métodos: `Add()`, `Clear()`, `ManipuladorGenerico()`, `ErrosParaString()` / `StringParaErros()` — os
dois últimos para trafegar a coleção entre processos.

Cada erro carregava **dois eixos ortogonais**:

| `Erro_Tipo_Externo` — visão do cliente | `Erro_Tipo_Interno` — diagnóstico técnico |
|---|---|
| `0 OK` · `1 Negocio` · `2 Interno` · `3 BancoDados` · `4 Comunicacao` | `0 Err_OK` · `1 Err_SQLServer` · `2 Err_SQLTrans` · `3 Err_SQLNegocio` · `4 Err_Comunicacao` · `5 Err_Spa` · `6 Err_Geral` |

O transporte era `RETURN 0` em sucesso e `RETURN 1` em erro, com `RAISERROR(...,11,1) WITH SETERROR`
na procedure — verificado em `spa_lancccor.sql:214`. A severidade 11 fazia o RDO levantar exceção, o
VB6 caía no `On Error`, e lá se testava a coleção.

Detalhe importante do próprio SPA2 (linha 260): **erro de negócio nunca propagava como exceção VB** —
era capturado em `spaErros`. O `RAISERROR` era transporte de infraestrutura, não o caminho de
negócio.

## 2. O que vem, o que não vem [AUTOR]

| Do SPA2 | Decisão | Motivo |
|---|---|---|
| coleção em vez de erro único | **vem** | um erro único obriga a escolher qual reportar quando há vários; o cliente perde o resto |
| dois eixos de classificação | **vem** | é a distinção entre o que se expõe e o que só vai para tracing, no tipo e não em convenção |
| `RAISERROR` + `RETURN 1` caindo no `catch` | **não vem** | mecânica de VB6. `RAISERROR` severidade 11 vira `SqlException` no ADO.NET — converteria em exceção justamente o erro que o Result Pattern existe para não converter. Contradiz `ARQUITETURA.md:453` |

O `RETURN 0`/`1` existia porque o VB6 não tinha como devolver estrutura. Nós temos o envelope JSON, e
ele já carrega `success` — o código de retorno seria redundante.

## 3. Onde o acúmulo acontece [AUTOR]

**A `spt` não acumula. Reporta no primeiro erro e sai.**

O acúmulo é para a **camada de aplicação**, no caso em que um erro gera outro, que gera outro — a
cadeia de falhas que só existe onde há orquestração. Dentro da procedure não há esse encadeamento: o
primeiro erro dispara `ROLLBACK` e encerra, e seguir acumulando depois do rollback não produziria
informação útil.

Consequência prática, e é boa: **o envelope de saída não muda.** Continua `"error": { ... }`
singular, como já está em `ARQUITETURA.md` §Envelope de saída. Não é preciso `spx` auxiliar para
acumular erro em tabela temporária, nem migrar o formato do envelope.

O que muda é só do lado C#: `BksResult<T>` passa a comportar mais de um erro, porque quem produz
mais de um é o pipeline, não o banco.

## 4. Forma proposta [INFERIDO]

```csharp
public sealed record BksError(
    BksErrorType   Type,        // eixo externo — o que o cliente vê
    BksErrorOrigin Origin,      // eixo interno — diagnóstico
    int            Code,
    string         Message,
    string         Source,
    bool           IsExposable);

public enum BksErrorType   { Contract, Infrastructure, Business }
public enum BksErrorOrigin { Engine, SqlRuntime, SqlTransaction, SqlBusiness, Network }
```

`BksResult<T>` ganha `IReadOnlyList<BksError> Errors`. `Error` sobrevive como o primeiro da lista,
para quem só quer um.

`BksErrorType` já existe e é o eixo externo do SPA2 achatado em três valores. `BksErrorOrigin` é o
eixo interno, que hoje não existe.

> [!uncertain] `[INFERIDO]` — `IsExposable` é a regra "decide quais expõe e quais só registra em
> tracing" virando contrato em vez de convenção. A alternativa é o cliente inferir de
> `Type == Business`. Prefiro o campo explícito: há erro de infraestrutura que se expõe ("serviço
> indisponível, tente de novo") e erro de negócio que não se expõe, porque a mensagem vazaria estado
> interno. Falta a confirmação do autor.

> [!uncertain] `[EM ABERTO]` — se a `spt` reporta um erro só, ela precisa preencher `Origin` e
> `IsExposable` no envelope, ou o motor deriva os dois da faixa do `Code`? Derivar é mais simples e
> não muda o contrato da procedure; deixar a `spt` declarar dá controle a quem escreveu a regra.

## 5. Fluxo de acionamento — tudo no cliente [AUTOR]

Registrado aqui porque é o que dá sentido à coleção: quem encadeia é quem acumula.

O motor é **biblioteca de transacionamento**. Ele dá autonomia ao consumidor e estabelece um padrão
de estruturação através dos steps — não orquestra a cadeia de actions.

```
cliente (API ou serviço)
  |-- Validate      -> motor -> spt traz dados; a aplicação aplica a regra
  |-- Execute       -> motor -> BksResult
  |     sucesso -> o cliente aciona Confirm
  |     erro    -> o cliente cai no catch e aciona Cancel
```

Confirma o que já está em `ARQUITETURA.md` §Quem compensa ("a compensação é decisão da aplicação, no
`catch` dela") e em D3 (`Validate` → `try { Execute; Confirm } catch { Cancel }`).

**Inconsistência a corrigir:** `ARQUITETURA.md:637` descreve `[40] Processing` como "chama a `spt`
com `Execute` **e** `Confirm`" — o que sugere o motor encadeando as duas dentro da etapa. Se o
encadeamento é do cliente, `[40]` chama **uma action por vez**. A mesma leitura chegou ao
`PRD` e à `FEAT`, que descrevem `[40]` do mesmo jeito.

## 6. Decisão fechada nesta rodada — `Register` implícito [AUTOR]

**Opção 1 confirmada** (ver `REGISTRO-IMPLICITO-NA-ACTION.md` §1).

`Register` sai da API pública. O `[Flags] enum` fica `Validate=1`, `Execute=2`, `Confirm=4`,
`Cancel=8`. O motor liga o bit `16` ao montar `@pAction`. O template de `spt` não muda — segue
testando `@pAction & @cRegister`, e o bit chega ligado.

Ajustes que a decisão obriga:

- R13 perde a metade que recusa transicionadora sem `Register`; sobrevive a que recusa duas
  transicionadoras juntas
- a frase do `CONTEXT.md` sobre `Validate` "herdar o `Register`" perde objeto e precisa ser
  reescrita: `Validate` sozinho não registra; `Validate | Execute` registra porque `Execute` registra

## Impacto

| Artefato | O que muda |
|---|---|
| `docs/canonical/CONTEXT.md` | §Actions (`Register` fora do enum público, frase do `Validate`); `BksError` com dois eixos; `[40]` chamando uma action por vez |
| `docs/canonical/PRD-bks-motor-sdk.md` | R12, R13; requisito novo para `BksErrorOrigin` e `IsExposable`; descrição de `[40]` |
| `decisions/ADR-003.md` | ADR nova que o supersede na composição de action |
| `specs/features/FEAT-transacao-execute.md` | tabela de `BksAction`, regra 7, diagrama, critérios com `Execute \| Register`, tipo `BksError` |
| envelope de saída da `spt` | **não muda** — segue `error` singular |

---

## Estado em 2026-09-10 — as três questões fechadas [AUTOR]

As três perguntas abertas em 2026-09-09 (§4 e `PAPEL-DA-SPT-E-ERROS.md` §3) foram decididas. As
seções 4 e 5 acima ficam como registro do caminho; **o que vale é esta seção**.

### 7. O motor não classifica o negócio de quem o usa [AUTOR]

Princípio que resolve as três de uma vez:

> O motor não tem como prever como o negócio quer reportar seus erros. Ele apenas **orienta** e
> **trata o que lhe cabe no próprio funcionamento**.

Consequências diretas:

- **Quem decide se um erro é de negócio ou de infraestrutura é o cliente do motor**, porque a regra
  está na aplicação. O motor classifica só o que ele mesmo produz.
- **Quem o motor chama tem autonomia de report.** A `spt` classifica; o motor **aceita e repassa,
  sem questionar**. Fica registrado que a origem foi o banco e a `spt` — e essa origem já é
  informação de diagnóstico por si.
- **A política de exposição é do cliente, inteira.**

Exemplo do autor, que mostra a fronteira: um dado consultado **de uma transação de negócio** que não
existe é erro de negócio; um **dado auxiliar** consultado sem o qual a transação não pode seguir é
erro de infraestrutura, tratado e registrado. Quem faz essa distinção é a aplicação, não o motor.

### 8. Exceção sem envelope é sempre infraestrutura [AUTOR]

**Fecha a terceira questão.** Qualquer erro que dispare por mau funcionamento — ainda que tratado —
é de infraestrutura: falha de conexão por credencial errada, timeout, servidor TCP que derruba o
cliente. Todos infra.

O motor **nunca infere negócio de uma exceção**. Erro de negócio só existe quando veio declarado —
pela `spt`, no envelope, ou pela aplicação, nos steps.

Caso especial que continua valendo: **timeout no `Execute` não chama `Cancel` às cegas.** Não se
sabe se commitou. O destino já existe no material — `Executing` acima do `ExecutionTimeout` vira
`ExecutionUnknown`, e daí só sai por `RecoverAsync` sob decisão explícita do consumidor. Cancelar o
que talvez não tenha executado é pior do que assumir o estado desconhecido.

### 9. `IsExposable` sai do tipo [AUTOR]

**Fecha a primeira questão, por remoção.** O motor não precisa definir o que deve ser exposto — a
política é de total liberdade do cliente.

`BksError` fica com quatro campos mais a origem:

```csharp
public sealed record BksError(
    BksErrorType   Type,      // eixo externo — natureza do erro
    BksErrorOrigin Origin,    // eixo interno — de onde veio
    int            Code,
    string         Message,
    string         Source);

public enum BksErrorType   { Contract, Infrastructure, Business }
public enum BksErrorOrigin { Engine, SqlRuntime, SqlTransaction, SqlBusiness, Network }
```

`BksResult<T>` ganha `IReadOnlyList<BksError> Errors`; `Error` sobrevive como o primeiro da lista.

Isso **revoga** a proposta de §4 acima, que sugeria o campo explícito.

### 10. Quem preenche `Origin` — e a classificação não é reescrita [AUTOR]

**Fecha a segunda questão.** `Origin` é do **motor**, e é o registro de por onde o erro entrou:
`SqlBusiness` quando a `spt` declarou negócio, `SqlRuntime` quando o driver estourou, `Engine`
quando o próprio motor recusou.

O que muda em relação ao que a nota dizia antes: **a classificação da `spt` não é reescrita pelo
motor.** `PAPEL-DA-SPT-E-ERROS.md` §3 afirma "se o `type` vier incoerente com o `code`, a faixa
numérica é a fonte confiável". **Isso deixa de valer.** O `type` declarado pela `spt` manda; a faixa
numérica é convenção de organização, não árbitro.

O motivo é o mesmo princípio de §7: quem implementa a `spt` pode precisar manter uma regra ali, e
deve poder reportá-la como negócio sem o motor discordar.

Consequência: a faixa `60000` **não** fica restrita a "invariante que exige lock". Ela é a faixa de
negócio da `spt`, e o que se escreve nela é escolha de quem implementa. Continua verdade que erro de
negócio vindo do banco tende a ser raro, porque a regra roda em C# antes — mas isso é observação,
não restrição de contrato.

### 11. O par técnico + reportável no que é do motor [AUTOR]

Para o que **o motor produz**, ele mapeia o retorno da `spt` ao padrão dele. Erro de sistema entra na
coleção de dois jeitos ao mesmo tempo:

1. o **erro técnico**, com mensagem, origem e código reais
2. um **erro de negócio padrão reportável** — "Transação não concluída"

Assim o cliente informa o erro de negócio ao usuário e grava o técnico na auditoria interna dele,
sabendo o que gerou o quê.

**A mensagem padrão é do motor, fixa, sobrescrevível por configuração** — `BksEngineOptions` permite
trocar texto e código.

Note que isto **não contradiz** §7: o motor não está classificando negócio alheio. Ele está dizendo
"a transação não concluiu", que é fato do funcionamento dele.

### 12. Modo de erro configurável na injeção [AUTOR]

O motor sempre devolve sucesso ou erro; o cliente consulta a coleção. Como a coleção é apresentada é
config de injeção, com **dois modos**:

| Modo | O que devolve |
|---|---|
| **neutro** — *default* | a coleção crua: todos os erros com mensagem, origem e tipo. O tratamento e o reporte ficam a cargo do cliente |
| **HTTP** | a coleção montada com status: `400` para negócio, `500` para interno de sistema, com os dados de cada erro |

Precedente: no SPA2 a execução retornava `0` sucesso e `1` erro, e cabia ao cliente consultar a
coleção. A mecânica é a mesma; o transporte é o envelope, não o `RETURN`.

> [!uncertain] `[INFERIDO]` — o Core não pode referenciar ASP.NET (`ARQUITETURA.md` §Domínio puro:
> `System.*` apenas). O modo HTTP precisa viver em pacote separado, ou expressar-se como um `int`
> sem tipo do ASP.NET. Preciso da escolha do autor sobre a forma.

## Impacto adicional desta rodada

| Artefato | O que muda |
|---|---|
| `PAPEL-DA-SPT-E-ERROS.md` §3 | "a faixa numérica é a fonte confiável" deixa de valer; e a faixa `Business` não fica restrita a invariante sob lock |
| `ARQUITETURA.md`, `CONTEXT.md` | `BksError` ganha `Origin`; nada de `IsExposable` |
| `docs/canonical/PRD-bks-motor-sdk.md` | requisitos novos: exceção sem envelope é `Infrastructure`; par técnico + reportável; modo de erro configurável |
| `BksEngineOptions` | dois campos novos: modo de erro e mensagem/código padrão de falha |

---

## Estado em 2026-09-10 (segunda rodada) — §12 revogado [AUTOR]

**Não há modo de erro configurável. O motor devolve sempre a coleção neutra.**

Componente não faz HTTP. A pergunta de §12 sobre onde o mapeamento `400`/`500` moraria sem sujar o
Core cai por não haver mapeamento nenhum a acomodar: o motor entrega `IReadOnlyList<BksError>` com
`Type`, `Origin`, `Code`, `Message` e `Source`, e quem expõe por HTTP decide o status a partir do
`Type`, no lado dele.

O que isso elimina:

- os dois modos e a config que os escolhia
- o campo de modo de erro em `BksEngineOptions`
- a necessidade de pacote separado para o mapeamento HTTP
- o `[INFERIDO]` que ficou pendente em §12

O que **sobrevive** de §11: o par técnico + reportável e a mensagem padrão configurável. Ela não é
mapeamento de transporte — é texto do próprio motor sobre o funcionamento dele, e continua
sobrescrevível por `BksEngineOptions`.

`BksEngineOptions` ganha, portanto, **um** campo novo e não dois: a mensagem/código padrão de falha.
