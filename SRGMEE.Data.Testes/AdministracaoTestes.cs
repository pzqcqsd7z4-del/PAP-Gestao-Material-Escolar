using SRGMEE.Data.Modelos;
using SRGMEE.Data.Repositorios;

namespace SRGMEE.Data.Testes;

/// <summary>
/// Testes da área do administrador, contra um MySQL real (ver RepositoriosTestes).
/// Utilizadores dos dados de exemplo: 1 = administrador, 2 = professora.
/// </summary>
public class AdministracaoTestes
{
    private const int Admin = 1;
    private const int Professor = 2;
    private static readonly string? Ligacao = Environment.GetEnvironmentVariable("SRGMEE_TEST_CONNECTION");

    private static BaseDados Bd()
    {
        Skip.If(string.IsNullOrWhiteSpace(Ligacao), "SRGMEE_TEST_CONNECTION não definida.");
        return new BaseDados(Ligacao!);
    }

    private static string Unico(string prefixo) => prefixo + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

    private static async Task<(int Id, int EquipamentoId)> CriarEquipamentoEPedido(BaseDados bd, int existentes, int pedidas)
    {
        var equip = new EquipamentoRepositorio(bd);
        var categoria = (await equip.ListarCategoriasAsync())[0].Id;
        var eqId = await equip.CriarAsync(new DadosEquipamento(Unico("T-"), "Equipamento de teste", null, categoria, null, null), existentes, Admin);
        var numero = await new RequisicaoRepositorio(bd).CriarAsync(new NovaRequisicao(
            Professor, "Teste", "Sala 1", null, DateTime.Today, DateTime.Today.AddDays(1), [new ItemPedido(eqId, pedidas)]));
        var req = (await new RequisicaoRepositorio(bd).ListarTodasAsync()).Single(r => r.Numero == numero);
        return (req.Id, eqId);
    }

    private static async Task<Equipamento> Equip(BaseDados bd, int id) =>
        (await new EquipamentoRepositorio(bd).ListarTodosAsync()).Single(e => e.Id == id);

    [SkippableFact]
    public async Task Ciclo_completo_atualiza_estado_e_quantidades()
    {
        var bd = Bd();
        var reqs = new RequisicaoRepositorio(bd);
        var (id, eq) = await CriarEquipamentoEPedido(bd, existentes: 5, pedidas: 2);

        await reqs.AnalisarAsync(id, Admin);
        await reqs.AprovarAsync(id, Admin);
        var e = await Equip(bd, eq);
        Assert.Equal((2, 3), (e.Reservada, e.Disponivel));

        await reqs.PrepararAsync(id, Admin);
        await reqs.DisponibilizarAsync(id, Admin);
        await reqs.EntregarAsync(id, Admin);
        e = await Equip(bd, eq);
        Assert.Equal((0, 2, 3), (e.Reservada, e.EmUso, e.Disponivel));

        await reqs.DevolverAsync(id, Admin, "OK");
        e = await Equip(bd, eq);
        Assert.Equal((0, 5), (e.EmUso, e.Disponivel));
        Assert.Equal(EstadoRequisicao.Devolvida, (await reqs.ListarTodasAsync()).Single(r => r.Id == id).Estado);

        var movimentos = await new EquipamentoRepositorio(bd).ListarMovimentosAsync(eq);
        Assert.Equal(
            [TipoMovimento.Entrada, TipoMovimento.Reserva, TipoMovimento.Entrega, TipoMovimento.Devolucao],
            movimentos.Select(m => m.Tipo).Reverse());
    }

    [SkippableFact]
    public async Task Recusar_depois_de_aprovar_liberta_a_reserva()
    {
        var bd = Bd();
        var reqs = new RequisicaoRepositorio(bd);
        var (id, eq) = await CriarEquipamentoEPedido(bd, 3, 3);
        await reqs.AprovarAsync(id, Admin);
        Assert.Equal(0, (await Equip(bd, eq)).Disponivel);

        await reqs.RecusarAsync(id, Admin, "Material avariado");
        Assert.Equal(3, (await Equip(bd, eq)).Disponivel);

        // O professor vê o motivo na sua lista.
        var doProfessor = (await reqs.ListarDoProfessorAsync(Professor)).Single(r => r.Id == id);
        Assert.Equal((EstadoRequisicao.Recusada, "Material avariado"), (doProfessor.Estado, doProfessor.MotivoRecusa));
    }

    [SkippableFact]
    public async Task Professor_nao_pode_aprovar_nem_gerir()
    {
        var bd = Bd();
        var (id, eq) = await CriarEquipamentoEPedido(bd, 2, 1);
        await Assert.ThrowsAsync<RegraNegocioException>(() => new RequisicaoRepositorio(bd).AprovarAsync(id, Professor));
        await Assert.ThrowsAsync<RegraNegocioException>(() => new EquipamentoRepositorio(bd).AjustarStockAsync(eq, true, 1, null, Professor));
        await Assert.ThrowsAsync<RegraNegocioException>(() => new UtilizadorRepositorio(bd).CriarAsync("X", Unico("x") + "@escola.pt", Perfil.Professor, "12345678", Professor));
    }

