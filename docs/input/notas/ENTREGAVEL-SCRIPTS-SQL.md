# Entregavel — scripts SQL do motor

## Estado em 2026-09-08

`[AUTOR]` O componente deste projeto nao entrega so a biblioteca .NET. Entrega **tambem os scripts
SQL necessarios para o motor funcionar**. Sem eles o pacote nao roda: o motor fala com o banco so
por stored procedure, e as procedures e tabelas de que ele depende nao existem no banco do
consumidor por padrao.

Ja fixado no [ADR-002], que definiu o entregavel como "SDK mais scripts de banco". Esta nota reforca
o ponto e registra o que ele implica na pratica.

### O que os scripts cobrem

- **Schema do journal** — `bks_transaction`, `bks_transaction_step`, `bks_idempotency` e o que mais
  o registro em duas camadas exigir
- **Tabela de log de negocio**
- **As `spx` auxiliares do motor** — `spxLogTransaction` e as demais que o pipeline chama
- **Template de `spt` normativo** — o modelo que toda procedure de negocio obedece para ser
  transacionada pelo motor: assinatura unica, 15 parametros de entrada mais `@pPayload` e 4 de
  saida, controle proprio de `BEGIN TRAN`/`COMMIT`/`ROLLBACK`

### Por que isso importa para o consumidor

Quem referencia `Bks.Engine` precisa provisionar o banco antes de a primeira transacao rodar. O
pacote sem os scripts seria uma biblioteca que compila e falha em execucao.

Ha um dialeto por banco: `Bks.Engine.SqlServer` e `Bks.Engine.PostgreSql` tem cada um o seu conjunto
de scripts. O template de `spt` tambem varia com o dialeto.

> [!uncertain] **Como os scripts chegam ao consumidor.** Embutidos no pacote como recurso, publicados
> em artefato separado, ou versionados so no repositorio? Nenhuma fonte decide.

> [!uncertain] **Versionamento dos scripts em relacao ao pacote.** Se o schema do journal mudar numa
> versao do motor, como o consumidor migra o banco dele? Nao ha decisao sobre migracao.

### Relacao com pendencias ja registradas

O **arquivo do template de `spt`** consta como pendencia no `STATUS.md`: decidido normativo, ainda
nao escrito. Esta nota nao o resolve — so situa o template dentro do entregavel maior.
