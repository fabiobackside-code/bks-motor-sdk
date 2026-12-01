# Status · bks-motor-sdk
> Espelho gerado de STATUS.md e outputs/run/. Não editar à mão. Atualizado: 2026-11-17 16:48

Modo: colaborativo · Etapa: sem execução em ondas · Concluídas: 0/0

## Em uma frase
**A FEAT de transação começou**: o autor a partiu em quatro — 4a executor e caminho feliz com
compensação, 4b idempotência e replay, 4c recuperação, decisão e estorno, 4d etapas opcionais e avaliação
—, e a 4a está **aprovada**, com o `TEST` aprovado: 72 critérios de aceite, 56 cenários e 18 bordas. As
decisões de contrato estão no ADR-053. As 29 TASKs da 4a, de 059 a 087, estão escritas, com o índice; a
TASK-068 espera uma decisão de nome. Três das seis FEATs do 1.0.0 seguem
concluídas: guardas, composição e sessão, e esquema SQL.

## Próximo passo
1. **Duas decisões do autor sobre as TASKs da 4a:**
   - o nome da constante pública do motivo da recusa de autorização em `BksDiagnostics`, que a TASK-068
     cria; a proposta é `bks.authorization.refusal`, no padrão de `bks.identity.refusal`;
   - mover a borda E17 da TASK-087 para o par 083/084, automatizada com `ActivityListener`, porque a
     API de exemplo não compõe telemetria nesta FEAT.
2. **Commit** das specs da 4a, do ADR-053 e do `PACOTES.md`.
3. **`/bks:loop` da TASK-059** e seguir o índice. Alguns pares podem não começar em vermelho — os
   cenários 49, 55 e 56 e parte da TASK-075 —; as TASKs mandam registrar isso no Status delas.
4. `/bks:canonize` e `/bks:prd`, para o canônico e o PRD absorverem o ADR-052 e o ADR-053: o recorte em
   quatro FEATs, o draft-07, o `NJsonSchema`, o autorizador e a compensação na 4a.

**Depois do 1.0.0:** SQL Server, como minor [ADR-035, ADR-041].

## Itens da spec
nenhum

## Falhas
nenhuma

## Bloqueios
nenhum
