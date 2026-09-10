# Steps e actions — os dois eixos do motor

Assunto: o que os steps são e para que servem, o que as actions são e para que servem, e por que os
dois eixos não se confundem. Esta nota é a explicação do autor sobre a intenção de uso do motor;
onde ela detalha algo que o material canônico só nomeia, é ela a fonte.

## Estado em 2026-09-10

### 1. Os dois eixos, em uma frase [AUTOR]

| Eixo | Onde vive | Para que serve |
|---|---|---|
| **Steps** | camada de aplicação, em C# | uniformizar e ordenar a construção de um fluxo transacional; é onde a regra de negócio do consumidor roda |
| **Actions** | banco, na `spt` | relação direta de como o fluxo é entendido pelo banco: pernas de persistência, confirmação, cancelamento |

Steps padronizam **como se constrói**. Actions descrevem **o que se persiste**. O motor oferece os
dois; não amarra um ao outro em nome do consumidor.

### 2. Steps — padronização do fluxo [AUTOR]

Os steps são a maneira de uniformizar a construção de um fluxo transacional. O motor já entrega o
esqueleto — pré-processamento, processamento e pós-processamento — e acrescenta dois steps
específicos.

| Step | Obrigatório | O que o autor espera dele |
|---|---|---|
| `[10] Validation` | opcional | regras **mínimas de acionamento** de uma transação. É também onde ocorrem **mapeamentos ou transformações de contrato**: da porta de consumo do cliente para a porta de entrada da transação atendida pelo motor |
| `[20] Idempotency` | obrigatório | diminuir o custo de processar mensagem em replay |
| `[30] PreProcessing` | opcional | etapa sobrescrita onde parte da regra de negócio pode rodar |
| `[40] Processing` | obrigatório | **dar sentido à transação na camada de negócio** |
| `[50] PostProcessing` | opcional | (a) conclusão de alguma perna, quando se deseja two-phase commit em arquitetura baseada em eventos; (b) difundir algo que deva ser informado a partir do processamento |

Dois pontos que o material canônico ainda não registra:

1. **`[10] Validation` é ponto de mapeamento de contrato**, não só de validação de formato. O
   material descreve `[10]` como "valida o contrato do request em C# — formato, campo obrigatório,
   faixa" (`ARQUITETURA.md` §Etapas do pipeline). Falta a metade do de-para entre a porta do cliente
   e a porta de entrada da transação.
2. **A regra de negócio não mora num step só.** Ela pode ser feita em etapas sobrescritas de
   validação e pré-processamento, ou durante o próprio processamento. Os steps ordenam; não
   prescrevem em qual deles a regra cabe.

#### O que "transação" quer dizer aqui [AUTOR]

Quando o autor menciona **a transação**, refere-se ao **handler de tratamento para um tipo de
transação** — não a uma instância de execução nem à transação de banco. É a unidade que o consumidor
escreve quando implementa um tipo transacional sobre o motor.

Vale registrar porque o termo é sobrecarregado no material: `bks_transaction` é a linha de journal,
`BEGIN TRAN` é a transação ACID, e o handler é a terceira coisa.

#### O que isso habilita [AUTOR]

Com a regra de negócio na aplicação e os steps no motor, o cliente pode implementar API, serviço ou
qualquer aplicação — síncrona ou assíncrona, inclusive baseada em SEDA. O motor não presume o
modelo de hospedagem.

### 3. Actions — o fluxo como o banco o entende [AUTOR]

Ficou decidido que o controle ACID transacional fica no banco, por stored procedure. As actions são
a relação direta disso: cada action é uma perna do fluxo persistida, e o SPA2 é o precedente — um
motor de controle de máquina de estados, em que cada estado é gerado por uma ação nas procedures de
transação (`docs/input/research/spa_lancccor.sql`, `spa_bloqueiosaldo.sql`).

As actions permitem:

- criar **perna de persistência** para fluxo iniciado (`Execute`)
- **conclusão de sucesso** (`Confirm`)
- **perna de cancelamento**, com regras de compensação do que já foi efetivado (`Cancel`)

Daí decorrem três mecanismos que o material precisa nomear: a **guarda de chamada por action**, a
capacidade de **recuperar o estado anterior ao efetivado**, e a **chamada de cancelamento de um
estado**.

#### Compensação é nova alteração, não desfazimento [AUTOR]

Um dado já alterado e commitado não se desfaz. Guarda-se a chamada que o alterou e, conhecendo a
informação anterior, chama-se de novo para alterar **como se desfizesse** — na verdade é uma nova
alteração.

Exemplo canônico: transação de débito de 100. No cancelamento, sabendo que o valor é 100 e que a
transação é de débito, o desfazimento **credita** 100.

Isso pode ficar na própria `spt` ou na camada de aplicação — o motor não obriga um dos dois.

#### O mesmo mecanismo serve estorno [AUTOR]

Funciona para transação **em curso** e também para **estorno de transação já concluída**. Estornando
um débito concluído: sabe-se que saiu valor da conta; sendo estorno, retorna-se o mesmo valor,
**grava-se esta nova transação de estorno** e marca-se a concluída como estornada, **com a chave da
transação de estorno** — referência cruzada, para haver rastro.

