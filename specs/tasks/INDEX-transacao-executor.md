---
relacionada: [ADR-039, ADR-041, ADR-052, ADR-053, ADR-054]
---
# Índice — TASKs do executor, caminho feliz e compensação

**Feature:** `specs/features/FEAT-transacao-executor.md`
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**TASKs:** 059 a 087

---

As TASKs foram ajustadas em 2026-11-21, com a FEAT (especificação de feature) e o TEST (especificação de
teste) de volta a rascunho, e seguem a reaprovação dos dois em 2026-11-22. Nenhuma task foi criada nem
apagada.

Cada TASK (unidade de trabalho) anda em par: a de teste escreve o cenário em vermelho, e a de
implementação o faz passar. Seguem a ordem das fases do contexto da transação: os tipos, a composição, a
entrada com a autorização e a chave, o contrato, a `[20]` e o executor, o banco, o caminho feliz, a
compensação e a telemetria. Têm task própria as mudanças nos scripts entregues, as `spt` de teste, a
sessão, a API de exemplo, a correção textual, a documentação e a validação.

## Ordem e dependência

| Tarefa | Título | Tipo | Agente | Depende de |
|---|---|---|---|---|
| TASK-059 | Testar as mudanças do esquema | Teste | implementador | nenhuma |
| TASK-060 | Implementar as mudanças do esquema | Implementação | implementador | TASK-059 |
| TASK-061 | Criar as `spt` de teste em `bks_test` | Setup | implementador | TASK-060 |
| TASK-062 | Testar os tipos públicos da execução | Teste | implementador | nenhuma; paralelizável com 059 a 061 |
| TASK-063 | Implementar os tipos públicos da execução | Implementação | implementador | TASK-062 |
| TASK-064 | Testar a composição da transação | Teste | implementador | TASK-063 |
| TASK-065 | Implementar a composição da transação | Implementação | implementador | TASK-064 |
| TASK-066 | Guardar o cabeçalho e a conexão na sessão | Implementação | implementador | nenhuma; paralelizável com 059 a 065 |
| TASK-067 | Testar a entrada de `ExecuteAsync`, a autorização e a chave | Teste | implementador | TASK-065 e TASK-066 |
| TASK-068 | Implementar a entrada de `ExecuteAsync`, a autorização e a chave | Implementação | implementador | TASK-067 |
| TASK-069 | Testar o contrato da mensagem | Teste | implementador | TASK-068 |
| TASK-070 | Implementar o contrato da mensagem, com o `NJsonSchema` | Implementação | implementador | TASK-069 |
| TASK-071 | Testar a `[20]` e o executor | Teste | implementador | TASK-070 |
| TASK-072 | Implementar a `[20]` e o executor | Implementação | implementador | TASK-071 |
| TASK-073 | Testar o adaptador PostgreSQL | Teste | implementador | TASK-072 e TASK-061 |
| TASK-074 | Implementar o adaptador PostgreSQL, com o `Dapper` | Implementação | implementador | TASK-073 |
| TASK-075 | Testar o caminho feliz ponta a ponta | Teste | implementador | TASK-074 |
| TASK-076 | Ligar o caminho feliz ponta a ponta | Implementação | implementador | TASK-075 |
| TASK-077 | Testar a compensação e o desfecho incerto | Teste | implementador | TASK-076 |
| TASK-078 | Implementar a compensação e o desfecho incerto | Implementação | implementador | TASK-077 |
| TASK-079 | Testar a telemetria da execução | Teste | implementador | TASK-078 |
| TASK-080 | Implementar a telemetria da execução | Implementação | implementador | TASK-079 |
| TASK-081 | Testar as metas do parecer NQuantic | Teste | implementador | TASK-080 |
| TASK-082 | Cumprir as metas do parecer NQuantic | Implementação | implementador | TASK-081 |
| TASK-083 | Testar o SQL da API de exemplo | Teste | implementador | TASK-060 e TASK-080 |
| TASK-084 | Implementar as seis transações da API de exemplo | Implementação | implementador | TASK-083 e TASK-078 |
| TASK-085 | Corrigir a regra 5 da especificação de composição e sessão | Documentação | implementador | nenhuma |
| TASK-086 | Documentar a execução | Documentação | implementador | TASK-082, TASK-084 e TASK-085 |
| TASK-087 | Validar a execução de ponta a ponta | Validação | validador | TASK-086 |

`NJsonSchema` 11.6.1 entra no `.csproj` na TASK-070, e `Dapper` 2.1.89 na TASK-074, cada uma conferindo
as guardas de baseline, pureza e fronteira.

## Cobertura dos cenários

Cada cenário é escrito numa task só e passa na que a segue. As exceções estão na própria linha. Os de
inspeção e de validação ficam nas TASKs 086 e 087.

