---
relacionada: [ADR-040, ADR-041, ADR-048, ADR-049, ADR-053, ADR-054, ADR-019, ADR-030, ADR-059]
---
# FEAT-idempotencia-replay-cache

- **Bounded Context:** Execução de transação, na etapa da chave de idempotência: o reenvio de uma chave
  já usada e o cache que o consumidor põe na frente do banco
- **Status:** Concluída em 2026-12-03, pelas TASKs 106 a 117, com build sem cache com `0 Aviso(s) · 0 Erro(s)` e `total: 711 · falhou: 0 · concluído com êxito: 711 · ignorados: 0`. Aprovada em 2026-12-02, com o ponto do código de outra transação decidido pelo autor (regra 39)
- **Projeto:** bks-motor-sdk
- **Marco do PRD (documento de requisitos do produto):** `F2`. É a parte 4b da FEAT (especificação de
  feature) de transação: depois da execução com compensação, já entregue, e antes da parte de executar
  agora e decidir depois.
- **Baseado em:** `docs/canonical/PRD-bks-motor-sdk.md` (v14), `docs/canonical/CONTEXT.md` (v24), o
  backlog aprovado `outputs/maintainability/backlog-1.0.0.md` (ações `C11` e `C13`) e as decisões do autor
  de 2026-12-02.
- **Padrão de implementação:** `[TXC]` no pipeline de `ExecuteAsync`: o contexto da transação (TXC)
  chega à etapa da chave já montado, e a etapa devolve "segue" ou a resposta pronta.
- **Depende de:** a FEAT de transação na parte do executor e da compensação, concluída com a emenda
- **Criado:** 2026-12-02

---

## Objetivo

Hoje, quando o cliente reenvia uma chave de idempotência já usada, o motor recusa com `40008`. Ao fim
desta FEAT, o reenvio devolve a resposta da primeira chamada, igual e sem marca, e não executa nada.
Enquanto a primeira chamada ainda roda, o reenvio ouve "ainda em execução", com `40010`.

O consumidor pode pôr um cache na frente do banco. O motor consulta o cache antes do banco e nunca grava
nele. Quem aquece o cache é um mecanismo do consumidor. Se o cache cai, o motor segue pelo banco; se
o cache foi declarado crítico, recusa antes de executar, com `50301`.

Quem usa é o time que escreve a API ou o Worker sobre o motor. O ganho aparece no retry em massa: o
reenvio para na etapa da chave, sem passar pelo executor nem pela `spt`.

Cobre do PRD:

- comportamento: `R66`, `R67`, `R68` na parte do reenvio, `R104` e `R131` na parte do reenvio, `R105`,
  `R115`;
- forma .NET: `RN39`, e `RN17` na parte do cache;
- cenários: 3 e 16.

> *Decisão: a idempotência é do motor, no banco, ligada por código no catálogo, com um cache opcional que o motor só lê (ADR-040, ADR-054).*

> *Decisão: o reenvio devolve o resultado da primeira execução sem marca; o reenvio aparece só na telemetria (ADR-048).*

---

## Regras de negócio

### O que a chave guarda e o que o log guarda

1. **A chave e o log respondem perguntas diferentes.** O log responde em que ponto a transação está.
   Cada ação chega à `spt` com o estado que a transação precisa ter e o estado que passa a ter, e
   confirmar ou cancelar depois é conferido por ali. A chave de idempotência responde só o que a chamada
   com aquela chave devolveu. Nenhum estado novo entra na chave nem no log. *(autor, 2026-12-02)*
2. A chave fica "em andamento" enquanto a chamada roda e, no fim da chamada, guarda o resultado final
   dela. Na chamada que valida, executa e confirma, cancelando se der erro, a chave termina sempre
   concluída, com sucesso ou com erro.
