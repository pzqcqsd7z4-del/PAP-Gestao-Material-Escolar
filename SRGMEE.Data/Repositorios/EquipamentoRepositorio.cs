using MySqlConnector;
using SRGMEE.Data.Modelos;

namespace SRGMEE.Data.Repositorios;

public sealed class EquipamentoRepositorio(BaseDados baseDados)
{
    private const string Colunas = """
        id, codigo, nome, descricao, categoria, codigo_barras, imagem,
        qtd_existente, qtd_reservada, qtd_em_uso, qtd_disponivel, ativo
        """;

    /// <summary>
    /// Catálogo de equipamentos ativos. A pesquisa procura no nome, no código
    /// interno (EQ-001) e no código de barras.
    /// </summary>
    public Task<IReadOnlyList<Equipamento>> ListarCatalogoAsync(string? pesquisa = null) =>
        baseDados.ExecutarAsync<IReadOnlyList<Equipamento>>(async ligacao =>
        {
            var sql = $"SELECT {Colunas} FROM vw_catalogo WHERE ativo = TRUE";
            await using var cmd = new MySqlCommand { Connection = ligacao };
            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                sql += " AND (nome LIKE @p OR codigo LIKE @p OR codigo_barras = @exato)";
                cmd.Parameters.AddWithValue("@p", "%" + EscaparLike(pesquisa.Trim()) + "%");
                cmd.Parameters.AddWithValue("@exato", pesquisa.Trim());
            }
            cmd.CommandText = sql + " ORDER BY categoria, nome";

            var lista = new List<Equipamento>();
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) lista.Add(Ler(r));
            return lista;
        });

    /// <summary>Todos os equipamentos, incluindo os desativados (área do administrador).</summary>
    public Task<IReadOnlyList<Equipamento>> ListarTodosAsync() =>
        baseDados.ExecutarAsync<IReadOnlyList<Equipamento>>(async ligacao =>
        {
            await using var cmd = new MySqlCommand($"SELECT {Colunas} FROM vw_catalogo ORDER BY ativo DESC, categoria, nome", ligacao);
            var lista = new List<Equipamento>();
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) lista.Add(Ler(r));
            return lista;
        });

    public Task<IReadOnlyList<Categoria>> ListarCategoriasAsync() =>
        baseDados.ExecutarAsync<IReadOnlyList<Categoria>>(async ligacao =>
        {
            await using var cmd = new MySqlCommand("SELECT id, nome FROM categorias ORDER BY nome", ligacao);
            var lista = new List<Categoria>();
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) lista.Add(new Categoria(r.GetInt32(0), r.GetString(1)));
            return lista;
        });

    /// <summary>Cria uma categoria nova (ou devolve a existente com o mesmo nome).</summary>
    public Task<Categoria> CriarCategoriaAsync(string nome, int adminId) =>
        baseDados.ExecutarAsync(async ligacao =>
        {
            nome = Obrigatorio(nome, "Indique o nome da categoria.", 60);
            await Administracao.ValidarAdministradorAsync(ligacao, adminId);
            await using (var inserir = new MySqlCommand("INSERT IGNORE INTO categorias (nome) VALUES (@n)", ligacao))
            {
                inserir.Parameters.AddWithValue("@n", nome);
                await inserir.ExecuteNonQueryAsync();
            }
            await using var ler = new MySqlCommand("SELECT id, nome FROM categorias WHERE nome = @n", ligacao);
            ler.Parameters.AddWithValue("@n", nome);
            await using var r = await ler.ExecuteReaderAsync();
            await r.ReadAsync();
            return new Categoria(r.GetInt32(0), r.GetString(1));
        });

    /// <summary>
    /// Cria um equipamento novo com 0 unidades e, se pedido, regista logo a entrada
    /// das unidades iniciais (pelo procedimento sp_ajustar_stock). Devolve o id.
    /// </summary>
    public Task<int> CriarAsync(DadosEquipamento dados, int quantidadeInicial, int adminId) =>
        baseDados.ExecutarAsync(async ligacao =>
        {
            var d = Validar(dados);
            if (quantidadeInicial < 0) throw new RegraNegocioException("A quantidade inicial não pode ser negativa.");
            await Administracao.ValidarAdministradorAsync(ligacao, adminId);

            const string sql = """
                INSERT INTO equipamentos (codigo, nome, descricao, categoria_id, codigo_barras, imagem)
                VALUES (@codigo, @nome, @descricao, @categoria, @barras, @imagem)
                """;
            await using var cmd = new MySqlCommand(sql, ligacao);
            Preencher(cmd, d);
            await cmd.ExecuteNonQueryAsync();
            var id = (int)cmd.LastInsertedId;

            if (quantidadeInicial > 0)
                await Administracao.ChamarAsync(ligacao, "sp_ajustar_stock", ("p_equipamento_id", id), ("p_admin_id", adminId),
                    ("p_tipo", "ENTRADA"), ("p_quantidade", quantidadeInicial), ("p_observacao", "Stock inicial"));
            return id;
        });

    /// <summary>Altera os dados descritivos (não as quantidades).</summary>
    public Task AtualizarAsync(int equipamentoId, DadosEquipamento dados, int adminId) =>
        baseDados.ExecutarAsync(async ligacao =>
        {
            var d = Validar(dados);
            await Administracao.ValidarAdministradorAsync(ligacao, adminId);
            const string sql = """
                UPDATE equipamentos
                   SET codigo = @codigo, nome = @nome, descricao = @descricao, categoria_id = @categoria,
                       codigo_barras = @barras, imagem = @imagem
                 WHERE id = @id
                """;
            await using var cmd = new MySqlCommand(sql, ligacao);
            Preencher(cmd, d);
            cmd.Parameters.AddWithValue("@id", equipamentoId);
            if (await cmd.ExecuteNonQueryAsync() == 0 && !await ExisteAsync(ligacao, equipamentoId))
                throw new RegraNegocioException("Equipamento não encontrado.");
            return true;
        });

    /// <summary>
    /// Desativa (deixa de aparecer no catálogo) ou volta a ativar. Não se pode desativar
    /// um equipamento com unidades reservadas ou em uso.
    /// </summary>
    public Task DefinirAtivoAsync(int equipamentoId, bool ativo, int adminId) =>
        baseDados.ExecutarAsync(async ligacao =>
        {
            await Administracao.ValidarAdministradorAsync(ligacao, adminId);
            await using var cmd = new MySqlCommand(
                "UPDATE equipamentos SET ativo = @ativo WHERE id = @id AND (@ativo OR (qtd_reservada = 0 AND qtd_em_uso = 0))", ligacao);
            cmd.Parameters.AddWithValue("@ativo", ativo);
            cmd.Parameters.AddWithValue("@id", equipamentoId);
            if (await cmd.ExecuteNonQueryAsync() == 0)
            {
                if (!await ExisteAsync(ligacao, equipamentoId)) throw new RegraNegocioException("Equipamento não encontrado.");
                if (!ativo) throw new RegraNegocioException("Não é possível desativar: há unidades reservadas ou em uso.");
            }
            return true;
        });

    /// <summary>Entrada de unidades novas ou abate (avaria, perda), pelo procedimento sp_ajustar_stock.</summary>
    public Task AjustarStockAsync(int equipamentoId, bool entrada, int quantidade, string? observacao, int adminId) =>
        baseDados.ExecutarAsync(async ligacao =>
        {
            await Administracao.ChamarAsync(ligacao, "sp_ajustar_stock", ("p_equipamento_id", equipamentoId), ("p_admin_id", adminId),
                ("p_tipo", entrada ? "ENTRADA" : "ABATE"), ("p_quantidade", quantidade),
                ("p_observacao", string.IsNullOrWhiteSpace(observacao) ? null : observacao.Trim()));
            return true;
        });

    /// <summary>Últimos movimentos de stock (todos os equipamentos, ou só um).</summary>
    public Task<IReadOnlyList<MovimentoStock>> ListarMovimentosAsync(int? equipamentoId = null, int limite = 300) =>
        baseDados.ExecutarAsync<IReadOnlyList<MovimentoStock>>(async ligacao =>
        {
            var sql = """
                SELECT m.id, m.criado_em, m.tipo, m.quantidade, e.codigo, e.nome, r.numero, u.nome, m.observacao
                  FROM movimentos_stock m
                  JOIN equipamentos e ON e.id = m.equipamento_id
                  JOIN utilizadores u ON u.id = m.utilizador_id
                  LEFT JOIN requisicoes r ON r.id = m.requisicao_id
                """;
            await using var cmd = new MySqlCommand { Connection = ligacao };
            if (equipamentoId is not null)
            {
                sql += " WHERE m.equipamento_id = @e";
                cmd.Parameters.AddWithValue("@e", equipamentoId);
            }
            cmd.CommandText = sql + " ORDER BY m.criado_em DESC, m.id DESC LIMIT @limite";
            cmd.Parameters.AddWithValue("@limite", limite);

            var lista = new List<MovimentoStock>();
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                lista.Add(new MovimentoStock(
                    r.GetInt32(0), r.GetDateTime(1), LerTipo(r.GetString(2)), r.GetInt32(3),
                    r.GetString(4), r.GetString(5), r.IsDBNull(6) ? null : r.GetString(6),
                    r.GetString(7), r.IsDBNull(8) ? null : r.GetString(8)));
            }
            return lista;
        });

    private static TipoMovimento LerTipo(string t) => t switch
    {
        "ENTRADA" => TipoMovimento.Entrada,
        "ABATE" => TipoMovimento.Abate,
        "RESERVA" => TipoMovimento.Reserva,
        "LIBERTACAO" => TipoMovimento.Libertacao,
        "ENTREGA" => TipoMovimento.Entrega,
        "DEVOLUCAO" => TipoMovimento.Devolucao,
        _ => throw new ArgumentException($"Tipo de movimento desconhecido: {t}")
    };

    private static DadosEquipamento Validar(DadosEquipamento d) => new(
        Obrigatorio(d.Codigo, "Indique o código interno (ex.: EQ-060).", 20).ToUpperInvariant(),
        Obrigatorio(d.Nome, "Indique o nome do equipamento.", 150),
        string.IsNullOrWhiteSpace(d.Descricao) ? null : d.Descricao.Trim(),
        d.CategoriaId > 0 ? d.CategoriaId : throw new RegraNegocioException("Escolha a categoria."),
        string.IsNullOrWhiteSpace(d.CodigoBarras) ? null : Limite(d.CodigoBarras.Trim(), 64, "O código de barras é demasiado longo."),
        string.IsNullOrWhiteSpace(d.Imagem) ? null : Limite(d.Imagem.Trim(), 255, "O caminho da imagem é demasiado longo."));

    private static void Preencher(MySqlCommand cmd, DadosEquipamento d)
    {
        cmd.Parameters.AddWithValue("@codigo", d.Codigo);
        cmd.Parameters.AddWithValue("@nome", d.Nome);
        cmd.Parameters.AddWithValue("@descricao", d.Descricao);
        cmd.Parameters.AddWithValue("@categoria", d.CategoriaId);
        cmd.Parameters.AddWithValue("@barras", d.CodigoBarras);
        cmd.Parameters.AddWithValue("@imagem", d.Imagem);
    }

    private static async Task<bool> ExisteAsync(MySqlConnection ligacao, int id)
    {
        await using var cmd = new MySqlCommand("SELECT 1 FROM equipamentos WHERE id = @id", ligacao);
        cmd.Parameters.AddWithValue("@id", id);
        return await cmd.ExecuteScalarAsync() is not null;
    }

    internal static string Obrigatorio(string? valor, string mensagem, int maximo) =>
        string.IsNullOrWhiteSpace(valor) ? throw new RegraNegocioException(mensagem) : Limite(valor.Trim(), maximo, mensagem);

    private static string Limite(string valor, int maximo, string mensagem) =>
        valor.Length <= maximo ? valor : throw new RegraNegocioException(mensagem + $" (máximo {maximo} caracteres)");

    /// <summary>Procura pelo código de barras lido pelo scanner. Devolve null se não existir.</summary>
    public Task<Equipamento?> ObterPorCodigoBarrasAsync(string codigoBarras) =>
        baseDados.ExecutarAsync(async ligacao =>
        {
            await using var cmd = new MySqlCommand($"SELECT {Colunas} FROM vw_catalogo WHERE codigo_barras = @c", ligacao);
            cmd.Parameters.AddWithValue("@c", codigoBarras.Trim());
            await using var r = await cmd.ExecuteReaderAsync();
            return await r.ReadAsync() ? Ler(r) : null;
        });

    private static Equipamento Ler(MySqlDataReader r) => new(
        r.GetInt32("id"),
        r.GetString("codigo"),
        r.GetString("nome"),
        r.TextoOuNulo("descricao"),
        r.GetString("categoria"),
        r.TextoOuNulo("codigo_barras"),
        r.TextoOuNulo("imagem"),
        r.GetInt32("qtd_existente"),
        r.GetInt32("qtd_reservada"),
        r.GetInt32("qtd_em_uso"),
        r.GetInt32("qtd_disponivel"),
        r.GetBoolean("ativo"));

    // Impede que % e _ escritos pelo utilizador funcionem como curingas.
    private static string EscaparLike(string texto) =>
        texto.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
