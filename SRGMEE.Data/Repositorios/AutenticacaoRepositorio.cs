using MySqlConnector;
using SRGMEE.Data.Modelos;

namespace SRGMEE.Data.Repositorios;

public sealed class AutenticacaoRepositorio(BaseDados baseDados)
{
    // Hash válido usado quando o email não existe, para que a resposta demore
    // o mesmo tempo (não revela quais emails estão registados).
    private const string HashFicticio = "$2b$11$EV/sYE8qhPGiCHnR/7mdC.E1etjmuwF6LUAdy0YRk8PCqyTkrvw5i";

    /// <summary>
    /// Devolve o utilizador se o email e a palavra-passe estiverem certos e a conta
    /// estiver ativa; caso contrário devolve null (sem dizer qual dos dois falhou).
    /// </summary>
    public Task<Utilizador?> AutenticarAsync(string email, string palavraPasse)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(palavraPasse))
            return Task.FromResult<Utilizador?>(null);

        return baseDados.ExecutarAsync(async ligacao =>
        {
            const string sql = """
                SELECT id, nome, email, perfil, password_hash
                  FROM utilizadores
                 WHERE email = @email AND ativo = TRUE
                """;
            await using var cmd = new MySqlCommand(sql, ligacao);
            cmd.Parameters.AddWithValue("@email", email.Trim());

            await using var r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync())
            {
                BCrypt.Net.BCrypt.Verify(palavraPasse, HashFicticio);
                return null;
            }

            var hash = r.GetString("password_hash");
            if (!BCrypt.Net.BCrypt.Verify(palavraPasse, hash))
                return null;

            return new Utilizador(
                r.GetInt32("id"),
                r.GetString("nome"),
                r.GetString("email"),
                r.GetString("perfil") == "ADMINISTRADOR" ? Perfil.Administrador : Perfil.Professor);
        });
    }

    /// <summary>Gera o hash BCrypt a guardar na coluna password_hash.</summary>
    public static string GerarHash(string palavraPasse) => BCrypt.Net.BCrypt.HashPassword(palavraPasse, workFactor: 11);
}