3. Na chamada que só executa, ou valida e executa, a chave termina "aguardando decisão". Para a chave,
   é o resultado normal de uma chamada que terminou, e o resultado é o número da transação. Esse
   caminho é da parte de executar agora e decidir depois. **Nesta FEAT**, a chave "aguardando decisão"
   recusa como "ainda em execução", com `40010`. Quando aquela parte for construída, ela troca a recusa
   pela devolução do número da transação. *(autor, 2026-12-02)*
4. Confirmar e cancelar depois não usam a chave. A repetição deles é conferida pelo log. Validar sozinho
   não registra nada e não tem reenvio a controlar.

### A etapa da chave

5. A etapa da chave roda só no código com `uses_idempotency` no catálogo, depois do contrato e antes do
   executor, como hoje. O código sem idempotência não consulta nem grava a chave, nem o cache.
6. A etapa consulta o cache, quando há cache registrado; sem resposta do cache, consulta o banco pela
   `bks.fcn_idempotency`. Conforme o desfecho:

   | Desfecho | O que a etapa faz |
   |---|---|
   | chave ausente | pede o estado "em andamento" e segue para o executor, como hoje |
   | concluída com sucesso | devolve o sucesso da primeira chamada e encerra |
   | concluída com erro | devolve o erro da primeira chamada e encerra |
   | em andamento | recusa com `40010` e encerra |
   | aguardando decisão | recusa com `40010` e encerra (regra 3) |

7. **O reenvio não chama o executor, não chama a `spt` e não grava nada:** nem log, nem chave, nem
   trilha. A autorização, o catálogo e o contrato da entrada rodam antes, como em toda chamada.
8. A corrida continua com `40008`. Duas chamadas leem a chave ausente ao mesmo tempo; a que pede o
   "em andamento" depois recebe zero linhas e é recusada com `40008`. O `40008` fica para este caso e para a chave usada
   por outro código de transação (regra 39). *(autor, 2026-12-02)*
9. O tempo limite no `Execute` ou no `Confirm` deixa a chave "em andamento", sem compensar, como hoje. O
   reenvio dessa chave recebe `40010` até a recuperação apurar o desfecho pelo log.

### A resposta do reenvio

10. **O sucesso reenviado é o mesmo sucesso.** O motor lê os dados brutos que a chave guardou, a saída
    da `spt` que a primeira chamada recebeu, e os desserializa no `TOut` com as opções de JSON do motor.
    O `TransactionId` vem da chave. O resultado não leva marca de reenvio: `BksResult<T>` continua sem
    `IsReplay`.
11. O sucesso reenviado **não** é conferido de novo contra o `output_schema` do catálogo: os dados
    brutos já passaram por ele na primeira chamada. Dados brutos que não desserializam no `TOut`
    recusam com `50106`, retorno fora do contrato. *(autor, 2026-12-02)*
12. **O erro reenviado é igual à primeira resposta.** O motor recompõe o `BksError` gravado na chave,
    com natureza, código, mensagem, fonte e origem, e acrescenta o par reportável padrão pela mesma
    regra da primeira chamada: só quando nenhum erro é de natureza `Business`. O `TransactionId` vem
    da chave, quando ela tem um. *(autor, 2026-12-02)*
13. A chave guarda um erro só, o primeiro da coleção. Quando a primeira resposta trazia mais de um erro
    além do reportável, o reenvio devolve o primeiro e o reportável. É limite do armazenamento: a
    coluna `error` guarda um objeto, e esta FEAT não a muda.
14. Para o erro ser recomposto com a origem, **o erro gravado passa a levar `origin`**: no
    `FailAsync` da chave e na causa que o `ToCancelMessage` padrão manda ao `Cancel`. O erro gravado
    sem `origin`, de linha anterior a esta FEAT, recompõe com a origem `Engine`.
15. Reenviar a chave de uma transação cancelada devolve o erro gravado no cancelamento, não o
    `TransactionId` sozinho. É o caso da regra 12: o `Cancel` concluiu a chave com erro.

### O cache

