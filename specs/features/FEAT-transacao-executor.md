---
relacionada: [ADR-054, ADR-053, ADR-039, ADR-002, ADR-003, ADR-005, ADR-006, ADR-007, ADR-014, ADR-015, ADR-017, ADR-019, ADR-023, ADR-033, ADR-035, ADR-038, ADR-040, ADR-041, ADR-042, ADR-043, ADR-044, ADR-046, ADR-047, ADR-048, ADR-049, ADR-052, ADR-055, ADR-056, ADR-057, ADR-058, ADR-059, ADR-060]
---
# FEAT-transacao-executor

- **Bounded Context:** Execução de transação — do código registrado até a `spt` confirmada, ou
  compensada quando algo falha depois do `Execute`
- **Status:** Concluída em 2026-12-02, com a emenda: regras 85 a 120 e `CA-83` a `CA-118`, aprovadas em
  2026-12-01 e implementadas nas TASKs 088 a 105; `0 Aviso(s) · 0 Erro(s)`,
  `total: 644 · falhou: 0 · ignorados: 0`. A parte original foi concluída em 2026-11-24 (TASKs 059 a 087); `0 Aviso(s)`, `total: 458 · falhou: 0 · ignorados: 0`. Reaprovada em 2026-11-22, com o executor único (ADR-054). Aprovada antes em 2026-11-17, com
  as decisões do autor do mesmo dia, ajustada no mesmo dia pelo TEST (especificação de teste) e revista
  em 2026-11-21
- **Projeto:** bks-motor-sdk
- **Marco do PRD (documento de requisitos do produto):** `F1`, com a compensação do `F3`. É a parte 4a
  da quarta FEAT (especificação de feature) do recorte. O autor partiu essa FEAT em quatro: 4a,
  executor, caminho feliz e compensação; 4b, idempotência, replay e cache. Seguem 4c, recuperação,
  pendente, decisão e estorno; e 4d, etapas opcionais e avaliação.
- **Baseado em:** `docs/canonical/PRD-bks-motor-sdk.md` (v11), `docs/canonical/CONTEXT.md` (v18) e as
  decisões do autor de 2026-11-17 e de 2026-11-21. A emenda de 2026-12-01 se baseia no PRD v14, no CONTEXT v22 e no backlog
  aprovado `outputs/maintainability/backlog-1.0.0.md`.
- **Padrão de implementação:** `[TXC]` no pipeline de `ExecuteAsync`: o contexto da transação (TXC)
  cruza catálogo, contrato, `[20]`, executor e runner, em fases distintas. `[ALT-4]` UtilityScript em
  `AddBksTransaction`, que só registra serviços
- **Depende de:** a FEAT de composição e sessão e a FEAT de esquema SQL, concluídas
- **Criado:** 2026-11-17

---

## Objetivo

O consumidor registra um tipo de transação por código e o executa com uma chamada só. O motor autoriza,
lê o catálogo, confere o contrato, registra a chave quando o catálogo pede idempotência e entrega ao
executor, que chama a `spt` em cada ação. A transação que grava sai confirmada, com o log e a chave
concluídos. Se algo falha depois do `Execute`, a base compensa pelo `Cancel`, e a chave guarda o erro. A
consulta percorre o mesmo fluxo e sai com o dado; sem log no catálogo, não grava nada.

Quem usa é o time que escreve a API ou o Worker sobre o motor. Hoje a sessão abre e não executa nada; ao
fim desta FEAT, executa e compensa. Os critérios de aceite são provados, quase todos, contra o esquema
real num PostgreSQL em contêiner.

Ficam para as partes seguintes o replay e o cache, na 4b; a recuperação, o pendente, a decisão e o
estorno, na 4c; as etapas opcionais e a avaliação, na 4d. Esta FEAT entrega os membros públicos que o
próprio fluxo usa. Nada é publicado antes do 1.0.0, então a superfície crescer entre as partes não sobe
a major.

> *Decisão: a FEAT de transação parte-se em 4a, 4b, 4c e 4d, e a compensação entra na 4a (ADR-053).*

> *Decisão: uma base de executor só, e a linha do catálogo decide log, idempotência e onde mora a regra (ADR-054).*

Cobre do PRD:

- comportamento: `R7`, `R9`, `R10` na parte da autorização, `R17`, `R18` a `R21`, `R24` a `R28`,
  `R36`, `R38`, `R39`, `R41`, `R45`, `R65`, `R69` a `R73`, `R75` a `R79`, `R85`, `R101`, `R103`,
  `R107` a `R110`;
- em parte: `R6` (sem fallback), `R30` e `R32` (só `[20]` e `[40]`), `R40` (só o modo completo),
  `R62`, `R95`, `R104`, `R111` (sem `rehydrate`), `R114` (só o modo completo) e `R116`;
- forma .NET: `RN7` (só `ExecuteAsync`), `RN8`, `RN10`, `RN14`, `RN16`, `RN17` (autorização), `RN18` a
  `RN20`, `RN36`, `RN43`;
- critérios de construção: `NF26` a `NF33`;
- cenários: 1 sem as etapas opcionais, 2, 15, 19, 20 e 21.

## Regras de negócio

O motor não tem regra de negócio própria. As regras abaixo são do contrato da execução.

As regras 79 a 84 entraram na revisão de 2026-11-21 e ficam na seção do assunto. As demais mantêm o
número que tinham.

### Composição da transação

1. **O registro é por código**, encadeado em `AddBksEngine`:

   ```csharp
   builder.Services
       .AddBksEngine(builder.Configuration.GetSection("Bks").Get<BksEngineOptions>()!)
       .AddBksTransaction<CreateStudentInput, CreateStudentEnvelope, CreateStudentOutput>(
           "GYM.STUDENT.CREATE", student => student
               .Envelope((seed, input) => new CreateStudentEnvelope(seed, input))
               .Executor<CreateStudentExecutor>());
   ```

   `AddBksTransaction` é membro de `BksEngineServiceCollectionExtensions` e devolve o
   `IServiceCollection`. O builder é `BksTransactionBuilder<TIn, TEnvelope, TOut>`, em
   `Bks.Engine.Hosting`.
2. **A fábrica do envelope é obrigatória e pura**: `(seed, input) => envelope`, com `BksEnvelopeSeed`
   como semente. Não há mapeador. A segunda forma, `.Envelope(create, rehydrate)`, entra na 4c.
3. **O executor é registrado por tipo, com tempo de vida `Scoped`**: uma instância por sessão,
   resolvida do escopo dela. As portas da aplicação entram pelo construtor, com o tempo de vida que o
   host registrou. O consumidor não escreve fábrica de dependência.
4. **Composição errada lança `BksCompositionException` na subida**, com o código na mensagem: falta
   envelope, falta executor ou código repetido. É erro de programação e nunca vira resultado. A
   composição não faz I/O.
5. **A linha do catálogo decide três coisas por código, não o tipo do executor**: se o bit `Register`
   vai na chamada, se há `[20]` e se o motor chama o `ApplyRuleAsync`. São as colunas `writes_log`,
   `uses_idempotency` e `rule_in_spt`, da regra 79. Há uma base de executor só, para gravação e para
   consulta. Não há opção na composição que mude as três.
6. **A chave `Database` escolhe as implementações internas.** Com `PostgreSql`, `AddBksEngine` registra
   o runner da `spt`, a leitura do catálogo e o armazenamento da chave. Ficam em
   `Internal/Database/PostgreSql/`, atrás de portas internas em `Internal/Ports/`.

> *Decisão: o executor conduz a cadeia, e o registro é tipado, com fábrica de envelope e sem mapeador (ADR-039).*

> *Decisão: o catálogo decide o bit `Register`, a `[20]` e onde mora a regra, e o executor direto sai (ADR-054).*

> *Decisão: o executor é registrado como `Scoped` (ADR-053).*

### Autorização

7. **Antes de ler o catálogo, o motor chama `IBksAuthorizer.AuthorizeAsync(identity, transactionCode,
   action, ct)`**, que devolve `BksResult<bool>`. A `action` é a máscara pedida pela rota: no modo
   completo, `Validate | Execute | Confirm`, a máscara `7`. A recusa encerra antes de ler o catálogo:
   nada é lido nem gravado.
8. **O padrão é o host confiável, que autoriza tudo.** O consumidor troca a porta encadeando
   `AddBksAuthorizer<T>()` em `AddBksEngine`, com o tempo de vida que declarar.
9. **Um código por capacidade.** Qualquer recusa da porta vira `Security` `70002`. O motivo que a porta
   deu vai só ao span, sem valor sensível.

> *Decisão: a autorização é pré-condição fixa, antes do `[10]` e do catálogo, sem tocar no banco (ADR-017, ADR-053).*

> *Decisão: a porta recebe a identidade, o código e a máscara, não o contexto da transação (ADR-053).*

### Contexto da transação

10. **O TXC é `BksTransactionContext`, um `record` imutável**, montado pelo motor depois da leitura do
    catálogo e antes da fábrica do envelope, e passado por parâmetro, sem `AsyncLocal`. Os campos e a
    origem de cada um:

    | Campo | Origem |
    |---|---|
    | `TenantId` | options |
    | `UserId`, `Channel`, `ApproverId` | a identidade da sessão |
    | `DeviceId` | o cabeçalho da sessão, que a sessão passa a guardar |
    | `TransactionCode` | o código pedido |
    | `IdempotencyKey` | o parâmetro de `ExecuteAsync` no código com `uses_idempotency`; nulo no código sem |
    | `ReferenceDate` | a data da sessão |
    | `CorrelationId` | a sessão |
    | `TraceId`, `SpanId` | o span corrente; nulos sem ouvinte |
    | `Mode` | `BksExecutionMode.Complete`, único valor desta FEAT |
11. **O TXC é somente leitura e não carrega retorno da `spt`.** Nenhuma propriedade recebe valor depois
    da construção. O estado de cada action volta no resultado do runner. É a lição `G11` do parecer
    NQuantic de 08/11.
12. **O `TransactionId` volta no resultado**: `BksResult<T>` ganha o membro `TransactionId`, `long?`. É
    preenchido quando o `Execute` do código com `writes_log` gerou o id, inclusive na falha compensada.
    Fica nulo no código sem log e na falha antes do `Execute`.
13. **A chave de idempotência é parâmetro opcional de `ExecuteAsync`, sem fallback gerado.** No código
    com `uses_idempotency` ela é obrigatória: nula ou vazia recusa com `Contract` `40007`, depois da
    leitura do catálogo e antes de qualquer `spt`. No código sem idempotência, a chave informada não é
    lida: o TXC a leva nula, e a `spt` recebe `p_idempotency_key` nulo.

> *Decisão: o `TransactionId` volta no resultado, e a chave vem do chamador, sem geração pelo motor (ADR-053).*

> *Decisão: a chave é opcional e só é conferida no código com idempotência, depois do catálogo (ADR-054).*

> *Decisão: o TXC é somente leitura e o runner devolve o estado da `spt` com o resultado (ADR-041).*

### Catálogo e contrato

14. **O catálogo é lido por transação, sem cache**, por `SELECT` inline no adaptador: a linha ativa do
    código em `bks.transaction_catalog`, com `writes_log`, `uses_idempotency` e `rule_in_spt` na mesma
    consulta. Sem linha ativa, recusa com `Infrastructure` `50101`, antes de chamar qualquer `spt`. É
    dado auxiliar sem o qual a transação não segue.
15. **`spt_name` é validado antes do `CALL`**: só a forma `schema.nome`, os dois em `snake_case`. Fora
    dela, recusa com `Infrastructure` `50102`.
16. **O `input_schema` confere o payload que vai à `spt`**, a mensagem de `ToInputMessage`. O
    `output_schema` confere o `p_payload_out` que a `spt` devolve no `Execute` e no `Confirm`. As
    mensagens de `Confirm` e `Cancel` são montadas pelo motor e não passam pelo `input_schema`.
17. **O batimento confere o tipo do corpo da mensagem contra o `input_schema`**: cada propriedade do
    schema existe no tipo, com tipo compatível, e o tipo não tem propriedade a mais. O nome comparado é o
    que o serializador do motor escreve, por comparação ordinal. Divergência recusa com `Contract`
    `40004`.
18. **O batimento roda uma vez por (código, versão, tipo)** e fica memoizado no processo. A versão só
    memoiza; não decide nada.
19. **A instância do payload é validada contra o `input_schema` a cada execução**, com `NJsonSchema`, no
    draft-07. Cada violação vira um erro `Contract` `40005`. A recusa vem antes de qualquer `spt`.
20. **A saída da `spt` que viola o `output_schema` vira `Infrastructure` `50107`.** No `Execute`, a
    violação chega depois do commit e leva à compensação da regra 37. No `Confirm` não há o que desfazer:
    a resposta é `50107`, com o `TransactionId` quando houver.
