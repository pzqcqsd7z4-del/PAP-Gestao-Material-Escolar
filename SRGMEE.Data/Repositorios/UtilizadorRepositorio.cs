using System.Net.Mail;
using MySqlConnector;
using SRGMEE.Data.Modelos;

namespace SRGMEE.Data.Repositorios;

/// <summary>Gestão de contas (só administradores).</summary>
public sealed class UtilizadorRepositorio(BaseDados baseDados)
{
    public const int TamanhoMinimoPalavraPasse = 8;

    public Task<IReadOnlyList<UtilizadorGestao>> ListarAsync() =>
        baseDados.ExecutarAsync<IReadOnlyList<UtilizadorGestao>>(async ligacao =>
        {
            await using var cmd = new MySqlCommand(
                "SELECT id, nome, email, perfil, ativo, criado_em FROM utilizadores ORDER BY ativo DESC, perfil, nome", ligacao);
            var lista = new List<UtilizadorGestao>();
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                lista.Add(new UtilizadorGestao(r.GetInt32(0), r.GetString(1), r.GetString(2),
                    r.GetString(3) == "ADMINISTRADOR" ? Perfil.Administrador : Perfil.Professor,
                    r.GetBoolean(4), r.GetDateTime(5)));
            }
            return lista;
        });

    /// <summary>Cria uma conta. A palavra-passe é guardada só como hash BCrypt. Devolve o id.</summary>
    public Task<int> CriarAsync(string nome, string email, Perfil perfil, string palavraPasse, int adminId)
    {
        nome = EquipamentoRepositorio.Obrigatorio(nome, "Indique o nome.", 120);
        email = ValidarEmail(email);
        ValidarPalavraPasse(palavraPasse);
        var hash = AutenticacaoRepositorio.GerarHash(palavraPasse);

        return baseDados.ExecutarAsync(async ligacao =>
        {
            await Administracao.ValidarAdministradorAsync(ligacao, adminId);
            await using var cmd = new MySqlCommand(
                "INSERT INTO utilizadores (nome, email, password_hash, perfil) VALUES (@nome, @email, @hash, @perfil)", ligacao);
            cmd.Parameters.AddWithValue("@nome", nome);
            cmd.Parameters.AddWithValue("@email", email);
            cmd.Parameters.AddWithValue("@hash", hash);
            cmd.Parameters.AddWithValue("@perfil", perfil == Perfil.Administrador ? "ADMINISTRADOR" : "PROFESSOR");
            await cmd.ExecuteNonQueryAsync();
            return (int)cmd.LastInsertedId;
        });
    }

    /// <summary>Ativa ou desativa uma conta. Um administrador não se pode desativar a si próprio.</summary>
    public Task DefinirAtivoAsync(int utilizadorId, bool ativo, int adminId)
    {
        if (!ativo && utilizadorId == adminId)
            throw new RegraNegocioException("Não pode desativar a sua própria conta.");

        return baseDados.ExecutarAsync(async ligacao =>
        {
            await Administracao.ValidarAdministradorAsync(ligacao, adminId);
            await using var cmd = new MySqlCommand("UPDATE utilizadores SET ativo = @ativo WHERE id = @id", ligacao);
            cmd.Parameters.AddWithValue("@ativo", ativo);
            cmd.Parameters.AddWithValue("@id", utilizadorId);
            await cmd.ExecuteNonQueryAsync();
            return true;
        });
    }

    /// <summary>Define uma palavra-passe nova para a conta indicada.</summary>
    public Task RedefinirPalavraPasseAsync(int utilizadorId, string novaPalavraPasse, int adminId)
    {
        ValidarPalavraPasse(novaPalavraPasse);
        var hash = AutenticacaoRepositorio.GerarHash(novaPalavraPasse);
        return baseDados.ExecutarAsync(async ligacao =>
        {
            await Administracao.ValidarAdministradorAsync(ligacao, adminId);
            await using var cmd = new MySqlCommand("UPDATE utilizadores SET password_hash = @hash WHERE id = @id", ligacao);
            cmd.Parameters.AddWithValue("@hash", hash);
            cmd.Parameters.AddWithValue("@id", utilizadorId);
            if (await cmd.ExecuteNonQueryAsync() == 0) throw new RegraNegocioException("Utilizador não encontrado.");
            return true;
        });
    }

    private static string ValidarEmail(string? email)
    {
        var e = EquipamentoRepositorio.Obrigatorio(email, "Indique o email.", 190).ToLowerInvariant();
        if (!MailAddress.TryCreate(e, out var m) || m.Address != e || !e.Contains('.'))
            throw new RegraNegocioException("O email não é válido.");
        return e;
    }

    private static void ValidarPalavraPasse(string? palavraPasse)
    {
        if (string.IsNullOrEmpty(palavraPasse) || palavraPasse.Length < TamanhoMinimoPalavraPasse)
            throw new RegraNegocioException($"A palavra-passe tem de ter pelo menos {TamanhoMinimoPalavraPasse} caracteres.");
        if (palavraPasse.Length > 72)
            throw new RegraNegocioException("A palavra-passe não pode ter mais de 72 caracteres.");
    }
}
