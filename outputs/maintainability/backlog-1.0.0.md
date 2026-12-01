# Backlog de melhoria até o 1.0.0

**Siglas.**
- **Documentos e etapas:** FEAT (especificação de funcionalidade); ADR (registro de decisão); F5 (marco de
  fechamento do release); PL/pgSQL (a linguagem de procedure do PostgreSQL).
- **Ações deste backlog:** C1 a C17 são do componente, A1 a A15 da API de exemplo e S1 a S8 do SQL.
- **Dos pareceres:** M01 a M24 são os achados de cada parecer, numerados por aplicação; P07 e PU03 a PU05
  são premissas da rubrica de manutenibilidade.

Classifica cada ação dos três pareceres de 2026-12-01 pelo momento em que ela entra. É a T-05 do plano
`planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md` e a fonte da T-08, a spec da emenda da 4a, e da
T-17, a refatoração do F5.

- **Fontes:**
  - `bks-engine_componente_2026-12-01.html`, nota 58,5;
  - `bks-engine-sample-api_api_2026-12-01.html`, nota 65,0;
  - `bks-sql_sql_2026-12-01.html`, nota 64,5.
- **Estado:** aprovado pelo autor em 2026-12-01, com a C9 no ADR-059 e a S6 no ADR-060.

## O critério

<!-- bks-escrita: ignorar -->

| Classe | Entra quando | Regra |
|---|---|---|
| **antes da 4b** | na emenda da 4a, a T-08 e a T-09 | toca código que a 4b, a 4c ou a 4d vão mudar, ou é padrão que as transações seguintes vão copiar |
| **junto da FEAT** | no `/bks:spec` da FEAT indicada | o código só muda por causa daquela FEAT; refatorar antes seria mexer duas vezes |
| **F5** | na T-17, a refatoração do fechamento, ou na FEAT de publicação e documentação | documentação de release, deploy e pipeline, e o que nenhuma FEAT seguinte toca |
| **fora** | não entra no 1.0.0 | o ganho pede reabrir decisão fechada, o custo supera o ganho, ou é do SQL Server |

<!-- /bks-escrita -->

A classe **junto da FEAT** não estava no plano, que previa três classes. Entrou porque o próprio critério
do plano já a pede: a extração da `[20]` só se paga quando a 4b mexe nela.

**Toda ação segue a régua sem custo** da resposta de 2026-12-01: sem perda de desempenho, sem gasto de
memória a mais, sem abstração nova e sem paradigma novo. Onde a ação escrita no parecer cobraria um preço,
a coluna "Forma" diz como fazer sem ele.

---

## Componente, `bks-engine`

<!-- bks-escrita: ignorar -->