| Cenário | Critérios de aceite | Escrito em | Passa em |
|---|---|---|---|
| 1 — Build e suíte | `CA-01` | TASK-087 | TASK-087 |
| 2 — Um pacote só | `CA-02` | TASK-087 | TASK-087 |
| 3 — Documentos normativos e superfície | `CA-03` a `CA-05` | TASK-062 | TASK-063 |
| 4 — `NJsonSchema` confinado | `CA-06` | TASK-069 | TASK-070 |
| 5 — Composição sem I/O | `CA-07` | TASK-064 | TASK-065 |
| 6 — Composição errada | `CA-08` | TASK-064 | TASK-065 |
| 7 — Executor por sessão | `CA-09` | TASK-071 | TASK-072 |
| 8 — Forma da hierarquia | `CA-10` | TASK-062 | TASK-063 |
| 9 — Banco pela chave | `CA-11` | TASK-073 | TASK-074 |
| 10 — Host confiável | `CA-12` | TASK-075 | TASK-076 |
| 11 — Autorização recusada | `CA-13` | TASK-067 | TASK-068 |
| 12 — O que o autorizador recebe | `CA-14` | TASK-067 | TASK-068 |
| 13 — Contexto imutável | `CA-15` | TASK-062 | TASK-063 |
| 14 — Chave obrigatória no código com idempotência, depois do catálogo | `CA-16` | TASK-067 | TASK-068 |
| 15 — Uso concorrente da sessão | `CA-17` | TASK-071 | TASK-072 |
| 16 — `TransactionId` no resultado | `CA-18` | TASK-075 | TASK-076 |
| 17 — Leitura do catálogo | `CA-19` | TASK-073 | TASK-074 |
| 18 — `spt_name` fora do formato | `CA-20` | TASK-073 | TASK-074 |
| 19 — Payload fora do contrato | `CA-21` | TASK-075 | TASK-076 |
| 20 — Batimento | `CA-22`, `CA-23` | TASK-069 | TASK-070 |
| 21 — Schema ilegível | `CA-24` | TASK-075 | TASK-076 |
| 22 — Saída fora do `output_schema` | `CA-25`, `CA-26` | TASK-077 | TASK-078 |
| 23 — Chave pendente antes do `Execute` | `CA-27` | TASK-075 | TASK-076 |
| 24 — Chave já registrada | `CA-28` | TASK-075 | TASK-076 |
| 25 — Caminho feliz | `CA-30` | TASK-075 | TASK-076 |
| 26 — Máscaras e estados por ação | `CA-31`, `CA-32` | TASK-071 | TASK-072 |
| 27 — Falha antes do commit do `Execute` | `CA-33`, `CA-34`, `CA-40` | TASK-075 | TASK-076 |
| 28 — Herança da saída | `CA-35` | TASK-071 | TASK-072 |
| 29 — Compensação pela ação do `Execute` | `CA-36`, `CA-37` | TASK-077 | TASK-078; a inspeção do `CA-37` na TASK-087 |
| 30 — Compensação pela recusa do `Confirm` | `CA-38` | TASK-077 | TASK-078 |
| 31 — Compensação que falha | `CA-39` | TASK-077 | TASK-078 |
| 32 — Cancelamento entre `Execute` e `Confirm` | `CA-41` | TASK-077 | TASK-078 |
| 33 — Ação que não chama a `spt` | `CA-43` | TASK-075 | TASK-076 |
| 34 — Segunda chamada na mesma ação | `CA-44` | TASK-071 | TASK-072 |
| 35 — Exceção do consumidor | `CA-45` | TASK-071 | TASK-072 |
| 36 — `BksActionMessage.From` | `CA-46` | TASK-062 | TASK-063 |
| 37 — A consulta como transação completa | `CA-47`, `CA-48` | TASK-075 | TASK-076 |
| 38 — Procedure inexistente | `CA-49` | TASK-073 | TASK-074 |
| 39 — Tempo limite no `Execute` | `CA-50` | TASK-073 | TASK-074 |
| 40 — Classificação e origem do erro | `CA-51` a `CA-53` | TASK-073 | TASK-074 |
| 41 — Action sem bloco | `CA-54` | TASK-073 | TASK-074 |
| 42 — Máscara inválida | `CA-55` | TASK-071 | TASK-072 |
| 43 — O runner devolve o estado | `CA-56` | TASK-073 | TASK-074 |
| 44 — Descarte devolve a conexão ao pool | `CA-57` | TASK-073 | TASK-074 |
| 45 — `raw_data` herdado | `CA-58` | TASK-059 | TASK-060 |
| 46 — Erro da causa na chave pela `spt` | `CA-59` | TASK-059 | TASK-060 |
| 47 — Os testes do esquema | `CA-61` | TASK-059 | TASK-060 |
| 48 — Sete saltos | `CA-62` | TASK-081 | TASK-082 |
| 49 — Teto de 30 linhas | `CA-63` | TASK-081 | TASK-082 |
| 50 — Spans | `CA-64`, `CA-65` | TASK-079 | TASK-080 |
| 51 — API de exemplo e o SQL dela | `CA-66` | TASK-083 | TASK-084 |
| 52 — `.http` e senha | `CA-67`, `CA-68` | TASK-087 | TASK-087 |
| 53 — Documentação | `CA-69` a `CA-72` | TASK-086 | TASK-086 |
| 54 — `p_rows` da chave | `CA-60` | TASK-059 | TASK-060 |
| 55 — Corrida na mesma chave | `CA-29` | TASK-077 | TASK-078 |
| 56 — Tempo limite no `Confirm` | `CA-42` | TASK-077 | TASK-078 |
| 57 — As colunas do catálogo e a restrição | `CA-73` | TASK-059 | TASK-060 |
| 58 — `writes_log` e o bit | `CA-74` | TASK-071 | TASK-072; o segundo bloco, do `Cancel`, na TASK-078 |
| 59 — `uses_idempotency` e a `[20]` | `CA-75` | TASK-071 | TASK-072 |
| 60 — Chave no código sem idempotência | `CA-76` | TASK-071 | TASK-072 |
| 61 — Regra na `spt` pula o `ApplyRuleAsync` | `CA-77` | TASK-071 | TASK-072 |
| 62 — Compensação na consulta | `CA-78` | TASK-077 | TASK-078 |
| 63 — Paridade dos dois modos | `CA-79` | TASK-075 | TASK-076 |
| 64 — Log sem chave | `CA-80` | TASK-059 | TASK-060 |
| 65 — Pontos de regra do template, lidos do contexto | `CA-81` | TASK-059, o primeiro bloco; TASK-061, o segundo | TASK-060, o primeiro bloco; TASK-061, o segundo |
| 66 — Corrida no cadastro de médico | `CA-82` | TASK-083 | TASK-084 |

