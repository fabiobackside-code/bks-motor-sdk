# Adoção do motor 3.0.0 do NQuantic — terceira colheita

> Material bruto para o `/bks:canonize`. O que está marcado `[AUTOR]` foi decidido em 2026-10-27 e
> virou os ADR-039 a ADR-041; o resto é pesquisa.

## Estado em 2026-10-27

### Por que esta nota existe

`[AUTOR]` "Analise o resultado final do motor no NQuantic na versão 3.0.0, ajuste o contexto do motor
BKS e **assuma todas as melhorias e suas justificativas**, e prepare para gerar a versão final do motor
BKS, material de uso, de debug e de treinamento e o documento de arquitetura."

`[PESQUISA]` Fontes lidas no repositório `X:/2brains/repos/w3/nquantic`:

| Fonte | O que traz |
|---|---|
| `decisions/ADR-078` a `ADR-086` | o desenho do 3.0.0; 079 a 082 e 084 com `status: proposta`, implementadas e publicadas em `nq-sdk/dev-3.0.0` (`f5ad1c0`) |
| `app/dotnet/nq-sdk-v3/nq-sdk/CHANGELOG.md` | o que quebra, o que entra e o que sai na 3.0.0 |
| `outputs/maintainability/nq-sdk-v3_componente_2026-10-26.html` | parecer do 3.0.0: **84, Bom**, confiança alta; achados G01 a G18 e plano até 91 |
| `tests/.../PublicApi/NQuantic.SDK.publicapi.txt` | a superfície aprovada: 40 tipos, 417 linhas, conferida por teste |
| `outputs/treinamento/` | treinamento em duas partes de cinco dias, roteiro por dia em `.md` e índice HTML |

O objetivo do 3.0.0, nas palavras da ADR-079 NQ: **um desenvolvedor pleno deduz onde cada coisa está
e o que acontece em cada etapa.** O parecer do 2.0.2 dava 61; o do 3.0.0, 84.

### O que o 3.0.0 mudou, e a justificativa de cada mudança

| # | Mudança | Justificativa registrada no NQ | ADR NQ |
|---|---|---|---|
| 1 | uma pasta interna por pergunta: `Session`, `Pipeline`, `Contract`, `Database`, `Ports`, `Domain` | o pleno acha o lugar pela pergunta que tem | 079 §1 |
| 2 | um caminho por modo, só descendente, com núcleo único para completo, pendente e avaliar | 16 saltos e um núcleo duplicado, cujas cópias divergiram na coleção de erros (D1, D5) | 079 §2 |
| 3 | hierarquia selada de executores: transacional (grava) × direto (consulta), sobre uma base que o consumidor não estende direto | seis interfaces de capacidade descobertas por reflexão (D4) | 079 §3 |
| 4 | cada ação é `virtual` e recebe a chamada à `spt` amarrada à própria action; só `ApplyRuleAsync` é abstrato; segunda chamada recusada, ação que grava sem chamar a `spt` vira erro | o executor repetia quatro ações que só chamavam o envelope (D8); a aplicação precisa chamar sistema externo antes ou depois da `spt` | 079 §4 |
| 5 | os três modos devolvem a coleção de erros | consequência do núcleo único | 079 §5 |
| 6 | telemetria num padrão só (OpenTelemetry Semantic Conventions), a instituição como atributo de recurso | três estilos de nome e nenhuma instituição (D9) | 079 §6 |
| 7 | a API de demonstração mostra a forma ideal de uso, sem marca de mudança, e é item de DoD | o exemplo é o que o consumidor copia | 079 §8 |
| 8 | registro tipado: `AddNqTransaction<TIn, TEnvelope, TOut>(code, tx => tx.Envelope(...).Executor<T>()...)` | dez parâmetros, provider capturado, mapeador por transação (D2, D8) | 080 §1 |
| 9 | o envelope nasce de uma fábrica pura `create(seed, input)`, com `rehydrate(seed, payload)` opcional; o mapeador sai | a classe mapeadora era cerimônia | 080 §2 |
| 10 | o executor e as etapas vivem o tempo da sessão, num escopo do contêiner; a sessão é interface `IAsyncDisposable` | adapter `Scoped` e `HttpClient` tipado entram pelo construtor | 080 §3 |
| 11 | a idempotência é imposta pelo tipo do executor: o transacional sempre a recebe, o direto nunca | `idempotency:` esquecível e conferência por reflexão | 080 §4 |
| 12 | a composição recusa com exceção própria: falta envelope, falta executor, código repetido | código duplicado sobrescrevia em silêncio | 080 §6 |
| 13 | o runner é interno; a mensagem da ação é um tipo selado, `NqActionMessage.From(body)`, serializado uma vez | nenhum consumidor trocava o runner; runner público dava a conexão à aplicação; `object` aceitava engano que só falhava na `spt` | 081 |
| 14 | a avaliação confere o contrato e roda a `[10]`; a `[10]` é validação pura | a avaliação aprovava o que a execução recusava | 082 |
| 15 | a idempotência é do motor, no banco; o ponto de extensão é um cache só lido pelo motor, aquecido fora dele, com modo crítico, contrato anticorrupção e suíte de conformidade em código-fonte | store trocável não via as duas conclusões feitas dentro da procedure e quebrava em silêncio | 084 |
| 16 | tempo limite da `spt` por transação, no catálogo; zero é indeterminado | o padrão de 30 s do ADO.NET abortava a carga em lote | 085 |
| 17 | procedure declarada no catálogo que não existe no banco tem código próprio, com o nome dela | caía na falha genérica da etapa | CHANGELOG |
| 18 | lista aprovada da superfície pública conferida por teste; documentação XML obrigatória; `CHANGELOG` por versão | quebra de API só em major, verificada por ferramenta | CHANGELOG |
| 19 | o batimento de contrato lê `[JsonPropertyName]` | o nome que vale é o que o serializador escreve | CHANGELOG |

