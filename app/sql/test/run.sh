#!/bin/sh
# Confere a transação no banco sem C#. Banco descartável com app/sql/postgresql, o 900-sample.sql e o 900-test-procedures.sql.
# Usa PGHOST, PGPORT, PGUSER e PGDATABASE. Sai com 1 se algum caso falhar.
P=0; F=0
q(){ psql -qAtX -v VERBOSITY=sqlstate -c "$1" 2>&1 | grep -v '^NOTICE'; }
call(){ q "CALL $1(bkstest.fcnHeader($2,'$3','$4',${6:-NULL},${7:-NULL}),'$5',jsonb_build_object('input','$5'::jsonb),NULL,NULL,NULL)"; }
field(){ grep -oE "\"$1\": \"?[A-Za-z0-9.]*" | head -1 | sed -E 's/.*: "?//'; }
sqlerr(){ grep -oE 'ERROR: +[A-Z0-9]{5}' | head -1 | sed -E 's/ERROR: +//'; }
bal(){ q "SELECT balance||'/'||blocked FROM wallet.account WHERE tenantId='banco1' AND number='${1:-001}'"; }
logs(){ q "SELECT count(*) FROM bks.transactionLog WHERE idempotencyKey LIKE '$1'"; }
num(){ q "SELECT authorizationCode FROM bks.transactionLog WHERE idempotencyKey='$1'"; }
check(){ if [ "$2" = "$3" ]; then P=$((P+1)); echo "ok    $1"; else F=$((F+1)); echo "FALHA $1: veio [$2], esperado [$3]"; fi; }

D='{"account":"001","amount":100}'; P50='{"account":"001","amount":50}'; C50='{"account":"001","amount":50,"acquirerCode":"A1"}'

echo "## depósito: sucesso, reenvio, conflito, recusa e reenvio da recusa"
R=$(call wallet.sptDeposit 1001 Single k1 "$D"); check "depósito grava" "$(echo "$R" | field status)" "Succeeded"
check "saldo depois do depósito" "$(bal)" "1100/0"
check "reenvio devolve a primeira" "$(call wallet.sptDeposit 1001 Single k1 "$D" | field outcome)" "Replay"
check "reenvio não repete o efeito" "$(bal)" "1100/0"
check "mesma chave, outro pedido" "$(call wallet.sptDeposit 1001 Single k1 '{"account":"001","amount":9}' | field outcome)" "Conflict"
check "recusa grava Refused" "$(call wallet.sptDeposit 1001 Single k2 '{"account":"999","amount":5}' | field status)" "Refused"
R=$(call wallet.sptDeposit 1001 Single k2 '{"account":"999","amount":5}')
check "reenvio da recusa" "$(echo "$R" | field outcome)/$(echo "$R" | field code)" "Replay/61002"

echo "## recusa depois do efeito: o bloco desfaz a reserva"
check "Single sem adquirente recusa" "$(call wallet.sptCardPayment 1003 Single c1 "$P50" | field tag)" "ACQUIRER.REQUIRED"
check "reserva desfeita" "$(bal)" "1100/0"

echo "## fluxo 3: prepara, confirmação recusada, confirma, repete, decisão contrária"
check "prepara" "$(call wallet.sptCardPayment 1003 Prepare p1 "$P50" | field status)" "Prepared"
check "saldo bloqueado" "$(bal)" "1100/50"
N=$(num p1)
R=$(call wallet.sptCardPayment 1003 Confirm p1 "$P50" "$N")
check "confirmação recusada segue Prepared" "$(echo "$R" | field status)/$(echo "$R" | field tag)" "Prepared/ACQUIRER.REQUIRED"
check "marca da decisão some" "$(q 'SELECT count(*) FROM bks.transactionDecisionMark')" "0"
check "confirma" "$(call wallet.sptCardPayment 1003 Confirm p1 "$C50" "$N" | field status)" "Succeeded"
check "saldo debitado" "$(bal)" "1050/0"
check "confirmação repetida" "$(call wallet.sptCardPayment 1003 Confirm p1 "$C50" "$N" | field outcome)" "Replay"
check "desfazer depois de confirmar" "$(call wallet.sptCardPayment 1003 Undo p1 "$C50" "$N" | field outcome)" "AlreadyDecided"
call wallet.sptCardPayment 1003 Prepare p2 "$P50" >/dev/null
check "prepara e desfaz" "$(call wallet.sptCardPayment 1003 Undo p2 "$P50" "$(num p2)" | field status)" "Undone"
check "saldo liberado" "$(bal)" "1050/0"
call wallet.sptCardPayment 1003 Prepare p3 "$P50" >/dev/null
B2=$(bal 002)
check "confirmar com outra conta na entrada" "$(call wallet.sptCardPayment 1003 Confirm p3 '{"account":"002","amount":50,"acquirerCode":"A1"}' "$(num p3)" | field status)" "Succeeded"
check "debita a conta da preparação" "$(bal)/$(bal 002)" "1000/0/$B2"
check "decisão com outro código não acha a preparada" "$(call wallet.sptCardPayment 1001 Confirm p1x "$C50" "$N" | field outcome)" "NotFound"