21. **Schema que não se lê** recusa com `Infrastructure` `50102`.
22. **`NJsonSchema` fica confinado a `Internal/Contract/`.** O `Newtonsoft.Json`, que ele traz, não é
    referenciado pelo código do motor.
79. **A linha do catálogo declara três colunas `boolean NOT NULL`, sem valor padrão**, lidas na mesma
    consulta da regra 14:

    | Coluna | `true` | `false` |
    |---|---|---|
    | `writes_log` | o bit `16` vai no `Execute`, no `Confirm` e no `Cancel`; o `TransactionId` volta no resultado | a `spt` recebe só a ação; o `TransactionId` sai nulo |
    | `uses_idempotency` | a chave é obrigatória e passa pela `[20]` | sem `[20]`; a chave não é lida nem gravada |
    | `rule_in_spt` | o motor não chama o `ApplyRuleAsync` e avisa a `spt` pelo `p_context`; a `spt` aplica a regra | a regra é do `ApplyRuleAsync` |

    O `Validate` nunca leva o bit. A restrição de tabela `ck_transaction_catalog_idempotency_requires_log`
    exige `writes_log` ou `NOT uses_idempotency`: sem log não há idempotência. A linha sem uma das três é
    recusada pelo banco na carga do catálogo e não vira comportamento silencioso. A guarda `c_persists`
    da `spt` segue: a `spt` que grava recusa a chamada sem o bit.

> *Decisão: o contrato é conferido com `NJsonSchema`, no draft-07, e o `input_schema` descreve o payload da `spt` (ADR-053).*

> *Decisão: as três colunas não têm valor padrão, e a restrição impede idempotência sem log (ADR-054).*

### O pipeline do modo completo

23. **A ordem é fixa:** registro do código → uso concorrente → autorização → catálogo → chave →
    contexto → fábrica do envelope → contrato do payload → `[20]` → `[40]`. A chave só é conferida, e a
    `[20]` só existe, no código com `uses_idempotency`. `[10]` e `[50]` são da 4d.
24. **A sessão recusa o uso concorrente.** Uma chamada a `ExecuteAsync` enquanto outra corre na mesma
    sessão devolve `Contract` `40009`, sem tocar no banco. A sessão tem uma conexão só.
25. **A `[20]` consulta a chave e a registra.** A consulta é por `bks.fcn_idempotency`. Com o desfecho
    `0`, chave ausente, o motor pede o estado 1 por `bks.spx_idempotency`. Qualquer outro desfecho
    recusa com `Contract` `40008`, antes do `Validate`. A 4b troca essa recusa pelo replay.
26. **A corrida na mesma chave também recusa.** Duas sessões podem achar a chave ausente ao mesmo tempo.
    A que pedir o estado 1 depois recebe `p_rows = 0` da `spx`, que não muda a chave. A `[20]` traduz
    isso como `40008`, antes de chegar ao log.
27. **O modo é `Complete`.** `BksExecutionMode` nasce com esse valor, o zero. Os demais entram com as
    rotas deles.

> *Decisão: a `[20]` da 4a grava a chave em 1 antes do `Execute` e recusa a chave já usada até a 4b existir (ADR-053).*

> *Decisão: a `spx_idempotency` devolve `p_rows`, e a corrida na mesma chave vira `40008` (ADR-053).*

### O executor

28. **A base conduz** `ValidateAsync` → `ApplyRuleAsync` → `ExecuteAsync` → `ConfirmAsync`, e chama
    `CancelAsync` quando algo falha depois do `Execute`. No código com idempotência, a chave já está em 1
    quando a base começa. Ordem, `try` e compensação ficam privados na base. O consumidor deriva de
    `BksTransactionalExecutor<TEnvelope, TValidation, TOut>`, a única base derivável, para gravação e
    para consulta. `BksExecutor<TEnvelope, TOut>` segue como base comum, com construtor `private
    protected`: é a âncora da restrição de `.Executor<T>()`, e o consumidor nunca deriva dela.
29. **Cada ação recebe um `BksSptCall<T>` amarrado à action dela**, e o corpo padrão é chamá-lo.
    `BksSptCall<T>` é `delegate Task<BksResult<T>> BksSptCall<T>(CancellationToken ct)`. Só
    `ApplyRuleAsync` é `abstract`; as ações são `virtual`:

    | Ação | Assinatura |
    |---|---|
    | validar | `ValidateAsync(TEnvelope envelope, BksSptCall<TValidation> query, CancellationToken ct)` |
    | regra | `ApplyRuleAsync(TEnvelope envelope, TValidation validation, CancellationToken ct)` |
    | executar | `ExecuteAsync(TEnvelope envelope, BksSptCall<TOut> persist, CancellationToken ct)` |
    | confirmar | `ConfirmAsync(TEnvelope envelope, TOut output, BksSptCall<TOut> persist, CancellationToken ct)` |
    | cancelar | `CancelAsync(TEnvelope envelope, BksError cause, BksSptCall<TOut> persist, CancellationToken ct)` |

    Todas devolvem `Task<BksResult<…>>` do tipo da ação. A `cause` é o primeiro erro da falha que
    motivou a compensação. O dado externo que a `spt` precisa gravar entra pelo envelope.
30. **`ValidateAsync`** chama a `spt` com `Validate` sozinho, sem o bit `16`, em todo código, e devolve
    `TValidation` da `p_payload_out`. Não persiste.
31. **`ApplyRuleAsync`** decide sobre o que o `Validate` trouxe. A falha dela encerra a transação com a
    coleção que ela devolveu, e nada foi persistido no negócio. No código com `rule_in_spt`, a base não a
    chama, pela regra 46.
32. **No código com idempotência, falha antes do `Execute` commitar conclui a chave com erro.** Recusa do
    `Validate`, da regra ou da própria `spt` do `Execute` leva o motor a gravar a chave em 3, com o
    primeiro erro, por `bks.spx_idempotency`. Sem idempotência não há chave a concluir. Não há
    compensação: nada do negócio foi gravado.
33. **`ExecuteAsync`** chama a `spt` com `Execute`, mais o bit `Register` no código com `writes_log`:
    máscara `18` com log e `2` sem. `p_transaction_id` vai `0`. Com log, a `spt` devolve o
    `transaction_id` gerado pela `spx` de log; sem log, nenhum id é gerado. A mensagem é a de
    `ToInputMessage`.
34. **`ConfirmAsync`** chama a `spt` com `Confirm`, máscara `20` com log e `4` sem, o `transaction_id` do
    `Execute` e a mensagem de `ToConfirmMessage`. Com log e idempotência, a etapa 2 do log conclui a
    chave com 2, atômica com o negócio. Com log sem idempotência, conclui só o log, pela regra 83.
35. **A saída da transação é a do `Confirm`; vazia, herda a do `Execute`**, lida do resultado em memória,
    sem consultar a chave nem a trilha.
36. **A base guarda a chamada em tempo de execução, em toda transação:**
    - a segunda chamada ao `BksSptCall<T>` na mesma ação não chama a `spt` e devolve `Infrastructure`
      `50202`. A ação falha com esse erro, qualquer que seja o retorno dela;
    - ação transicionadora — `ExecuteAsync`, `ConfirmAsync` ou `CancelAsync` — que devolve sucesso sem
      chamar a `spt` vira `Infrastructure` `50201`;
    - `ValidateAsync` não é transicionadora: devolver sucesso sem chamar a `spt` é permitido.

> *Decisão: quem conclui a chave no `Confirm` e no `Cancel` é a `spx` de log (ADR-040, ADR-052).*

> *Decisão: a herança de dado do `Execute` entra nesta FEAT (ADR-006, ADR-053).*

> *Decisão: o bit `Register` segue o `writes_log` do catálogo, e a base é uma só (ADR-054).*

### A compensação

37. **A base chama `CancelAsync` quando algo falha depois do `Execute` bem-sucedido, em toda transação,
    consulta inclusive**: a ação `ExecuteAsync` depois da `spt`, a saída do `Execute` fora do
    `output_schema`, a recusa da `spt` do `Confirm` ou a ação `ConfirmAsync`. Falha da própria `spt` do
    `Execute` não compensa: o `ROLLBACK` dela já desfez tudo. Tempo esgotado também não compensa, regra 43.
38. **A base dispara; como compensar é livre**, no bloco `Cancel` da `spt` ou na ação `CancelAsync`,
    antes ou depois da chamada à `spt`.
39. **O `Cancel` vai com `Cancel`, máscara `24` com log e `8` sem**, o `transaction_id` do `Execute`,
    `Executed` como estado esperado e `Cancelled` como alvo. A mensagem é a de `ToCancelMessage(cause)`,
    cujo padrão leva a marca de compensação e o erro:
    `{ "compensation": true, "error": { "type", "code", "message", "source" } }`.
40. **Com log e idempotência, a etapa 2 do log conclui a chave com 3 e o erro da causa.** O bloco `Cancel`
    do template passa à etapa 2 o `p_payload->'error'`, quando presente. Sem ele, o erro gravado é o
    `Business` `60999`, "A transação não foi executada". O log fica `(P, marcado)`. Com log sem
    idempotência, só o log fica `(P, marcado)`. Sem log, agem só o bloco `Cancel` da `spt` e a ação
    `CancelAsync`.
41. **A resposta é a falha que motivou a compensação**, com o par reportável quando não traz `Business`.
    O resultado leva o `TransactionId` quando houver.
42. **O `Cancel` que falha** devolve a causa e um `Infrastructure` `50204`, "a compensação falhou". O log
    e a chave ficam como o banco os deixou. A apuração de `CompensationFailed` é da 4c.
43. **Tempo limite esgotado no `Execute` ou no `Confirm` não compensa.** O desfecho é desconhecido: o
    motor não sabe se a `spt` commitou. Só recusa com `50104`, com o `TransactionId` quando houver, e, no
    código com idempotência, a chave fica em 1. A 4c apura o desfecho pelo log.
44. **Cancelamento da chamada entre o `Execute` e o `Confirm` compensa antes de propagar.** A base chama
    `CancelAsync` com um token que não está cancelado e, depois, deixa a `OperationCanceledException`
    seguir. A causa é o `Infrastructure` `50203`, pela emenda, regra 86.

> *Decisão: a compensação pela base, com o erro da causa na chave, nasce com o executor (ADR-053).*

> *Decisão: a compensação vale em toda transação, consulta inclusive (ADR-054).*

> *Decisão: tempo esgotado no `Execute` ou no `Confirm` deixa o desfecho para a apuração da 4c (ADR-053).*

> *Decisão: a base dispara a compensação; como compensar é da `spt` e do executor (ADR-005, ADR-039).*

### A consulta e a regra na `spt`

45. **A consulta é uma transação completa, derivada da mesma base.** O `ApplyRuleAsync` dela pode só
    devolver o que o `Validate` trouxe. O motor chama `Validate`, `Execute` e `Confirm`, e `Cancel`
    quando algo falha depois do `Execute`, como em toda transação. Na `spt` de consulta, o `Confirm` e o
    `Cancel` não fazem nada além do que o log pedir. A linha da consulta no catálogo declara
    `writes_log` e `uses_idempotency` falsos: a `spt` recebe só a ação, e o motor não lê nem grava a
    chave. Uma `spt` que grava, ligada a um código sem `writes_log`, recusa com `Infrastructure` `50600`
    no `Execute`, antes de gravar.
46. **No código com `rule_in_spt`, a regra mora na `spt`.** O motor não chama o `ApplyRuleAsync` e avisa
    a `spt` pelo `p_context`, regra 50. A `spt` aplica a regra nos pontos de regra do `Validate` e do
    `Execute`, regra 82. A recusa no `Validate` encerra antes do `Execute`. A recusa no `Execute` é falha
    da própria `spt` do `Execute` e não compensa, regra 37. A assinatura do executor não muda: o
    consumidor ainda implementa o `ApplyRuleAsync`, que fica sem uso nesse código.
80. **A transação que existe nos dois modos tem teste de paridade.** São dois códigos sobre a mesma
    `spt`: um com `rule_in_spt`, outro sem, com a regra no `ApplyRuleAsync`. Os mesmos cenários rodam
    pelos dois códigos e chegam ao mesmo desfecho: o resultado, os códigos de erro, o log e a chave.

> *Decisão: a consulta deriva da base única e percorre o fluxo inteiro, com três idas ao banco (ADR-054).*

> *Decisão: a regra na `spt` é escolhida pelo catálogo e informada pelo `p_context`, e a transação nos dois modos tem teste de paridade (ADR-054).*

### A mensagem da action

47. **O envelope, `BksTransactionEnvelope<TOut>`, diz a mensagem de cada ação**: `ToInputMessage`,
    abstrato; `ToConfirmMessage(output)`, cujo padrão é a própria saída; e `ToCancelMessage(cause)`, cujo
    padrão é o da regra 39. Os três devolvem `BksActionMessage`, selado, criado por
    `BksActionMessage.From<T>(body)`, pela emenda, regra 89.