16. O cache é a porta pública `IBksIdempotencyCache`, em `Bks.Engine.Extensibility`, com uma operação:

    ```csharp
    Task<BksResult<BksIdempotencyEntry?>> FindAsync(BksIdempotencyLookup lookup, CancellationToken ct);
    ```

    - sucesso com entrada: achou a chave, concluída com sucesso ou com erro;
    - sucesso com `null`: não tem a chave; o motor vai ao banco;
    - falha: o cache está fora do ar. Exceção lançada pelo cache conta como falha, exceto o
      cancelamento da chamada, que segue sendo relançado. *(autor, 2026-12-02)*
17. `BksIdempotencyLookup` traz o que identifica a chave: `TenantId`, `Channel`, `IdempotencyKey` e
    `TransactionCode`. É `sealed record`, com construtor público que recusa argumento nulo. O motor
    monta a consulta de cada chamada e nunca aceita uma vinda de fora; o construtor público serve a
    quem testa o próprio cache. *(autor, 2026-12-03)*
18. `BksIdempotencyEntry` só expressa desfecho final, por duas fábricas: `Succeeded(long? transactionId,
    string rawData)` e `Failed(long? transactionId, BksError error)`. Não há como o cache responder
    "em andamento" nem "aguardando decisão": esses estados vão sempre ao banco. `rawData` é o texto JSON
    dos dados brutos, o mesmo que a chave guarda.
19. O motor **nunca grava no cache**. Não há operação de escrita na porta.
20. O cache é registrado por `AddBksIdempotencyCache<TCache>(bool critical = false)`, em
    `BksEngineServiceCollectionExtensions`. Registrar duas vezes é falha de composição, com
    `BksCompositionException`. Sem registro, a etapa vai direto ao banco.
21. **Cache não crítico que falha:** a etapa segue pelo banco, e a resposta é a mesma que o banco daria.
    A falha vai à telemetria.
22. **Cache crítico que falha:** a etapa recusa antes de executar, com `50301`, natureza
    `Infrastructure`, origem `Engine`, mais o par reportável. A chave não é tocada.
23. O contrato do cache, que a suíte de conformidade confere, é este: o cache pode esquecer uma chave,
    nunca responder diferente do banco. O sucesso gravado muda uma vez, quando o estorno automático do
    pós-processamento crítico leva a chave a erro. Acompanhar essa mudança é de quem aquece o cache.

### A suíte de conformidade

24. A suíte é código-fonte, uma classe base abstrata `IdempotencyCacheConformance` em
    `tests/Bks.Engine.Tests/Contracts/`. Quem escreve o adapter copia a classe para a própria suíte,
    herda dela e implementa três membros: criar o cache, aquecer uma entrada e derrubar o cache.
25. Os casos da suíte: chave ausente devolve sucesso com `null`; a entrada de sucesso aquecida volta com
    os mesmos dados brutos e o mesmo `TransactionId`; a entrada de erro aquecida volta com o mesmo
    erro; tenant, canal, chave ou código de transação diferentes não acham a entrada; o cache derrubado devolve falha e não
    lança exceção.
26. A suíte do motor roda a conformidade contra um cache em memória de teste, para provar que a classe
    base compila e passa.

### Forma interna

27. **A etapa da chave sai do `CompleteExecution`** para um tipo interno próprio, em `Internal/Pipeline/`,
    que faz a consulta ao cache e ao banco, o pedido do "em andamento" e a montagem do reenvio. O
    `CompleteExecution` só a chama. O caminho de execução segue com sete saltos ou menos, e a tabela
    de saltos do `ARCHITECTURE.md` é atualizada. *(backlog, ação `C11`)*
28. **A interface `IInFlightMark` sai.** Ela marca a chamada em curso da sessão, contra o uso
    concorrente, recusado com `40009`. Isso não tem relação com a chave "em andamento", que é estado no
    banco. A interface tem uma implementação e nenhum dublê, e esta FEAT não lhe dá segundo uso. O
    `CompleteExecution` passa a receber a marca da sessão sem interface. *(backlog, ação `C13`)*