echo "## estorno"
check "estorna" "$(call wallet.sptDepositReverse 1004 Single r1 '{}' NULL "$(num k1)" | field status)" "Succeeded"
check "saldo estornado" "$(bal)" "900/0"
check "segundo estorno" "$(call wallet.sptDepositReverse 1004 Single r2 '{}' NULL "$(num k1)" | field outcome)" "AlreadyReversed"
check "estorno de original errada" "$(call wallet.sptDepositReverse 1004 Single r3 '{}' NULL "$N" | field outcome)" "OriginalNotFound"

echo "## fluxo 1 na transação de duas fases"
check "tudo numa chamada" "$(call wallet.sptCardPayment 1003 Single f1 "$C50" | field status)" "Succeeded"
check "saldo debitado sem bloqueio" "$(bal)" "850/0"
check "mesma chave em outro fluxo" "$(call wallet.sptCardPayment 1003 Prepare f1 "$C50" | field outcome)" "Conflict"

echo "## fluxo 2: validar não grava; o saldo que muda no meio recusa a execução"
L0=$(logs '%')
check "validação aceita" "$(call wallet.sptCardPayment 1003 Validate '' "$C50" | field status)" "Valid"
check "validação recusa" "$(call wallet.sptCardPayment 1003 Validate '' '{"account":"001","amount":999999}' | field status)" "Refused"
check "validação não grava log" "$(logs '%')" "$L0"
check "validação não mexe no saldo" "$(bal)" "850/0"
T='{"account":"001","amount":850,"acquirerCode":"A1"}'
check "valida o saldo inteiro" "$(call wallet.sptCardPayment 1003 Validate '' "$T" | field status)" "Valid"
call wallet.sptCardPayment 1003 Single f2x "$C50" >/dev/null
check "outro pagamento entrou; executa recusa" "$(call wallet.sptCardPayment 1003 Single f2y "$T" | field tag)" "BALANCE.INSUFFICIENT"
check "depósito valida e depois executa" "$(call wallet.sptDeposit 1001 Validate '' "$D" | field status)/$(call wallet.sptDeposit 1001 Single f4 "$D" | field status)" "Valid/Succeeded"
check "efeito fora do lugar na validação" "$(call bkstest.sptSlow 9110 Validate '' "$D" | sqlerr)" "25006"

echo "## a chamada e o estado precisam combinar"
check "preparar transação de fase única" "$(call wallet.sptDeposit 1001 Prepare a1 "$D" | sqlerr)" "BKS09"
check "estado de chegada errado" "$(q "CALL wallet.sptDeposit(bkstest.fcnHeader(1001,'Single','a2') || '{\"toStatus\":\"Undone\"}','$D',jsonb_build_object('input','$D'::jsonb),NULL,NULL,NULL)" | sqlerr)" "BKS09"
check "nada gravado nos dois" "$(logs 'a_')" "0"