48. **`From` recusa `string` e o próprio envelope**, com `ArgumentException`. Dentro do pipeline, o
    motor a captura como falha inesperada, regra 65.
49. **O motor serializa a mensagem uma vez**, com `JsonSerializerDefaults.Web`, nomes em camelCase. O
    mesmo JSON vai à `spt` e ao log, e é o que o batimento da regra 17 compara.

### O runner e o banco

50. **O runner é interno e chama a `spt` por `CALL`, com os parâmetros ligados por nome:**

    | Parâmetro | Valor |
    |---|---|
    | `p_tenant_id`, `p_user_id`, `p_approver_id`, `p_channel`, `p_device_id` | do TXC |
    | `p_transaction_code`, `p_idempotency_key`, `p_reference_date` | do TXC; a chave nula no código sem idempotência |
    | `p_correlation_id`, `p_trace_id`, `p_span_id` | do TXC |
    | `p_action` | a máscara da ação, com o bit `16` pelo `writes_log` do catálogo |
    | `p_expected_status`, `p_target_status` | regra 51 |
    | `p_transaction_id` | `0` no `Execute`; no `Confirm` e no `Cancel`, o que o `Execute` devolveu, `0` no código sem log |
    | `p_context` | `{"bks": {"rule_in_spt": <valor da coluna>}}`, em toda chamada; nada mais nesta FEAT |
    | `p_payload` | o JSON da mensagem da ação |
    | `p_payload_out`, `p_error`, `p_status` | saída; nulos e `0` na entrada |

    A máscara, o bit e o `p_context` são montados num ponto só. Duas transicionadoras na mesma máscara
    recusam ali com `Contract` `40006`, sem chamar a `spt`. O objeto `bks` do `p_context` é reservado ao
    motor. A etapa 1 do log grava o `p_context` na coluna `context`, como já faz.
51. **Estado esperado e alvo, por ação:**

    | Ação | `p_expected_status` | `p_target_status` |
    |---|---|---|
    | `Validate` | nulo | nulo |
    | `Execute` | nulo | `Executed` |
    | `Confirm` | `Executed` | `Confirmed` |
    | `Cancel` | `Executed` | `Cancelled` |
52. **Uma conexão por sessão**, aberta na primeira chamada de `spt` e fechada no descarte, que a devolve
    ao pool. A `spt` roda fora de transação aberta, como o `CALL` com `COMMIT` exige.
53. **O tempo limite do catálogo vai ao comando** em toda chamada da transação. `0` é sem limite.
    Esgotado, a chamada recusa com `Infrastructure` `50104`, sem compensação, pela regra 43.
54. **O runner devolve o estado da `spt` com o resultado**: `p_status`, `p_payload_out`, `p_error` e
    `p_transaction_id`. O TXC sai da chamada como entrou.
55. **O retorno da `spt` vira resultado assim:**
    - `p_status` `0`: sucesso, com `p_payload_out` desserializado no tipo da ação;
    - `p_status` diferente de `0`: um `BksError` montado do `p_error`, com o `type` que a `spt` declarou.
      O motor não reescreve a classificação, mesmo com o código fora da faixa;
    - `p_error` ilegível, `type` desconhecido, ou `Execute` com `writes_log` sem `transaction_id`:
      `Infrastructure` `50106`.
56. **A origem do erro**, `BksErrorOrigin`:

    | Caso | Origem |
    |---|---|
    | `p_error` com `type` `Business` | `SqlBusiness` |
    | `p_error` com outro `type` | `SqlTransaction` |
    | exceção do driver com `SQLSTATE` | `SqlRuntime` |
    | conexão recusada, socket | `Network` |
    | o que o motor produz | `Engine` |
    | o que o código do consumidor produz, pela emenda, regra 87 | `Application` |
57. **Exceção do driver é sempre infraestrutura**, nunca negócio:
    - `SQLSTATE` `42883`, procedure inexistente: `50103`, com o nome da `spt` na mensagem;
    - tempo esgotado: `50104`;
    - o resto — conexão recusada, socket, outro `SQLSTATE`: `50105`, com o `SQLSTATE` e sem a mensagem
      do banco.
58. **Action sem bloco na `spt` é no-op**: o template devolve `p_status` `0`, e o motor segue.

> *Decisão: a `spt` é `PROCEDURE` chamada por `CALL` em conexão direta, com parâmetros ligados por nome (ADR-015).*

> *Decisão: `spt_name` é validado e uma conexão serve a sessão (ADR-053).*

> *Decisão: o `p_context` leva à `spt` só o modo da regra nesta FEAT (ADR-054).*

### As peças do esquema que mudam

59. **`bks.spx_log_transaction` passa a gravar no `raw_data` a saída do `Confirm` ou, vazia, a do
    `Execute`**: `coalesce(p_output, info_execute->'output')`. Sem isso, o replay da 4b não teria o que
    devolver quando o `Confirm` não traz saída.
60. **O bloco `Cancel` do template e o de `bks_sample.spt_sample_note`** passam a usar
    `p_payload->'error'` como `p_error` da etapa 2 do registro, quando presente.
61. **`bks.spx_idempotency` ganha `INOUT p_rows integer DEFAULT NULL`.** Pedir o estado 1 numa chave que
    já existe não muda nada, não grava trilha e devolve `p_rows = 0`. Nos demais caminhos, devolve 1.
62. **As mudanças desta seção, regras 59 a 61 e 81 a 83, são nos scripts já entregues**, com os testes do
    esquema que os cobrem. Não há migração: os scripts ainda não foram publicados.
81. **`bks.transaction_catalog` ganha `writes_log`, `uses_idempotency` e `rule_in_spt`**, as três
    `boolean NOT NULL` sem `DEFAULT`, cada uma com `COMMENT ON COLUMN`, e a restrição de tabela
    `ck_transaction_catalog_idempotency_requires_log`, `writes_log OR NOT uses_idempotency`.
82. **O template ganha um ponto de regra no bloco `Validate` e outro no bloco `Execute`**, usados quando
    a regra é da `spt`. Os dois pontos leem `p_context->'bks'->>'rule_in_spt'`; ausente ou nulo, vale
    falso. A `spt` não lê o catálogo. Quem chama a `spt` fora do motor decide o modo pelo mesmo campo.
    A recusa segue a orientação que o template já dá: no `Validate`, `p_status` e `p_error` com `type`
    `Business`, e `RETURN`; no `Execute`, a exceção que desfaz o bloco.
83. **A linha do log aceita chave nula, para o código com log e sem idempotência.**
    `bks.business_log.idempotency_key` deixa de ser `NOT NULL`. O índice único `ux_business_log_key`
    fica, e o PostgreSQL trata chaves nulas como distintas. A `bks.spx_log_transaction` não chama a
    `bks.spx_idempotency` no `Confirm` nem no `Cancel` quando `p_idempotency_key` é nulo.

> *Decisão: emenda ao contrato das rotinas e da `spt`: `raw_data`, erro da compensação e `p_rows` da chave (ADR-052, ADR-053).*

> *Decisão: as três colunas do catálogo, a restrição, os pontos de regra lidos do `p_context` e a chave nula no log (ADR-054).*

### Erros

63. **Os códigos desta FEAT**, todos aprovados pelo autor em 2026-11-17:

    | Código | Tipo | O quê |
    |---|---|---|
    | `40002` | `Contract` | código sem registro na composição |
    | `40003` | `Contract` | `TIn` ou `TOut` diferentes do registro |
    | `40004` | `Contract` | o tipo do corpo da mensagem não bate com o `input_schema` |
    | `40005` | `Contract` | o payload viola o `input_schema`, um erro por violação |
    | `40006` | `Contract` | duas transicionadoras na mesma máscara |
    | `40007` | `Contract` | chave de idempotência nula ou vazia no código com `uses_idempotency`, conferida depois do catálogo |
    | `40008` | `Contract` | chave de idempotência já registrada, até a 4b, inclusive na corrida |
    | `40009` | `Contract` | uso concorrente da mesma sessão |
    | `50002` | `Infrastructure` | falha inesperada na execução |
    | `50101` | `Infrastructure` | código sem linha ativa no catálogo |
    | `50102` | `Infrastructure` | schema ilegível ou `spt_name` fora do formato |
    | `50103` | `Infrastructure` | a `spt` do catálogo não existe no banco |
    | `50104` | `Infrastructure` | tempo limite da `spt` esgotado |
    | `50105` | `Infrastructure` | falha do banco sem envelope |
    | `50106` | `Infrastructure` | retorno da `spt` fora do contrato |
    | `50107` | `Infrastructure` | saída da `spt` fora do `output_schema` |
    | `50201` | `Infrastructure` | ação transicionadora devolve sucesso sem chamar a `spt` |
    | `50202` | `Infrastructure` | segunda chamada à `spt` na mesma ação |
    | `50203` | `Infrastructure` | chamada cancelada entre o `Execute` e o `Confirm`, pela emenda, regra 86 |
    | `50204` | `Infrastructure` | a compensação falhou |
    | `70002` | `Security` | autorização negada, qualquer que seja o motivo |

    O código de `rehydrate` nulo é recusa de decisão, `Business`, e fica com a 4c. O código da recusa do
    modo pendente sem `writes_log` também nasce na 4c. Pela emenda, cada código tem a sua constante em
    `BksErrorCodes`, regra 90.
64. **Os códigos já fixados que esta FEAT repassa**: `50500` e `50600`, da `spt`; `60100`, da
    demonstração; `60999`, da `spx` de log no `Cancel` sem erro.
65. **Exceção nunca chega crua.** Exceção da fábrica do envelope, do autorizador, do executor ou de um
    adaptador vira `Infrastructure` `50002`. Só o cancelamento do token da chamada propaga, depois da
    compensação quando a regra 44 se aplica; a `OperationCanceledException` que nasce dentro de uma porta ou
    do executor, como o tempo limite de um cliente HTTP, vira `50002` como as outras. *(emenda do autor,
    2026-12-15, pela revisão do 1.0.0)*
66. **O par técnico + reportável vale em toda falha de `ExecuteAsync`.** A coleção ganha o `Business`
    padrão das options, salvo quando já traz um erro `Business`.
67. **A fonte do erro do motor** vem de `CallerMemberName` e `CallerFilePath`. Vai ao span e nunca ao
    cliente. No erro da `spt`, a fonte é o `source` que ela declarou, pela fábrica da regra 88.

> *Decisão: o reportável vale em toda saída pública, e a exceção vira falha tipada (ADR-023).*

> *Decisão: os códigos desta FEAT e a origem de cada erro foram aprovados com a FEAT (ADR-053).*

### Telemetria desta FEAT

68. **O motor abre um span por operação desta FEAT**, com os nomes como constantes públicas de
    `BksDiagnostics`:

    | Span | Quando | Atributos |
    |---|---|---|
    | `bks.transaction.execute` | a operação pública inteira; recebe os eventos `bks.error` | `bks.transaction.code`, `bks.channel`; `bks.authorization.refusal` na recusa de autorização |
    | `step.20` | a `[20]`, só no código com `uses_idempotency` | `bks.transaction.code` |
    | `step.40` | o executor | `bks.transaction.code` |
    | `bks.catalog.resolve` | a leitura do catálogo | `bks.transaction.code` |
    | `bks.idempotency.check` | a consulta e o registro da chave, só no código com `uses_idempotency` | `bks.idempotency.key`, `bks.idempotency.outcome` |
    | `bks.spt.exec` | cada chamada de `spt`, a do `Cancel` inclusive | `bks.procedure`, `bks.transaction.action` |

    Falha marca o span em erro. Payload, saída e senha não entram em span nem em atributo. Sem ouvinte,
    nenhum span é criado. As métricas são da FEAT de telemetria.

> *Decisão: o span da operação é `bks.transaction.execute`, e os spans internos nascem nesta FEAT (ADR-053).*

> *Decisão: `step.20` e `bks.idempotency.check` só existem com a idempotência ligada (ADR-054).*

### Metas do parecer NQuantic de 08/11

O parecer do motor NQuantic 3.2.0 deixou quatro lições para esta FEAT, registradas no `STATUS.md` e na
nota da quarta colheita. Cada uma vira um critério verificável.

69. **Contexto sem estado mutável** (`G11`): a regra 11, conferida por reflexão.
70. **No máximo sete saltos da sessão ao driver** (`G01`): de `IBksSession.ExecuteAsync` até a chamada
    do `Npgsql`, nenhum salto só repassando. O `ARCHITECTURE.md` lista cada salto e o que ele
    acrescenta.
71. **Runner e batimento com no máximo 30 linhas por método** (`G10`), sem a exceção por justificativa
    que o `NF27` admite para os demais métodos. Um teste próprio desta FEAT confere; não é guarda nova
    do inventário.