29. A leitura da chave no banco passa a devolver o desfecho completo: o estado, o `TransactionId`, os
    dados brutos e o erro, já lidos pela `bks.fcn_idempotency`. Hoje ela devolve só o estado.

### Erros

| Código | Natureza | Constante em `BksErrorCodes` | Quando |
|---|---|---|---|
| `40008` | `Contract` | `IdempotencyKeyAlreadyRegistered` | a corrida no pedido do "em andamento" (regra 8) e a chave de outro código de transação (regra 39) |
| `40010` | `Contract` | `ExecutionInProgress` | a chave está em andamento ou aguardando decisão |
| `50301` | `Infrastructure` | `CriticalIdempotencyCacheFailed` | o cache crítico falhou |

30. Os dois códigos novos nascem como constantes em `BksErrorCodes`, com a tabela de códigos do
    `ARCHITECTURE.md` e o `VOCABULARIO.md`. A guarda de número solto continua valendo.

### Telemetria

31. O span `bks.idempotency.check` ganha dois atributos:
    - `bks.idempotency.cache.outcome`: `hit`, `miss` ou `failed`, só quando há cache registrado;
    - `bks.idempotency.replay`: `true` quando a resposta é de uma chamada anterior, venha do cache ou do
      banco. *(autor, 2026-12-02)*
32. A falha do cache vai ao span como evento com o tipo da exceção ou o código do erro, **sem a
    mensagem**: a mensagem de um cliente de cache pode trazer endereço e credencial.
33. Os nomes dos atributos e dos valores são constantes em `BksDiagnostics`.

### API de exemplo

34. A API de exemplo ganha um cache em memória, `InMemoryIdempotencyCache`, **desligado por padrão**,
    ligado por configuração (`Sample:IdempotencyCache:Enabled`).
35. Quem aquece é o próprio exemplo: depois do `ExecuteAsync` de uma transação com chave, o endpoint grava
    no cache o desfecho final que recebeu. É o mecanismo do consumidor, fora do motor. O exemplo grava só
    o sucesso: o endpoint não distingue o erro que concluiu a chave do que a deixou em andamento, e
    gravar esse erro faria o cache divergir do banco (regra 23). *(TASK-115, 2026-12-03)*
36. O `.http` ganha o reenvio da mesma chave nas duas transações que gravam, cadastrar aluno e cadastrar
    médico. O README do exemplo explica como ligar o cache e o que cada reenvio exercita.

### O que já está implementado continua valendo

37. **A suíte atual continua verde.** Os 644 testes passam, exceto os dois que fixam o `40008` no
    reenvio, que são reescritos para o comportamento novo:
    - `HappyPathTests.KeyAlreadyRegistered_Returns40008_AndLeavesEverythingAsItWas` passa a provar o
      reenvio do sucesso;
    - `UncertainOutcomeTests.ResendAfterTheConfirmTimeout_Returns40008_AndTheKeyStaysAt1` passa a
      esperar `40010`.

    O teste de corrida sincronizado em `KeyRaceTests` continua com `40008`. O das cem rodadas, sem
    sincronia, confere uma execução só por chave, porque a segunda chamada pode cair na regra 9 ou no
    reenvio. *(TASK-113, 2026-12-03)*
38. Nada muda no executor, na compensação, na consulta, no catálogo, no contrato, na sessão, nas
    tabelas ou nas procedures. No SQL, só a `bks.fcn_idempotency` muda (regra 39). O código sem
    idempotência segue exatamente como hoje.

### A chave usada por outro código de transação

39. **A chave já usada por outro código de transação recusa com `40008`**, sem devolver nada da
    outra transação. A `bks.fcn_idempotency` passa a devolver também o `transaction_code` da chave, e a
    etapa compara com o código da chamada antes de montar o reenvio. A chave em andamento de outro
    código também recebe `40008`, não `40010`. *(autor, 2026-12-02)*
