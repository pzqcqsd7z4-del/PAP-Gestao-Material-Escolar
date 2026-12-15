using MySqlConnector;

namespace SRGMEE.Data;

/// <summary>
/// Erro de regra de negócio vindo dos procedimentos (SIGNAL SQLSTATE '45000').
/// A mensagem já está em português e pode ser mostrada ao utilizador.
/// </summary>
public sealed class RegraNegocioException(string mensagem, Exception? interna = null) : Exception(mensagem, interna);

/// <summary>Não foi possível ligar à base de dados ou a configuração está em falta.</summary>
public sealed class BaseDadosIndisponivelException(string mensagem, Exception? interna = null) : Exception(mensagem, interna);

internal static class TradutorErros
{
    /// <summary>Converte as exceções do MySQL nas exceções da aplicação.</summary>
    public static Exception Traduzir(MySqlException ex) => ex.ErrorCode switch
    {
        MySqlErrorCode.UnableToConnectToHost =>
            new BaseDadosIndisponivelException("Não foi possível ligar ao servidor MySQL. Confirme que o MySQL está a correr e que o endereço em appsettings.local.json está certo.", ex),
        MySqlErrorCode.AccessDenied =>
            new BaseDadosIndisponivelException("O MySQL recusou o utilizador ou a palavra-passe definidos em appsettings.local.json.", ex),
        MySqlErrorCode.UnknownDatabase =>
            new BaseDadosIndisponivelException("A base de dados 'srgmee' não existe. Corra os scripts da pasta database.", ex),
        _ when ex.SqlState == "45000" => new RegraNegocioException(ex.Message, ex),
        _ => ex
    };
}
