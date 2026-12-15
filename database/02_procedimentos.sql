-- =====================================================================
-- SRGMEE - Script 02: procedimentos com as regras de requisição e stock
--
-- Todas as alterações de stock passam por estes procedimentos.
-- Cada um corre numa transação e bloqueia (FOR UPDATE) as linhas que
-- altera, para que dois pedidos ao mesmo tempo não reservem a mesma
-- unidade. Em caso de erro, nada é gravado.
--
-- Erros de regra de negócio são devolvidos com SQLSTATE '45000' e uma
-- mensagem em português, que a aplicação pode mostrar ao utilizador.
-- =====================================================================

-- Garante que os acentos são lidos corretamente, seja qual for o cliente.
SET NAMES utf8mb4;

USE srgmee;

DROP PROCEDURE IF EXISTS sp_criar_requisicao;
DROP PROCEDURE IF EXISTS sp_aprovar_requisicao;
DROP PROCEDURE IF EXISTS sp_recusar_requisicao;
DROP PROCEDURE IF EXISTS sp_avancar_estado;
DROP PROCEDURE IF EXISTS sp_entregar_requisicao;
DROP PROCEDURE IF EXISTS sp_devolver_requisicao;
DROP PROCEDURE IF EXISTS sp_validar_utilizador;
DROP PROCEDURE IF EXISTS sp_ajustar_stock;

DELIMITER $$

-- ---------------------------------------------------------------------
-- Auxiliar: confirma que o utilizador existe, está ativo e (se pedido)
-- é administrador.
-- ---------------------------------------------------------------------
CREATE PROCEDURE sp_validar_utilizador(IN p_utilizador_id INT UNSIGNED, IN p_exige_admin BOOLEAN)
BEGIN
    DECLARE v_perfil VARCHAR(20);

    SELECT perfil INTO v_perfil
      FROM utilizadores
     WHERE id = p_utilizador_id AND ativo = TRUE;

    IF v_perfil IS NULL THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Utilizador inexistente ou desativado.';
    END IF;

    IF p_exige_admin AND v_perfil <> 'ADMINISTRADOR' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Apenas administradores podem realizar esta operação.';
    END IF;
END$$

-- ---------------------------------------------------------------------
-- Criar uma requisição a partir do carrinho.
-- p_itens é um JSON: [{"equipamento_id": 1, "quantidade": 2}, ...]
-- Não altera o stock (só a aprovação reserva), mas recusa pedidos que
-- já hoje excedem a disponibilidade.
-- ---------------------------------------------------------------------
CREATE PROCEDURE sp_criar_requisicao(
    IN  p_professor_id            INT UNSIGNED,
    IN  p_finalidade              VARCHAR(255),
    IN  p_local_utilizacao        VARCHAR(120),
    IN  p_observacoes             TEXT,
    IN  p_data_recolha            DATE,
    IN  p_data_prevista_devolucao DATE,
    IN  p_itens                   JSON,
    OUT p_numero                  VARCHAR(20)
)
BEGIN
    DECLARE v_ano        INT DEFAULT YEAR(CURRENT_DATE);
    DECLARE v_seguinte   INT;
    DECLARE v_req_id     INT UNSIGNED;
    DECLARE v_n_itens    INT;
    DECLARE v_problemas  INT;

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    IF p_finalidade IS NULL OR TRIM(p_finalidade) = '' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Indique a finalidade da requisição.';
    END IF;
    IF p_data_prevista_devolucao IS NULL OR p_data_prevista_devolucao < CURRENT_DATE THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'A data prevista de devolução não pode ser anterior a hoje.';
    END IF;
    IF p_data_recolha IS NOT NULL AND (p_data_recolha < CURRENT_DATE OR p_data_recolha > p_data_prevista_devolucao) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'A data de recolha tem de ser entre hoje e a data de devolução.';
    END IF;
    IF p_itens IS NULL OR JSON_LENGTH(p_itens) = 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'O carrinho está vazio.';
    END IF;

    START TRANSACTION;

    CALL sp_validar_utilizador(p_professor_id, FALSE);

    -- Itens do carrinho numa tabela temporária (soma linhas repetidas).
    DROP TEMPORARY TABLE IF EXISTS tmp_itens;
    CREATE TEMPORARY TABLE tmp_itens (
        equipamento_id INT UNSIGNED PRIMARY KEY,
        quantidade     INT NOT NULL
    );
    INSERT INTO tmp_itens (equipamento_id, quantidade)
    SELECT j.equipamento_id, SUM(j.quantidade)
      FROM JSON_TABLE(p_itens, '$[*]' COLUMNS (
               equipamento_id INT UNSIGNED PATH '$.equipamento_id' ERROR ON EMPTY,
               quantidade     INT          PATH '$.quantidade'     ERROR ON EMPTY
           )) AS j
     GROUP BY j.equipamento_id;

    SELECT COUNT(*) INTO v_n_itens FROM tmp_itens;

    SELECT COUNT(*) INTO v_problemas
      FROM tmp_itens t
      LEFT JOIN equipamentos e ON e.id = t.equipamento_id
     WHERE t.quantidade <= 0
        OR e.id IS NULL
        OR e.ativo = FALSE
        OR e.qtd_disponivel < t.quantidade;

    IF v_problemas > 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Há equipamentos inexistentes, desativados ou sem quantidade disponível suficiente.';
    END IF;

    -- Número sequencial por ano: REQ-2026-0001, REQ-2026-0002, ...
    SELECT COALESCE(MAX(CAST(SUBSTRING(numero, 10) AS UNSIGNED)), 0) + 1
      INTO v_seguinte
      FROM requisicoes
     WHERE numero LIKE CONCAT('REQ-', v_ano, '-%')
       FOR UPDATE;

    SET p_numero = CONCAT('REQ-', v_ano, '-', LPAD(v_seguinte, 4, '0'));

    INSERT INTO requisicoes (numero, professor_id, finalidade, local_utilizacao, observacoes, data_recolha, data_prevista_devolucao)
    VALUES (p_numero, p_professor_id, TRIM(p_finalidade), NULLIF(TRIM(p_local_utilizacao), ''), NULLIF(TRIM(p_observacoes), ''),
            p_data_recolha, p_data_prevista_devolucao);
    SET v_req_id = LAST_INSERT_ID();

    INSERT INTO requisicao_itens (requisicao_id, equipamento_id, quantidade)
    SELECT v_req_id, equipamento_id, quantidade FROM tmp_itens;

    INSERT INTO requisicao_historico (requisicao_id, estado_anterior, estado_novo, utilizador_id, nota)
    VALUES (v_req_id, NULL, 'PENDENTE', p_professor_id, CONCAT('Requisição criada com ', v_n_itens, ' equipamento(s).'));

    DROP TEMPORARY TABLE IF EXISTS tmp_itens;
    COMMIT;