    [SkippableFact]
    public async Task Itens_da_requisicao_mostram_o_disponivel_atual()
    {
        var bd = Bd();
        var (id, eq) = await CriarEquipamentoEPedido(bd, 4, 3);
        var item = Assert.Single(await new RequisicaoRepositorio(bd).ListarItensAsync(id));
        Assert.Equal((eq, 3, 4), (item.EquipamentoId, item.Quantidade, item.DisponivelAgora));
    }

    [SkippableFact]
    public async Task Equipamento_criar_editar_ajustar_e_desativar()
    {
        var bd = Bd();
        var repo = new EquipamentoRepositorio(bd);
        var categoria = (await repo.CriarCategoriaAsync("Câmaras", Admin)).Id;
        var codigo = Unico("eq-");
        var id = await repo.CriarAsync(new DadosEquipamento(codigo, "Câmara", null, categoria, Unico("99"), null), 0, Admin);
        var e = await Equip(bd, id);
        Assert.Equal((codigo.ToUpperInvariant(), 0, "Câmaras"), (e.Codigo, e.Existente, e.Categoria));

        await repo.AtualizarAsync(id, new DadosEquipamento(codigo, "Câmara Canon", "Com tripé", categoria, null, null), Admin);
        await repo.AjustarStockAsync(id, entrada: true, 4, "Compra", Admin);
        await repo.AjustarStockAsync(id, entrada: false, 1, "Partida", Admin);
        e = await Equip(bd, id);
        Assert.Equal(("Câmara Canon", 3, null as string), (e.Nome, e.Existente, e.CodigoBarras));

        await repo.DefinirAtivoAsync(id, false, Admin);
        Assert.DoesNotContain(await repo.ListarCatalogoAsync(), x => x.Id == id);
        await repo.DefinirAtivoAsync(id, true, Admin);
        Assert.Contains(await repo.ListarCatalogoAsync(), x => x.Id == id);
    }

    [SkippableFact]
    public async Task Codigo_repetido_da_mensagem_clara()
    {
        var bd = Bd();
        var repo = new EquipamentoRepositorio(bd);
        var ex = await Assert.ThrowsAsync<RegraNegocioException>(() =>
            repo.CriarAsync(new DadosEquipamento("EQ-001", "Duplicado", null, 1, null, null), 0, Admin));
        Assert.Equal("Já existe um equipamento com esse código.", ex.Message);
    }

    [SkippableFact]
    public async Task Nao_desativa_equipamento_em_uso()
    {
        var bd = Bd();
        var (id, eq) = await CriarEquipamentoEPedido(bd, 2, 1);
        await new RequisicaoRepositorio(bd).AprovarAsync(id, Admin);
        var ex = await Assert.ThrowsAsync<RegraNegocioException>(() => new EquipamentoRepositorio(bd).DefinirAtivoAsync(eq, false, Admin));
        Assert.Contains("reservadas ou em uso", ex.Message);
    }

    [SkippableFact]
    public async Task Utilizador_criar_entrar_redefinir_e_desativar()
    {
        var bd = Bd();
        var repo = new UtilizadorRepositorio(bd);
        var auth = new AutenticacaoRepositorio(bd);
        var email = Unico("prof") .ToLowerInvariant() + "@escola.pt";

        var id = await repo.CriarAsync("Rui Costa", email, Perfil.Professor, "Inicial#123", Admin);
        Assert.Equal(id, (await auth.AutenticarAsync(email, "Inicial#123"))?.Id);

        await repo.RedefinirPalavraPasseAsync(id, "Nova#4567", Admin);
        Assert.Null(await auth.AutenticarAsync(email, "Inicial#123"));
        Assert.NotNull(await auth.AutenticarAsync(email, "Nova#4567"));

        await repo.DefinirAtivoAsync(id, false, Admin);
        Assert.Null(await auth.AutenticarAsync(email, "Nova#4567"));
        Assert.False((await repo.ListarAsync()).Single(u => u.Id == id).Ativo);

        var dup = await Assert.ThrowsAsync<RegraNegocioException>(() => repo.CriarAsync("Outro", email, Perfil.Professor, "12345678", Admin));
        Assert.Equal("Já existe um utilizador com esse email.", dup.Message);
    }

    [SkippableTheory]
    [InlineData("Nome", "sem-arroba", "12345678", "email")]
    [InlineData("Nome", "a@escola.pt", "curta", "pelo menos 8")]
    [InlineData("", "a@escola.pt", "12345678", "nome")]
    public async Task Utilizador_com_dados_invalidos_e_recusado(string nome, string email, string pw, string mensagemContem)
    {
        var ex = await Assert.ThrowsAsync<RegraNegocioException>(() => new UtilizadorRepositorio(Bd()).CriarAsync(nome, email, Perfil.Professor, pw, Admin));
        Assert.Contains(mensagemContem, ex.Message);
    }

    [SkippableFact]
    public async Task Administrador_nao_se_desativa_a_si_proprio()
    {
        await Assert.ThrowsAsync<RegraNegocioException>(() => new UtilizadorRepositorio(Bd()).DefinirAtivoAsync(Admin, false, Admin));
    }
}
