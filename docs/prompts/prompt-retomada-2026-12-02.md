# Retomada — reenvio e cache, depois da TASK-111

**Onde parou:** a especificação de feature (FEAT) `specs/features/FEAT-idempotencia-replay-cache.md` está aprovada, com 42 regras. As
TASKs 106 a 111 estão concluídas, e a TASK-112 está em andamento, com os testes do cache escritos. Último
commit de código: `b49ec89`.

**O que a conversa decidiu e ainda não está no código:**
- regra 42: a chave é de quem a gera e a encaminha; o motor só a registra e confere, e não a prende ao
  usuário. O README do motor diz isso na TASK-116.

**Abra a sessão na raiz do repositório e siga nesta ordem:**

1. Rode `/bks:brain`.
2. Ache por que quatro testes do `ErrorMappingTests` passam sozinhos e falham na suíte inteira, com `50105`
   no lugar de `50103` e de `Business`. Pistas:
   - começou na TASK-112, que acrescentou o `IdempotencyCacheTests`, o `TestIdempotencyCache`, a
     conformidade em `Contracts/` e o gancho `configure` no `EndToEndTestKit.Engine`;
   - sem o teste do cancelamento no cache, três seguem falhando;
   - comece rodando a suíte com `--filter "FullyQualifiedName!~IdempotencyCacheTests"`.
3. Pergunte ao autor se o construtor de `BksIdempotencyLookup` vira público ou se a suíte de conformidade
   segue chamando-o por reflexão.
4. Feche a TASK-112 e siga com `/bks:loop` nas TASKs 113 a 117, pelo
   `specs/tasks/INDEX-idempotencia-replay-cache.md`.

**Verificação:** `dotnet build Bks.Engine.slnx` e `dotnet test Bks.Engine.slnx --no-build`, em
`app/dotnet/`, com o Docker Desktop rodando.
