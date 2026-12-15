# Arquitetura do bks-motor-sdk 1.0.0

Esta é a visão de entrada da arquitetura: o que o motor é, com quem fala e por onde passa uma execução. O
detalhe de cada peça, com a razão de cada decisão, está em `app/dotnet/ARCHITECTURE.md`. O uso está no
`app/dotnet/README.md`, e a investigação de falha no `app/dotnet/DEBUG.md`.

## Os diagramas

| Diagrama | Pergunta que responde | Arquivo |
|---|---|---|
| Arquitetura | do que o motor é feito e com quem ele fala | `outputs/arquitetura/motor.html` |
| Sequência | em que ordem uma execução completa acontece | `outputs/arquitetura/execucao.html` |

Os dois são HTML autocontido: abrem direto no navegador, sem servidor, com tema claro e escuro e exportação
para imagem. A entrada versionada de cada um é o JSON ao lado, `motor.architecture.json` e
`execucao.sequence.json`. O HTML é saída do renderer `archify`; o `aplicar-paleta.py` passa a paleta de cores do kit, os
rótulos em português e os rótulos de relação sempre visíveis. Para regerar, a partir da pasta da skill
`archify`:

```
node bin/archify.mjs render architecture <repo>/outputs/arquitetura/motor.architecture.json <repo>/outputs/arquitetura/motor.html
python <repo>/outputs/arquitetura/aplicar-paleta.py <repo>/outputs/arquitetura/motor.html
```

O de sequência segue o mesmo par de comandos, com `render sequence` e `execucao.sequence.json`.

## Contexto

O motor é uma biblioteca .NET 10, o pacote `Bks.Engine`, sem host nem ponto de entrada. Ele roda dentro do
processo de quem o usa, uma Minimal API ou um Worker, e fala com o PostgreSQL só por stored procedure. Fora
do processo há duas coisas: o banco e, quando o host compõe a telemetria, um coletor que recebe traces e
métricas pelo protocolo do OpenTelemetry (OTLP).

| Papel | O que é | De quem é |
|---|---|---|
| host | a aplicação que compõe o motor e abre sessões | consumidor |
| `Bks.Engine` | sessão, pipeline, executor base e adaptador PostgreSQL | motor |
| executor e `spt` | a regra e a gravação de cada código de transação | consumidor |
| portas | identidade, autorização, segredo, data de referência e cache da chave | consumidor, com padrão do motor |
| schema `bks` | log de negócio, chave, trilha, catálogo e as rotinas `spx` e `fcn` | motor, instalado pelos scripts |

## Contêineres e componentes

O diagrama de arquitetura mostra o processo do host com quatro peças do motor e duas do consumidor. A
sessão abre por chamada, resolve a identidade e autoriza o código. O pipeline roda a validação, a chave de
idempotência, o executor e o pós-processamento. O executor do consumidor chama a `spt` pelo `BksSptCall`.
Toda chamada ao banco passa pelo adaptador PostgreSQL, que é interno ao motor.

No banco, a `spt` do consumidor grava o log de negócio chamando `bks.spx_log_transaction`, na mesma
transação dela. É ali que a chave é concluída no `Confirm`.

## O caminho de uma execução

O diagrama de sequência segue um `ExecuteAsync` de um código que grava:

1. **Admissão:** autorização, leitura do catálogo e validação da entrada. A recusa aqui não grava nada.
2. **Chave:** a chave abre em 1, pela `bks.spx_idempotency`. O reenvio de uma chave concluída devolve a
   resposta da primeira chamada sem chegar ao executor.
3. **Execução:** `Validate`, regra, `Execute` e `Confirm` sobre a `spt`. O `Execute` grava o log em `P`; o
   `Confirm` o passa a `C` e conclui a chave em 2.
4. **Resposta:** o pós-processamento roda, e a sessão devolve o `BksResult`.

Na falha depois do `Execute`, o motor chama o `Cancel` da `spt` e conclui a chave em 3 com o erro. O salto a
salto do código, com o teto de métodos entre a sessão e o runner, está na seção 3 do `ARCHITECTURE.md`.

## As decisões que dão a forma

> *Decisão: um pacote e um assembly, só .NET 10 (ADR-033, ADR-034).*

> *Decisão: PostgreSQL por padrão, escolhido por chave nas options, com o adaptador interno (ADR-015, ADR-035).*

> *Decisão: identidade na sessão e autorização por transação (ADR-017, ADR-038).*

> *Decisão: modos completo, avaliação e pendente com decisão posterior (ADR-039, ADR-042).*

> *Decisão: sem journal: log, chave e trilha no schema `bks` (ADR-049).*

> *Decisão: pacote no GitHub Packages e scripts num arquivo da mesma release do GitHub (ADR-045, ADR-065).*

> *Decisão: pacote documental como item de entrega do release (ADR-041).*

## O que ainda não fecha

- A pipeline de publicação no repositório é do GitLab e ficou sem uso; a próxima versão precisa de uma do GitHub
  Actions.
- Cinco comportamentos achados pelo guia de debug ficaram para uma 1.0.x; estão no `STATUS.md`.