72. **A leitura do catálogo pelo motor é provada contra PostgreSQL real** (`G26`), como todo adaptador.

> *Decisão: os critérios de construção do release vêm dos achados do parecer NQuantic (ADR-041).*

> *Decisão: o teto de 30 linhas do runner e do batimento é teste desta FEAT, sem exceção (ADR-053).*

### API de exemplo

73. **Esta FEAT entrega as seis transações da API de exemplo que exercitam o caminho feliz:**

    | Grupo | Transação | Código | `writes_log` | `uses_idempotency` | `rule_in_spt` | Uso mínimo |
    |---|---|---|---|---|---|---|
    | `/wallet` | validar senha | `WALLET.PASSWORD.VALIDATE` | `false` | `false` | `false` | consulta |
    | `/wallet` | consultar saldo | `WALLET.BALANCE.GET` | `false` | `false` | `false` | consulta |
    | `/gym` | cadastrar aluno | `GYM.STUDENT.CREATE` | `true` | `true` | `false` | grava só com os corpos padrão e a regra no `ApplyRuleAsync` |
    | `/gym` | consultar o treino do dia | `GYM.WORKOUT.GET` | `false` | `false` | `false` | consulta |
    | `/clinic` | cadastrar médico | `CLINIC.DOCTOR.CREATE` | `true` | `true` | `true` | grava só com os corpos padrão; a regra na `spt` |
    | `/clinic` | consultar a agenda, de um médico ou de todos | `CLINIC.SCHEDULE.GET` | `false` | `false` | `false` | consulta |

    Na consulta, o `ApplyRuleAsync` só devolve o que o `Validate` trouxe. Cadastrar aluno mostra a regra
    no `ApplyRuleAsync`. Cadastrar médico mostra a regra na `spt`, regra 84. As três transações restantes
    ficam para depois, em § Fora de escopo.
74. **Validar senha é consulta.** A `spt` compara a senha contra o hash guardado, com `crypt` do
    `pgcrypto` e o algoritmo `bf`, e devolve só válido ou inválido. A senha não vai ao log porque a linha
    do catálogo declara `writes_log` falso e a `spt` declara `c_persists := false`. O motor não tem guarda
    para a consulta de dado sensível com `writes_log` ligado: quem confere é o teste do `sql/` da API de
    exemplo, que lê a linha. A senha não entra em span.
75. **O SQL de domínio fica em `samples/Bks.Engine.Sample.Api/sql/`**, fora do artefato do motor: as
    tabelas, as `spt` a partir do template, as linhas do catálogo e a carga de exemplo para as
    consultas. A `spt` que grava declara `c_persists := true`; a de consulta, `false`. Cada linha do
    catálogo declara as três colunas da tabela da regra 73. A `spt` de cadastrar médico preenche os dois
    pontos de regra do template; as demais os deixam vazios.
76. **Cada transação é uma rota `POST` no grupo dela.** O host monta o cabeçalho como na FEAT anterior.
    A chave de idempotência vem do cabeçalho HTTP `Idempotency-Key`, obrigatório nas duas transações com
    `uses_idempotency`, as que gravam. As consultas não leem o cabeçalho. Toda recusa sai `422`, com a
    coleção de erros.
77. **A rota `POST /{grupo}/session` sai** dos três grupos, porque cada um ganha a primeira transação.
78. **Os erros de negócio das `spt` de domínio** ficam na faixa da API de exemplo: `62100` a `62199` na
    carteira, `62200` a `62299` na academia e `62300` a `62399` na clínica.
84. **Cadastrar médico recusa o médico já cadastrado no tenant nos dois pontos de regra**, com o mesmo
    `Business` `62301`. O ponto do `Validate` recusa cedo, sem gravar. O do `Execute` grava contra o índice
    único do tenant e do registro do médico e traduz a violação para o `62301`, o que torna a regra
    atômica com a gravação. Na corrida de duas chamadas com o mesmo médico, as duas passam no `Validate`. A segunda é
    recusada no `Execute`, sem compensação, e a chave dela fica em 3 com o `62301`.

> *Decisão: a API de exemplo cobre três domínios, e validar senha é consulta, sem log pela linha do catálogo (ADR-046, ADR-054).*

> *Decisão: códigos, faixa de erros, hash da senha e cabeçalho da chave da API de exemplo (ADR-053).*

> *Decisão: cadastrar médico é a transação com a regra na `spt`, validada nos dois pontos de regra (ADR-054).*

## Emenda de 2026-12-01 — correções antes da 4b

A 4a entregou três comportamentos diferentes das decisões fechadas. A exceção do executor depois do
`Execute` commitado não compensa. A causa do cancelamento da chamada sai como o `Business` padrão. E a
recusa da regra da aplicação sai com a origem `Engine`. Depois da 4a, o autor fechou mais quatro
decisões: a fonte declarada pela `spt`, o código `50203`, o `From` genérico e os códigos como constantes
públicas. O backlog aprovado de 2026-12-01 acrescenta as ações que tocam código que a 4b, a 4c e a 4d vão
mudar, ou que as transações seguintes vão copiar.

A emenda cobre a coluna "antes da 4b" do backlog: dez ações do motor e a parte de JSON de uma décima
primeira, dez da API de exemplo e seis do SQL do motor. A extração da `[20]` do `CompleteExecution` e a
decisão sobre a `IInFlightMark` ficam com a 4b, que reescreve esses pontos. A superfície pública muda só no
que as decisões aprovam: o valor `Application`, o `From<T>` e o `BksErrorCodes`.

Cobre do PRD v14: `R63`, `R70`, `R77`, `R85` e `R133` na parte que a 4a não cumpria; `RN9`, `RN22`,
`RN43`, `RN48` e `RN50`; `NF27`, `NF30`, `NF32` e `NF38`.

> *Decisão: a causa do cancelamento é de infraestrutura, e a recusa da aplicação tem origem própria (ADR-055).*

> *Decisão: o erro da `spt` leva a fonte que ela declarou (ADR-056).*

> *Decisão: o cancelamento da chamada tem o código `50203` (ADR-057).*

> *Decisão: o `From` passa a genérico, e os nomes da semente e do contexto ficam (ADR-058).*

> *Decisão: os códigos do motor são constantes públicas antes do 1.0.0 (ADR-059).*

> *Decisão: a chave e a trilha ficam sem chave estrangeira, e quem limpa remove as duas juntas (ADR-060).*

### O que a 4a faz diferente das decisões

85. **A exceção do executor entre o commit do `Execute` e o commit do `Confirm` compensa.** Hoje o
    `BksTransactionalExecutor` só captura o cancelamento da chamada; qualquer outra exceção sobe, vira
    `Infrastructure` `50002` e não chama o `Cancel`, e a chave fica em 1. Passa a valer: a base chama
    `CancelAsync` com a causa `50002`, origem `Engine`, como na regra 37. Com log e idempotência, a chave
    conclui em 3 com o `50002`, e o log fica `(P, marcado)`. A resposta é o `50002` com o par reportável,
    regra 66. Vale para a exceção da ação `ExecuteAsync` depois da `spt` e da ação `ConfirmAsync` antes
    da `spt` do `Confirm`. Exceção depois do commit do `Confirm` não compensa, como já decide a base.
86. **A causa do cancelamento da chamada é o `Infrastructure` `50203`**, origem `Engine`, mensagem "A
    chamada foi cancelada entre o Execute e o Confirm". Substitui o `Business` padrão da regra 44. A
    chave conclui em 3 com o `50203`, qualquer que seja o `DefaultFailureCode` das options. O log guarda
    o código onde já guarda o erro da compensação: em `info_cancel -> 'input' -> 'error' ->> 'code'`. O
    `bks.business_log` não ganha coluna, e o esquema não muda.
87. **`BksErrorOrigin` ganha `Application = 5`**, a origem do erro que o código do consumidor produz,
    como a recusa da regra. O motor não atribui origem ao erro do consumidor: quem cria o `BksError`
    escolhe. `Engine` fica para o que o próprio motor produz. Passam a `Application` o
    `StudentExecutor` da API de exemplo e os dublês da suíte que fazem papel de consumidor: os
    executores e o autorizador dos kits de teste e as portas de `TestAdapters`.
88. **O erro que a `spt` declara leva o `source` dela.** O tradutor do `p_error` passa a ler o campo
    `source` e cria o erro por uma fábrica `internal` nomeada do `BksError`. Sem `source`, nulo ou vazio,
    a fonte é a do tradutor. O construtor público não muda. A fábrica, e não uma sobrecarga do
    construtor, é a forma: o construtor público já aceita dois `string` opcionais, e uma sobrecarga com
    cinco argumentos seria escolhida pelo compilador sem aviso. A decisão da fonte ganha nota de redação
    com a forma.
89. **`BksActionMessage.From<T>(T body)`, com `where T : notnull`, substitui o `From(object)`** na
    superfície, com as mesmas recusas da regra 48. O corpo segue guardado como `object` num membro
    `internal`. O padrão de `ToConfirmMessage(output)` usa uma fábrica `internal` não genérica, com as
    mesmas recusas: o `TOut` do envelope não ganha restrição, e a chamada sobre o `TOut` sem restrição
    não quebra o build com o `CS8714`.

### Os códigos como constantes públicas

90. **`BksErrorCodes` é `public static class` em `Bks.Engine.Sessions.Results`**, ao lado do
    `BksError`, com um `public const int` por código que o pacote entrega: os que o C# produz e os do
    SQL do motor. Ficam fora os que a `spt` do consumidor declara e os da API de exemplo. O nome diz o
    significado, em inglês e PascalCase, sem a natureza nem o número:

    | Código | Constante | Onde nasce |
    |---|---|---|
    | `40001` | `InvalidSessionHeader` | sessão |
    | `40002` | `TransactionNotRegistered` | execução |
    | `40003` | `TransactionTypesMismatch` | execução |
    | `40004` | `BodyTypeMismatch` | contrato |
    | `40005` | `PayloadViolatesInputSchema` | contrato |
    | `40006` | `TwoTransitionsInMask` | máscara |
    | `40007` | `IdempotencyKeyRequired` | execução |
    | `40008` | `IdempotencyKeyAlreadyRegistered` | execução |
    | `40009` | `ConcurrentSessionUse` | execução |
    | `50001` | `UnexpectedSessionFailure` | sessão |
    | `50002` | `UnexpectedExecutionFailure` | execução |
    | `50101` | `CatalogEntryNotFound` | catálogo |
    | `50102` | `CatalogEntryUnreadable` | catálogo e contrato |
    | `50103` | `SptNotFound` | adaptador |
    | `50104` | `SptTimeout` | adaptador |
    | `50105` | `DatabaseFailure` | adaptador |
    | `50106` | `SptReplyOutOfContract` | execução |
    | `50107` | `OutputViolatesOutputSchema` | contrato |
    | `50201` | `TransitionWithoutSptCall` | execução |
    | `50202` | `SecondSptCall` | execução |
    | `50203` | `CallCancelledBeforeConfirm` | execução |
    | `50204` | `CompensationFailed` | execução |
    | `50500` | `SptUnexpectedFailure` | template da `spt` |
    | `50600` | `SptCalledWithoutLog` | template da `spt` |
    | `52001` | `SecretUnavailable` | sessão |
    | `52002` | `ConnectionStringRefused` | sessão |
    | `52003` | `ReferenceDateUnavailable` | sessão |
    | `60600` | `ReversalOriginalNotFound` | `spx_reverse_transaction` |
    | `60601` | `ReversalOriginalIsReversal` | `spx_reverse_transaction` |
    | `60602` | `ReversalOriginalNotConfirmed` | `spx_reverse_transaction` |
    | `60603` | `ReversalOriginalAlreadyReversed` | `spx_reverse_transaction` |
    | `60604` | `ReversalAlreadyConfirmed` | `spx_reverse_transaction` |
    | `60999` | `TransactionNotCompleted` | `spx_log_transaction` e o padrão de `DefaultFailureCode` |
    | `70001` | `IdentityRefused` | sessão |
    | `70002` | `NotAuthorized` | execução |

    O padrão de `DefaultFailureCode` passa a `BksErrorCodes.TransactionNotCompleted`. O tipo entra na
    lista aprovada e no `VOCABULARIO.md`, e a tabela de códigos do `ARCHITECTURE.md` cita a constante de
    cada código. O código novo da 4b em diante nasce na constante, na task que o cria.
91. **Todo código do motor nasce numa fábrica interna de erro, com a constante.** Saem os literais de
    `PostgreSqlCatalogReader` (`50101`, `50102`), de `ActionMask` (`40006`), de `InMemorySecretProvider`
    (`52001`) e as constantes locais de `ActionGateway` (`50104`, `50107`). O teste de arquitetura recusa
    literal inteiro de 40000 a 79999 em `src/Bks.Engine/` fora do `BksErrorCodes`.
