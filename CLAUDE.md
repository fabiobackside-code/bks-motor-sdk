# bks-motor-sdk

Biblioteca .NET 10 reusavel, categoria `backside`, perfil `component`. Publicada em registro
interno; nao ha versao anterior a manter.

## Boot da sessao

1. `X:\2brains\workbench\profile.md` — quem e o usuario e como ele trabalha (LER SEMPRE)
2. `STATUS.md` — onde o projeto parou, o que trava, proximo passo
3. `WORKFLOW.md` — o fluxo de comandos deste perfil
4. `brain/domain/` — o que a biblioteca e
5. `brain/engineering/` — como se constroi aqui; sobrescreve a skill equivalente do kit

## Fonte de verdade

| O que | Onde |
|---|---|
| Contrato publico e specs | `specs/features/`, `specs/tests/`, `specs/tasks/` |
| Decisoes fechadas | `decisions/ADR-NNN.md` |
| Contexto consolidado | `docs/canonical/CONTEXT.md` |
| Arquitetura | `outputs/ARCH-bks-motor-sdk.md` |

Specs citam `docs/canonical/` — nunca `docs/input/` direto.

## Skills deste perfil

`bks-sdd` · `bks-standards` · `bks-dotnet-solutions` · `bks-tests` · `bks-arch` · `api-design`

Renderer de arquitetura: `archify` — diagrama sai como HTML autocontido, nao como bloco Mermaid.

## Regras

O contrato vem antes da implementacao. Mudanca de contrato publico depois de publicado quebra
quem consome: sobe a major, sem excecao.

Não há aplicação aqui — sem host, sem interface, sem `Program.cs` de produção. A exceção nomeada é
`app/dotnet/samples/Bks.Engine.Sample.Api`: API de exemplo só para teste manual da superfície pública,
fora do pacote (ADR-037).

`README.md` e `ARCHITECTURE.md` sao item de DoD, junto com o build e os testes.

## Implementacao

Protocolo LOOP-4 — no maximo quatro tentativas contra goals verificaveis.

Verificacao: `dotnet build` e `dotnet test`.