END$$

-- ---------------------------------------------------------------------
-- Aprovar: as quantidades passam de disponíveis a reservadas.
-- ---------------------------------------------------------------------
CREATE PROCEDURE sp_aprovar_requisicao(IN p_requisicao_id INT UNSIGNED, IN p_admin_id INT UNSIGNED)
BEGIN
    DECLARE v_estado VARCHAR(30);
    DECLARE v_falta  INT;

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    START TRANSACTION;

    CALL sp_validar_utilizador(p_admin_id, TRUE);

    SELECT estado INTO v_estado FROM requisicoes WHERE id = p_requisicao_id FOR UPDATE;
    IF v_estado IS NULL THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Requisição não encontrada.';
    END IF;
    IF v_estado NOT IN ('PENDENTE', 'EM_ANALISE') THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Só é possível aprovar requisições pendentes ou em análise.';
    END IF;

    -- Bloqueia os equipamentos envolvidos e verifica a disponibilidade.
    SELECT COUNT(*) INTO v_falta
      FROM requisicao_itens i
      JOIN equipamentos e ON e.id = i.equipamento_id
     WHERE i.requisicao_id = p_requisicao_id
       AND (e.ativo = FALSE OR e.qtd_disponivel < i.quantidade)
       FOR UPDATE;

    IF v_falta > 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Não há quantidade disponível suficiente para aprovar esta requisição.';
    END IF;

    UPDATE equipamentos e
      JOIN requisicao_itens i ON i.equipamento_id = e.id
       SET e.qtd_reservada = e.qtd_reservada + i.quantidade
     WHERE i.requisicao_id = p_requisicao_id;

    INSERT INTO movimentos_stock (equipamento_id, requisicao_id, utilizador_id, tipo, quantidade)
    SELECT equipamento_id, p_requisicao_id, p_admin_id, 'RESERVA', quantidade
      FROM requisicao_itens WHERE requisicao_id = p_requisicao_id;

    UPDATE requisicoes SET estado = 'APROVADA', decidido_por = p_admin_id WHERE id = p_requisicao_id;

    INSERT INTO requisicao_historico (requisicao_id, estado_anterior, estado_novo, utilizador_id)
    VALUES (p_requisicao_id, v_estado, 'APROVADA', p_admin_id);

    COMMIT;
END$$

