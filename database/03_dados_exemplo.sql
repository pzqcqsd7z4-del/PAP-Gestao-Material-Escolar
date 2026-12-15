-- =====================================================================
-- SRGMEE - Script 03: dados de exemplo (os mesmos da versão de demonstração)
--
-- Contas de teste (palavra-passe de ambas: Demo#2026):
--   admin@escola.pt      -> ADMINISTRADOR
--   professor@escola.pt  -> PROFESSOR
-- Mude ou desative estas contas antes de usar a aplicação a sério.
-- =====================================================================

-- Garante que os acentos são lidos corretamente, seja qual for o cliente.
SET NAMES utf8mb4;

USE srgmee;

INSERT INTO utilizadores (id, nome, email, password_hash, perfil) VALUES
    (1, 'Administrador SRGMEE', 'admin@escola.pt',     '$2b$11$EV/sYE8qhPGiCHnR/7mdC.E1etjmuwF6LUAdy0YRk8PCqyTkrvw5i', 'ADMINISTRADOR'),
    (2, 'Mariana Silva',   'professor@escola.pt', '$2b$11$EV/sYE8qhPGiCHnR/7mdC.E1etjmuwF6LUAdy0YRk8PCqyTkrvw5i', 'PROFESSOR');

INSERT INTO categorias (id, nome) VALUES
    (1, 'Portáteis'),
    (2, 'Tablets'),
    (3, 'Projetores'),
    (4, 'Áudio');

-- Quantidades: o portátil tem 19 unidades, 1 delas em uso (REQ-2026-0142),
-- por isso mostra 18 disponíveis, como no ecrã de demonstração.
INSERT INTO equipamentos (id, codigo, nome, descricao, categoria_id, codigo_barras, qtd_existente, qtd_reservada, qtd_em_uso) VALUES
    (1, 'EQ-001', 'Portátil Lenovo ThinkPad E14',   'Portátil 14", Intel Core i5, 16 GB RAM.', 1, '2000000000015', 19, 0, 1),
    (2, 'EQ-025', 'Tablet Samsung Galaxy Tab A9',   'Tablet 8,7", 64 GB.',                     2, '2000000000251', 12, 0, 0),
    (3, 'EQ-045', 'Projetor Epson EB-W06',          'Projetor WXGA, 3700 lúmens, HDMI.',      3, '2000000000459', 6,  0, 0),
    (4, 'EQ-053', 'Auscultadores Logitech H390',    'Auscultadores USB com microfone.',        4, '2000000000534', 15, 0, 0);

-- Entradas iniciais em stock (para o histórico começar coerente).
INSERT INTO movimentos_stock (equipamento_id, utilizador_id, tipo, quantidade, observacao) VALUES
    (1, 1, 'ENTRADA', 19, 'Stock inicial'),
    (2, 1, 'ENTRADA', 12, 'Stock inicial'),
    (3, 1, 'ENTRADA', 6,  'Stock inicial'),
    (4, 1, 'ENTRADA', 15, 'Stock inicial');

-- Requisição já entregue (em utilização).
INSERT INTO requisicoes (id, numero, professor_id, finalidade, estado, data_criacao, data_prevista_devolucao, data_entrega, decidido_por) VALUES
    (1, 'REQ-2026-0142', 2, 'Aula de Programação - 12.º ano', 'ENTREGUE', '2026-12-01 09:30:00', '2026-12-08', '2026-12-02 08:15:00', 1);
INSERT INTO requisicao_itens (requisicao_id, equipamento_id, quantidade) VALUES (1, 1, 1);
INSERT INTO movimentos_stock (equipamento_id, requisicao_id, utilizador_id, tipo, quantidade, criado_em) VALUES
    (1, 1, 1, 'RESERVA', 1, '2026-12-01 14:00:00'),
    (1, 1, 1, 'ENTREGA', 1, '2026-12-02 08:15:00');
INSERT INTO requisicao_historico (requisicao_id, estado_anterior, estado_novo, utilizador_id, criado_em) VALUES
    (1, NULL,       'PENDENTE', 2, '2026-12-01 09:30:00'),
    (1, 'PENDENTE', 'APROVADA', 1, '2026-12-01 14:00:00'),
    (1, 'APROVADA', 'ENTREGUE', 1, '2026-12-02 08:15:00');

-- Requisição pendente.
INSERT INTO requisicoes (id, numero, professor_id, finalidade, estado, data_criacao, data_prevista_devolucao) VALUES
    (2, 'REQ-2026-0156', 2, 'Apresentação de projetos finais', 'PENDENTE', '2026-12-03 11:00:00', '2026-12-04');
INSERT INTO requisicao_itens (requisicao_id, equipamento_id, quantidade) VALUES (2, 3, 1);
INSERT INTO requisicao_historico (requisicao_id, estado_anterior, estado_novo, utilizador_id, criado_em) VALUES
    (2, NULL, 'PENDENTE', 2, '2026-12-03 11:00:00');
