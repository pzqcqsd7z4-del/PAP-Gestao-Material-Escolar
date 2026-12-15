-- =====================================================================
-- SRGMEE - teste das regras de requisição e stock
-- Correr DEPOIS dos scripts 01 a 05 (usa os dados de exemplo).
-- As linhas "ESPERADO" dizem o resultado certo de cada passo.
-- =====================================================================
-- Garante que os acentos são lidos corretamente, seja qual for o cliente.
SET NAMES utf8mb4;

USE srgmee;

-- 1) Professor cria requisição com 2 tablets e 1 projetor.
CALL sp_criar_requisicao(2, 'Aula de Física', 'Laboratório 3', NULL, CURRENT_DATE, DATE_ADD(CURRENT_DATE, INTERVAL 3 DAY),
     '[{"equipamento_id":2,"quantidade":2},{"equipamento_id":3,"quantidade":1}]', @num);
SELECT @num AS numero_criado;                      -- ESPERADO: REQ-<ano>-0157 em 2026 / REQ-<ano>-0001 noutro ano
SET @req = (SELECT id FROM requisicoes WHERE numero = @num);

-- 2) Aprovar: tablets disponíveis 12 -> 10, projetor 6 -> 5.
CALL sp_aprovar_requisicao(@req, 1);
SELECT codigo, qtd_reservada, qtd_disponivel FROM equipamentos WHERE id IN (2,3);

-- 3) Preparar, disponibilizar e entregar.
CALL sp_avancar_estado(@req, 1, 'EM_PREPARACAO');
CALL sp_avancar_estado(@req, 1, 'DISPONIVEL_LEVANTAMENTO');
CALL sp_entregar_requisicao(@req, 1);
SELECT codigo, qtd_reservada, qtd_em_uso, qtd_disponivel FROM equipamentos WHERE id IN (2,3);  -- ESPERADO: reservada 0, em uso 2/1

-- 4) Devolver: tudo volta a disponível (12 e 6).
CALL sp_devolver_requisicao(@req, 1, 'Tudo em bom estado');
SELECT codigo, qtd_em_uso, qtd_disponivel FROM equipamentos WHERE id IN (2,3);

-- 5) Histórico da requisição.
SELECT estado_anterior, estado_novo, nota FROM requisicao_historico WHERE requisicao_id = @req ORDER BY id;
