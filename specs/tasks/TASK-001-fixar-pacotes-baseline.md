# Task — TASK-001: Fixar a baseline de pacotes

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Setup
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** nenhuma
**Status:** Concluída

---

## Contexto

A FEAT das guardas fixa, na regra 14, a lista de pacotes aprovados da F1 e diz que pacote só entra no `.csproj` com a versão escrita em `docs/canonical/PACOTES.md`. As versões de `xunit.v3`, `xunit.runner.visualstudio` e `Microsoft.NET.Test.Sdk` ainda não foram decididas e precisam de aprovação do autor. Os pacotes do `Bks.Engine` sem versão decidida ficam como "a fixar na FEAT que o usa".

## Instrução

Criar `docs/canonical/PACOTES.md` com a lista de pacotes por projeto, os quatro papéis de pasta e a exceção nomeada do OTLP, depois de o autor aprovar as versões dos três pacotes de teste.

**Antes de escrever:** apresentar ao autor as versões propostas dos três pacotes de teste e aguardar aprovação. Não escolher versão sozinho.

## Arquivos a criar ou modificar

- `docs/canonical/PACOTES.md` — criar: tabela de pacotes de `Bks.Engine` e de `Bks.Engine.Tests`; tabela dos quatro papéis (pastas e referências permitidas, regra 7 da FEAT); a exceção do exportador OTLP restrita a `Hosting/`

## Critério de aceite

Ter `PACOTES.md` com as duas listas da regra 14, as versões dos três pacotes de teste aprovadas pelo autor, os quatro papéis e a exceção do OTLP, sem pacote de SQL Server nem driver de Redis.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes passando: Cenário 22 — conferido à mão; o teste automatizado depende do leitor (TASK-005)
- [x] Sem regressões nos testes existentes — não há testes ainda
- [x] Task marcada como Concluída neste arquivo

## Registro

- 2026-10-12: versões aprovadas pelo autor — `xunit.v3` 4.0.1, `xunit.runner.visualstudio` 4.0.0, `Microsoft.NET.Test.Sdk` 18.10.1 (opção "assentadas"; as mais recentes tinham três dias de publicação).
- Os pacotes de SQL Server e o driver de Redis aparecem só na seção "Proibidos", fora das listas aprovadas.
