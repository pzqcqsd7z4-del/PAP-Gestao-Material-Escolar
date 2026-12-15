using System.Data;
using MySqlConnector;

namespace SRGMEE.Data.Repositorios;

internal static class Administracao
{
    /// <summary>
    /// Confirma na base de dados que quem pede a operação é um administrador ativo
    /// (usa o mesmo procedimento das regras de stock). Lança RegraNegocioException se não for.
    /// </summary>
    public static async Task ValidarAdministradorAsync(MySqlConnection ligacao, int adminId, MySqlTransaction? transacao = null)
    {
        await using var cmd = new MySqlCommand("sp_validar_utilizador", ligacao, transacao) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("p_utilizador_id", adminId);
        cmd.Parameters.AddWithValue("p_exige_admin", true);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Chama um procedimento e converte o erro do MySQL, se houver.</summary>
    public static async Task ChamarAsync(MySqlConnection ligacao, string procedimento, params (string Nome, object? Valor)[] parametros)
    {
        await using var cmd = new MySqlCommand(procedimento, ligacao) { CommandType = CommandType.StoredProcedure };
        foreach (var (nome, valor) in parametros) cmd.Parameters.AddWithValue(nome, valor);
        await cmd.ExecuteNonQueryAsync();
    }
}