-- ---------------------------------------------------------------------
-- Recusar: se já havia reserva, as quantidades são libertadas.
-- ---------------------------------------------------------------------
CREATE PROCEDURE sp_recusar_requisicao(IN p_requisicao_id INT UNSIGNED, IN p_admin_id INT UNSIGNED, IN p_motivo VARCHAR(255))
BEGIN
    DECLARE v_estado VARCHAR(30);

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    IF p_motivo IS NULL OR TRIM(p_motivo) = '' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Indique o motivo da recusa.';
    END IF;

    START TRANSACTION;

    CALL sp_validar_utilizador(p_admin_id, TRUE);

    SELECT estado INTO v_estado FROM requisicoes WHERE id = p_requisicao_id FOR UPDATE;
    IF v_estado IS NULL THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Requisição não encontrada.';
    END IF;
    IF v_estado NOT IN ('PENDENTE', 'EM_ANALISE', 'APROVADA', 'EM_PREPARACAO', 'DISPONIVEL_LEVANTAMENTO') THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Esta requisição já não pode ser recusada.';
    END IF;

    IF v_estado IN ('APROVADA', 'EM_PREPARACAO', 'DISPONIVEL_LEVANTAMENTO') THEN
        UPDATE equipamentos e
          JOIN requisicao_itens i ON i.equipamento_id = e.id
           SET e.qtd_reservada = e.qtd_reservada - i.quantidade
         WHERE i.requisicao_id = p_requisicao_id;

        INSERT INTO movimentos_stock (equipamento_id, requisicao_id, utilizador_id, tipo, quantidade, observacao)
        SELECT equipamento_id, p_requisicao_id, p_admin_id, 'LIBERTACAO', quantidade, 'Requisição recusada'
          FROM requisicao_itens WHERE requisicao_id = p_requisicao_id;
    END IF;

    UPDATE requisicoes
       SET estado = 'RECUSADA', decidido_por = p_admin_id, motivo_recusa = TRIM(p_motivo)
     WHERE id = p_requisicao_id;

    INSERT INTO requisicao_historico (requisicao_id, estado_anterior, estado_novo, utilizador_id, nota)
    VALUES (p_requisicao_id, v_estado, 'RECUSADA', p_admin_id, TRIM(p_motivo));

    COMMIT;
END$$

-- ---------------------------------------------------------------------
-- Passos intermédios que não mexem no stock:
--   PENDENTE      -> EM_ANALISE
--   APROVADA      -> EM_PREPARACAO
--   EM_PREPARACAO -> DISPONIVEL_LEVANTAMENTO
-- ---------------------------------------------------------------------
CREATE PROCEDURE sp_avancar_estado(IN p_requisicao_id INT UNSIGNED, IN p_admin_id INT UNSIGNED, IN p_novo_estado VARCHAR(30))
BEGIN
    DECLARE v_estado VARCHAR(30);

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    START TRANSACTION;

    CALL sp_validar_utilizador(p_admin_id, TRUE);

    SELECT estado INTO v_estado FROM requisicoes WHERE id = p_requisicao_id FOR UPDATE;
    IF v_estado IS NULL THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Requisição não encontrada.';
    END IF;

    IF NOT (   (v_estado = 'PENDENTE'      AND p_novo_estado = 'EM_ANALISE')
            OR (v_estado = 'APROVADA'      AND p_novo_estado = 'EM_PREPARACAO')
            OR (v_estado = 'EM_PREPARACAO' AND p_novo_estado = 'DISPONIVEL_LEVANTAMENTO')) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Mudança de estado não permitida.';
    END IF;

    UPDATE requisicoes SET estado = p_novo_estado WHERE id = p_requisicao_id;

    INSERT INTO requisicao_historico (requisicao_id, estado_anterior, estado_novo, utilizador_id)
    VALUES (p_requisicao_id, v_estado, p_novo_estado, p_admin_id);

    COMMIT;
END$$

-- ---------------------------------------------------------------------
-- Entregar: as quantidades passam de reservadas a "em uso".
-- ---------------------------------------------------------------------
CREATE PROCEDURE sp_entregar_requisicao(IN p_requisicao_id INT UNSIGNED, IN p_admin_id INT UNSIGNED)
BEGIN
    DECLARE v_estado VARCHAR(30);

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    START TRANSACTION;

    CALL sp_validar_utilizador(p_admin_id, TRUE);

    SELECT estado INTO v_estado FROM requisicoes WHERE id = p_requisicao_id FOR UPDATE;
    IF v_estado IS NULL THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Requisição não encontrada.';
    END IF;
    IF v_estado NOT IN ('APROVADA', 'EM_PREPARACAO', 'DISPONIVEL_LEVANTAMENTO') THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Só é possível entregar requisições aprovadas.';
    END IF;

    UPDATE equipamentos e
      JOIN requisicao_itens i ON i.equipamento_id = e.id
       SET e.qtd_reservada = e.qtd_reservada - i.quantidade,
           e.qtd_em_uso    = e.qtd_em_uso + i.quantidade
     WHERE i.requisicao_id = p_requisicao_id;

    INSERT INTO movimentos_stock (equipamento_id, requisicao_id, utilizador_id, tipo, quantidade)
    SELECT equipamento_id, p_requisicao_id, p_admin_id, 'ENTREGA', quantidade
      FROM requisicao_itens WHERE requisicao_id = p_requisicao_id;

    UPDATE requisicoes SET estado = 'ENTREGUE', data_entrega = NOW() WHERE id = p_requisicao_id;

    INSERT INTO requisicao_historico (requisicao_id, estado_anterior, estado_novo, utilizador_id)
    VALUES (p_requisicao_id, v_estado, 'ENTREGUE', p_admin_id);

    COMMIT;