92. **`PostgreSqlConnection.Of(IDatabaseConnection)`, com guarda de tipo, substitui os três casts** de
    `PostgreSqlCatalogReader`, `PostgreSqlIdempotencyStore` e `PostgreSqlSptRunner`. A conexão de outro
    tipo lança `InvalidOperationException`, que o pipeline devolve como `50002`, regra 65.

### Recurso assíncrono

93. **A leitura do schema é assíncrona.** O `SchemaReader` deixa o `GetAwaiter().GetResult()` e passa a
    `async`, com o token da chamada; o cache por texto do schema continua. O batimento e a validação do
    contrato, e a porta interna do batimento, passam a `async` com o token. O schema ilegível segue
    `50102` e passa a marcar o tipo da exceção no span, no atributo `bks.exception.type`. O cancelamento
    propaga.
94. **Todo `await` de `src/Bks.Engine/` usa `ConfigureAwait(false)`**, `await using` inclusive. Uma
    guarda de arquitetura confere, com os três testes de `NF18`: nenhuma violação na árvore; a violação
    plantada é detectada; o legítimo é aceito.
95. **`ITransactionBinding<TIn, TOut>` perde o `in`.** O registro exige o tipo exato, e a variância não
    tem uso.

### Forma interna

96. **`ActionMask.Compose` e `SptReply.Translate` recebem a `CatalogEntry`**, e não os `bool` de
    `writes_log` e `rule_in_spt`. A `CatalogEntry` passa de `Internal/Ports/` a `Internal/Domain/`, e a
    porta do catálogo devolve o tipo de domínio: o domínio não passa a depender de porta.
97. **A compensação corre em sequência, sem função de ordem superior.** `ActionGateway.CompensateAsync`
    não recebe `Func`; o comportamento das regras 37 a 44 e das regras 85 e 86 não muda.
98. **Os métodos privados com nome de estado passam a verbo**: `RuledAsync` a `ValidateAndRuleAsync`,
    `ConfirmedAsync` a `ConfirmOrKeepAsync`, `Replied` a `TranslateReply`, `AuthorizedRowAsync` a
    `AuthorizeAndReadCatalogAsync`, `WithReportable` a `AddReportable`; o `Reported` ganha nome de verbo
    na task.
99. **Uma instância só de `JsonSerializerOptions`** no motor, `internal static`, com
    `JsonSerializerDefaults.Web`, usada pela mensagem da action, pelo tradutor da `spt` e pelo batimento.
    O teste do batimento contra o serializador do motor, `NF32`, segue verde.
100. **O teto de 30 linhas por método vale para toda a árvore** de `src/Bks.Engine/`. O
     `MethodLengthTests` deixa de medir só o runner e o batimento. A exceção por justificativa de `NF27`,
     fora deles, entra numa lista nominal do teste, com a razão no `ARCHITECTURE.md`; hoje a lista é vazia.
101. **Os comentários da suíte ficam em português**: as 151 linhas em inglês de 36 arquivos de
     `tests/Bks.Engine.Tests/`. Mudam só os comentários; nomes e mensagens de teste ficam.

### Documentação

102. **O `ARCHITECTURE.md` do motor fica conferido contra o código.** O texto e a tabela do caminho
     de `ExecuteAsync` dizem o mesmo número de saltos. A causa do `Cancel` no cancelamento é o `50203`,
     e não o `Business` padrão. A tabela de códigos tem o `50203` e a constante de cada código, e a
     compensação da regra 85 está descrita. A documentação XML de `TransactionTelemetry` fica sobre o
     membro que descreve, e `TagRefusal` ganha a sua.
103. **O `README.md` do motor perde o aviso de estado** que diz que a sessão não executa, e a seção
     Stack lista `NJsonSchema` e `Dapper`, com as versões do `.csproj`. Mostra o tratamento de um código
     pela constante.
104. **O `ARCHITECTURE.md` e o `README.md` de `app/sql/` dizem por que a chave e a trilha não têm chave
     estrangeira**: a escrita na trilha não paga a busca no índice da chave, em toda transação com
     idempotência. Dizem também a regra que decorre disso: quem limpa remove a chave e a trilha dela na
     mesma transação de banco, porque a chave reusada sem a trilha limpa continuaria a sequência antiga.
     Levam os dois porquês da TASK-053: a recusa funciona porque a variável da procedure não volta no
     desfazer, e a etapa 1 com `p_rows = 0` encerra a `spt` sem erro. E o porquê de o erro `jsonb` ser
     montado por `jsonb_build_object`, sem função própria.
105. **O `VOCABULARIO.md` e a lista aprovada** recebem `BksErrorCodes`, o valor `Application` e o
     `From<T>`; o `From(object)` sai da lista. A decisão da fonte da `spt` ganha a nota de redação da
     regra 88, e a do `50203`, a de onde o log guarda o código, regra 86.

### API de exemplo

106. **A recusa da idade sai com a origem `Application`** em `StudentExecutor`, regra 87.
107. **`PasswordInput` vira `sealed class`**, sem `ToString` que imprima a senha. A cópia do tipo na
     suíte segue a mesma forma.
108. **A validação da senha calcula o `crypt` também quando a conta não existe**, contra um hash `bf`
     fixo, e a recusa segue `62101`. O tempo de resposta não diz se a conta existe.
109. **`confirmed` não tem `DEFAULT`** nas tabelas do aluno e do médico. Todo `INSERT`, das `spt` e da
     carga, grava o valor explícito, e cada tabela ganha um `CHECK` que liga o `confirmed` ao que a
     `spt` grava.
110. **O `Program.cs` registra um provedor de data de referência**, e o `StudentExecutor` não recorre ao
     relógio do sistema. O README diz de onde vem a data. As sete recusas, `62101`, `62102`, `62201`,
     `62202`, `62203`, `62301` e `62302`, têm teste.
111. **As seis `spt` do exemplo trazem de volta a linha do template** sobre a recusa de negócio no
     handler. As três consultas recusam no `Execute` com `RAISE`, e não com `RETURN`, como a `310`.
112. **As duas transações que gravam têm tipo de validação próprio**, e as consultas dizem na
     documentação XML que o `Validate` não traz dado.
113. **`KeyOf` usa `RequestHeaders.Optional`**, que passa a `internal`, e a regra do cabeçalho opcional
     fica num lugar só.
114. **O teste de conformidade do template roda sobre as seis cópias** do exemplo, em `[Theory]`, e os
     corpos do `.http` são conferidos contra o `input_schema` do catálogo do exemplo.
115. **Os códigos de recusa do `bks_test` saem da faixa do exemplo**, de `622xx` para `629xx`, no SQL
     de teste e na suíte.

### SQL do motor

116. **As `spt` 920 e 930 da demonstração passam à etapa 2 do `Cancel` o `p_payload -> 'error'`**, na
     forma do template. O teste confere a chave concluída com o erro do payload e, sem ele, com o
     `60999`.
117. **Os estados da chave e as ações viram `CONSTANT`** na `spx_idempotency` e na `spx_log_transaction`:
     `c_pending`, `c_done`, `c_failed`, `c_waiting` e `c_cancel`, ao lado dos `c_execute` e `c_confirm`
     que já existem. Nenhuma variável recebe valor que nunca é lido.
118. **A `spx_log_transaction` fica organizada por transição**, um bloco marcado por transição, dentro
     da própria procedure, sem função nova no banco. A `spx_idempotency` deixa de reler a chave numa
     subconsulta e usa o valor travado pelo `FOR UPDATE`. Os testes de regressão das duas rotinas
     rodam verdes antes e depois.
119. **O `50500` do template leva o campo `routine`**, a primeira rotina do `PG_EXCEPTION_CONTEXT`, com
     nome e linha e sem a mensagem do banco. O teste de conformidade com os blocos do template roda
     sobre a demonstração, 910, 920 e 930.
120. **A guarda de orçamento de comentário inspeciona também o SQL do motor**, `app/sql/postgresql/`,
     com o prefixo `--`, com os três testes de `NF18`.

## Entidades e tipos

**Tipos públicos que esta FEAT entrega:**

| Tipo | Namespace | Forma | Papel |
|---|---|---|---|
| `BksTransactionBuilder<TIn, TEnvelope, TOut>` | `Bks.Engine.Hosting` | `sealed class` | `.Envelope(create)` e `.Executor<T>()` |
| `BksAction` | `Bks.Engine.Sessions.Transactions` | `[Flags] enum` | `Validate = 1`, `Execute = 2`, `Confirm = 4`, `Cancel = 8`; sem o `16` |
| `BksExecutionMode` | `Bks.Engine.Sessions.Transactions` | `enum` | `Complete = 0` |
| `BksExecutor<TEnvelope, TOut>` | `Bks.Engine.Sessions.Transactions` | `abstract class`, construtor `private protected` | base comum, âncora do registro; o consumidor não deriva dela |
| `BksTransactionalExecutor<TEnvelope, TValidation, TOut>` | `Bks.Engine.Sessions.Transactions` | `abstract class` | a base de toda transação, gravação ou consulta, com compensação |
| `BksSptCall<T>` | `Bks.Engine.Sessions.Transactions` | `delegate` | a chamada amarrada à action |
| `BksActionMessage` | `Bks.Engine.Sessions.Transactions` | `sealed class` | a mensagem da action |
| `BksTransactionContext` | `Bks.Engine.Sessions.Transactions` | `sealed record` | o TXC |
| `BksTransactionEnvelope<TOut>` | `Bks.Engine.Sessions.Transactions` | `abstract class` | o envelope |
| `BksEnvelopeSeed` | `Bks.Engine.Sessions.Transactions` | `readonly record struct` | o que o motor entrega à fábrica |
| `IBksAuthorizer` | `Bks.Engine.Extensibility` | `interface` | porta de autorização |
| `BksErrorCodes` | `Bks.Engine.Sessions.Results` | `static class` | os códigos do motor como constantes, pela emenda |

**Membros novos em tipos já entregues:**

| Tipo | Membro |
|---|---|
| `IBksSession` | `Task<BksResult<TOut>> ExecuteAsync<TIn, TOut>(string code, TIn input, string? idempotencyKey, CancellationToken ct)` |
| `BksResult<T>` | `long? TransactionId` |
| `BksEngineServiceCollectionExtensions` | `AddBksTransaction<TIn, TEnvelope, TOut>` e `AddBksAuthorizer<T>` |
| `BksDiagnostics` | os nomes dos spans e atributos da regra 68 |
| `BksErrorOrigin` | `Application = 5`, pela emenda |
| `BksActionMessage` | `From<T>(T body)` no lugar de `From(object)`, pela emenda |

`TIn` ou `TOut` diferentes do registro recusam com `Contract` `40003`, e código sem registro, com
`40002`.

**Tipos internos**, um por pergunta de pasta:

| Pasta | O que fica |
|---|---|
| `Internal/Session/` | a sessão guarda o cabeçalho, a conexão e a marca de chamada em curso; resolve o executor do escopo |
| `Internal/Pipeline/` | o núcleo de execução do modo completo, a `[20]`, a `[40]`, a compensação e a base interna de etapa |
| `Internal/Contract/` | o registro dos códigos, o batimento e a validação de instância, com `NJsonSchema` |
| `Internal/Ports/` | as portas do runner, do catálogo, que devolve a linha com as três colunas, e da chave |
| `Internal/Domain/` | a montagem da máscara e do `p_context`, o estado por ação e o mapeamento do retorno da `spt` em `BksError` |
| `Internal/Database/PostgreSql/` | o runner, a leitura do catálogo e o armazenamento da chave |

O código de `Internal/Pipeline/` só referencia `System.*` e `Bks.Engine.*`. Resolver o executor do
contêiner fica em `Internal/Session/`, o papel que admite as abstrações de injeção.

**Mudanças no `VOCABULARIO.md`**, na mesma entrega:

- passam a `entregue`: `BksTransactionBuilder<TIn, TEnvelope, TOut>`, `BksAction`, `BksExecutionMode`,
  `BksExecutor<TEnvelope, TOut>`, `BksTransactionalExecutor<TEnvelope, TValidation, TOut>`,
  `BksSptCall<T>`, `BksActionMessage` e `IBksAuthorizer`;
- sai do vocabulário: `BksDirectExecutor<TEnvelope, TOut>`;
- entram como `entregue`: `BksTransactionContext`, `BksTransactionEnvelope<TOut>` e `BksEnvelopeSeed`;
- seguem `planejado`: `IBksCipher`; `BksStatus` e `BksPendingKey`, para a 4c; `IBksIdempotencyCache`,
  para a 4b; `BksValidationStep<TIn>` e `BksPostProcessingStep<TEnvelope, TOut>`, para a 4d.

**Pacotes**, conforme o `PACOTES.md` que o coordenador atualiza: `Dapper` em
`Internal/Database/PostgreSql/` e `NJsonSchema` em `Internal/Contract/`, com versões aprovadas pelo
autor antes do `.csproj`. `JsonSchema.Net` sai. `Npgsql` 10.0.3 já está aprovado.

