# FEAT-guardas-de-arquitetura

**Bounded Context:** Qualidade do componente — guardas de arquitetura executáveis
**Status:** Rascunho
**Projeto:** bks-motor-sdk
**Documento:** comum — o comportamento. A forma está em `FEAT-guardas-de-arquitetura-dotnet.md` e `FEAT-guardas-de-arquitetura-go.md` [ADR-012]
**Fase do PRD:** F1, primeira de quatro FEATs: guardas → composição e sessão → esquema SQL → transação
**Baseado em:** `docs/canonical/PRD-bks-motor-sdk.md` (v6), `docs/canonical/CONTEXT.md` (v9)
**Criado:** 2026-10-07

---

## Objetivo

Antes de existir código do motor, as duas plataformas ganham o esqueleto do componente e as **sete guardas de arquitetura**, lendo **dois documentos normativos** que nascem nesta FEAT. A regra passa a viver onde o trabalho é conferido: toda FEAT seguinte é escrita com as guardas já ativas, e uma violação quebra o build de teste desde o primeiro tipo público.

Cobre NF1, NF2, NF3, NF5, NF12, NF15 a NF21 do PRD comum, e prepara o terreno para R1 a R100 sem implementar nenhum deles.

## Regras de negócio

O motor não tem regra de negócio própria. As regras abaixo são do **contrato de qualidade** do
componente.

### As sete guardas

1. **As sete guardas existem nas duas plataformas**, cada uma na suíte de teste da plataforma
   [NF17, CONTEXT §Vocabulário normativo e guardas]:

   | Guarda | O que recusa |
   |---|---|
   | pureza de domínio | dependência fora da biblioteca base no código que executa transação; SDK ou exportador do OpenTelemetry fora da composição da telemetria [NF1, NF2, ADR-022] |
   | fronteira de transporte | HTTP ou driver de banco referenciado pelo núcleo; o exportador OTLP é a **única exceção nomeada**, e só na composição da telemetria [NF1, ADR-020] |
   | pureza de porta | porta com operação síncrona, ou com tipo de implementação (driver, transporte) na assinatura [CONTEXT §Superfície pública] |
   | superfície pública | tipo público fora das áreas públicas; tipo da área interna exposto; tipo de transporte, de driver ou material de chave (bytes crus, tipos de criptografia) na superfície [NF5] |
   | baseline de pacotes | pacote fora da lista aprovada **para aquele projeto** [NF21] |
   | orçamento de comentário | bloco de comentário acima de 5 linhas; marca de severidade; ponteiro para documento ("Ver ARCHITECTURE.md", "Ver README", "See ARCHITECTURE"); código de spec (`[ADR-xxx]`, `CA-xx`, `TASK-xxx`, nome de fase) [NF20, ADR-021] |
   | vocabulário | nome público fora do dicionário; linha do dicionário em desacordo com o código (regra 6) [NF16, NF19] |

2. **Cada guarda tem os três testes** [NF18]:
   - **nenhuma violação existe** no código real do componente;
   - **detecta a violação plantada** — uma amostra que viola a regra é recusada;
   - **aceita o legítimo** — uma amostra parecida, mas permitida, passa.

   Uma guarda sem o segundo teste passa verde para sempre, mesmo quebrada. Uma sem o terceiro vira ruído e acaba desligada.

3. **A fonte da verdade é o documento, não o teste** [NF19]. As guardas cuja regra é uma lista — o
   vocabulário, os pacotes por projeto, as referências permitidas por papel e a exceção nomeada —  leem a lista do documento normativo. Mudar a lista é mudar o documento; o teste não carrega cópia dela.

4. **A guarda sobre código vazio é verde, não pulada.** Nesta FEAT o motor ainda não tem tipos: o
   teste "nenhuma violação existe" roda e passa sobre o esqueleto. Os testes de violação plantada e de legítimo provam que a guarda funciona sem depender de código do motor.

### Os documentos normativos

5. **`docs/canonical/VOCABULARIO.md` — o dicionário.** Uma linha por nome público, com as colunas
   `Papel`, `.NET`, `Go`, `Estado` e `Divergência` [NF16, NF15]:
   - **nasce completo**, com o léxico que o CONTEXT v9 e os derivados v4 já fixaram — áreas públicas, tipos e portas —, cada linha com `Estado` = `planejado`;
   - **`Divergência`** é obrigatória quando os nomes das duas colunas diferem além do prefixo de
     plataforma, e diz o motivo de idioma [NF15];
   - célula vazia numa coluna diz que aquele nome não existe naquela plataforma, e a `Divergência`  explica.

6. **O que a guarda de vocabulário confere**, por plataforma, sobre a coluna dela:

   | Situação | Resultado |
   |---|---|
   | nome público no código, ausente do dicionário | recusa |
   | linha `entregue`, sem o nome no código | recusa |
   | linha `planejado`, com o nome já no código | recusa — a FEAT que entrega o nome vira a linha para `entregue` |
   | nome público na área pública errada (namespace ou pacote diferente do dicionário) | recusa |

   O nome público coberto é o **tipo** e a **área** (namespace ou pacote). Membro de tipo não entra no
   dicionário.

