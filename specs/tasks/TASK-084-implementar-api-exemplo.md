---
relacionada: [ADR-037, ADR-041, ADR-046, ADR-048, ADR-053, ADR-054]
---
# Task — TASK-084: Implementar as seis transações da API de exemplo

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-083 e TASK-078
**Status:** Concluída em 2026-11-24, na primeira tentativa do LOOP-4. Build com `0 Aviso(s) · 0 Erro(s)`;
testes com `total: 458 · falhou: 0 · ignorados: 0`. Entraram os doze scripts de `sql/`, os quatro tipos de
cada transação nas pastas `Wallet/`, `Gym/` e `Clinic/`, um módulo por domínio com o registro e as rotas, e
a rota genérica em `Transactions/`; a `SessionEndpoints` e a pasta `Sessions/` saíram.

Além da suíte, a API subiu contra um PostgreSQL descartável, com a instalação e o `sql/` aplicados pelo
`psql`. As doze chamadas de sucesso e de recusa responderam como o `.http` diz. O log ficou só com as duas
gravações, as chaves em 2 ou em 3 com `62201` e `62301`, e o log da API sem a senha. A chamada manual pelo
`.http` segue para a TASK-087.

Escolhas desta task:
- a senha inválida, e a conta que não existe, recusam com `62101`, e a válida devolve `valid` verdadeiro;
- a regra do aluno no `ApplyRuleAsync` é a idade mínima de 14 anos na data de referência, com `62201`;
  o erro leva a origem `Engine`, como os executores da suíte, porque o `BksErrorOrigin` não tem origem
  de aplicação;
- os demais códigos: `62102` conta não encontrada, `62202` dia sem treino, `62203` aluno sem nome,
  `62302` médico não encontrado;
- os testes da TASK-083 passaram a abrir o motor no tenant `demo`, o da carga e do `appsettings.json`.

---

## Contexto

Os cenários 51 e 66 estão vermelhos. Entram as seis transações da tabela da regra 73 da
FEAT (especificação de feature): validar senha, consultar saldo, cadastrar aluno, consultar o treino do
dia, cadastrar médico e consultar a agenda. A API mostra o uso ideal: sem comentário, nome ou rota que
diga que algo mudou. Usa só a superfície pública e não tem `PackageReference`.

Toda transação deriva da base única e percorre `Validate`, `Execute` e `Confirm`. Cadastrar aluno e
cadastrar médico mostram, lado a lado, a regra no `ApplyRuleAsync` e a regra na `spt`.

## Instrução

- **SQL**, em `samples/Bks.Engine.Sample.Api/sql/`, com prefixo numérico: as tabelas dos três domínios,
  as seis `spt` a partir do template, as linhas do catálogo e a carga de exemplo das consultas.
- **Linhas do catálogo:** `input_schema` e `output_schema` em draft-07, e `writes_log`,
  `uses_idempotency` e `rule_in_spt` como na tabela da regra 73.
- **`spt`:** a que grava declara `c_persists := true`; a de consulta, `false`. A de consulta deixa o
  `Confirm` e o `Cancel` sem negócio. A senha é comparada com `crypt` do `pgcrypto`, algoritmo `bf`, e só
  válido ou inválido volta.
- **Regra na `spt`, cadastrar médico, regra 84:** os dois pontos de regra do template recusam o médico
  já cadastrado no tenant com `Business` `62301`. O do `Validate` consulta e recusa cedo. O do `Execute`
  grava contra um índice único de tenant e registro do médico, na tabela de médicos, e traduz a
  violação `23505` desse índice para o `62301`. Os dois
  agem pelo modo que o motor passa no `p_context`. As demais `spt` deixam os pontos vazios.
- **Erros de negócio** das `spt` na faixa da regra 78: `62100` a `62199` na carteira, `62200` a `62299` na
  academia, `62300` a `62399` na clínica.
- **Código**: por transação, a entrada, o envelope, a saída e o executor, todos derivados de
  `BksTransactionalExecutor<TEnvelope, TValidation, TOut>`. Cadastrar aluno só com `ApplyRuleAsync`, que
  aplica a regra. Cadastrar médico com um `ApplyRuleAsync` que só devolve a validação, sem uso no código
  com a regra na `spt`. As quatro consultas com um `ApplyRuleAsync` que só devolve a validação. O registro
  com `AddBksTransaction`.
- **Rotas**: um `POST` por transação, no grupo dela; o cabeçalho montado como hoje. O cabeçalho HTTP
  `Idempotency-Key` é obrigatório nas duas que gravam; as consultas não o leem. Toda recusa sai `422` com
  a coleção. A rota `POST /{grupo}/session` sai.
- **`.http`**: por transação, uma chamada de sucesso e uma recusa; a senha com uma válida e uma inválida;
  cadastrar médico com a recusa do médico repetido.
- **README da API de exemplo**: o que cada rota e cada chamada exercita, as três colunas de cada linha do
  catálogo, os dois pontos de regra do cadastro de médico e como aplicar o `sql/`.

## Arquivos a criar ou modificar

- `app/dotnet/samples/Bks.Engine.Sample.Api/sql/` — criar
- `app/dotnet/samples/Bks.Engine.Sample.Api/` — modificar: domínios, rotas e registro
- `app/dotnet/samples/Bks.Engine.Sample.Api/Bks.Engine.Sample.Api.http` — modificar
- `app/dotnet/samples/Bks.Engine.Sample.Api/README.md` — modificar

## Critério de aceite

Os cenários 51 e 66 e a borda `E17` passam, e a solution compila sem aviso. A suíte inteira segue verde,
com `ignorados: 0`. A chamada manual do `.http` fica para a TASK-087.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes passando: 51 e 66; borda `E17`
- [x] Sem regressões nos testes existentes
- [x] A API de exemplo sem `PackageReference` e fora de `InternalsVisibleTo`
- [x] README da API de exemplo atualizado com o que esta task produziu
- [x] Comentários seguem a convenção, também nos `--` do SQL
- [x] `writing_guard` sem achado no README da API de exemplo
- [x] Task marcada como Concluída neste arquivo
