# Módulo 1 — O ambiente e a anatomia de uma transação

**Objetivo:** subir a API de exemplo contra um PostgreSQL local, chamar as quatro consultas e ler a
resposta de recusa do motor.

**Duração estimada:** 60 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 10 |
| Preparação do ambiente | 15 |
| Demonstração | 10 |
| Exercícios | 25 |

**Pré-requisito:** SDK do .NET 10, um PostgreSQL local com o banco `bks` e o `psql`. Os caminhos abaixo
partem de `app/dotnet/` no repositório do motor.

## Conceito

O `Bks.Engine` é uma biblioteca, não um serviço. A API referencia o motor, abre uma sessão por
requisição e pede a transação pelo código, como `GYM.WORKOUT.GET`.

O motor fala com o banco só por stored procedure. A do consumidor é a `spt`, uma por código. As do
motor ficam no schema `bks`, com os prefixos `spx` e `fcn`. O motor nunca escreve `INSERT` nem `SELECT`
direto.

Cada transação tem quatro tipos na pasta do domínio:

- **a entrada**, o corpo que o cliente manda, como `WorkoutInput`;
- **o envelope**, que diz qual mensagem vai à `spt`, como `WorkoutEnvelope`;
- **a saída**, o que volta ao cliente, como `Workout`;
- **o executor**, derivado de `BksTransactionalExecutor`, que tem a regra no `ApplyRuleAsync`.

O motor conduz o executor numa ordem fixa: `Validate`, regra, `Execute` e `Confirm`. Cada passo chama a
mesma `spt`, com uma máscara que diz a ação.

A linha do catálogo, `bks.transaction_catalog`, declara três colunas por código. `writes_log` liga o log
de negócio. `uses_idempotency` exige a chave de idempotência. `rule_in_spt` diz se a regra mora na `spt`
ou no `ApplyRuleAsync`. As quatro consultas do exemplo têm as três desligadas.

**A recusa sai sempre `422`.** A API de exemplo devolve a coleção de erros do motor, na ordem em que ele
a montou. Cada item traz `code`, `type` e `message`.

Há duas formas de recusa:

- **a de negócio**, de tipo `Business`, sai sozinha: `[62202]`;
- **a técnica**, de tipo `Contract` ou `Infrastructure`, sai seguida do erro reportável `60999`, "Transação
  não concluída".

Os códigos de negócio do exemplo seguem a faixa do domínio: `62100` a `62199` na carteira, `62200` a
`62299` na academia e `62300` a `62399` na clínica.

## Preparação do ambiente

1. Aplique a instalação do motor, de `app/sql/postgresql/`, pelo roteiro de `app/sql/README.md`.
2. Aplique os scripts da API, a partir de `samples/Bks.Engine.Sample.Api/`:

```
for f in sql/*.sql; do psql -v ON_ERROR_STOP=1 -d bks -f "$f"; done
```

3. Grave a string de conexão em user-secrets, a partir de `app/dotnet/`:

```
dotnet user-secrets set "Bks:Secrets:ConnectionString" "Host=localhost;Database=bks;Username=bks" --project samples/Bks.Engine.Sample.Api
```

4. Suba a API:

```
dotnet run --project samples/Bks.Engine.Sample.Api
```

A API responde em `http://localhost:5080`. As chamadas deste treinamento usam a sintaxe dos arquivos
`.http`, que rodam no Visual Studio, no Rider ou na extensão REST Client do Visual Studio Code.

A carga traz o tenant `demo`, as contas `acc-001` e `acc-002`, o treino de segunda a sexta e os médicos
`CRM-SP-100001` e `CRM-SP-100002`, com uma consulta cada.

## Demonstração

Abra `samples/Bks.Engine.Sample.Api/Bks.Engine.Sample.Api.http` e rode as duas chamadas do treino:
"Academia: treino do dia" e "Academia: dia sem treino".