40. A função muda no próprio script, `functions/100-fcn_idempotency.sql`, e não por migração:
    `migrations/` segue vazia no 1.0.0, porque nenhum schema foi publicado. O retorno muda de forma, e
    o script passa a remover a função antes de criá-la, porque `CREATE OR REPLACE` não troca o tipo de
    retorno. O teste do esquema SQL que confere a função é atualizado.
41. O cache acha a entrada pela consulta inteira, com o código de transação. A chave de outro código
    não acha entrada no cache, vai ao banco e cai na regra 39.

### Quem responde pela chave

42. **A chave é de responsabilidade de quem a gera e a encaminha ao motor.** Cabe a quem a gera fazê-la
    imprevisível e própria de quem a usa. O motor só registra e confere a chave, e com isso pode usar o
    cache. A chave não guarda o usuário: o reenvio da mesma chave por outro usuário do mesmo canal
    devolve a resposta da primeira chamada, depois de a autorização liberar o código. O README do motor
    diz isso a quem consome. *(autor, 2026-12-02, depois de a revisão de segurança apontar o reenvio entre
    usuários)*

---

## Entidades e tipos

| Tipo | Onde | Forma |
|---|---|---|
| `IBksIdempotencyCache` | `Bks.Engine.Extensibility` | interface pública, uma operação `FindAsync` |
| `BksIdempotencyLookup` | `Bks.Engine.Extensibility` | `sealed record`, construtor público com os quatro campos |
| `BksIdempotencyEntry` | `Bks.Engine.Extensibility` | `sealed record`, duas fábricas, `IsSuccess`, `TransactionId`, `RawData`, `Error` |
| `AddBksIdempotencyCache<TCache>(bool critical = false)` | `Bks.Engine.Hosting` | extensão de `IServiceCollection` |
| `BksErrorCodes.ExecutionInProgress`, `CriticalIdempotencyCacheFailed` | `Bks.Engine.Sessions.Results` | constantes |
| `BksDiagnostics` | `Bks.Engine.Diagnostics` | os nomes da regra 31 |
| etapa da chave | `Internal/Pipeline/` | `internal sealed class` |
| desfecho da chave | `Internal/Ports/` | `internal sealed record` com estado, `TransactionId`, dados brutos e erro |

Toda mudança de superfície pública entra na lista aprovada em `PublicApi/` e no `VOCABULARIO.md`,
que muda o `IBksIdempotencyCache` de "planejado" para "entregue".

---

## Operações e pipeline

```
ExecuteAsync
  ├── registro, uso concorrente, autorização, catálogo, chave, contexto, contrato    (sem mudança)
  ├── [20] etapa da chave            só com uses_idempotency
  │     ├── cache registrado? FindAsync
  │     │     ├── entrada        → reenvio (regras 10 a 12)          encerra
  │     │     ├── null           → banco
  │     │     └── falha          → crítico: 50301, encerra · não crítico: banco
  │     └── banco: fcn_idempotency
  │           ├── outro código   → 40008                                encerra
  │           ├── ausente        → pede "em andamento" (0 linhas: 40008) → segue
  │           ├── sucesso / erro → reenvio                              encerra
  │           └── em andamento / aguardando decisão → 40010             encerra
  └── [40] executor                  (sem mudança)
```

---

## Integrações

Nenhuma integração nova. O cache é do consumidor, atrás da porta. Nenhum pacote NuGet novo.

---

## Fora de escopo

- Devolver o número da transação na chave "aguardando decisão": entra com a parte de executar agora e
  decidir depois.
- Recuperação, decisão repetida e estorno.
- Gravar mais de um erro na chave (regra 13).
- Escrita no cache pelo motor, invalidação ou tempo de vida da entrada: são do consumidor.
- Um adapter de cache distribuído no pacote: o motor não referencia `IDistributedCache` nem Redis.

---

## Critérios de aceite (verificáveis — viram goals do LOOP-4)

**Reenvio**

- **CA-01** Uma transação que grava confirma; o reenvio da mesma chave devolve sucesso com o mesmo
  `TOut` e o mesmo `TransactionId`; o log, a chave e a trilha ficam com as mesmas linhas de antes do
  reenvio; nenhuma `spt` é chamada.
