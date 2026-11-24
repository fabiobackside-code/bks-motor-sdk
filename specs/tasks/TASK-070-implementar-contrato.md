---
relacionada: [ADR-039, ADR-041, ADR-053]
---
# Task — TASK-070: Implementar o contrato da mensagem

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Hydrate — o contrato
**Agente:** implementador
**Dependências:** TASK-069
**Status:** Concluída em 2026-11-23

---

## Contexto

Os testes da TASK-069 estão vermelhos. É a primeira task que precisa do `NJsonSchema`: a versão 11.6.1
está aprovada no `PACOTES.md`, e o papel de pasta `Internal/Contract/**` já o admite. Ele traz o
`Newtonsoft.Json` como dependência, que o código do motor não referencia. As regras são as 16 a 22 da
FEAT (especificação de feature).

## Instrução

- Acrescentar `<PackageReference Include="NJsonSchema" Version="11.6.1" />` ao `.csproj` do
  `Bks.Engine`. Se a restauração trouxer aviso de conflito de versão transitiva, parar e relatar.
- Conferir que a guarda de baseline aceita o pacote e que as de pureza e de fronteira seguem verdes.
- O código de `Internal/Contract/` usa só `NJsonSchema`, `System.*` e `Bks.Engine.*`. Se a API do
  `NJsonSchema` exigir um `using Newtonsoft.Json`, parar e relatar: o papel de pasta não o admite.
- Em `Internal/Contract/`: o batimento, como serviço interno registrado no contêiner, memoizado por
  código, versão e tipo; a validação de instância, um erro `40005` por violação; schema que não se lê,
  `50102`.
- O nome comparado no batimento é o que `JsonSerializerDefaults.Web` escreve, `[JsonPropertyName]`
  incluído, por comparação ordinal.
- O núcleo chama a fábrica do envelope com o contexto montado pela TASK-068 e confere o contrato antes
  da `[20]`, quando o código a tem, ou antes da `[40]`.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Bks.Engine.csproj` — modificar
- `app/dotnet/src/Bks.Engine/Internal/Contract/` — criar: batimento e validação
- `app/dotnet/src/Bks.Engine/Internal/Pipeline/` — modificar: a fábrica do envelope e a fase do contrato
- `app/dotnet/ARCHITECTURE.md` — modificar: o contrato, o draft-07 e por que o batimento é memoizado

## Critério de aceite

Os testes da TASK-069 passam. A suíte inteira segue verde, guardas de baseline, pureza e fronteira
incluídas, com `ignorados: 0`. Build sem aviso de restauração.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes passando: 4 e 20
- [x] Estado de cada fase verificado no valor que ela devolve
- [x] Sem regressões nos testes existentes
- [x] ARCHITECTURE.md atualizado com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] `writing_guard` sem achado no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
