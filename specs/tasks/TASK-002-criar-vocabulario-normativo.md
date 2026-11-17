# Task — TASK-002: Criar o vocabulário normativo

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

A guarda de vocabulário confronta os tipos públicos com `docs/canonical/VOCABULARIO.md`. O dicionário nasce nesta FEAT com todo o léxico de tipos públicos já fixado no CONTEXT v12 e no PRD v9, todas as linhas em `planejado`, porque ainda não há código do motor.

## Instrução

Criar `docs/canonical/VOCABULARIO.md` com uma linha por tipo público nomeado no CONTEXT v12 e no PRD v9.

Tipo citado sem namespace definido no canônico não ganha namespace inventado: a linha entra com o namespace em branco e o caso é reportado ao autor.

## Arquivos a criar ou modificar

- `docs/canonical/VOCABULARIO.md` — criar: tabela com as colunas `Papel`, `Tipo`, `Namespace` e `Estado`; todas as linhas `planejado`; nome genérico escrito como em C# (`BksResult<T>`)

## Critério de aceite

Ter `VOCABULARIO.md` com as quatro colunas, todas as linhas `planejado`, e cada tipo público citado no CONTEXT v12 e no PRD v9 presente, no namespace que eles fixam.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes passando: Cenário 20 — conferido à mão; o teste automatizado depende do leitor (TASK-005)
- [x] Sem regressões nos testes existentes — não há testes ainda
- [x] Task marcada como Concluída neste arquivo

## Registro

- 2026-10-12: 17 tipos, todos `planejado`. Duas lacunas do canônico foram ao autor e viraram o ADR-038: portas com prefixo `IBks`, e o namespace de `BksSessionScope`, `BksErrorOrigin` e `BksStatus`.
- Ficam fora, por não terem nome no canônico: as portas de runner e de segredo, a fábrica de sessão, o envelope, os modos de execução, o executor-template, o estado de recuperação e a classe de extensão do `AddBksEngine`. Entram com a FEAT que os nomeia.