### O que o parecer de 26/10 ainda aponta no 3.0.0

`[PESQUISA]` São lições para construir o BKS já sem o defeito, não pendências do NQ a copiar.

| Achado | O que é | Como o BKS evita |
|---|---|---|
| G01 | 10 saltos da sessão ao driver | a guarda da ação chama o runner direto; nenhum repasse privado no envelope; meta ≤ 7 saltos |
| G02, G08, G10, G18 | métodos acima de 50 linhas cresceram de 5 para 9 | teto de 30 linhas por método do motor, medido na entrega; a regra do exemplo em dois métodos |
| G03 | ramo de produção só para teste | o host de teste monta a composição pela superfície; nenhum ramo de apoio |
| G05 | conversão por `object` espalhada | conversão num método nomeado, com a guarda de tipo ao lado |
| G11 | `bool` atravessando cinco assinaturas e estado devolvido pela `spt` num campo mutável do contexto | valor nomeado para a origem do cancelamento; o runner devolve o estado com o resultado; o TXC não carrega retorno |
| G12 | porta de aviso que lança no Confirmar desfaz a confirmada | já resolvido no BKS pelo ADR-029: depois da `spt` do Confirmar, a exceção vai ao span e não muda o resultado |
| G13 | o batimento reimplementa a regra de nome do serializador | teste que serializa com o serializador do motor e compara |
| G14, P14 | sem teste contra banco; o D1 passou porque o dublê injetava o que o adaptador não lia | integração com PostgreSQL real por Testcontainers |
| G15 | a árvore de testes não espelha a de código | guarda: toda pasta de `tests/.../Internal/` existe em `src/.../Internal/` |
| G16 | tipo interno fora de `Internal/`, achado só por leitura | guarda: nenhum tipo `internal` de topo fora de `Internal/` |
| — | ADR reescrita no lugar | o BKS mantém ADR imutável, com supersede |

### Contradições declaradas com o que está fechado

| Fechado hoje | O que o 3.0.0 traz | `[AUTOR]` |
|---|---|---|
| ADR-011: o cliente encadeia as actions; o motor não orquestra | o executor é obrigatório e conduz Validar → regra → Executar → Confirmar/Cancelar | **adotar o NQ** |
| ADR-014, ADR-029: executor-template opcional, com `OnConfirmed`/`OnCancelled` | hierarquia selada; o efeito vai no corpo da ação, depois da `spt` | **adotar o NQ**; a regra do ADR-029 fica |
| ADR-036: três modos, o motor preenche o cache por `IDistributedCache` | idempotência imposta pelo tipo; cache por porta, só lido | **adotar o NQ** |
| ADR-014, ADR-035: runner público e trocável | runner interno | assumido ("todas as melhorias") |
| ADR-001: sessão `Scoped` ou `Singleton` | sessão aberta por unidade de trabalho, `IAsyncDisposable`, com escopo do contêiner | assumido |
| ADR-014 ajustando ADR-003: a `[10]` pode ler o banco com `Validate` | a `[10]` é pura e roda também na avaliação | assumido |
| ADR-028: mapeador, executor e etapas por tipo ou fábrica, a cada execução | registro tipado, fábrica de envelope, escopo da sessão | assumido |
| PRD v9, § 9: entrega em fases F1 a F6 | — | **1.0.0 com F1 a F5**; SQL Server segue como F6, minor |

### O que não muda

- O que é bancário segue fora: conta, resolução de conta, instituição, agência, NSU de grupo, licença.
- A segurança segue no motor (ADR-017): o 3.0.0 não mexeu no `nq-sec-sdk`.
- `Cancelled` e `Reversed` seguem distintos; o estorno automático da `[50]` crítica (ADR-030) já é o
  que o 3.0.0 chama de "a `[50]` crítica que falha desfaz a transação".
- O modo pendente do NQ não entrou na colheita de 29/09 e não entrou agora — ver a pergunta abaixo.

> [!uncertain] **O modo pendente.** Com o executor conduzindo Executar → Confirmar numa chamada, o
> cliente perde o jeito de executar agora e decidir depois — que o encadeamento manual dava e que o
> modo pendente do NQ dá. A rota de decisão do BKS (ADR-019) já existe.

> [!uncertain] **A `[30]`.** No BKS ela é pré-processamento do consumidor, com `Validate` e regra. No
> 3.0.0 o Validar e a regra estão no executor (`ValidateAsync` → `ApplyRuleAsync`), e a `[30]` do NQ é
> resolução de conta, que é bancária.

### Material de entrega

`[AUTOR]` Treinamento **no formato do NQ, enxuto**: roteiro por dia em `.md` mais um índice HTML,
menos dias que os dez do NQ, sem domínio bancário, com os exercícios sobre a API de exemplo.

`[INFERIDO]` O resto do pacote documental espelha o 3.0.0: `README.md` de uso (roteiro situação → o
que fazer → o que o motor faz → exemplo → limite, como a §12 do `PADRAO-ESCRITA` NQ), `ARCHITECTURE.md`
com o inventário de tipos, `CHANGELOG.md`, e um guia de debug.
