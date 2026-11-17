# PRD v2 — arquivo ausente

A versão 2 do PRD foi escrita e substituída pela v3 **na mesma sessão de 2026-09-10**, sem ter sido
commitada nem arquivada. O arquivo não é recuperável.

## O que ela era

Um PRD único da plataforma .NET, com os requisitos funcionais escritos em C# (R1-R50) e uma seção
`§6a Requisitos de plataforma` com treze linhas comparando .NET e Go lado a lado.

## Por que foi substituída

O arranjo fazia o .NET parecer o default e o Go parecer o ajuste — `§5` era "os requisitos" e `§6a`
era "a exceção" — quando o ADR-008 estabelece que nenhuma das duas plataformas é default, e a
especificação neutra é. A v3 divide em PRD comum mais dois derivados.

## Onde o conteúdo dela está

| O que havia na v2 | Onde está agora |
|---|---|
| requisitos funcionais em C# | `PRD-bks-motor-sdk.md` v3 §5, reescritos em comportamento |
| `§6a`, coluna .NET | `PRD-bks-motor-sdk-dotnet.md`, como `RN*` |
| `§6a`, coluna Go | `PRD-bks-motor-sdk-go.md`, como `RG*` |
| plano de entrega intercalado | `PRD-bks-motor-sdk.md` v3 §9, inalterado em substância |
| riscos A1 e A10 | `PRD-bks-motor-sdk.md` v3 §11 — A1 rebaixado de Alto para Médio |

Nenhuma decisão se perdeu. O que não existe é o arquivo intermediário.