### 4. Actions, auditoria e log de negócio [AUTOR]

As actions no banco também se relacionam com a auditoria e o log do negócio transacional:

| Action | O que faz no log |
|---|---|
| `Execute` | cria log **pendente**: chave, data e hora de início, e o que foi passado para se fazer |
| `Confirm` | busca o log pela chave e marca **confirmado** |
| `Cancel` | busca o log pela chave e **marca o campo de estorno**, sem tocar no status — que fica como estava (`P` no fluxo, `C` no estorno de confirmada) |

A assimetria do `Cancel` é intencional e é o que distingue os dois casos:

| Situação | Status da transação | Marca de estorno | Leitura |
|---|---|---|---|
| cancelamento ainda no fluxo de execução | `Pendente` | marcado | o cancelamento se deu **automático**, dentro do fluxo |
| estorno de transação já concluída | `Confirmado` | marcado | foi estornada **depois** de concluída |

#### A forma da tabela de log de negócio [AUTOR]

**Dois campos, e é o segundo que carrega o significado.**

| Campo | Domínio | O que diz |
|---|---|---|
| status | `P` · `C` — **só esses dois** | a transação está pendente ou foi confirmada |
| estorno | `null` por padrão, ou marcado | houve estorno |

A leitura sai do cruzamento dos dois:

| status | estorno | Leitura |
|---|---|---|
| `P` | `null` | em curso, nada aconteceu ainda |
| `P` | marcado | **a pendente foi estornada** — cancelamento automático, ainda no fluxo |
| `C` | `null` | concluída |
| `C` | marcado | **depois de confirmada, outra transação veio e a estornou** |

O `E` que circulava no material como terceiro valor de status **não existe**: estorno é o segundo
campo, não um valor do primeiro. Um status único com três valores perderia justamente a distinção
entre cancelar o que estava pendente e estornar o que já estava confirmado.

#### Relação com a máquina de estados do motor [INFERIDO]

São duas tabelas com propósitos distintos, e agora dá para dizer como se correspondem:

| `bks_transaction` — máquina do motor | log de negócio |
|---|---|
| `Pending`, `Executing`, `Executed` | status `P`, estorno `null` |
| `Confirmed` | status `C`, estorno `null` |
| `Cancelled` | status `P`, estorno marcado |
| `Reversed` | status `C`, estorno marcado |
| `ExecutionUnknown`, `CompensationFailed` | sem correspondência — são estados de operação do motor, não fatos de negócio |

A máquina do motor fica como está: ela controla o que o cliente **pode fazer a seguir** e é a guarda
atômica do `UPDATE`. O log de negócio registra o **fato**, e é o que a auditoria lê.

> [!uncertain] `[INFERIDO]` — a correspondência acima é leitura nossa a partir da forma que o autor
> descreveu. Falta confirmar se `Cancelled`/`Reversed` continuam existindo como nomes no motor, ou
> se o motor também passa a expressar o desfecho como par (estado, marca).

### 5. Estrutura dos blocos da `spt` [AUTOR]

Confirma e detalha o que `REGISTRO-IMPLICITO-NA-ACTION.md` §4 levantou do SPA:

- As `spt`, nas ações específicas, **abrem `BEGIN`**, fazem as alterações necessárias e **commitam**,
  sempre com tratamento de erro que permita `ROLLBACK`.
- **Exceto validações**, que devem ser blocos **apenas de consulta** — sem escrita, sem transação.

#### A `spx` única de auditoria [AUTOR]

Os blocos de persistência devem chamar o **bloco único de registro de auditoria**, que é uma `spx`
que grava tudo.

Ela é **transparente**: a `spt` não sabe se a `spx` insere ou atualiza — para a transação tanto faz.
A `spt` só precisa saber **se foi feita**, a **chave** do que foi alterado e o **retorno** que deve
devolver.

A rotina de gravação grava log, idempotência e, se precisar, valida dados de entrada.

#### São duas `spx`, por SRP [AUTOR]

**Uma para log, uma para idempotência** — princípio da responsabilidade única.

A de **log encapsula** a de idempotência: no caminho normal, a `spt` chama a de log e a de
idempotência é acionada por dentro. A de **idempotência continua chamável por fora**, em caso de
necessidade — é o que permite à etapa `[20]` consultar sem passar pelo log.

O que a nota descreveu acima como “uma `spx` que grava tudo” vale para a **transparência**, não para
a contagem: a `spt` continua sem saber se houve insert ou update, e continua precisando só de saber
se foi feita, da chave e do retorno.

## Impacto

| Artefato | O que muda |
|---|---|
| `ARQUITETURA.md` §Etapas do pipeline | `[10]` ganha o papel de mapeamento/transformação de contrato; `[50]` ganha os dois usos nomeados |
| `docs/canonical/CONTEXT.md` | mesma correção de `[10]` e `[50]`; glossário ganha "transação" no sentido de handler |
| `docs/canonical/PRD-bks-motor-sdk.md` | requisito de `[10]` como ponto de de-para |
| template de `spt` | bloco de validação sem transação; chamada obrigatória à `spx` de auditoria nos blocos de persistência |
| máquina de estados | conferir alinhamento entre `Cancelled`/`Reversed` e o status `P`/`C`/`E` mais marca de estorno |
