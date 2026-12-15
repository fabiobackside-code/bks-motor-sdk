# Módulo 2 — Gravar com regra: na aplicação ou na `spt`

**Objetivo:** cadastrar aluno e médico, ler o que o motor grava no log e decidir onde mora a regra de
negócio de uma transação.

**Duração estimada:** 55 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 12 |
| Demonstração | 8 |
| Exercícios | 35 |

**Pré-requisito:** módulo 1, com a API no ar e o `psql` aberto no banco `bks`.

## Conceito

**A transação que grava passa pelo log de negócio.** Com `writes_log` ligado, a `spt` grava uma linha em
`bks.business_log` no `Execute`, com status `P`, e a passa a `C` no `Confirm`. O número dessa linha é o
NSU (número sequencial único), devolvido ao cliente em `transaction_id`.

**A transação que grava exige a chave de idempotência.** Com `uses_idempotency` ligado, o cabeçalho
`Idempotency-Key` é obrigatório. Sem ele, o motor recusa com `40007` antes de chamar a `spt`. O estado da
chave fica em `bks.idempotency`: `1` em andamento, `2` concluída, `3` erro e `4` aguardando decisão.

**A regra de negócio tem dois lugares possíveis**, e a coluna `rule_in_spt` do catálogo diz qual:

- **na aplicação**, com `rule_in_spt` desligado: o motor chama o `ApplyRuleAsync` do executor depois do
  `Validate` da `spt`. É o caso do aluno, que precisa ter 14 anos;
- **na `spt`**, com `rule_in_spt` ligado: o motor não chama o `ApplyRuleAsync`. É o caso do médico, que não
  pode repetir o registro no tenant.

O motor avisa a `spt` do modo em toda chamada, pelo `p_context` `{"bks": {"rule_in_spt": true}}`. A `spt`
não lê o catálogo.

**A regra na aplicação usa a data de referência.** O executor do aluno não lê o relógio. A data vem do
provedor que o `Program.cs` registra com `AddBksReferenceDateProvider`, lida uma vez na abertura da sessão.

**A regra na `spt` tem dois pontos.** O `Validate` da `clinic.spt_doctor_create` consulta a tabela e recusa
cedo. O `Execute` grava contra o índice único `uq_doctor_registry` e traduz a violação para o mesmo
`62301`. O segundo ponto cobre duas chamadas simultâneas com o mesmo registro.

## Demonstração

Rode, no `.http` da API, "Academia: cadastrar aluno" e "Clínica: médico repetido".

```http
POST {{api}}/gym/students
Content-Type: application/json
X-User-Id: u-1
X-Device-Id: dev-1
Idempotency-Key: {{$guid}}

{ "name": "Ana Prado", "birth_date": "2000-05-10" }
```

O aluno volta `200` com `transaction_id`. O médico `CRM-SP-100001` volta `422` com `62301`. Abra o
`StudentExecutor` e mostre a regra no `ApplyRuleAsync`. Abra o `DoctorExecutor` e mostre que o
`ApplyRuleAsync` só devolve a validação.

## Exercícios

Cabeçalho do arquivo. Troque o sufixo `s` a cada vez que repetir o módulo, para não reaproveitar chave:

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-User-Id: u-1` e `X-Device-Id: dev-1`. As da clínica levam também
`X-Approver-Id: sup-1`.

**Exercício 1 — o aluno e o log.** Cadastre `{ "name": "Lia Torres", "birth_date": "1995-02-01" }` com a
chave `m02-{{s}}-lia`. Anote o `transaction_id`. Depois rode:

```sql
SELECT b.status, b.transaction_code, s.confirmed, i.status AS key_status
  FROM bks.business_log AS b
  JOIN gym.student AS s ON s.tenant_id = b.tenant_id AND s.transaction_id = b.transaction_id
  JOIN bks.idempotency AS i ON i.tenant_id = b.tenant_id AND i.channel = b.channel AND i.idempotency_key = b.idempotency_key
 WHERE b.tenant_id = 'demo' AND b.idempotency_key = 'm02-a1-lia';
