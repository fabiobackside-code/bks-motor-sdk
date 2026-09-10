# Papel da `spt` e classificação de erro

Assunto: o que a `spt` faz e o que ela deixa de fazer em relação ao SPA de origem, e como o erro
que ela reporta vira `BksError` do lado do motor.

## 1. A `spt` não decide — é a diferença central para o SPA [AUTOR]

No SPA (`docs/input/research/spa_lancccor.sql`) a procedure implementava validação e regra de
negócio. **Aqui não.** A `spt` trabalha só a transação de banco: controle ACID na persistência de
tabelas e dados.

A regra de negócio é implementada na camada de aplicação — e é para isso que existem os steps do
pipeline. O motor não traz regra; ele dá o lugar onde a regra do consumidor roda com telemetria,
idempotência e journal em volta.

Isso já está fixado no material canônico e a nota apenas nomeia o porquê:

| Onde | O que diz |
|---|---|
| `docs/canonical/CONTEXT.md`, linha 112 | regra de negócio roda na aplicação, entre `Validate` e `Execute` [ADR-004] |
| `ARQUITETURA.md`, linha 168 | "a `spt` busca, não decide" |
| `ARQUITETURA.md`, §Fluxo de referência, passo 4 | "como validação e regra já rodaram na aplicação, ela **abre transação e persiste** — não decide" |

O que se herda do SPA é a **mecânica**: bitmask de action, blocos `IF @pAction & @cXxx`, um único
`BEGIN TRAN`, `COMMIT` no fim, `ROLLBACK` em cada guarda. O que não se herda é a **decisão dentro da
procedure**.

## 2. Vocabulário que parece bancário e não é [AUTOR]

Três termos foram questionados como resíduo bancário. O autor manteve os três, com a justificativa
abaixo. Registrado para não serem questionados de novo.

| Termo | Por que fica |
|---|---|
| **NSU** | não é bancário — é regra de **identidade de transação**. Sequencial gerado dentro da transação é o que garante ordem e unicidade em qualquer domínio |
| **Status `P` / `C` / `E`** | controle de **auditoria do log de negócio**, não estado de conta |
| **Data contábil** (`ReferenceDate`) | nasce em sistema financeiro, mas **todo sistema tem sua contabilidade** e trabalha só com datas válidas — sem feriado, sem fim de semana. Por isso `IBksReferenceDateProvider` é opcional: quem não tem calendário deixa nulo |

> [!uncertain] `[INFERIDO]` — sobra uma observação de forma, não de conceito: `P`/`C`/`E` são
> iniciais de português (`Pendente`, `Confirmada`, `Estorno`) num projeto que decidiu inglês em todo
> identificador. Em inglês seriam `P`ending / `C`onfirmed / `R`eversed — duas das três letras
> coincidem. Cosmético; decide quem escreve o template.

## 3. Como o erro é classificado [AUTOR]

### O que a `spt` reporta

A `spt` reporta **se o erro é de negócio ou de sistema**, no envelope de saída que já está fixado em
`ARQUITETURA.md` §Envelope de saída:

```json
{ "success": false,
  "error": { "type": "business", "code": 60012, "message": "...", "source": "sptCreateUser" } }
```

**O motor pode definir a faixa.** A `spt` classifica; o motor roteia. Se o `type` vier incoerente com
o `code`, a faixa numérica é a fonte confiável — ela é do motor, o `type` é texto de quem escreveu a
procedure.

| Faixa | Tipo | Quem gera |
|---|---|---|
| 40000-49999 | `Contract` | motor, antes de tocar o banco |
| 50000-59999 | `Infrastructure` | motor e as `spx` |
| 60000-69999 | `Business` | a `spt` |

**Erro de negócio será raro.** Como a regra já rodou em C# antes do `Execute`, a faixa `60000` sobra
para a invariante que só o banco pode checar sob lock — o estado que mudou entre a leitura do
`Validate` e a escrita do `Execute`. A descrição atual dessa faixa em `ARQUITETURA.md` linha 471
("regra recusou") e em `CONTEXT.md` linha 363 induz ao contrário: sugere que a `spt` decide regra.
A redação precisa dizer **invariante que exige lock**, não "regra recusou".

