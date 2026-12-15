#!/usr/bin/env bash
# Cada comando tem de FALHAR com a mensagem indicada. Uso: ./testar_erros.sh [opções do mysql]
M="mysql --default-character-set=utf8mb4 $* srgmee -N -e"
t() { echo "-- $1"; $M "$2" 2>&1 | sed 's/^/   /'; }
t "Pedir mais tablets do que existem"          "CALL sp_criar_requisicao(2,'x',NULL,NULL,NULL,CURRENT_DATE,'[{\"equipamento_id\":2,\"quantidade\":99}]',@n)"
t "Carrinho vazio"                             "CALL sp_criar_requisicao(2,'x',NULL,NULL,NULL,CURRENT_DATE,'[]',@n)"
t "Professor tenta aprovar"                    "CALL sp_aprovar_requisicao(2,2)"
t "Entregar requisição pendente"               "CALL sp_entregar_requisicao(2,1)"
t "Recusar sem motivo"                         "CALL sp_recusar_requisicao(2,1,'')"
t "Abater mais do que o disponível"            "CALL sp_ajustar_stock(3,1,'ABATE',50,NULL)"
t "Alterar quantidade diretamente (app user)"  "UPDATE equipamentos SET qtd_existente=999 WHERE id=1"
