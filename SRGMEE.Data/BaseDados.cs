using System.Text.Json;
using MySqlConnector;

namespace SRGMEE.Data;

/// <summary>
/// Ponto único de acesso ao MySQL. Cada operação abre uma ligação nova
/// (o MySqlConnector reaproveita-as automaticamente em pool).
/// </summary>
public sealed class BaseDados
{
    public const string FicheiroConfiguracao = "appsettings.local.json";

    private readonly string _connectionString;

    public BaseDados(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new BaseDadosIndisponivelException("A ligação à base de dados não está configurada.");
        _connectionString = connectionString;
    }

    /// <summary>
    /// Pastas onde se procura appsettings.local.json, por esta ordem:
    /// 1) a pasta da aplicação (desenvolvimento, Visual Studio);
    /// 2) C:\ProgramData\SRGMEE (aplicação instalada; o instalador escreve aí).
    /// </summary>
    public static IReadOnlyList<string> PastasConfiguracao(string pastaAplicacao) =>
    [
        pastaAplicacao,
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SRGMEE")
    ];

    /// <summary>
    /// Lê "ConnectionStrings:Srgmee" do primeiro appsettings.local.json encontrado
    /// (ver PastasConfiguracao). Esse ficheiro tem a palavra-passe e não vai para o GitHub.
    /// </summary>
    public static BaseDados DaConfiguracao(string pastaAplicacao) =>
        DaConfiguracao(PastasConfiguracao(pastaAplicacao));

    public static BaseDados DaConfiguracao(IEnumerable<string> pastas)
    {
        var lista = pastas.ToList();
        var caminho = lista.Select(p => Path.Combine(p, FicheiroConfiguracao)).FirstOrDefault(File.Exists);
        if (caminho is null)
            throw new BaseDadosIndisponivelException(
                $"Falta o ficheiro {FicheiroConfiguracao}. Copie appsettings.example.json para {FicheiroConfiguracao} " +
                $"e preencha a palavra-passe do MySQL. Pastas procuradas: {string.Join("; ", lista)}");

        using var documento = JsonDocument.Parse(File.ReadAllText(caminho));
        if (!documento.RootElement.TryGetProperty("ConnectionStrings", out var ligacoes) ||
            !ligacoes.TryGetProperty("Srgmee", out var srgmee) ||
            srgmee.GetString() is not { Length: > 0 } texto)
        {
            throw new BaseDadosIndisponivelException($"O ficheiro {caminho} não tem a chave ConnectionStrings:Srgmee.");
        }
        return new BaseDados(texto);
    }

    internal async Task<T> ExecutarAsync<T>(Func<MySqlConnection, Task<T>> operacao)
    {
        try
        {
            await using var ligacao = new MySqlConnection(_connectionString);
            await ligacao.OpenAsync();
            return await operacao(ligacao);
        }
        catch (MySqlException ex)
        {
            throw TradutorErros.Traduzir(ex);
        }
    }

    /// <summary>Confirma que a base de dados responde (útil no arranque).</summary>
    public Task TestarLigacaoAsync() => ExecutarAsync(async l =>
    {
        await using var cmd = new MySqlCommand("SELECT 1", l);
        return await cmd.ExecuteScalarAsync();
    });
}

internal static class LeitorExtensoes
{
    public static string? TextoOuNulo(this MySqlDataReader r, string coluna)
    {
        var i = r.GetOrdinal(coluna);
        return r.IsDBNull(i) ? null : r.GetString(i);
    }

    public static DateTime? DataOuNula(this MySqlDataReader r, string coluna)
    {
        var i = r.GetOrdinal(coluna);
        return r.IsDBNull(i) ? null : r.GetDateTime(i);
    }
}
