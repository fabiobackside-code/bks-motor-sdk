# bks-motor-sdk

> Categoria: backside · Perfil: component · Criado em 2026-09-07 · Status: levantamento

Biblioteca .NET 10 reusavel, consumida por outros projetos e publicada em registro interno. Nao e
aplicacao: nao ha host, interface nem `Program.cs` de producao.

Para saber **onde o projeto esta**, leia `STATUS.md`. Para o **fluxo de comandos**, `WORKFLOW.md`.
Este README diz onde cada coisa entra.

## O ciclo de vida

```
docs/input/  ->  docs/design/  ->  /canonize  ->  docs/canonical/CONTEXT.md  ->
/spec  ->  specs/  ->  /arch  ->  outputs/  ->  /loop  ->  app/
```

Regra de ouro: **specs so citam `docs/canonical/`** — nunca material bruto de `docs/input/` nem
rascunho de `docs/design/`. Se uma spec precisar de algo que so existe no bruto, o canonico esta
incompleto: rode `/canonize` de novo antes de seguir.

Neste perfil o contrato publico e o primeiro artefato. `/spec` desenha a API antes de existir
implementacao, e `TEST-*.md` prova esse contrato — quem consome a biblioteca depende dele.

## Onde colocar material

| Voce tem isto | Coloque em |
|---|---|
| Escopo, proposta, requisito de quem vai consumir | `docs/input/scope/` |
| Entrevista, transcricao, resposta de formulario | `docs/input/interviews/` |
| Artigo, norma, contrato de API existente, benchmark | `docs/input/research/` |
| Print, diagrama de referencia, imagem | `docs/input/assets/` |
| Nota viva sua, escrita pelo `/note` | `docs/input/notas/` |
| Sua propria analise, notas de reuniao, rascunho | `docs/design/` |
| Codigo ou prototipo de referencia | `app/` |

`docs/input/` e material bruto e imutavel — nao edite o que esta la; o que ficar superado vai
para `docs/history/`.

Conhecimento tecnico transversal (Hexagonal, DDD, TXC, .NET) mora em `knowledge/` do vault, nao
aqui. Neste repositorio entra so o que e desta biblioteca.

## Estrutura

| Pasta | O que e |
|---|---|
| `app/` | codigo da biblioteca |
| `specs/{features,tests,tasks}/` | specs bks-sdd deste projeto |
| `decisions/` | ADRs deste projeto |
| `outputs/` | entregaveis — `ARCH-bks-motor-sdk.md`, documentos |
| `brain/domain/` | o que a biblioteca e |
| `brain/engineering/` | como se constroi aqui |
| `docs/canonical/` | `CONTEXT.md`, gerado pelo `/canonize` |
| `docs/prompts/` | prompt de cada rodada de `/canonize` |
| `docs/history/` | versoes superadas |

## Verificacao

```
dotnet build
dotnet test
```

`README.md` e `ARCHITECTURE.md` atualizados sao item de DoD, na mesma lista do build e dos testes.