- **CA-02** Uma transação recusada pela `spt` no `Execute`; o reenvio devolve o mesmo erro, com natureza,
  código, mensagem, fonte e origem, mais o reportável pela mesma regra.
- **CA-03** Uma transação compensada pelo `Cancel`; o reenvio devolve o erro da causa gravado no
  cancelamento.
- **CA-04** Chave em andamento, por tempo limite no `Confirm`; o reenvio devolve `40010`, e a chave
  segue em 1.
- **CA-05** Chave em "aguardando decisão", gravada à mão no banco; o reenvio devolve `40010`.
- **CA-06** Corrida: duas sessões leem a chave ausente; uma confirma, a outra recebe `40008`.
- **CA-07** Dados brutos que não desserializam no `TOut` devolvem `50106`.
- **CA-08** O resultado do reenvio é indistinguível do da primeira chamada pela superfície pública.
- **CA-09** Erro gravado sem `origin` recompõe com `Engine`.
- **CA-10** O `FailAsync` e o `ToCancelMessage` padrão gravam o `origin`.
- **CA-30** A chave concluída por cadastrar aluno, reenviada em cadastrar médico, devolve `40008`; nada
  é gravado, e nenhuma `spt` é chamada. O mesmo vale com a chave em andamento.
- **CA-31** A `bks.fcn_idempotency` devolve o `transaction_code` da chave, e nulo na chave ausente.

**Cache**

- **CA-11** Cache aquecido com o sucesso: o reenvio devolve o mesmo resultado sem consultar o banco.
- **CA-12** Cache sem a chave: o reenvio vai ao banco e devolve o resultado do banco.
- **CA-13** Cache não crítico fora do ar: o reenvio devolve o mesmo resultado pelo banco, e o span tem
  `bks.idempotency.cache.outcome = failed`.
- **CA-14** Cache crítico fora do ar: a chamada devolve `50301` e o reportável, sem chamar a `spt` e
  sem tocar a chave.
- **CA-15** Cache que lança exceção conta como fora do ar; cancelamento da chamada é relançado.
- **CA-16** Chave em andamento vai sempre ao banco, mesmo com cache registrado.
- **CA-17** O motor nunca grava no cache: o cache de teste registra zero escritas em todo o fluxo.
- **CA-18** Registrar o cache duas vezes falha com `BksCompositionException`.
- **CA-19** Código sem `uses_idempotency` não consulta o cache.

**Conformidade e telemetria**

- **CA-20** A classe `IdempotencyCacheConformance` roda verde contra o cache em memória de teste.
- **CA-21** O span `bks.idempotency.check` leva `bks.idempotency.replay = true` no reenvio, pelo cache
  e pelo banco, e não o leva na primeira chamada.
- **CA-22** `bks.idempotency.cache.outcome` vale `hit`, `miss` ou `failed` conforme o caso, e não
  aparece sem cache registrado.
- **CA-23** Nenhum span leva a mensagem da exceção do cache.

**Forma, exemplo e regressão**

- **CA-24** A etapa da chave é tipo próprio; o `CompleteExecution` não consulta chave nem cache; o
  caminho tem sete saltos ou menos, conferido pelo teste de saltos.
- **CA-25** `IInFlightMark` não existe; o uso concorrente da sessão segue recusado com `40009`.
- **CA-26** A lista aprovada da superfície pública tem os tipos novos e nada além deles.
- **CA-27** A API de exemplo sobe com o cache desligado por padrão; ligado, o reenvio de cadastrar
  aluno é respondido pelo cache.
- **CA-28** `dotnet build` com `0 Aviso(s) · 0 Erro(s)`; `dotnet test` verde, com os 644 testes
  anteriores passando, menos os dois reescritos pela regra 37.
- **CA-29** `README.md` e `ARCHITECTURE.md` do motor e o README do exemplo descrevem o reenvio, o cache,
  os códigos novos e a telemetria.