echo "## campo sensível, tempo de trava, erro técnico e catálogo trocado"
R=$(call wallet.sptDeposit 9300 Single s1 '{"account":"002","amount":10}')
check "saída sensível volta na primeira" "$(echo "$R" | field balance)" "60"
check "saída sensível não fica no log" "$(q "SELECT output::text FROM bks.transactionLog WHERE idempotencyKey='s1'")" "{}"
check "reenvio sem o campo sensível" "$(call wallet.sptDeposit 9300 Single s1 '{"account":"002","amount":10}' | field balance)" ""
B=$(bal 002)
check "layout de saída com \$ref é recusado" "$(call wallet.sptDeposit 9303 Single ref1 '{"account":"002","amount":10}' | sqlerr)" "0A000"
check "nada gravado com o layout recusado" "$(bal 002)/$(logs ref1)" "$B/0"
check "\$ref para campo marcado ao lado" "$(q "SELECT bks.fcnWithoutSensitive('{\"type\":\"object\",\"properties\":{\"pin\":{\"x-sensitive\":true},\"copy\":{\"\$ref\":\"#/properties/pin\"}}}', '{\"pin\":1,\"copy\":1}')" | sqlerr)" "0A000"
check "\$ref recursivo" "$(q "SELECT bks.fcnWithoutSensitive('{\"type\":\"object\",\"properties\":{\"pin\":{\"x-sensitive\":true},\"next\":{\"\$ref\":\"#\"}}}', '{\"next\":{\"pin\":1}}')" | sqlerr)" "0A000"
check "\$ref externo" "$(q "SELECT bks.fcnWithoutSensitive('{\"type\":\"object\",\"properties\":{\"card\":{\"\$ref\":\"https://example.com/card.json\"}}}', '{\"card\":{\"pin\":1}}')" | sqlerr)" "0A000"
check "marca em additionalProperties" "$(q "SELECT bks.fcnWithoutSensitive('{\"type\":\"object\",\"additionalProperties\":{\"x-sensitive\":true}}', '{\"pin\":1}')" | sqlerr)" "0A000"
check "marca em if/then" "$(q "SELECT bks.fcnWithoutSensitive('{\"type\":\"object\",\"if\":{},\"then\":{\"properties\":{\"pin\":{\"x-sensitive\":true}}}}', '{\"pin\":1}')" | sqlerr)" "0A000"
check "marca aninhada no alcance" "$(q "SELECT bks.fcnWithoutSensitive('{\"type\":\"object\",\"properties\":{\"card\":{\"type\":\"object\",\"properties\":{\"pin\":{\"x-sensitive\":true},\"last\":{}}},\"list\":{\"type\":\"array\",\"items\":{\"type\":\"object\",\"properties\":{\"cvv\":{\"x-sensitive\":true}}}}}}', '{\"card\":{\"pin\":1,\"last\":2},\"list\":[{\"cvv\":3,\"n\":4}]}')::text")" '{"card": {"last": 2}, "list": [{"n": 4}]}'
psql -qAtX -c "BEGIN; SELECT 1 FROM wallet.account WHERE tenantId='banco1' AND number='002' FOR UPDATE; SELECT pg_sleep(3); COMMIT;" >/dev/null 2>&1 &
sleep 0.5
check "conta travada esgota o tempo" "$(call wallet.sptDeposit 9301 Single t1 '{"account":"002","amount":1}' | sqlerr)" "55P03"
check "tempo esgotado não deixa chave" "$(logs t1)" "0"
wait
check "a mesma chave depois grava" "$(call wallet.sptDeposit 9301 Single t1 '{"account":"002","amount":1}' | field status)" "Succeeded"
B=$(bal)
check "erro técnico" "$(call bkstest.sptCrash 9111 Single e1 "$D" | sqlerr)" "22012"
check "erro técnico desfaz e não deixa chave" "$(bal)/$(logs e1)" "$B/0"
check "versão antiga com chave nova" "$(call wallet.sptDeposit 9302 Single v1 "$D" | field outcome)" "Stale"
check "validação na versão antiga" "$(call wallet.sptDeposit 9302 Validate '' "$D" | field outcome)" "Stale"

echo "## erros de template plantados"
for p in sptBadNoOpen sptBadNoClose sptBadNoBlock sptBadNoCommit sptBadDefiner; do
    check "$p tem defeito no texto" "$(q "SELECT cardinality(bks.fcnProcedureDefects('bkstest.$p', 'SinglePhase')) > 0")" "t"
done
for p in sptBadNoRaise sptBadNoCheck sptBadReturn sptBadHandler sptSlow sptCrash; do
    check "$p passa no texto" "$(q "SELECT cardinality(bks.fcnProcedureDefects('bkstest.$p', 'SinglePhase'))")" "0"