## Cobertura das bordas

| Borda | Situação | Escrita em | Passa em |
|---|---|---|---|
| `E1` | Chave só com espaços | TASK-075 | TASK-076 |
| `E2` | Chave no código sem idempotência | TASK-075 | TASK-076 |
| `E3` | Canal ausente | TASK-075 | TASK-076 |
| `E4` | Duas sessões, mesma chave, ao mesmo tempo | TASK-077 | TASK-078 |
| `E5` | Uso concorrente da sessão, depois de liberada | TASK-071 | TASK-072 |
| `E6` | Uso concorrente na falha | TASK-071 | TASK-072 |
| `E7` | Banco cai no meio | TASK-077 | TASK-078 |
| `E8` | Banco fora do ar na leitura do catálogo | TASK-073 | TASK-074 |
| `E9` | Reenvio depois do tempo esgotado no `Confirm` | TASK-077 | TASK-078 |
| `E10` | Token já cancelado na entrada | TASK-067 | TASK-068 |
| `E11` | Autorizador que lança | TASK-067 | TASK-068 |
| `E12` | Payload grande | TASK-075 | TASK-076 |
| `E13` | Código sem registro | TASK-067 | TASK-068 |
| `E14` | Tipos diferentes do registro | TASK-067 | TASK-068 |
| `E15` | Recusa de negócio da `spt` não ganha o padrão | TASK-075 | TASK-076 |
| `E16` | Sem Docker | TASK-087 | TASK-087, à mão com o Docker parado |
| `E17` | Senha fora do span | TASK-083 | TASK-084 |
| `E18` | Motivo da recusa sem valor sensível | TASK-067 | TASK-068 |
| `E19` | Reenvio no código sem idempotência | TASK-075 | TASK-076 |
| `E20` | Log sem idempotência, ponta a ponta | TASK-075 | TASK-076 |

## Trabalho fora do motor

| Item da especificação de feature | Task |
|---|---|
| `200-spx_idempotency.sql` com `p_rows` | TASK-059 e TASK-060 |
| `210-spx_log_transaction.sql` com o `raw_data` herdado e sem concluir a chave nula | TASK-059 e TASK-060 |
| `020-transaction_catalog.sql` com as três colunas e a restrição | TASK-059 e TASK-060 |
| `030-business_log.sql` com a chave que aceita nulo | TASK-059 e TASK-060 |
| o `Cancel` do template e da `spt_sample_note` com o erro da causa | TASK-059 e TASK-060 |
| os pontos de regra do template no `Validate` e no `Execute`, lidos do `p_context` | TASK-059 e TASK-060 |
| a sessão guardar o cabeçalho, a conexão e a marca de chamada em curso | TASK-066 |
| a correção textual da regra 5 da especificação de composição e sessão | TASK-085 |
| as correções do canônico no próximo canonize | fora destas tasks: é do coordenador |