END$$

-- ---------------------------------------------------------------------
-- Devolver: as quantidades voltam a ficar disponíveis.
-- ---------------------------------------------------------------------
CREATE PROCEDURE sp_devolver_requisicao(IN p_requisicao_id INT UNSIGNED, IN p_admin_id INT UNSIGNED, IN p_nota VARCHAR(255))
BEGIN
    DECLARE v_estado VARCHAR(30);

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    START TRANSACTION;

    CALL sp_validar_utilizador(p_admin_id, TRUE);

    SELECT estado INTO v_estado FROM requisicoes WHERE id = p_requisicao_id FOR UPDATE;
    IF v_estado IS NULL THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Requisição não encontrada.';
    END IF;
    IF v_estado <> 'ENTREGUE' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Só é possível devolver requisições entregues.';
    END IF;

    UPDATE equipamentos e
      JOIN requisicao_itens i ON i.equipamento_id = e.id
       SET e.qtd_em_uso = e.qtd_em_uso - i.quantidade
     WHERE i.requisicao_id = p_requisicao_id;

    INSERT INTO movimentos_stock (equipamento_id, requisicao_id, utilizador_id, tipo, quantidade, observacao)
    SELECT equipamento_id, p_requisicao_id, p_admin_id, 'DEVOLUCAO', quantidade, p_nota
      FROM requisicao_itens WHERE requisicao_id = p_requisicao_id;

    UPDATE requisicoes SET estado = 'DEVOLVIDA', data_devolucao = NOW() WHERE id = p_requisicao_id;

    INSERT INTO requisicao_historico (requisicao_id, estado_anterior, estado_novo, utilizador_id, nota)
    VALUES (p_requisicao_id, v_estado, 'DEVOLVIDA', p_admin_id, p_nota);

    COMMIT;
END$$

-- ---------------------------------------------------------------------
-- Entrada de novas unidades ou abate (avaria, perda) de unidades.
-- O abate só retira unidades que estejam disponíveis.
-- ---------------------------------------------------------------------
CREATE PROCEDURE sp_ajustar_stock(
    IN p_equipamento_id INT UNSIGNED,
    IN p_admin_id       INT UNSIGNED,
    IN p_tipo           VARCHAR(10),      -- 'ENTRADA' ou 'ABATE'
    IN p_quantidade     INT,
    IN p_observacao     VARCHAR(255)
)
BEGIN
    DECLARE v_disponivel INT;

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    IF p_tipo NOT IN ('ENTRADA', 'ABATE') THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Tipo de ajuste inválido (use ENTRADA ou ABATE).';
    END IF;
    IF p_quantidade IS NULL OR p_quantidade <= 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'A quantidade tem de ser maior do que zero.';
    END IF;

    START TRANSACTION;

    CALL sp_validar_utilizador(p_admin_id, TRUE);

    SELECT qtd_disponivel INTO v_disponivel FROM equipamentos WHERE id = p_equipamento_id FOR UPDATE;
    IF v_disponivel IS NULL THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Equipamento não encontrado.';
    END IF;

    IF p_tipo = 'ENTRADA' THEN
        UPDATE equipamentos SET qtd_existente = qtd_existente + p_quantidade WHERE id = p_equipamento_id;
    ELSE
        IF v_disponivel < p_quantidade THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Não é possível abater mais unidades do que as disponíveis.';
        END IF;
        UPDATE equipamentos SET qtd_existente = qtd_existente - p_quantidade WHERE id = p_equipamento_id;
    END IF;

    INSERT INTO movimentos_stock (equipamento_id, utilizador_id, tipo, quantidade, observacao)
    VALUES (p_equipamento_id, p_admin_id, p_tipo, p_quantidade, p_observacao);

    COMMIT;
END$$

DELIMITER ;
