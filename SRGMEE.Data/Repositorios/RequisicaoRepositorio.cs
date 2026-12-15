using System.Data;
using System.Text.Json;
using MySqlConnector;
using SRGMEE.Data.Modelos;

namespace SRGMEE.Data.Repositorios;

public sealed class RequisicaoRepositorio(BaseDados baseDados)
{
    /// <summary>Requisições de um professor, das mais recentes para as mais antigas.</summary>
    public Task<IReadOnlyList<RequisicaoResumo>> ListarDoProfessorAsync(int professorId) =>
        baseDados.ExecutarAsync<IReadOnlyList<RequisicaoResumo>>(async ligacao =>
        {
            const string sql = """
                SELECT id, numero, estado, finalidade, local_utilizacao, data_criacao, data_recolha,
                       data_prevista_devolucao, data_entrega, data_devolucao, professor_id, professor,
                       total_unidades, descricao_itens, em_atraso
                  FROM vw_requisicoes
                 WHERE professor_id = @professor
                 ORDER BY data_criacao DESC, id DESC
                """;
            await using var cmd = new MySqlCommand(sql, ligacao);
            cmd.Parameters.AddWithValue("@professor", professorId);

            var lista = new List<RequisicaoResumo>();
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                lista.Add(new RequisicaoResumo(
                    r.GetInt32("id"),
                    r.GetString("numero"),
                    EstadoRequisicaoExtensoes.DeTextoBaseDados(r.GetString("estado")),
                    r.GetString("finalidade"),
                    r.TextoOuNulo("local_utilizacao"),
                    r.GetDateTime("data_criacao"),
                    r.DataOuNula("data_recolha"),
                    r.GetDateTime("data_prevista_devolucao"),
                    r.DataOuNula("data_entrega"),
                    r.DataOuNula("data_devolucao"),
                    r.GetInt32("professor_id"),
                    r.GetString("professor"),
                    Convert.ToInt32(r.GetValue(r.GetOrdinal("total_unidades"))),
                    r.TextoOuNulo("descricao_itens") ?? "",
                    Convert.ToBoolean(r.GetValue(r.GetOrdinal("em_atraso")))));
            }
            return lista;
        });

    /// <summary>
    /// Grava uma nova requisição através de sp_criar_requisicao e devolve o número
    /// gerado (ex.: REQ-2026-0157). As validações são feitas na base de dados;
    /// se alguma falhar é lançada uma RegraNegocioException com a mensagem.
    /// </summary>
    public Task<string> CriarAsync(NovaRequisicao pedido)
    {
        var itensJson = JsonSerializer.Serialize(
            pedido.Itens.Select(i => new { equipamento_id = i.EquipamentoId, quantidade = i.Quantidade }));

        return baseDados.ExecutarAsync(async ligacao =>
        {
            await using var cmd = new MySqlCommand("sp_criar_requisicao", ligacao) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.AddWithValue("p_professor_id", pedido.ProfessorId);
            cmd.Parameters.AddWithValue("p_finalidade", pedido.Finalidade);
            cmd.Parameters.AddWithValue("p_local_utilizacao", pedido.LocalUtilizacao);
            cmd.Parameters.AddWithValue("p_observacoes", pedido.Observacoes);
            cmd.Parameters.AddWithValue("p_data_recolha", pedido.DataRecolha?.Date);
            cmd.Parameters.AddWithValue("p_data_prevista_devolucao", pedido.DataPrevistaDevolucao.Date);
            cmd.Parameters.AddWithValue("p_itens", itensJson);
            var numero = new MySqlParameter("p_numero", MySqlDbType.VarChar, 20) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(numero);

            await cmd.ExecuteNonQueryAsync();
            return (string)numero.Value!;
        });
    }
}