### O que a aplicação faz no `catch`

O padrão fixado em D3: `Validate` → `try { Execute; Confirm } catch { Cancel }`.

**O `catch` é da aplicação, não do motor** — `ARQUITETURA.md` §Quem compensa: "a compensação é
decisão da aplicação, no `catch` dela". Uma versão anterior daquela nota dizia que o motor
orquestrava, e foi corrigida em 2026-09-08. Esta nota não reabre isso.

Qualquer erro capturado no `catch`, seja falha de infraestrutura ou report do banco, **precisa ter o
tipo avaliado antes de decidir o que fazer** — e os dois desfechos não são equivalentes:

| Origem do erro | Estado do banco | O que cabe |
|---|---|---|
| falha **dentro** do `Execute`, com envelope de erro | o `ROLLBACK` da `spt` já desfez; nada commitou | não há o que compensar |
| falha **depois** do `Execute` bem-sucedido | commitado | a aplicação chama `Cancel`, com o motivo no `@pPayload` |

### A lacuna [EM ABERTO]

O material cobre o erro que **chega em envelope**. Não cobre o erro que **não chega**: exceção do
driver, timeout de conexão, socket caído, deadlock abortado pelo servidor. Aí não há `type` para ler
nem `code` para enquadrar.

> [!uncertain] `[INFERIDO]` — a regra que parece certa, e que **não está escrita em lugar nenhum**:
> exceção que não trouxe envelope é sempre `Infrastructure` (faixa `50000`); só o que veio em
> envelope pode ser `Business`. O motor nunca infere negócio de uma exceção.
>
> O caso duro é o timeout no `Execute`: não se sabe se commitou. O material já tem o destino —
> `Executing` acima do `ExecutionTimeout` vira `ExecutionUnknown`, e daí só sai por `RecoverAsync`
> sob decisão explícita do consumidor. Falta ligar as duas pontas: dizer que o `catch` de timeout
> **não deve chamar `Cancel` às cegas**, porque cancelar o que talvez não tenha executado é pior do
> que assumir o estado desconhecido.

## Impacto

| Artefato | O que muda |
|---|---|
| `ARQUITETURA.md`, linha 471 | descrição da faixa `Business`: "invariante que exige lock", não "regra recusou" |
| `docs/canonical/CONTEXT.md`, linha 363 | mesma correção |
| `docs/canonical/PRD-bks-motor-sdk.md` | requisito novo para classificação de exceção sem envelope, se a regra inferida acima for confirmada |
| template de `spt` | comentário normativo dizendo que a procedure persiste e não decide |

---

## Estado em 2026-09-10 — o que esta nota perde [AUTOR]

Duas afirmações de §3 foram revogadas pela decisão registrada em `COLECAO-DE-ERROS.md` §7 a §12.
Ficam aqui como registro do caminho, mas **não valem mais**:

| O que §3 diz | O que vale agora |
|---|---|
| "se o `type` vier incoerente com o `code`, a faixa numérica é a fonte confiável" | **o `type` declarado pela `spt` manda.** O motor aceita e repassa sem questionar; a faixa é convenção de organização, não árbitro. Quem implementa a `spt` pode precisar manter regra ali e deve poder reportá-la como negócio |
| a faixa `Business` deve ser redigida como "invariante que exige lock" | a faixa `Business` é **a faixa de negócio da `spt`**, e o que se escreve nela é escolha de quem a implementa. Que erro de negócio vindo do banco tenda a ser raro é observação, não restrição de contrato |

A lacuna de §3 (`[EM ABERTO]`, exceção sem envelope) está **fechada**: exceção sem envelope é sempre
`Infrastructure`; ver `COLECAO-DE-ERROS.md` §8, com o caso do timeout no `Execute`.

§1 e §2 continuam válidas: a `spt` não decide **a regra do fluxo** — validação e regra rodam nos
steps, em C#. O que a decisão de 2026-09-10 abre é a **liberdade** de quem escreve a `spt` manter
alguma regra ali e reportá-la; não é a volta do SPA, é ausência de proibição.
