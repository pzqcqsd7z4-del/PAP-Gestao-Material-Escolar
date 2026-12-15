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
