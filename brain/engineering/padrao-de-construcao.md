# Padrão de construção do bks-motor-sdk

Como se constrói e se entrega código neste repositório. Vale por cima da skill equivalente do kit: onde as
duas divergem, segue-se esta nota.

## Ciclo de uma task

Cada task roda no protocolo de quatro tentativas, contra metas verificáveis: build limpo, suíte verde,
cenários do teste cobertos e as guardas de arquitetura passando. Correção de defeito começa pelo teste
vermelho: o teste novo falha contra o código antigo antes de o código mudar. A quinta tentativa não existe;
na quarta falha, a task para com um registro de bloqueio.

Uma task só fecha com `README.md` e `ARCHITECTURE.md` atualizados quando ela mexe em tipo público, função
pública ou decisão estrutural. O hook do kit recusa gravar tipo público novo antes disso.

## Build e testes

Tudo roda a partir de `app/dotnet/`:

```
dotnet build --no-incremental
dotnet test
```

- O `Directory.Build.props` liga `Nullable`, desliga `ImplicitUsings` e trata aviso como erro: build com
  aviso é build quebrado.
- A suíte usa xUnit v3 sobre o Microsoft Testing Platform, com o `Assert` nativo. O filtro vai depois de
  `--`, como em `dotnet test --no-build -- --filter-class 'Bks.Engine.Tests.Sql.VerifyTests'`.
- A suíte de SQL sobe um PostgreSQL por Testcontainers e precisa do Docker no ar. Sem ele, os testes falham
  na fixture em 0 ms; nunca são pulados. No Windows, o `DOCKER_HOST` é
  `npipe://./pipe/dockerDesktopLinuxEngine`.
- Papel de banco vale para o cluster inteiro: teste que cria papel usa nome único por teste.

## As guardas

As guardas de arquitetura ficam em `tests/Bks.Engine.Tests/Architecture/` e rodam com a suíte. São treze
detectores, cada um com seus testes, e o `GuardInventoryTests` confere o conjunto. Os que mais pegam no dia a
dia:

| Guarda | O que recusa |
|---|---|
| orçamento de comentário | bloco acima de 5 linhas, marca de severidade ou ponteiro para documento |
| superfície aprovada | membro público fora de `PublicApi/Bks.Engine.publicapi.txt` ou sem documentação XML |
| tipo interno no lugar e espelho da suíte | tipo `internal` de topo fora de `Internal/` e pasta de teste sem par em `src/` |
| nomes de telemetria | nome de span ou métrica fora da lista do `ARCHITECTURE.md` |
| vocabulário e literal de código de erro | termo fora do vocabulário e código de erro escrito como número |

Na mesma pasta, dois testes medem a forma do código sem ser detectores do inventário:

| Teste | O que recusa |
|---|---|
| `ExecutionPathTests` | mais de 6 métodos do motor entre a sessão e o runner, ou 7 nas rotas novas |
| `MethodLengthTests` | método acima de 30 linhas |

Fora dessa pasta, o detector de bloqueio síncrono recusa `.Result` e `.Wait()` sobre tarefa, inclusive numa
propriedade que só se chama `Result`.

Mudar a superfície pública é mudar o contrato: atualize a lista aprovada no mesmo commit. Depois do 1.0.0,
quebra de contrato sobe a versão major.

## Versão e entrega

- A versão mora só na `Version` do `Bks.Engine.csproj`. Testes conferem que o assembly, a linha gravada em
  `bks.schema_version` e o `verify.sql` têm a mesma.
- Script SQL publicado não muda. Correção vira script novo em `migrations/`.
- Toda rotina do motor roda como dono, com `search_path` fixo em `pg_catalog, bks, pg_temp`, pela
  `bks.spx_grant_runtime`.
- A API de exemplo usa só a superfície pública, sem `PackageReference` próprio. O que ela não consegue fazer
  com o público é lacuna da superfície.
- Pacote novo no motor só com aprovação explícita do autor.

## Escrita

Documentação em português do Brasil com acentuação; código e identificadores em inglês. Antes de fechar,
passe a guarda de escrita do kit a partir da raiz do repositório:

```
python ../prj-bks-kit/hooks/scripts/writing_guard.py <arquivos>
```

O `ARCHITECTURE.md` cita a decisão em nota, no formato `> *Decisão: ... (ADR-NNN).*`. O README, o `DEBUG.md` e o
treinamento não citam decisão nem código do processo.

## Hooks do kit que mudam o jeito de trabalhar

- O guarda de segredo decide o que é o projeto pelo diretório do shell. Gravar com o shell fora do
  repositório é recusado: faça `cd` para a raiz antes, ou grave no scratchpad e copie.
- O mesmo guarda recusa comando que cita nome de arquivo com cara de segredo, como o arquivo de ambiente
  local. Escolha outro sufixo para arquivo de variáveis de pipeline, como `release.vars`.
- Remoção recursiva de pasta dentro do repositório é recusada; apague arquivo por arquivo.
