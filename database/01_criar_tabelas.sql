-- =====================================================================
-- SRGMEE - Sistema de Requisição e Gestão de Material Eletrónico Escolar
-- Script 01: criação da base de dados e das tabelas (MySQL 8.0.16+)
--
-- ATENÇÃO: este script APAGA a base de dados srgmee se ela já existir.
-- =====================================================================

-- Garante que os acentos são lidos corretamente, seja qual for o cliente.
SET NAMES utf8mb4;

DROP DATABASE IF EXISTS srgmee;
CREATE DATABASE srgmee
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_0900_ai_ci;

USE srgmee;

-- ---------------------------------------------------------------------
-- Utilizadores: só professores e administradores entram na aplicação.
-- A palavra-passe é guardada apenas como hash BCrypt.
-- ---------------------------------------------------------------------
CREATE TABLE utilizadores (
    id              INT UNSIGNED  NOT NULL AUTO_INCREMENT,
    nome            VARCHAR(120)  NOT NULL,
    email           VARCHAR(190)  NOT NULL,
    password_hash   CHAR(60)      NOT NULL,
    perfil          ENUM('PROFESSOR', 'ADMINISTRADOR') NOT NULL,
    ativo           BOOLEAN       NOT NULL DEFAULT TRUE,
    criado_em       DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    atualizado_em   DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (id),
    UNIQUE KEY uq_utilizadores_email (email)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Categorias de equipamento (Portáteis, Tablets, Projetores, Áudio...).
-- ---------------------------------------------------------------------
CREATE TABLE categorias (
    id      INT UNSIGNED NOT NULL AUTO_INCREMENT,
    nome    VARCHAR(60)  NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_categorias_nome (nome)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Equipamentos.
--   qtd_existente  = total de unidades que a escola tem
--   qtd_reservada  = unidades de requisições aprovadas, ainda por entregar
--   qtd_em_uso     = unidades entregues, ainda por devolver
--   qtd_disponivel = calculada pela base de dados; nunca pode ser negativa
-- ---------------------------------------------------------------------
CREATE TABLE equipamentos (
    id              INT UNSIGNED  NOT NULL AUTO_INCREMENT,
    codigo          VARCHAR(20)   NOT NULL,            -- ex.: EQ-001
    nome            VARCHAR(150)  NOT NULL,
    descricao       TEXT          NULL,
    categoria_id    INT UNSIGNED  NOT NULL,
    codigo_barras   VARCHAR(64)   NULL,                -- lido pelo scanner USB
    imagem          VARCHAR(255)  NULL,                -- caminho ou URL da imagem
    qtd_existente   INT UNSIGNED  NOT NULL DEFAULT 0,
    qtd_reservada   INT UNSIGNED  NOT NULL DEFAULT 0,
    qtd_em_uso      INT UNSIGNED  NOT NULL DEFAULT 0,
    qtd_disponivel  INT AS (CAST(qtd_existente AS SIGNED) - CAST(qtd_reservada AS SIGNED) - CAST(qtd_em_uso AS SIGNED)) STORED,
    ativo           BOOLEAN       NOT NULL DEFAULT TRUE,
    criado_em       DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    atualizado_em   DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (id),
    UNIQUE KEY uq_equipamentos_codigo (codigo),
    UNIQUE KEY uq_equipamentos_codigo_barras (codigo_barras),
    KEY ix_equipamentos_nome (nome),
    KEY ix_equipamentos_categoria (categoria_id),
    CONSTRAINT fk_equipamentos_categoria FOREIGN KEY (categoria_id) REFERENCES categorias (id),
    CONSTRAINT ck_equipamentos_disponivel CHECK (qtd_disponivel >= 0)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Requisições feitas pelos professores.
-- ---------------------------------------------------------------------
CREATE TABLE requisicoes (
    id                       INT UNSIGNED NOT NULL AUTO_INCREMENT,
    numero                   VARCHAR(20)  NOT NULL,     -- ex.: REQ-2026-0142
    professor_id             INT UNSIGNED NOT NULL,
    finalidade               VARCHAR(255) NOT NULL,
    local_utilizacao         VARCHAR(120) NULL,         -- ex.: Sala 12 · Bloco B
    observacoes              TEXT         NULL,
    estado                   ENUM(
                                 'PENDENTE',
                                 'EM_ANALISE',
                                 'APROVADA',
                                 'EM_PREPARACAO',
                                 'DISPONIVEL_LEVANTAMENTO',
                                 'ENTREGUE',
                                 'DEVOLVIDA',
                                 'RECUSADA'
                             ) NOT NULL DEFAULT 'PENDENTE',
    data_criacao             DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_recolha             DATE         NULL,          -- quando o professor quer levantar
    data_prevista_devolucao  DATE         NOT NULL,
    data_entrega             DATETIME     NULL,
    data_devolucao           DATETIME     NULL,
    decidido_por             INT UNSIGNED NULL,          -- administrador que aprovou/recusou
    motivo_recusa            VARCHAR(255) NULL,
    atualizado_em            DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (id),
    UNIQUE KEY uq_requisicoes_numero (numero),
    KEY ix_requisicoes_professor (professor_id),
    KEY ix_requisicoes_estado (estado),
    CONSTRAINT fk_requisicoes_professor FOREIGN KEY (professor_id) REFERENCES utilizadores (id),
    CONSTRAINT fk_requisicoes_decidido_por FOREIGN KEY (decidido_por) REFERENCES utilizadores (id)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Itens (linhas do carrinho) de cada requisição.
-- ---------------------------------------------------------------------
CREATE TABLE requisicao_itens (
    requisicao_id   INT UNSIGNED NOT NULL,
    equipamento_id  INT UNSIGNED NOT NULL,
    quantidade      INT UNSIGNED NOT NULL,
    PRIMARY KEY (requisicao_id, equipamento_id),
    KEY ix_itens_equipamento (equipamento_id),
    CONSTRAINT fk_itens_requisicao  FOREIGN KEY (requisicao_id)  REFERENCES requisicoes (id) ON DELETE CASCADE,
    CONSTRAINT fk_itens_equipamento FOREIGN KEY (equipamento_id) REFERENCES equipamentos (id),
    CONSTRAINT ck_itens_quantidade CHECK (quantidade > 0)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Histórico de mudanças de estado de cada requisição.
-- ---------------------------------------------------------------------
CREATE TABLE requisicao_historico (
    id               INT UNSIGNED NOT NULL AUTO_INCREMENT,
    requisicao_id    INT UNSIGNED NOT NULL,
    estado_anterior  VARCHAR(30)  NULL,
    estado_novo      VARCHAR(30)  NOT NULL,
    utilizador_id    INT UNSIGNED NOT NULL,
    nota             VARCHAR(255) NULL,
    criado_em        DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (id),
    KEY ix_historico_requisicao (requisicao_id),
    CONSTRAINT fk_historico_requisicao FOREIGN KEY (requisicao_id) REFERENCES requisicoes (id) ON DELETE CASCADE,
    CONSTRAINT fk_historico_utilizador FOREIGN KEY (utilizador_id) REFERENCES utilizadores (id)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Movimentos de stock: cada alteração às quantidades fica registada.
-- ---------------------------------------------------------------------
CREATE TABLE movimentos_stock (
    id              INT UNSIGNED NOT NULL AUTO_INCREMENT,
    equipamento_id  INT UNSIGNED NOT NULL,
    requisicao_id   INT UNSIGNED NULL,
    utilizador_id   INT UNSIGNED NOT NULL,
    tipo            ENUM('ENTRADA', 'ABATE', 'RESERVA', 'LIBERTACAO', 'ENTREGA', 'DEVOLUCAO') NOT NULL,
    quantidade      INT UNSIGNED NOT NULL,
    observacao      VARCHAR(255) NULL,
    criado_em       DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (id),
    KEY ix_movimentos_equipamento (equipamento_id, criado_em),
    KEY ix_movimentos_requisicao (requisicao_id),
    CONSTRAINT fk_movimentos_equipamento FOREIGN KEY (equipamento_id) REFERENCES equipamentos (id),
    CONSTRAINT fk_movimentos_requisicao  FOREIGN KEY (requisicao_id)  REFERENCES requisicoes (id),
    CONSTRAINT fk_movimentos_utilizador  FOREIGN KEY (utilizador_id)  REFERENCES utilizadores (id),
    CONSTRAINT ck_movimentos_quantidade CHECK (quantidade > 0)
) ENGINE = InnoDB;
