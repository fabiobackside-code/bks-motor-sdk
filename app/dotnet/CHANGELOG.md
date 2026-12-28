# Histórico do Bks.Engine

## 2.0.0-alpha.3 — 2026-12-28

Reescrita do motor. Quebra o contrato do 1.0.0 inteiro, na API pública, no esquema SQL e na assinatura da
procedure. O caminho está em `MIGRATION.md`.

### O que entra

- Sessão por tenant: tenant, banco e identidade são resolvidos na abertura, e um motor atende vários tenants.
- Transação em fase única com 4 idas ao banco e 1 commit, contra 6 idas e 3 commits do 1.0.0.
- Catálogo `bks.transactionCatalog` por código e versão. A transação nasce no banco; o C# registra só a que
  tem etapa em código.
- Conferência do JSON pelo layout do catálogo, com um erro por campo. O campo sensível não vai ao log.
- Procedure de quatro parâmetros em JSON: cabeçalho, entrada, saída e recusa.
- Contrato do cliente, para procedures que já existem com outra assinatura.
- Cinco etapas fixas, as quatro em código opcionais, que rodam em toda fase.
- Contexto da transação: um conjunto fixo do motor e um espaço do cliente.
- Número de autorização (NSU) em toda transação gravada. Ele e a chave de idempotência localizam a transação.
- Duas fases para a saga do cliente: preparar, e depois confirmar ou desfazer com entrada nova. O campo
  preenchido na preparação fica fixo.
- Estorno como código próprio do catálogo, um por original.
- Consulta das preparadas abertas.
- API de exemplo em `samples/Bks.Engine.Sample.Api`, para teste manual.
- Solution com o motor e os testes em `src/`, `src/Bks.Engine` e `src/Bks.Engine.Tests`, e a API de exemplo em
  `samples/`. Os serviços internos ficam em `Domain/Services`.

### O que sai

- `BksEngineOptions` com tenant fixo, `IBksSessionFactory` e `BksRequestHeader`.
- Envelope, executor e as mensagens por ação.
- `ExecutePendingAsync`, `EvaluateAsync`, `RecoverAsync`, `RecoverByKeyAsync` e `CloseUnknownAsync`.
- A compensação automática dentro do motor: a perna externa é da saga do cliente.
- Os códigos de erro numéricos, no lugar de códigos em texto como `INPUT.REQUIRED`.
- O cache de idempotência do consumidor, o provedor de segredo e o de data de referência.
- `AddBksEngineTelemetry`: o motor emite spans e medidas na fonte `Bks.Engine`, e o exportador é da aplicação.