| # | Ação | Achados | Classe | Motivo | Forma |
|---|---|---|---|---|---|
| C1 | Emenda da 4a: compensar a exceção depois do `Execute`; causa `50203`; `BksErrorOrigin.Application`; fonte da `spt`; `From<T>`; os testes que faltam; o `MethodLengthTests` sobre a árvore inteira | M01, M02, M03, M04, M19, M11 | antes da 4b | é a própria emenda; o M01 é o único achado de severidade Alta | a fonte da `spt` por método de fábrica `internal` nomeado, e não por sobrecarga do construtor: com cinco argumentos, o compilador escolheria a sobrecarga sem aviso. Cumpre o ADR-056 e muda a forma; ver § Para a T-08 |
| C2 | Trocar os `bool` de `ActionMask.Compose` e `SptReply.Translate` pela `CatalogEntry` | M06 · PU05 | antes da 4b | a 4c, com o pendente, e a 4d, com os modos, passam por esses dois pontos | um parâmetro a menos e nenhum tipo novo |
| C3 | `SchemaReader` assíncrono, com token e com o tipo da exceção no span | M05 · P07 | antes da 4b | a avaliação da 4d e toda rota nova passam pelo contrato; tira o bloqueio síncrono do caminho da requisição | melhora o desempenho |
| C4 | `ConfigureAwait(false)` em todo `await`, com guarda de arquitetura; tirar o `in` de `ITransactionBinding` | M22, M14 | antes da 4b | com a guarda pronta, cada `await` novo da 4b à 4d já nasce conferido | melhora o desempenho; a guarda é só um teste |
| C5 | Compensação em sequência, sem `Func` de ordem superior | M09 | antes da 4b | a 4c compensa na decisão da pendente e no estorno | tira a alocação de closure e de delegate |
| C6 | Renomear os métodos privados com nome de estado | M20 | antes da 4b | os métodos estão no `BksTransactionalExecutor`, no `ActionGateway` e no `CompleteExecution`, que as três FEATs mudam | — |
| C7 | Comentários da suíte em português | M24, a parte do K-81 | antes da 4b | é regra global do autor; os testes da 4b em diante copiam o que encontram | mecânico, 151 linhas |
| C8 | Códigos nas fábricas de erro; `PostgreSqlConnection.Of` com guarda | M18 | antes da 4b | a 4b e a 4c criam os códigos que ainda não têm número | — |
| C9 | `BksErrorCodes` público, antes do 1.0.0 | M07 | antes da 4b, **com ADR** | os códigos novos da 4b à 4d nasceriam como literais, e expor depois do 1.0.0 é mudança de superfície | constantes, sem custo em execução; amplia a superfície e por isso pede ADR. **Decisão do autor** |
| C10 | `ARCHITECTURE.md` corrigido: a contagem de saltos, a causa `Business` revogada e a XML doc fora do lugar; `README.md` sem o aviso de estado e com a seção Stack completa | M12, M08 | antes da 4b | a emenda reescreve esses mesmos trechos, e README e ARCHITECTURE são item de DoD | — |
| C11 | Extrair a etapa `[20]` do `CompleteExecution` | M10 | junto da 4b | a 4b reescreve a `[20]`; extrair antes seria mexer duas vezes | é a única ação que acrescenta estrutura; o caminho tem 6 saltos, e o teto do ADR-039 é 7 |
| C12 | Uma fonte de telemetria, um gravador do evento de erro e um reportável; uma instância só de `JsonSerializerOptions` | M16, M17 | a parte da telemetria junto da FEAT de telemetria; a das `JsonSerializerOptions` antes da 4b | a FEAT de telemetria reescreve a `SessionTelemetry` e a `TransactionTelemetry`; as opções de JSON custam a cada serialização | a instância única melhora o desempenho |
| C13 | Decidir a `IInFlightMark`, que tem uma implementação e nenhum dublê | M23 | junto da 4b | a 4b trata a execução em andamento, e ali se vê se a interface tem segundo uso | se não tiver, a interface sai: menos abstração |
| C14 | `CHANGELOG.md` com `[Unreleased]` | M13 | F5 | pertence ao pacote documental do release | — |
| C15 | Nomes de teste em três partes | M24, a parte do K-70 | F5, só para os testes antigos | são 198 renomeações sem ganho de comportamento; os testes novos, da 4b em diante, já nascem no padrão | — |
| C16 | Unificar a escolha do banco | M21 | fora | só faz diferença com o SQL Server, que vem depois do 1.0.0, como minor | entra na fase do SQL Server |
| C17 | Passagens finas do caminho | M15 | fora | o caminho está no teto decidido no ADR-039 §10; o achado só protege esse teto | — |

<!-- /bks-escrita -->

## API de exemplo, `bks-engine-sample-api`

<!-- bks-escrita: ignorar -->