done
check "duas fases sem Confirm e Undo" "$(q "SELECT cardinality(bks.fcnProcedureDefects('wallet.sptDeposit', 'TwoPhase')) > 0")" "t"
B=$(bal)
check "recusa sem RAISE" "$(call bkstest.sptBadNoRaise 9101 Single b1 "$D" | sqlerr)" "BKS08"
check "bloco que não marca a recusa" "$(call bkstest.sptBadHandler 9104 Single b4 "$D" | sqlerr)" "BKS08"
check "RETURN antes do Close" "$(call bkstest.sptBadReturn 9103 Single b3 "$D" | sqlerr)" "25000"
check "os três não mudam o saldo" "$(bal)" "$B"
B=$(q "SELECT balance FROM wallet.account WHERE tenantId='banco1' AND number='001'")
check "sem o IF do outcome, a primeira passa" "$(call bkstest.sptBadNoCheck 9102 Single b2 "$D" | field status)" "Succeeded"
check "sem o IF do outcome, o reenvio cai" "$(call bkstest.sptBadNoCheck 9102 Single b2 "$D" | sqlerr)" "BKS09"
check "o efeito aconteceu uma vez" "$(q "SELECT balance FROM wallet.account WHERE tenantId='banco1' AND number='001'")" "$((B+1))"

echo "## catálogo do exemplo no template"
check "nenhuma procedure do exemplo com defeito" "$(q 'SELECT count(*) FROM bks.fcnCatalogDefects() WHERE code IN (1001, 1003, 1004)')" "0"
check "as plantadas aparecem na pipeline" "$(q 'SELECT count(*) FROM bks.fcnCatalogDefects() WHERE code BETWEEN 9101 AND 9111')" "5"

echo "## antes de publicar: nada no catálogo fora do template"
check "linha corrente sem procedure ou de outro contrato" "$(q "SELECT count(*) FROM bks.transactionCatalog WHERE isCurrent AND (procedureName IS NULL OR contract <> 'BKS')")" "0"
check "preparada de versão fora do template" "$(q "SELECT count(*) FROM bks.transactionLog AS l JOIN bks.transactionCatalog AS c ON c.code = l.transactionCode AND c.version = l.version WHERE l.status = 'Prepared' AND (c.procedureName IS NULL OR c.contract <> 'BKS')")" "0"

echo "## registro no catálogo"
L="bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal')"
check "transação sem procedure" "$(q "CALL bks.spxCatalogRegister(9401, 'T', 1, 'SinglePhase', NULL, $L, pRequiresCode => true)" | sqlerr)" "22023"
check "outro contrato" "$(q "CALL bks.spxCatalogRegister(9402, 'T', 1, 'SinglePhase', 'wallet.sptDeposit', $L, pContract => 'TEST')" | sqlerr)" "22023"
check "procedure sem Open" "$(q "CALL bks.spxCatalogRegister(9403, 'T', 1, 'SinglePhase', 'bkstest.sptBadNoOpen', $L)" | sqlerr)" "42883"
check "duas fases sem Confirm e Undo" "$(q "CALL bks.spxCatalogRegister(9404, 'T', 1, 'TwoPhase', 'wallet.sptDeposit', $L)" | sqlerr)" "42883"
check "consulta de seis parâmetros" "$(q "CALL bks.spxCatalogRegister(9405, 'T', 1, 'Query', 'bkstest.sptSlow', $L)" | sqlerr)" "42883"
check "procedure no template entra" "$(q "CALL bks.spxCatalogRegister(9406, 'T', 1, 'SinglePhase', 'wallet.sptDeposit', $L)")" ""
check "nada recusado ficou no catálogo" "$(q 'SELECT count(*) FROM bks.transactionCatalog WHERE code BETWEEN 9401 AND 9405')" "0"

echo "## consulta que tenta comitar para gravar"
B=$(bal)
check "COMMIT dentro da consulta" "$(q "CALL bks.spxQueryRun(bkstest.fcnHeader(9407,'Query',NULL),'{}',NULL,NULL)" | sqlerr)" "2D000"
check "a consulta não gravou" "$(bal)" "$B"

echo "## dentro de BEGIN da aplicação"
check "CALL com COMMIT dentro de BEGIN" "$(psql -qAtX -v VERBOSITY=sqlstate -c "BEGIN" -c "CALL wallet.sptDeposit(bkstest.fcnHeader(1001,'Single','tx'),'$D',jsonb_build_object('input','$D'::jsonb),NULL,NULL,NULL)" -c "ROLLBACK" 2>&1 | sqlerr)" "2D000"
check "nada ficou" "$(logs tx)" "0"