## Operações (use cases) e Pipeline

| Operação | Entrada | Saída | Pipeline |
|---|---|---|---|
| registrar transação | código, fábrica, tipo do executor | serviços registrados, ou `BksCompositionException` | nenhum: registro |
| executar | código, entrada, chave opcional | `BksResult<TOut>`, com `TransactionId` no código com log | registro → sessão → autorização → catálogo → chave, com idempotência → contexto → fábrica → contrato → `[20]`, com idempotência → `[40]` |

```
IBksSession.ExecuteAsync(code, input, key?)         span bks.transaction.execute
  registro              sem registro → 40002 · tipos → 40003
  sessão                outra chamada em curso → Contract 40009
  autorização           IBksAuthorizer(identity, code, 7) → Security 70002
  catálogo              span bks.catalog.resolve · sem linha → 50101 · spt_name → 50102
                        writes_log, uses_idempotency e rule_in_spt na mesma consulta
  chave                 com uses_idempotency: nula ou vazia → 40007
                        sem uses_idempotency: a chave não é lida
  contexto              o TXC, com a chave ou com ela nula
  fábrica               (seed, input) => envelope
  contrato              batimento → 40004 · instância → 40005   (NJsonSchema, draft-07)
  [20]                  só com uses_idempotency · span step.20 · bks.idempotency.check
                        desfecho ≠ 0 → 40008 · desfecho 0 → pede a chave em 1
                        p_rows = 0, corrida na mesma chave → 40008
  [40]                  span step.40 · R é o bit 16, só com writes_log
                        p_context = {"bks": {"rule_in_spt": …}} em toda chamada
       ValidateAsync    spt 1, nunca com R
       ApplyRuleAsync   regra da aplicação; não é chamada com rule_in_spt
         falha até aqui, ou da spt do Execute → com idempotência, chave em 3 com o erro
       ExecuteAsync     spt 2 + R   → com log, transaction_id
       ConfirmAsync     spt 4 + R   → com log e chave, a spx de log conclui a chave com 2
       tempo esgotado no Execute ou no Confirm → 50104, sem Cancel; com idempotência, chave em 1
       outra falha depois do Execute, ou cancelamento da chamada:
         CancelAsync    spt 8 + R   → com log e chave, a spx de log conclui a chave com 3 e o erro
  ← BksResult<TOut>    (falha: técnico + reportável, salvo erro Business)
```

**Transaction Map.** Neste projeto o TXC é imutável. O estado de cada fase vive no valor que a fase
devolve, nunca num campo do contexto.

| Fase | Método semântico | Responsabilidade | Estado intermediário |
|---|---|---|---|
| 1. Authorize | `AuthorizeAsync` | a porta decide | nenhum; recusa encerra |
| 2. Resolve | ler o catálogo | linha ativa, as três colunas e a regra da chave | a linha do catálogo |
| 3. Hydrate | montar o contexto e conferir o contrato | identidade, chave pela coluna, rastreio e modo; batimento e instância | o TXC, imutável |
| 4. Apply | `[20]` e executor | registrar a chave quando há idempotência, validar, regra da aplicação, executar, confirmar ou compensar | o resultado de cada chamada do runner |
| 5. Finalize | completar a falha ou a saída | par reportável, herança, `TransactionId` | `BksResult<TOut>` |

## Integrações

O PostgreSQL, por conexão direta com `Npgsql`, chamando as `spt` e as rotinas do schema `bks`. Nos
testes, o contêiner `postgres:18-alpine` por `Testcontainers.PostgreSql`, com a instalação do esquema e
a demonstração em `bks_sample`. Nenhuma fila, nenhum transporte HTTP no motor.

## Fora de escopo

| O que | Onde entra |
|---|---|
| replay dos desfechos 1 a 4 da `[20]`, no lugar do `40008`, e o erro de execução em andamento | 4b |
| cache de idempotência, crítico e não crítico, a suíte de conformidade e o cache em memória da API de exemplo | 4b |
| o reenvio da mesma chave no `.http` da API de exemplo | 4b, sobre `GYM.STUDENT.CREATE` |
| `BksStatus`, a máquina de estados, as actions permitidas, a recuperação e a apuração de `CompensationFailed` | 4c |
| a apuração pelo log do desfecho do tempo esgotado no `Execute` e no `Confirm` | 4c |
| modo pendente, `ConfirmPendingAsync`, `CancelPendingAsync`, `BksPendingKey`, `.Envelope(create, rehydrate)` e o código de `rehydrate` nulo | 4c |
| a recusa do modo pendente no código sem `writes_log`, antes de qualquer etapa, e o código dela | 4c |
| a recuperação e o estorno de transação com log e sem chave, a linha com `idempotency_key` nulo | 4c |
| conferência do cabeçalho, decisão repetida e os códigos das recusas de decisão | 4c |
| estorno por transação e o tratamento do `p_rows = 0` do desfazer | 4c |
| transferir entre contas, na API de exemplo: débito, crédito e estorno | 4c |
| agendar consulta, na API de exemplo: pendente e `rehydrate` | 4c |
| `[10]` com `BksValidationStep<TIn>` | 4d |
| `[50]` crítica e não crítica, com `BksPostProcessingStep<TEnvelope, TOut>`, o estorno automático e o código da `[50]` crítica que falhou | 4d |
| modo `Evaluate` e a avaliação recusando entrada inválida na API de exemplo | 4d |
| efeito depois da `spt` do `Confirm` e do `Cancel` sem mudar o resultado, cenário 14 | 4d |
| anotar feedback, na API de exemplo: o uso "efeito depois da `spt` no `Confirm`" | 4d, que entrega a regra do efeito posterior que ela demonstra |
| atributos do consumidor no `p_context`, fora do objeto `bks` | sem previsão nesta FEAT |
| guarda no motor para a consulta de dado sensível com `writes_log` ligado | sem previsão; a revisão do catálogo é de quem o preenche |
| `IBksCipher`, porta de cifra | fora desta FEAT; segue `planejado` |
| as métricas, os nomes de métrica e `AddBksEngineTelemetry` | FEAT de telemetria |
| `DEBUG.md`, `CHANGELOG.md`, pacote documental conferido, pipeline e artefato de scripts | FEAT de publicação e documentação |
| SQL Server | fase própria, depois do 1.0.0 |

## Critérios de aceite (verificáveis — viram goals do LOOP-4)

Cada critério tem um teste em `tests/Bks.Engine.Tests/`, na pasta que espelha a de `src/`, salvo os de
documentação, os da API de exemplo e os marcados como conferidos por inspeção. Os de banco rodam sobre o
esquema instalado no contêiner.

Os critérios `CA-73` a `CA-82` entraram na revisão de 2026-11-21 e ficam na seção do assunto.

**Build, superfície e documentos normativos**

- [ ] CA-01 — `dotnet build` limpo, sem warning; `dotnet test` verde, com as guardas e os testes de
      integração.
- [ ] CA-02 — `dotnet pack` gera um pacote, `Bks.Engine`; a API de exemplo não gera pacote, não tem
      `PackageReference` e não aparece em `InternalsVisibleTo`.
- [ ] CA-03 — Os tipos da tabela de tipos públicos estão no `VOCABULARIO.md` como `entregue`;
      `BksDirectExecutor<TEnvelope, TOut>` não está no vocabulário; `IBksCipher` segue `planejado`; a
      guarda de vocabulário passa.
- [ ] CA-04 — `Dapper` e `NJsonSchema` estão no `PACOTES.md` com a versão aprovada, e a guarda de
      baseline passa.
- [ ] CA-05 — A lista aprovada em `PublicApi/` traz os membros novos, todo membro público tem
      documentação XML, e a guarda de superfície aprovada passa.
- [ ] CA-06 — Nenhum arquivo fora de `Internal/Contract/` usa `NJsonSchema` ou `Newtonsoft.Json`.

**Composição**

- [ ] CA-07 — Com `AddBksEngine`, `AddBksTransaction` e nenhum banco no ar, o contêiner é construído e
      `IBksSessionFactory` é resolvida sem exceção e sem I/O.
- [ ] CA-08 — `AddBksTransaction` lança `BksCompositionException` com o código na mensagem em cada
      caso: sem `.Envelope`, sem `.Executor<T>()` e o mesmo código registrado duas vezes.
- [ ] CA-09 — Um executor com dependência `Scoped` recebe uma instância por sessão; duas sessões recebem
      instâncias diferentes.
- [ ] CA-10 — Por reflexão: `BksExecutor<TEnvelope, TOut>` não tem construtor `public` nem `protected`;
      `BksTransactionalExecutor<TEnvelope, TValidation, TOut>` é o único tipo público que deriva dela, e
      nele só `ApplyRuleAsync` é `abstract`; `BksDirectExecutor<TEnvelope, TOut>` não existe; `BksAction`
      não tem o valor `16`.
- [ ] CA-11 — Sem a chave `Database`, as implementações internas registradas são as do PostgreSQL, e
      nenhum tipo público fora de `Bks.Engine.Hosting` nomeia banco.

**Autorização, contexto e sessão**

- [ ] CA-12 — Com o host confiável, a transação executa.
- [ ] CA-13 — Um autorizador que recusa por dois motivos diferentes devolve o mesmo `Security` `70002`,
      mais o `Business` padrão; a porta do catálogo não é chamada, e nada é gravado no banco.
- [ ] CA-14 — O autorizador recebe a identidade da sessão, o código pedido e a máscara `7`.
- [ ] CA-15 — Por reflexão, `BksTransactionContext` não tem propriedade com `set` fora de `init` nem
      campo não `readonly`, e não tem membro para status, saída ou erro da `spt`.
- [ ] CA-16 — No código com `uses_idempotency`, chave nula ou vazia devolve `Contract` `40007` depois da
      leitura do catálogo: o autorizador foi chamado e o catálogo lido; a fábrica do envelope, a porta da
      chave e o runner não foram chamados.
- [ ] CA-76 — No código sem `uses_idempotency`, a execução sem chave termina com sucesso. Com chave
      informada, o contexto entregue à fábrica tem `IdempotencyKey` nulo, o runner recebe
      `p_idempotency_key` nulo, e a porta da chave não é chamada.
- [ ] CA-17 — Duas chamadas concorrentes a `ExecuteAsync` na mesma sessão: uma executa, a outra
      devolve `Contract` `40009` e não toca no banco.
- [ ] CA-18 — O sucesso do código com `writes_log` traz `TransactionId` igual ao `transaction_id` do log;
      o código sem log traz `TransactionId` nulo.

**Catálogo e contrato**

- [ ] CA-19 — Contra o PostgreSQL real, a leitura do catálogo acha a linha ativa do código, com
      `writes_log`, `uses_idempotency` e `rule_in_spt` como gravados, numa consulta só. Com a linha
      inativa ou ausente, a execução devolve `Infrastructure` `50101`, e nenhuma `spt` é chamada.
- [ ] CA-20 — Um `spt_name` fora da forma `schema.nome` devolve `Infrastructure` `50102`, e nenhum
      `CALL` é feito.
- [ ] CA-21 — Um payload com duas violações de um `input_schema` draft-07 devolve dois erros `Contract`
      `40005`, e nada é gravado.
- [ ] CA-22 — Um corpo de mensagem com propriedade a mais, ou sem uma do schema, devolve `Contract`
      `40004`; um corpo com `[JsonPropertyName]` igual ao nome do schema passa.
- [ ] CA-23 — Duas execuções do mesmo código e versão rodam o batimento uma vez. A contagem usa um ponto
      de troca interno que a TASK (especificação de tarefa) define, sem ramo de produção só para teste.
- [ ] CA-24 — Um `input_schema` que não se lê devolve `Infrastructure` `50102`.
- [ ] CA-25 — Uma saída do `Execute` fora do `output_schema` devolve `Infrastructure` `50107` e leva ao
      `Cancel`.
- [ ] CA-26 — Uma saída do `Confirm` fora do `output_schema` devolve `Infrastructure` `50107`, com o
      `TransactionId`, e o log fica `(C, null)`.

**`[20]`, no código com `uses_idempotency`**

- [ ] CA-27 — Antes do `Execute`, a chave já está em 1: a `spt` do `Execute` encontra a chave em 1.
- [ ] CA-28 — Com a chave já registrada por uma execução anterior, a segunda devolve `Contract` `40008`
      sem chamar a `spt`.
- [ ] CA-29 — Duas sessões executam ao mesmo tempo com a mesma chave, as duas achando a chave ausente.
      Uma confirma, a outra recusa com `Contract` `40008`, e a chave fica concluída com 2 pela primeira.

**Executor sobre `bks_sample.spt_sample_note`, com log e idempotência**

