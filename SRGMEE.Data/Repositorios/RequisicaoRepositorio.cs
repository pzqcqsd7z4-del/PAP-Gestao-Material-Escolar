using System.Data;
using System.Text.Json;
using MySqlConnector;
using SRGMEE.Data.Modelos;

namespace SRGMEE.Data.Repositorios;

public sealed class RequisicaoRepositorio(BaseDados baseDados)
{
    private const string ColunasResumo = """
        SELECT id, numero, estado, finalidade, local_utilizacao, data_criacao, data_recolha,
               data_prevista_devolucao, data_entrega, data_devolucao, motivo_recusa, professor_id, professor,
               total_unidades, descricao_itens, em_atraso
          FROM vw_requisicoes
        """;

    /// <summary>Requisições de um professor, das mais recentes para as mais antigas.</summary>
    public Task<IReadOnlyList<RequisicaoResumo>> ListarDoProfessorAsync(int professorId) =>
        ListarAsync(ColunasResumo + " WHERE professor_id = @professor ORDER BY data_criacao DESC, id DESC",
            ("@professor", professorId));

    /// <summary>Todas as requisições (área do administrador), das mais recentes para as mais antigas.</summary>
    public Task<IReadOnlyList<RequisicaoResumo>> ListarTodasAsync() =>
        ListarAsync(ColunasResumo + " ORDER BY data_criacao DESC, id DESC");

    /// <summary>Equipamentos e quantidades de uma requisição, com o disponível atual de cada um.</summary>
    public Task<IReadOnlyList<ItemRequisicao>> ListarItensAsync(int requisicaoId) =>
        baseDados.ExecutarAsync<IReadOnlyList<ItemRequisicao>>(async ligacao =>
        {
            const string sql = """
                SELECT e.id, e.codigo, e.nome, i.quantidade, e.qtd_disponivel
                  FROM requisicao_itens i
                  JOIN equipamentos e ON e.id = i.equipamento_id
                 WHERE i.requisicao_id = @id
                 ORDER BY e.nome
                """;
            await using var cmd = new MySqlCommand(sql, ligacao);
            cmd.Parameters.AddWithValue("@id", requisicaoId);
            var lista = new List<ItemRequisicao>();
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                lista.Add(new ItemRequisicao(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetInt32(4)));
            return lista;
        });

    // ----- Ações do administrador (cada uma chama o procedimento com as regras) -----

    public Task AnalisarAsync(int requisicaoId, int adminId) => AvancarAsync(requisicaoId, adminId, EstadoRequisicao.EmAnalise);
    public Task PrepararAsync(int requisicaoId, int adminId) => AvancarAsync(requisicaoId, adminId, EstadoRequisicao.EmPreparacao);
    public Task DisponibilizarAsync(int requisicaoId, int adminId) => AvancarAsync(requisicaoId, adminId, EstadoRequisicao.DisponivelLevantamento);

    public Task AprovarAsync(int requisicaoId, int adminId) => baseDados.ExecutarAsync(async l =>
    {
        await Administracao.ChamarAsync(l, "sp_aprovar_requisicao", ("p_requisicao_id", requisicaoId), ("p_admin_id", adminId));
        return true;
    });

    public Task RecusarAsync(int requisicaoId, int adminId, string motivo) => baseDados.ExecutarAsync(async l =>
    {
        await Administracao.ChamarAsync(l, "sp_recusar_requisicao", ("p_requisicao_id", requisicaoId), ("p_admin_id", adminId), ("p_motivo", motivo));
        return true;
    });

    public Task EntregarAsync(int requisicaoId, int adminId) => baseDados.ExecutarAsync(async l =>
    {
        await Administracao.ChamarAsync(l, "sp_entregar_requisicao", ("p_requisicao_id", requisicaoId), ("p_admin_id", adminId));
        return true;
    });

    public Task DevolverAsync(int requisicaoId, int adminId, string? nota) => baseDados.ExecutarAsync(async l =>
    {
        await Administracao.ChamarAsync(l, "sp_devolver_requisicao", ("p_requisicao_id", requisicaoId), ("p_admin_id", adminId),
            ("p_nota", string.IsNullOrWhiteSpace(nota) ? null : nota.Trim()));
        return true;
    });

    private Task AvancarAsync(int requisicaoId, int adminId, EstadoRequisicao novo) => baseDados.ExecutarAsync(async l =>
    {
        await Administracao.ChamarAsync(l, "sp_avancar_estado", ("p_requisicao_id", requisicaoId), ("p_admin_id", adminId),
            ("p_novo_estado", novo.ParaTextoBaseDados()));
        return true;
    });

    private Task<IReadOnlyList<RequisicaoResumo>> ListarAsync(string sql, params (string Nome, object Valor)[] parametros) =>
        baseDados.ExecutarAsync<IReadOnlyList<RequisicaoResumo>>(async ligacao =>
        {
            await using var cmd = new MySqlCommand(sql, ligacao);
            foreach (var (nome, valor) in parametros) cmd.Parameters.AddWithValue(nome, valor);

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
                    r.TextoOuNulo("motivo_recusa"),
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