| # | Ação | Achados | Classe | Motivo | Forma |
|---|---|---|---|---|---|
| A1 | Trocar `Engine` por `Application` em `StudentExecutor.cs:26` | M02 · PU03 | antes da 4b | faz parte da emenda; depende do valor novo no motor, a C1 | — |
| A2 | `PasswordInput` como `sealed class`, sem `ToString` que imprima a senha | M15 | antes da 4b | é segurança: o `ToString` do `record` vaza a senha | — |
| A3 | `crypt` contra um hash fixo quando a conta não existe | M17 | antes da 4b | é segurança: a diferença de tempo revela se a conta existe | custa um hash por tentativa inválida, de propósito; a razão vai ao ARCHITECTURE do exemplo |
| A4 | Tirar os `DEFAULT` de `confirmed`, gravar o valor explícito e pôr o `CHECK` | M16 | antes da 4b | as três transações que faltam, na 4c, copiam o esquema das que já existem | o `CHECK` custa uma comparação por `INSERT` |
| A5 | Provedor de data de referência registrado no `Program.cs`; README alinhado; testes das sete recusas | M18, M08, M07 | antes da 4b | a 4c copia o executor; o relógio injetado permite testar a regra da idade sem host | — |
| A6 | Devolver às seis `spt` a linha do template e recusar com `RAISE` nas três consultas | M06, M03 | antes da 4b | a 4c escreve três `spt` novas a partir destas | — |
| A7 | Tipo de validação próprio nas duas transações que gravam; `summary` nas consultas | M01 | antes da 4b | é padrão que a 4c copia | — |
| A8 | `KeyOf` usando `RequestHeaders.Optional` | M13 | antes da 4b | a 4b mexe na leitura do `Idempotency-Key`, para o reenvio e o cache | — |
| A9 | `[Theory]` do template sobre as seis cópias; corpos do `.http` conferidos contra o `input_schema` | M05, M04 | antes da 4b | o mesmo teste pega as `spt` novas da 4c; é par da S5 | só teste |
| A10 | Mover os códigos `622xx` do `bks_test` para fora da faixa do exemplo | M14 | antes da 4b | os testes da 4b à 4d usam o `bks_test`, e o conflito cresceria | — |
| A11 | `ARCHITECTURE.md` curto do exemplo, com a razão do M17 | M19 | F5 | pertence ao pacote documental | — |
| A12 | README: coluna da `spt`, recusa `62203`, remoção e evolução do `sql/`, rotas sem autorização | M09, M10, M21 | F5 | pertence ao pacote documental | — |
| A13 | `sealed record` para o corpo da recusa | M12 | F5 | nenhuma FEAT seguinte toca a `FailureResults` | — |
| A14 | `Trait` de integração nas classes de teste | M20 | F5, **com decisão** | depende de rever o ADR-049 item 8, que manda provar o esquema no `dotnet test`; o lugar é a pipeline da FEAT de publicação | — |
| A15 | Abstrair os envelopes e executores repetidos | M11 | fora | a repetição é imposta pelo motor, pelo ADR-054; abstrair no exemplo esconderia o uso que ele existe para mostrar | registrar a lacuna da superfície no parecer, como já está |

<!-- /bks-escrita -->

## SQL do motor, `bks-sql`

<!-- bks-escrita: ignorar -->

| # | Ação | Achados | Classe | Motivo | Forma |
|---|---|---|---|---|---|
| S1 | Alinhar a etapa 2 do `Cancel` das `spt` 920 e 930 ao template, com teste do erro na chave | M01, M14 · PU04 | antes da 4b | sem isso o `50203` da emenda se perde no exemplo; a 4c usa a 920 no estorno | — |
| S2 | Constantes nomeadas para os estados da chave e para o `Cancel`; tirar o `p_rows` lido e não usado | M03, M10 | antes da 4b | a 4b muda a `spx_idempotency`, e a 4c, a `spx_log_transaction` | `CONSTANT` em PL/pgSQL não custa nada em execução |
| S3 | Reorganizar a `spx_log_transaction` por transição, com marca de bloco, e tirar a subconsulta da `spx_idempotency` | M04 | antes da 4b, com teste de regressão antes | a 4c acrescenta transições a essa procedure | dentro da própria procedure, um bloco por transição; **sem função PL/pgSQL nova** no caminho quente do log. Se a mescla do `output` precisar sair, que seja função `LANGUAGE sql` simples, que o planner embute |
| S4 | Teste de conformidade das `spt` com os blocos de contrato do template; o `50500` passa a levar o nome da rotina | M02, M11 | antes da 4b | a 4c escreve `spt` novas a partir do template | só teste e uma linha do template |
| S5 | Guarda de comentário também sobre o SQL | M16 | antes da 4b | a 4c acrescenta SQL | só teste |
| S6 | Decidir e registrar a integridade entre a chave e a trilha; levar os dois porquês da TASK-053 ao `ARCHITECTURE.md` | M15, M13 | antes da 4b, **com ADR** | a 4b muda a chave e a trilha | registrar a decisão de não ter FK, com o risco da chave reusada. A FK cobraria uma busca no índice a cada `INSERT` na trilha e travaria o pai no `DELETE`. **Decisão do autor** |
| S7 | Fechar o deploy: `verify.sql` por assinatura e coluna; nome único da migração e o caminho da base nova no README; `install.sql`; parágrafo do rollback; tirar o `DROP` da assinatura nunca publicada | M05, M06, M07, M08, M09 | F5 | pertence à FEAT de publicação: o artefato de scripts e a pipeline | — |
| S8 | Função para montar o erro `jsonb` | M12 | fora | `jsonb_build_object` já é uma linha; uma função PL/pgSQL acrescentaria uma chamada por erro e mais um objeto de banco | registrar o porquê no `ARCHITECTURE.md`, junto da S6 |