- [ ] CA-30 — Um executor que só implementa `ApplyRuleAsync` executa com uma chamada, e o resultado é
      sucesso. O log fica `(C, null)`, com `info_execute`, `info_confirm` e a chave informada, e a chave
      fica em 2. A trilha tem as linhas de estado 1 e 2, nessa ordem.
- [ ] CA-31 — Um runner dublê registra as máscaras `1`, `18` e `20`, nessa ordem. O `Execute` sai com
      `p_transaction_id` `0`, e o `Confirm` leva o id que o `Execute` devolveu.
- [ ] CA-32 — Um runner dublê registra, por ação, o estado esperado e o alvo da regra 51. Em toda chamada,
      o `p_context` é `{"bks": {"rule_in_spt": false}}`.
- [ ] CA-33 — `ApplyRuleAsync` que devolve um erro `Business` encerra com esse erro, sem o reportável.
      Não deixa linha no log, e a chave fica em 3 com esse erro.
- [ ] CA-34 — Texto vazio devolve `Business` `60100` do `Validate`, sem o reportável. Não deixa linha no
      log, e a chave fica em 3 com o `60100`.
- [ ] CA-35 — Com o `Confirm` sem saída, o resultado traz a saída do `Execute`; com saída no `Confirm`,
      traz a do `Confirm`.

**Compensação**

- [ ] CA-36 — `ExecuteAsync` sobrescrito que chama a `spt` e depois devolve falha leva a base ao
      `Cancel`, máscara `24`. O log fica `(P, marcado)`, a nota é apagada, e a chave fica em 3.
- [ ] CA-37 — Na compensação, a chave guarda o erro da causa, não o `60999`, e a resposta é a falha que
      motivou o `Cancel`, com o `TransactionId`. Que o consumidor não escreveu `try` nem `catch` é
      conferido por inspeção.
- [ ] CA-38 — Com a `spt` do `Confirm` recusando, a base compensa, e a chave fica em 3 com o erro da
      recusa.
- [ ] CA-39 — Com a `spt` do `Cancel` também falhando, a resposta traz a causa e o `Infrastructure`
      `50204`.
- [ ] CA-40 — Uma falha da própria `spt` do `Execute` não chama o `Cancel`: o runner dublê não registra a
      máscara `24`, e a chave fica em 3.
- [ ] CA-41 — Com o token cancelado depois do `Execute`, a base chama o `Cancel` com um token não
      cancelado, e depois a `OperationCanceledException` propaga.
- [ ] CA-42 — Com tempo esgotado no `Confirm`, a resposta é `Infrastructure` `50104`, o `Cancel` não é
      chamado, e a chave fica em 1.
- [ ] CA-78 — Na leitura da nota, sem log e sem idempotência, um `ExecuteAsync` sobrescrito que chama a
      `spt` e depois devolve falha leva a base ao `Cancel`, máscara `8`. A resposta é a falha que motivou
      o `Cancel`, com `TransactionId` nulo, e o log e a chave não têm linha nova.

**Guardas do executor**

- [ ] CA-43 — `ExecuteAsync` sobrescrito que devolve sucesso sem chamar a `spt` devolve `Infrastructure`
      `50201` e não deixa linha no log; o mesmo vale na leitura da nota.
- [ ] CA-44 — Uma ação que chama o `BksSptCall<T>` duas vezes devolve `Infrastructure` `50202`, e a
      `spt` roda uma vez só, na nota e na leitura da nota.
- [ ] CA-45 — A fábrica do envelope que lança `InvalidOperationException` devolve `Infrastructure`
      `50002` mais o `Business` padrão; o mesmo vale para `ApplyRuleAsync`. Com
      `OperationCanceledException` antes do `Execute`, a exceção propaga.
- [ ] CA-46 — `BksActionMessage.From` lança `ArgumentException` com `string` e com o próprio envelope.

**Consulta e configuração pelo catálogo**

- [ ] CA-47 — A leitura da nota, sobre `bks_sample.spt_sample_note_read`, com as três colunas falsas,
      devolve a nota. O runner registra as máscaras `1`, `2` e `4`, nessa ordem. A porta da chave não é
      chamada, o log e a chave não têm linha nova, e o `TransactionId` é nulo.
- [ ] CA-48 — Um código sobre `bks_sample.spt_sample_note` com `writes_log` e `uses_idempotency` falsos
      devolve `Infrastructure` `50600` do `Execute`, mais o `Business` padrão; o `Cancel` não é chamado, e
      nada é gravado.
- [ ] CA-74 — Com o runner dublê e a mesma transação, `writes_log` verdadeiro registra as máscaras `1`,
      `18` e `20`, e `24` na compensação; falso registra `1`, `2` e `4`, e `8` na compensação. O
      `Validate` nunca leva o bit `16`.
- [ ] CA-75 — Com `uses_idempotency` verdadeiro, a porta da chave consulta e registra a chave antes do
      `Validate`. Com falso, a porta da chave não é chamada, e duas execuções com a mesma entrada e a
      mesma chave terminam as duas com sucesso.
- [ ] CA-77 — Com `rule_in_spt` verdadeiro, o `ApplyRuleAsync` não é chamado, e o runner dublê registra
      `1`, `18` e `20`, todas com `p_context` `{"bks": {"rule_in_spt": true}}`. Com falso, o
      `ApplyRuleAsync` é chamado uma vez, entre o `Validate` e o `Execute`, e o `p_context` leva `false`.
- [ ] CA-79 — Dois códigos sobre `bks_test.spt_test_rule_parity`, um com `rule_in_spt` e outro com a
      mesma regra no `ApplyRuleAsync`, chegam ao mesmo desfecho em cada cenário da paridade: aprovado,
      recusado no `Validate` e recusado no `Execute`. O desfecho comparado é o resultado, os códigos de
      erro, o estado do log e o estado da chave.

**Runner e banco**

- [ ] CA-49 — Um catálogo que aponta uma `spt` inexistente devolve `Infrastructure` `50103`, com o nome
      da `spt` na mensagem, e nada é gravado no negócio.
- [ ] CA-50 — Com `timeout_seconds` `1`, uma `spt` de teste que dorme dois segundos no `Execute` devolve
      `Infrastructure` `50104`, e o `Cancel` não é chamado; com `0`, a mesma `spt` termina com sucesso.
- [ ] CA-51 — Uma `spt` de teste que declara `type` `Business` com código `59000` devolve
      `BksErrorType.Business` e `BksErrorOrigin.SqlBusiness` com `59000`, sem o reportável.
- [ ] CA-52 — Uma `spt` que cai no `EXCEPTION` devolve `Infrastructure` `50500` com origem
      `SqlTransaction`, mais o reportável, e a mensagem do banco não aparece na coleção.
- [ ] CA-53 — Com a string de conexão apontando uma porta fechada, a execução devolve `Infrastructure`
      `50105` com origem `Network`, mais o reportável.
- [ ] CA-54 — Uma `spt` sem o bloco de negócio do `Confirm` confirma com sucesso.
- [ ] CA-55 — A montagem da máscara recusa `Execute | Confirm` com `Contract` `40006`, sem chamar o
      runner.
- [ ] CA-56 — O resultado do runner traz status, saída, erro e `transaction_id`; o TXC passado tem os
      mesmos valores antes e depois da chamada.
- [ ] CA-57 — Depois de `DisposeAsync`, a conexão da sessão está `Closed` e devolvida ao pool.

**Esquema**

- [ ] CA-58 — `bks.spx_log_transaction` no `Confirm` com `p_output` nulo grava no `raw_data` o
      `output` do `info_execute`; com `p_output` preenchido, grava o `p_output`.
- [ ] CA-59 — `bks_sample.spt_sample_note` chamada com `Cancel` e um `error` no `p_payload` conclui a
      chave com esse erro; sem `error`, com o `60999`. O template traz o mesmo bloco.
- [ ] CA-60 — `bks.spx_idempotency` pedindo o estado 1 numa chave existente devolve `p_rows = 0` e não
      muda a chave nem a trilha. Numa chave ausente, e nos demais caminhos, devolve `p_rows = 1`.
- [ ] CA-61 — Os testes do esquema já entregues passam com as mudanças das regras 59 a 61 e 81 a 83.
- [ ] CA-73 — `bks.transaction_catalog` tem `writes_log`, `uses_idempotency` e `rule_in_spt`,
      `boolean NOT NULL` sem valor padrão. Um `INSERT` sem uma delas recusa com `SQLSTATE` `23502`. O
      par `writes_log` falso com `uses_idempotency` verdadeiro recusa com `23514`, nomeando
      `ck_transaction_catalog_idempotency_requires_log`; os outros três pares gravam.
- [ ] CA-80 — `bks.spx_log_transaction` com `p_idempotency_key` nulo grava a linha do log com a chave
      nula e, no `Confirm` e no `Cancel`, não grava em `bks.idempotency` nem na trilha. Duas linhas com
      chave nula no mesmo tenant e canal convivem.
- [ ] CA-81 — O template traz o ponto de regra no bloco `Validate` e no bloco `Execute`, condicionados a
      `p_context->'bks'->>'rule_in_spt'`, e não lê `bks.transaction_catalog`. Chamada com
      `{"bks": {"rule_in_spt": true}}`, `bks_test.spt_test_rule_parity` aplica a regra; com `false`, com
      o campo ausente ou com `p_context` nulo, não aplica.

**Metas do parecer**

- [ ] CA-62 — Com as portas internas dubladas e completando de forma síncrona, a pilha capturada no
      runner tem no máximo seis métodos do motor desde `ExecuteAsync`; o runner do PostgreSQL chama o
      driver no próprio método. São no máximo sete saltos.
- [ ] CA-63 — Nenhum método do runner e do batimento passa de 30 linhas; um método plantado com 31
      linhas é recusado pelo teste.

**Telemetria**

- [ ] CA-64 — Com `ActivityListener`, a execução da nota, com idempotência, emite
      `bks.transaction.execute`, `bks.catalog.resolve`, `step.20`, `bks.idempotency.check`, `step.40` e
      um `bks.spt.exec` por chamada. A leitura da nota, sem idempotência, não emite `step.20` nem
      `bks.idempotency.check`, e emite três `bks.spt.exec`.
- [ ] CA-65 — Uma falha registra um evento `bks.error` por erro no span `bks.transaction.execute`.
      Nenhum atributo nem evento contém o payload, a saída ou a senha; sem ouvinte, nenhuma `Activity`
      é criada.

**API de exemplo e documentação**

- [ ] CA-66 — A API de exemplo compila na solution; o `sql/` dela aplica sem erro numa base com o
      esquema do motor instalado. As seis linhas do catálogo trazem `writes_log`, `uses_idempotency` e
      `rule_in_spt` como na tabela da regra 73.
- [ ] CA-82 — Duas execuções de `CLINIC.DOCTOR.CREATE` com o mesmo médico, seguradas depois do
      `Validate` e soltas juntas: uma confirma, e a outra devolve `Business` `62301` do `Execute`. A
      recusada não chama o `Cancel`, não deixa linha no log, e a chave dela fica em 3 com o `62301`. A
      tabela de médicos tem uma linha só.
- [ ] CA-67 — Conferido por inspeção: o `.http` traz, para cada uma das seis transações, uma chamada de
      sucesso e uma recusa com `422`. A validação de senha traz uma senha válida e uma inválida.
- [ ] CA-68 — Conferido por inspeção: depois de validar uma senha, `bks.business_log` e
      `bks.idempotency` não têm linha da transação de senha.
- [ ] CA-69 — O `README.md` de `app/dotnet/` mostra o registro, um executor que grava só com
      `ApplyRuleAsync`, uma consulta cujo `ApplyRuleAsync` só devolve a validação, as três colunas do
      catálogo, a chamada de `ExecuteAsync` e a compensação feita pela base. Não cita ADR nem código de
      spec.
- [ ] CA-70 — O `ARCHITECTURE.md` traz o caminho de `ExecuteAsync` ao driver salto a salto, com o que
      cada salto acrescenta. Traz também a tabela de códigos desta FEAT, com causa e onde olhar.
      Explica ainda o TXC imutável, o bit, a `[20]` e a regra pela linha do catálogo, e a compensação.
- [ ] CA-71 — O `README.md` da API de exemplo diz o que cada rota e cada chamada do `.http` exercita e
      como aplicar o `sql/`.
- [ ] CA-72 — O `writing_guard` passa nos dois `README.md`, no `ARCHITECTURE.md` e no `README.md` de
      `app/sql/`, que registra as mudanças do esquema.

**Emenda de 2026-12-01**

Os critérios `CA-83` a `CA-118` são da emenda. Os de banco rodam sobre o esquema instalado no contêiner.

- [ ] CA-83 — Uma ação `ExecuteAsync` que lança depois da `spt` do `Execute` faz a base chamar o
      `Cancel` com a causa `Infrastructure` `50002`; a resposta traz o `50002` e o reportável; a chave
      conclui em 3 com o `50002`, e o log fica `(P, marcado)`. Regra 85.
