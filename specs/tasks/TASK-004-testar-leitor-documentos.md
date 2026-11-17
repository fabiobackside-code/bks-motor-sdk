# Task — TASK-004: Testar o leitor de documentos

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-002, TASK-003
**Status:** Concluída

---

## Contexto

Toda guarda que usa lista lê a lista de `PACOTES.md` ou `VOCABULARIO.md`, achados subindo do diretório do assembly de teste até `docs/canonical/`. Documento ausente reprova a guarda, sem pular. O leitor devolve `record`s.

## Instrução

Escrever os testes do leitor de documentos normativos, em vermelho, antes da implementação.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/Documents/NormativeDocumentReaderTests.cs` — criar

## Critério de aceite

Ter testes que falham por falta do leitor e cobrem: leitura das listas de pacotes por projeto, dos papéis de pasta, da exceção do OTLP e das linhas do vocabulário; documento ausente produzindo falha que nomeia o arquivo.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes escritos como teste, em vermelho: E2; base dos cenários 17, 18, 21, 22 e 23
- [x] Os testes que já existiam seguem verdes — não havia testes
- [x] Task marcada como Concluída neste arquivo

## Registro

- 2026-10-12. 12 testes em `Architecture/Documents/NormativeDocumentReaderTests.cs`: pacotes por projeto, versão "a fixar" como nula, proibidos fora da lista, papéis, fronteira, exceção nomeada, vocabulário com estados, estado desconhecido recusado, leitura dos documentos reais a partir da saída do teste, e documento ausente nomeando o arquivo (E2).
- As amostras de markdown usam nomes fictícios (`Sample.*`), para não copiar nenhuma lista real (cenário 23).
- Para os testes compilarem, a TASK cria os `record`s do modelo e o leitor com os quatro métodos lançando `NotImplementedException`. A TASK-005 preenche os métodos.
- `dotnet test` exigiu `app/dotnet/global.json` com `"test": { "runner": "Microsoft.Testing.Platform" }`: o SDK 10 recusa o modo VSTest com o xUnit v3 4.x. Registrado no `ARCHITECTURE.md`.
- `dotnet build`: `0 Aviso(s)`, `0 Erro(s)`. `dotnet test Bks.Engine.slnx`: `total: 12 · falhou: 12 · concluído com êxito: 0 · ignorados: 0` — todos por `NotImplementedException`.
