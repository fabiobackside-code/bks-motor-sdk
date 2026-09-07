# STATUS — bks-motor-sdk

> Ponto de entrada do projeto. Leia so este arquivo para saber onde as coisas estao e o que fazer
> a seguir. Atualizado pelo `/save` ao fim de cada sessao; lido pelo `/brain`.
>
> Ultima atualizacao: 2026-09-07

---

## Em uma frase

Projeto criado com o esqueleto canonico; nada de material de entrada ainda — o escopo da
biblioteca nao existe em `docs/input/`.

---

## Fase atual

**Levantamento** — reunir o material que define o contrato publico da biblioteca. Encerra quando
`docs/input/` tiver escopo suficiente para o `/canonize` produzir um `CONTEXT.md` sem lacuna.

---

## O que trava

Nada trava.

---

## Proximo passo

Rodar `/note escopo` na raiz deste repositorio e registrar em `docs/input/notas/` o que a
biblioteca expoe: qual capacidade ela entrega, quem a consome e o que fica de fora.

---

## Aberto

- Registro interno de publicacao a definir (Nexus, GitLab Package Registry ou outro)
- Nome do assembly e do pacote ainda nao fixados
- Sem versao anterior a manter — nao ha compatibilidade retroativa a preservar

---

## Onde estao as coisas

| O que | Onde |
|---|---|
| Fluxo de comandos | `WORKFLOW.md` |
| Marcos e sessoes | `JOURNAL.md` |
| Decisoes | `decisions/` |
| Especificacoes | `specs/features/`, `specs/tests/`, `specs/tasks/` |
| Contexto consolidado | `docs/canonical/` |
| Material bruto | `docs/input/` |
| Dominio do produto | `brain/domain/` |
| Padroes tecnicos deste projeto | `brain/engineering/` |
