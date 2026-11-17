# Bks.Engine.Sample.Api

API de exemplo do motor `Bks.Engine`, só para teste manual da superfície pública. Não é parte do pacote
e não vai para produção.

Ela mostra o motor em três domínios de uso, cada um num grupo de rotas com o seu canal:

| Grupo | Canal | Domínio |
|---|---|---|
| `/wallet` | `wallet` | carteira: validar senha, consultar saldo, transferir entre contas |
| `/gym` | `gym` | academia: cadastrar aluno, consultar o treino do dia, anotar feedback |
| `/clinic` | `clinic` | clínica: agendar consulta, consultar a agenda, cadastrar médico |

Por enquanto cada grupo tem só `POST /{grupo}/session`, que abre a sessão do motor e a descarta. As
transações de cada domínio, com as procedures e as tabelas delas, entram com a transação do motor.

## O que é preciso

- SDK do .NET 10: `dotnet --version` começa com `10.`.
- Um PostgreSQL local, para a string de conexão. Nesta etapa a sessão não conecta ao banco: basta a
  string válida, com `Host` e `Database`.

## A string de conexão

A string de conexão não entra no repositório. O `appsettings.json` versionado traz só o `TenantId` e o
nome do segredo, `ConnectionSecretName`. A string vem de user-secrets:

```
dotnet user-secrets set "Bks:Secrets:ConnectionString" "Host=localhost;Database=bks;Username=bks" --project samples/Bks.Engine.Sample.Api
```

Ou da variável de ambiente, que vale também fora do ambiente de desenvolvimento:

```
Bks__Secrets__ConnectionString=Host=localhost;Database=bks;Username=bks
```

Com `Host=localhost` ou `127.0.0.1`, o motor aceita a string sem SSL (Secure Sockets Layer). Com outro
host, a string precisa de `SSL Mode=Require`, `VerifyCA` ou `VerifyFull`, senão a sessão recusa com
`52002`.

## Como subir

A partir de `app/dotnet/`:

```
dotnet run --project samples/Bks.Engine.Sample.Api
```

A API sobe em `http://localhost:5080`.

## O que o `.http` exercita

`Bks.Engine.Sample.Api.http` traz três chamadas por domínio:

| Chamada | Cabeçalhos | Resposta | O que mostra |
|---|---|---|---|
| sessão aberta | `X-User-Id`, `X-Device-Id` | `204` | a cascata da abertura inteira: identidade, segredo e política |
| identidade recusada | só `X-Device-Id` | `422` | o host confiável recusa sem usuário, com `70001` |
| cabeçalho inválido | só `X-User-Id` | `422` | o primeiro passo recusa sem dispositivo, com `40001` |

A clínica traz também `X-Approver-Id`, que vai à identidade como aprovador.

## Como a falha vira resposta

O motor não decide o que o cliente vê. A API de exemplo mostra uma política de exposição, a mesma da
API de depuração do motor NQuantic: toda recusa sai `422`, com a coleção inteira de erros, na ordem em
que o motor a devolveu. Quem recebe escolhe o que mostrar.

```json
{
  "errors": [
    { "code": 70001, "type": "Security", "message": "Identidade recusada." },
    { "code": 60999, "type": "Business", "message": "Transação não concluída" }
  ]
}
```

O primeiro erro é o técnico, com o código da capacidade; o último é o reportável, com o código e a
mensagem padrão das options. A fonte de cada erro vai só ao log da API, nunca à resposta.
