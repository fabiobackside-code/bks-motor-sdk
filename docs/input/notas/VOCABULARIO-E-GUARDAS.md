# Vocabulário normativo e guardas executáveis

Assunto: o NQuantic definiu para o motor dele um vocabulário extenso — métodos, interfaces, padrões —
e testes que barram alteração que o viole. Esta nota avalia o que disso vale aqui e o que não vale.

## Estado em 2026-09-10

### 1. A decisão [AUTOR]

**Aproveitar o mecanismo; redefinir o vocabulário.**

O `nq-sdk` continua sendo referência consultável, nunca lei — divergir dele é escolha, não erro
(`LEIA-ME.md` §Hierarquia de fontes). O que se traz é a **ideia**: um léxico fixo mais guardas
executáveis que barram violação. O léxico em si é próprio do `bks-motor-sdk`, com prefixo `Bks`.

O motivo de não copiar o léxico: o motor daqui difere do NQ em pontos já decididos — `Register`
implícito, `spt` que não decide, `BksError` com dois eixos, cinco etapas com `Idempotency`. Herdar
nome sem herdar semântica produz o pior dos dois.

### 2. O que existe no NQuantic [PESQUISA]

Em `X:/2brains/repos/w3/nquantic/app/dotnet/nq-sdk/tests/NQuantic.SDK.Tests/Architecture/`:

| Peça | O que faz |
|---|---|
| `VocabularyGuard` | lê a tabela de tipos da seção normativa do documento de vocabulário e confronta com os tipos públicos do assembly; devolve os que não estão documentados |
| `DomainPurityGuard` | recusa `using` de biblioteca externa ou driver no domínio |
| `TransportBoundaryGuard` | recusa `Microsoft.AspNetCore.*` fora da camada de entrada |
| `LanguageGuard` | recusa identificador público em português |
| `CommentBudgetGuard` | recusa bloco de comentário acima do teto e marca de severidade |
| `PortPurityTests`, `SptBoundaryTests` | fronteiras de porta e da `spt` |
| `GuardInventoryTests` | inventaria as guardas — impede que uma guarda suma sem alguém notar |

Dois traços do desenho que valem copiar tal qual:

1. **Cada guarda tem caso positivo e caso negativo.** Não basta "nenhuma violação existe"; há também
   "a guarda detecta uma violação plantada" e "a guarda aceita o que é legítimo". Sem isso, uma
   guarda quebrada passa verde para sempre.
2. **A fonte da verdade é o documento, não o teste.** `VocabularyGuard` lê o markdown normativo e
   compara com a reflexão do assembly. O vocabulário mora na documentação; o teste só cobra.

### 3. Por que isso vale aqui [AUTOR]

Alinha com a regra do perfil global — regra sem guarda executável é intenção, e intenção não
sobrevive à pressa (lição do `nq-sec-sdk`). O motor daqui já tem várias regras que hoje só existem
em prosa e que são exatamente do tipo que uma guarda cobra:

| Regra já fixada | Guarda que a cobraria |
|---|---|
| Core com `System.*` apenas | pureza de domínio |
| identificador em inglês | idioma |
| teto de comentário e sem marca de severidade | orçamento de comentário |
| tipos públicos batem com o vocabulário documentado | vocabulário |
| `spt` só por porta; sem SQL fora da Infrastructure | fronteira da `spt` |
| envelope de saída com formato fixo | fronteira de contrato |

### 4. Onde o vocabulário mora [AUTOR]

**Nasce em `docs/input/notas/`, migra no `/canonize` e depois é sempre atualizado lá** — toda
mudança de vocabulário atualiza o documento canônico junto.

Enquanto está em notas, é rascunho e nenhuma guarda o cobra. Depois de canonizado, é ele que o
`VocabularyGuard` lê — o que resolve a objeção de o teste cobrar material bruto: quando o teste
existir, o documento já será canônico.

É também a diferença para o NQ, onde o vocabulário ficou em `docs/input/notas/motor/` e o teste o
lê de lá.

### 5. Duas plataformas — o vocabulário vira dicionário [AUTOR]

O motor será gerado em **.NET e em Go** (`MOTOR-EM-DUAS-PLATAFORMAS.md`). O documento de
vocabulário passa a ter **uma coluna por plataforma**, e é nele que a paridade de nomes se cobra:
onde os dois nomes diferem, a linha mostra os dois e o motivo.

Cada plataforma tem a sua suíte de guardas, lendo **o mesmo documento** — a guarda .NET confere a
coluna .NET; a do Go, a coluna Go.

### 6. O que falta decidir [EM ABERTO]

> [!uncertain] `[EM ABERTO]` — três pontos:
>
> 1. **Quando o léxico se fixa.** Fixar nome antes de haver uso congela o errado; fixar depois deixa
>    a primeira fatia sem guarda. Proposta: a `FEAT-transacao-execute` já nomeia os tipos dela, e o
>    vocabulário nasce dessa FEAT, crescendo por FEAT.
> 2. **Quais guardas entram na fase F1** e quais esperam. Pureza de domínio, idioma e comentário são
>    baratas e independem de API estável. Vocabulário e fronteira da `spt` dependem de haver código.
> 3. **Se as guardas vivem no projeto de teste único** (`CLAUDE-TESTS` manda projeto único dentro de
>    `src/`) ou em projeto separado de arquitetura.

## Impacto

| Artefato | O que muda |
|---|---|
| `docs/canonical/PRD-bks-motor-sdk.md` | requisito não-funcional novo: guardas de arquitetura executáveis, com caso positivo e negativo por guarda |
| `docs/canonical/CONTEXT.md` | seção nova de vocabulário normativo, ou ponteiro para onde ele mora |
| `specs/features/FEAT-transacao-execute.md` | os tipos que ela nomeia viram a primeira entrada do vocabulário |
| `brain/engineering/` | o padrão "guarda com caso positivo e negativo" é padrão técnico deste projeto |