```http
POST {{api}}/gym/workout
Content-Type: application/json
X-User-Id: u-1
X-Device-Id: dev-1

{ "weekday": 3 }
```

A primeira devolve `200` com o treino de quarta. A segunda, com `weekday` 7, devolve `422`:

```json
{ "errors": [ { "code": 62202, "type": "Business", "message": "Não há treino para o dia." } ] }
```

Mostre o caminho no código. O `GymModule` registra o código com `AddBksTransaction` e mapeia a rota com
`MapTransaction`. O `WorkoutExecutor` só devolve o que o `Validate` trouxe. Quem recusa o domingo é a
`gym.spt_workout_get`, no bloco `Execute`.

## Exercícios

Use este cabeçalho de arquivo em todas as chamadas, com `X-User-Id: u-1` e `X-Device-Id: dev-1` em cada
requisição, salvo quando o exercício pede outra coisa:

```http
@api = http://localhost:5080
```

**Exercício 1 — o saldo.** Consulte o saldo da `acc-002` em `POST /wallet/balance`. Anote o status HTTP e
os campos da resposta.

**Exercício 2 — o treino de quarta.** Peça o treino com `weekday` 3. Anote o `title` e quantos itens vêm em
`exercises`.

**Exercício 3 — o contrato da entrada.** Peça o treino com `weekday` 8. Anote os códigos e os tipos da
recusa. Explique por que a recusa não é `62202`.

**Exercício 4 — a senha.** Chame `POST /wallet/password/validate` duas vezes: a `acc-001` com a senha
`errada`, e a conta `acc-999`, que não existe, com qualquer senha. Compare os dois códigos.

**Exercício 5 — o cabeçalho da sessão.** Chame `POST /wallet/balance` com a `acc-002`, sem o cabeçalho
`X-Device-Id`. Anote os códigos da recusa e diga quem recusou: a `spt` ou a abertura da sessão.

**Exercício 6 — a agenda.** Chame `POST /clinic/schedule` com `{ "registry": null }`. Anote quantas
consultas vêm e o `patient` da primeira.

**Exercício 7 — consulta não grava.** Depois dos exercícios anteriores, rode no `psql`:

```sql
SELECT count(*) FROM bks.business_log
 WHERE tenant_id = 'demo'
   AND transaction_code IN ('WALLET.BALANCE.GET', 'GYM.WORKOUT.GET', 'WALLET.PASSWORD.VALIDATE', 'CLINIC.SCHEDULE.GET');
```

Anote o resultado e diga qual coluna do catálogo o explica.

## Gabarito

**Exercício 1.** `200` com `{ "account_id": "acc-002", "balance": 42.50 }`, o saldo da carga.

**Exercício 2.** `200`, `title` igual a `"Pernas"` e três itens em `exercises`: agachamento, leg press e
cadeira extensora.

**Exercício 3.** `422` com dois erros: `40005`, tipo `Contract`, e `60999`, tipo `Business`. O
`input_schema` do catálogo limita `weekday` de 1 a 7. O motor confere a mensagem contra o schema antes de
chamar a `spt`, e por isso a `spt` nunca vê o 8. O `40005` é técnico e ganha o reportável `60999`.

**Exercício 4.** As duas recusam com `422` e `62101`, "Conta ou senha inválida". A `spt` calcula o hash
contra um valor fixo quando a conta não existe. O código e o tempo de resposta não dizem se a conta existe.

**Exercício 5.** `422` com `40001`, tipo `Contract`, e `60999`. Quem recusou foi a abertura da sessão: o
`DeviceId` é obrigatório no cabeçalho, e a transação nem começou.

**Exercício 6.** `200` com duas consultas em `appointments`, em ordem de horário. A primeira tem `patient`
igual a `"Paciente A"`, do médico `CRM-SP-100001`.

**Exercício 7.** `0`. As quatro consultas têm `writes_log` desligado no catálogo, e o motor não pede o log
à `spt`. Pela mesma razão, a senha da validação nunca chega ao `bks.business_log`.