- [ ] CA-84 — Uma ação `ConfirmAsync` que lança antes da `spt` do `Confirm` tem o mesmo desfecho do
      CA-83. Regra 85.
- [ ] CA-85 — O cancelamento da chamada entre o `Execute` e o `Confirm` chama o `Cancel` com o
      `Infrastructure` `50203`, origem `Engine`; a chave conclui em 3 com o `50203`, com um
      `DefaultFailureCode` diferente do padrão nas options; o `info_cancel -> 'input' -> 'error' ->>
      'code'` do log é `50203`; e a `OperationCanceledException` propaga. Regra 86.
- [ ] CA-86 — `BksErrorOrigin.Application` vale `5`. Nenhum dublê de consumidor da suíte e nenhum
      executor da API de exemplo cria erro com `BksErrorOrigin.Engine`. Regra 87.
- [ ] CA-87 — Um `p_error` com `source` chega com esse valor em `BksError.Source` e no atributo
      `bks.error.source` do span; sem `source`, a fonte é a do tradutor. `BksError` tem um construtor
      público só, com a assinatura de hoje. Regra 88.
- [ ] CA-88 — `BksActionMessage.From<T>` recusa `string` e o próprio envelope com `ArgumentException`;
      nenhum membro público de `BksActionMessage` recebe `object`; um envelope com `TOut` sem restrição
      compila com o `ToConfirmMessage` padrão, sem aviso. Regra 89.
- [ ] CA-89 — `BksErrorCodes` é `public static class` em `Bks.Engine.Sessions.Results`, com as 35
      constantes da regra 90, nos valores da tabela. Regra 90.
- [ ] CA-90 — Cada constante do C# é o código que a fábrica correspondente produz, conferido por teste;
      as do SQL do motor são conferidas contra o código que a rotina grava. O padrão de
      `DefaultFailureCode` é `BksErrorCodes.TransactionNotCompleted`. Regra 90.
- [ ] CA-91 — O teste de arquitetura não acha literal inteiro de 40000 a 79999 em `src/Bks.Engine/`
      fora de `BksErrorCodes`, detecta o literal plantado e aceita a constante. Regra 91.
- [ ] CA-92 — `PostgreSqlConnection.Of` recusa conexão de outro tipo com `InvalidOperationException`,
      e nenhum cast direto para `PostgreSqlConnection` fica no adaptador. Regra 92.
- [ ] CA-93 — Nenhum `GetAwaiter().GetResult()`, `.Result` ou `.Wait()` sobre tarefa em
      `src/Bks.Engine/`. O schema ilegível devolve `50102`, com o tipo da exceção em
      `bks.exception.type` no span. O cancelamento durante a leitura do schema propaga. Regra 93.
- [ ] CA-94 — A guarda de `ConfigureAwait(false)` passa na árvore, detecta o `await` plantado sem a
      chamada, `await using` inclusive, e aceita o legítimo. Regra 94.
- [ ] CA-95 — `ITransactionBinding<TIn, TOut>` não declara variância. Conferido por reflexão. Regra 95.
- [ ] CA-96 — `ActionMask.Compose` e `SptReply.Translate` não têm parâmetro `bool`; `CatalogEntry`
      está em `Internal/Domain/`, e nenhum tipo de `Internal/Domain/` referencia
      `Bks.Engine.Internal.Ports`. Regra 96.
- [ ] CA-97 — `ActionGateway.CompensateAsync` não tem parâmetro de tipo `Func` nem delegate, e os
      testes de compensação seguem verdes. Regra 97.
- [ ] CA-98 — Nenhum método privado de `BksTransactionalExecutor`, `ActionGateway` e
      `CompleteExecution` tem os nomes antigos da regra 98. Conferido por reflexão. Regra 98.
- [ ] CA-99 — `src/Bks.Engine/` cria uma instância só de `JsonSerializerOptions`, usada pela mensagem,
      pelo tradutor e pelo batimento; o teste do batimento contra o serializador do motor segue verde.
      Regra 99.
- [ ] CA-100 — O `MethodLengthTests` mede todos os métodos de `src/Bks.Engine/`, e nenhum passa de 30
      linhas fora da lista nominal, que está vazia. Regra 100.
- [ ] CA-101 — Nenhum comentário de `tests/Bks.Engine.Tests/` está em inglês. Conferido por inspeção.
      Regra 101.
- [ ] CA-102 — O `ARCHITECTURE.md` do motor cumpre a regra 102, conferido contra o código. Regra 102.
- [ ] CA-103 — O `README.md` do motor cumpre a regra 103. Regra 103.
- [ ] CA-104 — O `ARCHITECTURE.md` e o `README.md` de `app/sql/` trazem os porquês da regra 104.
      Regra 104.
- [ ] CA-105 — A lista aprovada e o `VOCABULARIO.md` batem com a superfície depois da emenda, pelos
      testes de superfície aprovada e de vocabulário. As decisões da fonte e do `50203` têm as notas de
      redação. Regra 105.
- [ ] CA-106 — A recusa `62201` do aluno sai com a origem `Application`. Regra 106.
- [ ] CA-107 — O `ToString()` de `PasswordInput` não contém a senha. Regra 107.
- [ ] CA-108 — A senha errada e a conta inexistente devolvem `62101`, e a `spt` calcula o `crypt` nos
      dois caminhos. Conferido no corpo da `spt` por teste. Regra 108.
- [ ] CA-109 — Nenhuma coluna `confirmed` do exemplo tem `DEFAULT`; o `INSERT` sem `confirmed` falha; o
      `CHECK` de cada tabela recusa a linha inconsistente. Regra 109.
- [ ] CA-110 — O `Program.cs` registra o provedor de data, e a recusa da idade usa a data dele, por
      teste sem host. As sete recusas da regra 110 têm teste. Regra 110.
- [ ] CA-111 — As seis `spt` do exemplo trazem a linha do template, e as três consultas recusam no
      `Execute` com `RAISE`, com o mesmo código de hoje. Regra 111.
- [ ] CA-112 — As duas transações que gravam têm `TValidation` diferente de `TOut`. Regra 112.
- [ ] CA-113 — O `KeyOf` chama `RequestHeaders.Optional`, e a regra do cabeçalho opcional não se
      repete. Regra 113.
- [ ] CA-114 — O teste de conformidade do template roda sobre as seis cópias, e todo corpo do `.http`
      passa no `input_schema` do código que ele chama. Regra 114.
- [ ] CA-115 — Nenhum código de `bks_test` nem da suíte usa a faixa `622xx`. Regra 115.
- [ ] CA-116 — O `Cancel` das `spt` 920 e 930 conclui a chave com o erro do payload e, sem ele, com o
      `60999`. Regra 116.
- [ ] CA-117 — A `spx_idempotency` e a `spx_log_transaction` não comparam estado nem ação com literal,
      e a `spx_idempotency` não tem subconsulta sobre `bks.idempotency`. Os testes de regressão das duas
      seguem verdes. Regras 117 e 118.
- [ ] CA-118 — O `50500` traz `routine` com nome e linha, sem a mensagem do banco; a conformidade com o
      template roda sobre 910, 920 e 930; a guarda de comentário inspeciona o SQL do motor, com os três
      testes de `NF18`. Regras 119 e 120.

## Tasks desta Feature

A ordem, a cobertura de cenários e bordas e o trabalho fora do motor estão em
`specs/tasks/INDEX-transacao-executor.md`.

| ID | Descrição | Método semântico | Tipo | Dependência |
|----|-----------|------------------|------|-------------|
| TASK-059 | Testar as mudanças do esquema | n/a | Teste | nenhuma |
| TASK-060 | Implementar as mudanças do esquema | n/a | Implementação | TASK-059 |
| TASK-061 | Criar as `spt` de teste em `bks_test` | n/a | Setup | TASK-060 |
| TASK-062 | Testar os tipos públicos da execução | n/a | Teste | nenhuma; paralelizável com 059 a 061 |
| TASK-063 | Implementar os tipos públicos da execução | n/a | Implementação | TASK-062 |
| TASK-064 | Testar a composição da transação | n/a | Teste | TASK-063 |
| TASK-065 | Implementar a composição da transação | n/a | Implementação | TASK-064 |
| TASK-066 | Guardar o cabeçalho e a conexão na sessão | n/a | Implementação | nenhuma; paralelizável com 059 a 065 |
| TASK-067 | Testar a entrada de `ExecuteAsync`, a autorização e a chave | n/a | Teste | TASK-065 e TASK-066 |
| TASK-068 | Implementar a entrada de `ExecuteAsync`, a autorização e a chave | n/a | Implementação | TASK-067 |
| TASK-069 | Testar o contrato da mensagem | n/a | Teste | TASK-068 |
| TASK-070 | Implementar o contrato da mensagem, com o `NJsonSchema` | n/a | Implementação | TASK-069 |
| TASK-071 | Testar a `[20]` e o executor | n/a | Teste | TASK-070 |
| TASK-072 | Implementar a `[20]` e o executor | n/a | Implementação | TASK-071 |
| TASK-073 | Testar o adaptador PostgreSQL | n/a | Teste | TASK-072 e TASK-061 |
| TASK-074 | Implementar o adaptador PostgreSQL, com o `Dapper` | n/a | Implementação | TASK-073 |
| TASK-075 | Testar o caminho feliz ponta a ponta | n/a | Teste | TASK-074 |
| TASK-076 | Ligar o caminho feliz ponta a ponta | n/a | Implementação | TASK-075 |
| TASK-077 | Testar a compensação e o desfecho incerto | n/a | Teste | TASK-076 |
| TASK-078 | Implementar a compensação e o desfecho incerto | n/a | Implementação | TASK-077 |
| TASK-079 | Testar a telemetria da execução | n/a | Teste | TASK-078 |
| TASK-080 | Implementar a telemetria da execução | n/a | Implementação | TASK-079 |
| TASK-081 | Testar as metas do parecer NQuantic | n/a | Teste | TASK-080 |
| TASK-082 | Cumprir as metas do parecer NQuantic | n/a | Implementação | TASK-081 |
| TASK-083 | Testar o SQL da API de exemplo | n/a | Teste | TASK-060 e TASK-080 |
| TASK-084 | Implementar as seis transações da API de exemplo | n/a | Implementação | TASK-083 e TASK-078 |
| TASK-085 | Corrigir a regra 5 da especificação de composição e sessão | n/a | Documentação | nenhuma |
| TASK-086 | Documentar a execução | n/a | Documentação | TASK-082, TASK-084 e TASK-085 |
| TASK-087 | Validar a execução de ponta a ponta | n/a | Validação | TASK-086 |

As TASKs da emenda, de 088 em diante, saem com `specs/tasks/INDEX-correcoes-4a.md`, depois do TEST
aprovado.

## Trabalho fora do motor que esta FEAT carrega

- **`210-spx_log_transaction.sql`** muda o `raw_data` do `Confirm`, pela regra 59, e deixa de concluir a
  chave quando ela é nula, pela regra 83, com o teste do esquema.
- **`templates/spt_template.sql` e `samples/910-spt_sample_note.sql`** passam o `p_payload->'error'` à
  etapa 2 do `Cancel`, pela regra 60, com o teste da demonstração. O template ganha também os pontos de
  regra do `Validate` e do `Execute`, lidos do `p_context`, pela regra 82.
- **`200-spx_idempotency.sql`** ganha o `INOUT p_rows`, pela regra 61, com o teste do esquema que cobre a
  rotina.
- **`020-transaction_catalog.sql`** ganha as três colunas e a restrição, pela regra 81, com o teste das
  restrições de tabela.
- **`030-business_log.sql`** passa a aceitar `idempotency_key` nulo, pela regra 83.
- **`BksSession` passa a guardar o cabeçalho, a conexão e a marca de chamada em curso.** É mudança
  interna de `Internal/Session/`.
- **Correção textual a fazer na `FEAT-composicao-e-sessao`**: a regra 5 fala em "leitura do journal".
  O journal saiu, e o que a substitui é a leitura do catálogo e da chave, entregue aqui.
- **Correções do canônico a fazer no próximo `/bks:canonize`**: o CONTEXT diz que o motor conduz o
  "erro antes da compensação". Quem conclui a chave no `Cancel` é a `spx_log_transaction`. O draft do
  JSON Schema passa de 2020-12 a draft-07. O CONTEXT e o PRD passam a ter o executor único, as três
  colunas do catálogo, a regra configurável e o modo da regra no `p_context`.
- **Na emenda de 2026-12-01**: as `spt` 920 e 930 e o template, regras 116 e 119; a `spx_idempotency` e a
  `spx_log_transaction`, regras 117 e 118; o `sql/` da API de exemplo, regras 108, 109 e 111; e as notas
  de redação nas decisões da fonte da `spt` e do `50203`, regra 105.