echo "## concorrência"
B=$(q "SELECT balance FROM wallet.account WHERE tenantId='banco1' AND number='002'")
O=$(for i in $(seq 40); do (call wallet.sptDeposit 1001 Single kk '{"account":"002","amount":100}' | field outcome) & done; wait)
check "40 juntas com a mesma chave" "$(echo "$O" | sort | uniq -c | sed -E 's/^ +//' | tr '\n' ' ')" "1 Done 39 Replay "
check "um efeito só" "$(q "SELECT balance FROM wallet.account WHERE tenantId='banco1' AND number='002'")" "$((B+100))"
call wallet.sptCardPayment 1003 Prepare pp "$P50" >/dev/null; N=$(num pp)
O=$(for i in $(seq 8); do (call wallet.sptCardPayment 1003 Confirm pp "$C50" "$N" | field outcome) & (call wallet.sptCardPayment 1003 Undo pp "$C50" "$N" | field outcome) & done; wait)
check "16 decisões juntas: um desfecho" "$(echo "$O" | grep -c Done)" "1"
check "nenhum bloqueio sobra" "$(bal | cut -d/ -f2)" "0"

echo "## cliente morto no meio da CALL"
B=$(q "SELECT balance FROM wallet.account WHERE tenantId='banco1' AND number='001'")
psql -qAtX -c "CALL bkstest.sptSlow(bkstest.fcnHeader(9110,'Single','dead'),'$D',jsonb_build_object('input','$D'::jsonb),NULL,NULL,NULL)" >/dev/null 2>&1 & X=$!
sleep 0.5; kill -9 $X; wait $X 2>/dev/null
check "o reenvio espera a primeira e traz a resposta" "$(call bkstest.sptSlow 9110 Single dead "$D" | field outcome)" "Replay"
check "efeito uma vez" "$(q "SELECT balance FROM wallet.account WHERE tenantId='banco1' AND number='001'")" "$((B+1))"

echo "## forma antiga e forma nova no mesmo banco"
psql -qAtX >/dev/null 2>&1 <<S
BEGIN;
CALL bks.spxTransactionRegister('banco1','ana','app','old1',1001,'T',1,'{"phase":"Single"}','$D',NULL,NULL,NULL,NULL,NULL,NULL,NULL);
CALL wallet.sptDeposit(pHeader => '{"tenantId":"banco1"}', pPayload => '$D', pOutput => NULL, pError => NULL);
SELECT authorizationCode AS n FROM bks.transactionLog WHERE idempotencyKey='old1' \gset
CALL bks.spxTransactionFinish('banco1',:n,'{"balance":1}',NULL,false);
COMMIT;
S
check "a forma de quatro parâmetros grava" "$(q "SELECT status FROM bks.transactionLog WHERE idempotencyKey='old1'")" "Succeeded"
check "a forma nova reconhece o reenvio" "$(call wallet.sptDeposit 1001 Single old1 "$D" | field outcome)" "Replay"
B=$(q "SELECT balance FROM wallet.account WHERE tenantId='banco1' AND number='001'")
psql -qAtX >/dev/null 2>&1 <<S
BEGIN;
CALL bks.spxTransactionRegister('banco1','ana','app','old2',1003,'T',1,'{"phase":"Prepare"}','$P50',NULL,NULL,NULL,NULL,NULL,NULL,NULL);
CALL wallet.sptCardPayment(pHeader => '{"tenantId":"banco1","phase":"Prepare"}', pPayload => '$P50', pOutput => NULL, pError => NULL);
SELECT authorizationCode AS n FROM bks.transactionLog WHERE idempotencyKey='old2' \gset
CALL bks.spxTransactionFinish('banco1',:n,'{}',NULL,true);
COMMIT;
S
check "preparada na forma antiga, confirmada na nova" "$(call wallet.sptCardPayment 1003 Confirm old2 "$C50" "$(num old2)" | field status)" "Succeeded"
check "saldo debitado uma vez" "$(q "SELECT balance FROM wallet.account WHERE tenantId='banco1' AND number='001'")" "$((B-50))"

echo "## consulta numa CALL só"
check "consulta" "$(q "CALL bks.spxQueryRun(bkstest.fcnHeader(1002,'Query',NULL),'{\"account\":\"002\"}',NULL,NULL)" | field balance)" "$(q "SELECT balance FROM wallet.account WHERE tenantId='banco1' AND number='002'")"
check "consulta de código que grava" "$(q "CALL bks.spxQueryRun(bkstest.fcnHeader(1001,'Query',NULL),'$D',NULL,NULL)" | sqlerr)" "22023"

echo "passaram $P, falharam $F"
[ "$F" -eq 0 ]