<!-- /bks-escrita -->

---

## Fora, sem ação

As "Decisões registradas que merecem revisão" dos três pareceres não entram: cada uma pede reabrir um ADR
fechado, e nenhuma é necessária para a meta de 85. Seguem nos pareceres para uma decisão futura.

O mesmo vale para os eixos que não sobem sem quebra de paradigma:
- o caminho do componente, que já está no teto de sete saltos fixado para o motor;
- o custo de uma transação nova na API de exemplo, 11 arquivos, que vem da base de executor com a regra
  abstrata;
- a cópia do esqueleto da `spt` no SQL, que é própria do PL/pgSQL.

> Decisões de origem: o teto de saltos é o ADR-039 §10; a regra abstrata do executor, o ADR-054 item 1.

## Para a T-08

A spec da emenda precisa fechar dois pontos que os pareceres levantaram nos ADRs de 2026-12-01:

1. **Onde o log guarda o `50203`.** A decisão diz que o log grava o código da causa do cancelamento, mas o
   `bks.business_log` não tem coluna de erro; o código só chega lá dentro de `info_cancel.input`. A FEAT
   deve dizer onde o código fica e, se preciso, a decisão ganha uma nota de redação.
2. **Como a fonte da `spt` chega ao erro.** A decisão é passar a fonte por um caminho `internal`. A
   proposta é que esse caminho seja um método de fábrica nomeado, e não uma sobrecarga do construtor
   público, que já aceita dois `string` opcionais. A decisão não muda, só a forma; a FEAT registra a
   escolha.

> Decisões de origem: o código do cancelamento é o ADR-057; a fonte da `spt`, o ADR-056.

## Resumo

<!-- bks-escrita: ignorar -->

| Aplicação | Antes da 4b | Junto da FEAT | F5 | Fora |
|---|---|---|---|---|
| `bks-engine` | C1 a C10, e a parte de JSON da C12 | C11, C12 na telemetria, C13 | C14, C15 | C16, C17 |
| `bks-engine-sample-api` | A1 a A10 | — | A11 a A14 | A15 |
| `bks-sql` | S1 a S6 | — | S7 | S8 |

<!-- /bks-escrita -->

As duas ações que pediam decisão já a têm: a **C9**, `BksErrorCodes` público, no ADR-059, e a **S6**, a
integridade entre a chave e a trilha, no ADR-060.

Os pareceres projetam as notas assim:
- **Componente:** chega a 85 com as ações 1 a 8 do plano dele. Todas estão em "antes da 4b", exceto a
  parte de telemetria da C12.
- **API de exemplo:** chega a 86,0 com as ações 1 a 8 do plano dela, todas em "antes da 4b".
- **SQL:** chega a 86,5 com as ações 1 a 6 do plano dele. Só a ação 3, o deploy, a S7, fica para o F5.

São projeções do avaliador. Quem confirma é a T-21.
