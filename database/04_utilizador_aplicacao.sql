-- =====================================================================
-- SRGMEE - Script 04: utilizador MySQL usado pela aplicação
--
-- A aplicação NÃO deve ligar-se como root. Este utilizador só pode
-- ler os dados e chamar os procedimentos; não pode apagar tabelas
-- nem alterar o stock diretamente.
--
-- ANTES DE CORRER: troque 'MUDAR_ESTA_PALAVRA_PASSE' por uma
-- palavra-passe forte e NÃO a envie para o GitHub.
-- =====================================================================

-- Garante que os acentos são lidos corretamente, seja qual for o cliente.
SET NAMES utf8mb4;

USE srgmee;

DROP USER IF EXISTS 'srgmee_app'@'localhost';
CREATE USER 'srgmee_app'@'localhost' IDENTIFIED BY 'MUDAR_ESTA_PALAVRA_PASSE';

-- Leitura de todas as tabelas.
GRANT SELECT ON srgmee.* TO 'srgmee_app'@'localhost';

-- Gestão de utilizadores e categorias.
GRANT INSERT, UPDATE ON srgmee.utilizadores TO 'srgmee_app'@'localhost';
GRANT INSERT, UPDATE ON srgmee.categorias   TO 'srgmee_app'@'localhost';

-- Equipamentos: só os dados descritivos. As quantidades NÃO podem ser
-- alteradas diretamente (um equipamento novo começa com 0 unidades).
GRANT INSERT (codigo, nome, descricao, categoria_id, codigo_barras, imagem, ativo),
      UPDATE (codigo, nome, descricao, categoria_id, codigo_barras, imagem, ativo)
   ON srgmee.equipamentos TO 'srgmee_app'@'localhost';

-- Requisições e quantidades em stock: só através dos procedimentos
-- (sp_criar_requisicao, sp_aprovar_requisicao, sp_ajustar_stock, ...).
GRANT EXECUTE ON srgmee.* TO 'srgmee_app'@'localhost';