```

Troque `a1` pelo seu sufixo.

**Exercício 2 — a fronteira dos 14 anos.** Seja `hoje` a data local da máquina que roda a API. Cadastre
um aluno nascido exatamente 14 anos antes de `hoje`, com a chave `m02-{{s}}-limite`. Depois cadastre um
nascido um dia depois disso, com a chave `m02-{{s}}-jovem`. Anote o status e o código de cada um.

**Exercício 3 — sem chave.** Cadastre um aluno adulto sem o cabeçalho `Idempotency-Key`. Anote os códigos e
os tipos da recusa.

**Exercício 4 — o `Validate` da `spt`.** Cadastre `{ "name": "   ", "birth_date": "1990-01-01" }`, com três
espaços no nome e a chave `m02-{{s}}-vazio`. Anote o código. Diga por que o nome vazio, `""`, daria outro
código.

**Exercício 5 — o médico repetido.** Cadastre `{ "registry": "CRM-SP-100002", "name": "Dr. Teste" }` com a
chave `m02-{{s}}-crm`. Anote o código. Depois conte as linhas do log com essa chave e leia o estado dela:

```sql
SELECT (SELECT count(*) FROM bks.business_log WHERE tenant_id = 'demo' AND idempotency_key = 'm02-a1-crm') AS log_rows,
       (SELECT status FROM bks.idempotency WHERE tenant_id = 'demo' AND channel = 'clinic' AND idempotency_key = 'm02-a1-crm') AS key_status;
```

**Exercício 6 — a regra fora do lugar.** Desligue a regra da `spt` no catálogo, sem reiniciar a API:

```sql
UPDATE bks.transaction_catalog SET rule_in_spt = false
 WHERE transaction_code = 'CLINIC.DOCTOR.CREATE' AND active;
```

Repita o médico `CRM-SP-100002` com a chave `m02-{{s}}-crm2`. Anote os códigos e os tipos. Ao fim, volte o
catálogo:

```sql
UPDATE bks.transaction_catalog SET rule_in_spt = true
 WHERE transaction_code = 'CLINIC.DOCTOR.CREATE' AND active;
```

## Gabarito

**Exercício 1.** `200` com `transaction_id`. A consulta devolve uma linha: `status` igual a `C`,
`transaction_code` igual a `GYM.STUDENT.CREATE`, `confirmed` verdadeiro e `key_status` igual a `2`. O
`Execute` gravou o aluno com `confirmed` falso, e o `Confirm` o efetivou.

**Exercício 2.** O primeiro volta `200`: a regra aceita quem completa 14 anos na data de referência. O
segundo volta `422` com `62201`, tipo `Business`, sozinho. A recusa nasce no `ApplyRuleAsync`, antes do
`Execute`, e não há linha no `gym.student`.

**Exercício 3.** `422` com `40007`, tipo `Contract`, e `60999`, tipo `Business`. O catálogo declara
`uses_idempotency` para `GYM.STUDENT.CREATE`, e o motor recusa antes de abrir a chave.

**Exercício 4.** `422` com `62203`, "O aluno precisa de nome". O schema aceita três espaços, porque o
`minLength` é 1, e quem recusa é o `Validate` da `gym.spt_student_create`. O nome `""` viola o
`input_schema` e sairia `40005` com `60999`, sem chegar à `spt`.

**Exercício 5.** `422` com `62301`, tipo `Business`. A consulta devolve `log_rows` igual a `0` e `key_status`
igual a `3`. O `Validate` recusou antes de gravar o log, e a chave terminou em erro com esse código.

**Exercício 6.** `422` com `50500`, tipo `Infrastructure`, e `60999`. Sem o modo da regra, o `Validate` da
`spt` não consulta a tabela. O `Execute` bate no índice único e não traduz a violação, porque o ponto de
regra só age com `rule_in_spt`. A violação vira falha inesperada da `spt`, e o `ROLLBACK` desfaz também a
linha do log. A lição: o catálogo e a `spt` precisam concordar sobre onde mora a regra.