7. **`docs/canonical/PACOTES.md` — a baseline.** Por projeto ou módulo publicável e por projeto de
   teste, lista [NF21]:
   - os pacotes aprovados, com versão onde já foi decidida;
   - as referências permitidas por papel: o que o código que executa transação pode referenciar, e o
     que só a composição da telemetria pode [NF2, ADR-022];
   - a exceção nomeada do exportador OTLP [ADR-020].

   Pacote novo entra no documento **antes** de entrar no projeto, com aprovação do autor.

8. **Os documentos acompanham o código.** Toda FEAT seguinte que cria tipo público ou pacote atualiza
   `VOCABULARIO.md` ou `PACOTES.md` na mesma entrega; a guarda reprova se não atualizar.

### Esqueleto e entrega

9. **O esqueleto tem as áreas do componente e nenhum código do motor.** Os projetos ou módulos
   publicáveis da F1 e a suíte de teste existem e compilam; a raiz de cada projeto não tem código
   [NF5].
10. **`README.md` e `ARCHITECTURE.md` existem para cada plataforma** [NF12]. O README descreve a
    estrutura e o papel de cada área, sem citar ADR, spec nem código SDD; o ARCHITECTURE registra as
    sete guardas e o porquê de cada uma, citando ADR.
11. **Nenhum código de produção do motor nesta FEAT.** Nada de sessão, pipeline, erro ou porta: só o
    esqueleto, as guardas e os documentos.

### Códigos de erro

Esta FEAT não produz erro em tempo de execução: guarda reprova teste, não devolve código ao
consumidor. Nenhum código é fixado aqui.

## Entidades e Value Objects

Nenhuma entidade de domínio. Os artefatos desta FEAT são:

| Artefato | O que é |
|---|---|
| dicionário de vocabulário | `docs/canonical/VOCABULARIO.md`, regras 5 e 6 |
| baseline de pacotes | `docs/canonical/PACOTES.md`, regra 7 |
| guarda | um conjunto de três testes sobre uma regra, mais o detector que eles exercitam |
| detector | a função que recebe o que inspecionar (tipos, referências, linhas de comentário) e devolve as violações; testável com amostra plantada, sem depender do código do motor |

## Operações (use cases) e Pipeline (Minimal/Standard/Full)

Não há operação de runtime nem pipeline: a FEAT entrega teste.

| Operação | Quem dispara | Resultado |
|---|---|---|
| rodar a suíte da plataforma | o desenvolvedor e a esteira | as sete guardas verdes, 21 testes no mínimo |
| acrescentar tipo público | FEAT seguinte | a guarda de vocabulário exige a linha `entregue` no dicionário |
| acrescentar pacote | FEAT seguinte | a guarda de baseline exige a linha em `PACOTES.md` |

## Integrações (TCP frames / filas / SEDA estágios)

Nenhuma. As guardas leem arquivo do repositório e inspecionam o componente; não há banco, rede nem fila.

## Fora de escopo

- **Código do motor**: sessão, configuração, pipeline, erros, portas — FEATs seguintes da F1.
- **Scripts SQL**: o orçamento de comentário e o vocabulário sobre `app/sql/` entram com a FEAT do
  esquema SQL, que decide qual suíte os confere.
- **O adaptador da API-ACL** (`Auth.Http` / `authhttp`): entra quando a API-ACL existir [PRD Go RG1,
  PRD .NET RN2].
- **Publicação**: pacote NuGet, repositório Go publicado e o passo que leva os scripts SQL para dentro
  do módulo Go — F5.
- **Guarda de idioma** (identificador em português): não é uma das sete; o NF4 é conferido por
  revisão.

## Critérios de aceite (verificáveis — viram goals do LOOP-4)

- [ ] As sete guardas existem nas duas plataformas, cada uma com os três testes de NF18; o inventário
      confere sete por plataforma.
- [ ] A suíte de cada plataforma roda verde sobre o esqueleto, sem teste pulado.
- [ ] Para cada guarda, a amostra plantada que viola a regra é recusada, e a amostra legítima passa.
- [ ] `docs/canonical/VOCABULARIO.md` existe, com as cinco colunas, todo o léxico do CONTEXT v9 e dos
      derivados v4, todas as linhas `planejado`, e `Divergência` preenchida onde os nomes diferem.
- [ ] A guarda de vocabulário recusa: nome público ausente; linha `entregue` sem nome no código; linha
      `planejado` com nome no código; nome na área errada.
- [ ] `docs/canonical/PACOTES.md` existe, por projeto e por suíte de teste, com as referências por papel
      e a exceção nomeada do OTLP.
- [ ] Um pacote acrescentado a um projeto sem linha em `PACOTES.md` faz a guarda de baseline falhar.
- [ ] Uma referência ao SDK do OpenTelemetry fora da composição da telemetria faz a guarda de pureza
      falhar; a mesma referência dentro da composição passa.
- [ ] Um comentário de 6 linhas, um com marca de severidade, um com "Ver ARCHITECTURE.md" e um com
      `[ADR-001]` são recusados; um bloco de 5 linhas sem nada disso passa; o mesmo texto fora de
      comentário passa.
- [ ] Nenhum arquivo de código na raiz de projeto ou módulo.
- [ ] `README.md` e `ARCHITECTURE.md` presentes por plataforma; o README sem ADR nem código de spec.
- [ ] Nenhuma lista de regra duplicada no código de teste: vocabulário, pacotes e referências por
      papel vêm só dos documentos normativos.
