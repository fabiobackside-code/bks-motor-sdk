# Arquitetura do bks-motor-sdk 2.0

Esta é a visão de entrada da arquitetura: o que o motor é, com quem fala e por onde passa uma execução. As
regras que o código garante, pasta a pasta, estão em `app/dotnet/ARCHITECTURE.md`. O uso está no
`app/dotnet/README.md`, e a passagem do 1.0.0 para o 2.0 no `app/dotnet/MIGRATION.md`.

## Os diagramas

| Diagrama | Pergunta que responde | Arquivo |
|---|---|---|
| Arquitetura | do que o motor é feito e com quem ele fala | `outputs/arquitetura/motor.html` |
| Sequência | em que ordem uma gravação acontece | `outputs/arquitetura/execucao.html` |

Os dois são HTML autocontido: abrem direto no navegador, sem servidor, com tema claro e escuro e exportação
para imagem. A entrada versionada de cada um é o JSON ao lado, `motor.architecture.json` e
`execucao.sequence.json`. O HTML é saída do renderer `archify`. O `aplicar-paleta.py` aplica a paleta de cores,
os rótulos em português e os rótulos de relação sempre visíveis. Para regerar, a partir da pasta da skill
`archify`:

```
node bin/archify.mjs render architecture <repo>/outputs/arquitetura/motor.architecture.json <repo>/outputs/arquitetura/motor.html
python <repo>/outputs/arquitetura/aplicar-paleta.py <repo>/outputs/arquitetura/motor.html
```

O de sequência segue o mesmo par de comandos, com `render sequence` e `execucao.sequence.json`.

## Contexto

O motor é uma biblioteca .NET 10, o pacote `Bks.Engine`, sem host nem ponto de entrada. Ele roda dentro do
processo de quem o usa, uma Minimal API ou um Worker, e fala com o PostgreSQL do tenant. Cada tenant tem o seu
banco, resolvido na abertura da sessão. A telemetria sai pela fonte `Bks.Engine`, e quem liga o exportador é a
aplicação.

| Papel | O que é | De quem é |
|---|---|---|
| host | a aplicação que compõe o motor e abre uma sessão por chamada | consumidor |
| `Bks.Engine` | sessão, serviços, memória do catálogo, conferência do layout e adaptador PostgreSQL | motor |
| linha do catálogo | código, versão, modo, procedure, layout de entrada e de saída | consumidor, gravada no banco |
| procedure e etapas em código | o efeito e a regra de cada código de transação | consumidor |
| portas | diretório de tenants, identidade e autorização | consumidor |
| esquema `bks` | catálogo, log com chave e número de autorização, as rotinas `spx` e a `fcnLayout` | motor, instalado pelos scripts de `app/sql/postgresql` |

## Contêineres e componentes

O diagrama de arquitetura mostra o processo do host e o banco do tenant. O host abre a sessão pelo
`IBksEngine`, com o tenant, o usuário e o canal. A sessão confirma a identidade, acha o banco do tenant e
autoriza cada código. Os serviços leem a linha do catálogo, conferem o JSON pelo layout e conduzem as etapas
em código que o consumidor registrou. Toda ida ao banco passa pelo adaptador PostgreSQL, que é interno ao motor.

No banco, a transação é da procedure do consumidor. O motor manda uma `CALL` com cabeçalho, entrada e pedido em
JSON. A procedure chama `bks.spxTransactionOpen`, que grava o log com a chave, faz o efeito, chama
`bks.spxTransactionClose` e roda o `COMMIT`. Um gatilho adiado recusa o `COMMIT` que deixa o log em andamento.

## O caminho de uma gravação

O diagrama de sequência segue um `ExecuteAsync` de um código em fase única:

1. **Admissão:** a autorização libera o código, a linha existe no catálogo do tenant, o modo bate com a chamada
   e o JSON bate com o layout. A recusa aqui não grava nada.
2. **Entrada:** o pré-processamento completa a entrada, o layout confere de novo e a validação devolve os
   erros. As duas etapas rodam também no reenvio.
3. **Abertura:** o motor manda a `CALL`, e o `Open` grava no log a linha com a chave e o número de autorização. A
   chave repetida espera a primeira chamada no índice único e devolve a resposta gravada.
4. **Efeito:** a procedure aplica a regra e grava. A recusa de negócio desfaz o efeito no bloco interno e fica no
   log; a falha técnica desfaz tudo, chave incluída.
5. **Fechamento e resposta:** o `Close` grava o desfecho, a procedure roda o `COMMIT`, o pós-processamento roda
   uma vez, e a sessão devolve o `BksResult`.

As duas fases seguem o mesmo caminho na preparação, pelo `PrepareAsync`. A decisão confere os campos fixos, roda
as etapas com a fase `Confirm` ou `Undo` e manda uma `CALL`, cujo `Open` trava a linha preparada.

## As decisões que dão a forma

> *Decisão: um pacote e um assembly, só .NET 10 e PostgreSQL.*

> *Decisão: a transação nasce numa linha do catálogo no banco; o C# registra só as etapas em código.*

> *Decisão: um `COMMIT` por gravação, feito pela procedure, com log, chave e efeito juntos; o motor não abre transação.*

> *Decisão: a entrada é JSON conferido pelo layout; a procedure com regra é testada contra banco real.*

> *Decisão: duas fases como apoio à saga da aplicação, sem prazo no motor.*

> *Decisão: um span por operação, e o log guarda contexto, entrada, saída e decisão.*

## O que ainda não fecha

- A publicação não é automática. A release `v2.0.0`, com o pacote e os scripts SQL, foi montada à mão; publicar
  pela tag pede um workflow do GitHub Actions.
- O número de autorização sai de uma sequence e tem lacunas: o reenvio e a falha técnica consomem um número sem
  gravar linha.
