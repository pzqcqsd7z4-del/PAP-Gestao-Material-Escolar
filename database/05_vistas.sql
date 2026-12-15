-- =====================================================================
-- SRGMEE - Script 05: vistas usadas pelos ecrãs da aplicação
-- =====================================================================

-- Garante que os acentos são lidos corretamente, seja qual for o cliente.
SET NAMES utf8mb4;

USE srgmee;

-- Catálogo: equipamentos com o nome da categoria.
CREATE OR REPLACE VIEW vw_catalogo AS
SELECT e.id,
       e.codigo,
       e.nome,
       e.descricao,
       c.nome AS categoria,
       e.codigo_barras,
       e.imagem,
       e.qtd_existente,
       e.qtd_reservada,
       e.qtd_em_uso,
       e.qtd_disponivel,
       e.ativo
  FROM equipamentos e
  JOIN categorias c ON c.id = e.categoria_id;

-- Lista de requisições com o professor e o total de unidades.
CREATE OR REPLACE VIEW vw_requisicoes AS
SELECT r.id,
       r.numero,
       r.estado,
       r.finalidade,
       r.local_utilizacao,
       r.data_criacao,
       r.data_recolha,
       r.data_prevista_devolucao,
       r.data_entrega,
       r.data_devolucao,
       r.motivo_recusa,
       r.professor_id,
       u.nome AS professor,
       (SELECT COALESCE(SUM(i.quantidade), 0) FROM requisicao_itens i WHERE i.requisicao_id = r.id) AS total_unidades,
       (SELECT GROUP_CONCAT(CONCAT(i.quantidade, ' × ', e.nome) ORDER BY e.nome SEPARATOR ', ')
          FROM requisicao_itens i JOIN equipamentos e ON e.id = i.equipamento_id
         WHERE i.requisicao_id = r.id) AS descricao_itens,
       (r.estado = 'ENTREGUE' AND r.data_prevista_devolucao < CURRENT_DATE) AS em_atraso
  FROM requisicoes r
  JOIN utilizadores u ON u.id = r.professor_id;
