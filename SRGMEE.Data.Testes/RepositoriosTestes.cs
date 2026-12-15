using SRGMEE.Data.Modelos;
using SRGMEE.Data.Repositorios;

namespace SRGMEE.Data.Testes;

/// <summary>
/// Testes de integração contra um MySQL real, com os scripts 01 a 05 já corridos
/// (dados de exemplo incluídos). Definir a variável de ambiente
/// SRGMEE_TEST_CONNECTION com a ligação; sem ela os testes são ignorados.
/// ATENÇÃO: criam requisições novas. Use uma base de dados de teste.
/// </summary>
public class RepositoriosTestes
{
    private static readonly string? Ligacao = Environment.GetEnvironmentVariable("SRGMEE_TEST_CONNECTION");

    private static BaseDados Bd()
    {
        Skip.If(string.IsNullOrWhiteSpace(Ligacao), "SRGMEE_TEST_CONNECTION não definida.");
        return new BaseDados(Ligacao!);
    }

    [SkippableFact]
    public async Task Login_com_dados_certos_devolve_o_administrador()
    {
        var u = await new AutenticacaoRepositorio(Bd()).AutenticarAsync("admin@escola.pt", "Demo#2026");
        Assert.NotNull(u);
        Assert.Equal(Perfil.Administrador, u!.Perfil);
    }

    [SkippableTheory]
    [InlineData("admin@escola.pt", "errada")]
    [InlineData("naoexiste@escola.pt", "Demo#2026")]
    [InlineData("", "")]
    public async Task Login_com_dados_errados_devolve_null(string email, string palavraPasse)
    {
        Assert.Null(await new AutenticacaoRepositorio(Bd()).AutenticarAsync(email, palavraPasse));
    }

    [SkippableFact]
    public async Task Catalogo_lista_os_equipamentos_com_quantidades()
    {
        var lista = await new EquipamentoRepositorio(Bd()).ListarCatalogoAsync();
        Assert.True(lista.Count >= 4);
        var portatil = Assert.Single(lista, e => e.Codigo == "EQ-001");
        Assert.Equal(portatil.Existente - portatil.Reservada - portatil.EmUso, portatil.Disponivel);
    }

    [SkippableTheory]
    [InlineData("Tablet", "EQ-025")]
    [InlineData("eq-045", "EQ-045")]
    [InlineData("2000000000534", "EQ-053")]
    public async Task Pesquisa_por_nome_codigo_ou_codigo_de_barras(string pesquisa, string esperado)
    {
        var lista = await new EquipamentoRepositorio(Bd()).ListarCatalogoAsync(pesquisa);
        Assert.Equal(esperado, Assert.Single(lista).Codigo);
    }

    [SkippableFact]
    public async Task Pesquisa_com_percentagem_nao_funciona_como_curinga()
    {
        Assert.Empty(await new EquipamentoRepositorio(Bd()).ListarCatalogoAsync("%"));
    }

    [SkippableFact]
    public async Task Scanner_encontra_por_codigo_de_barras_e_devolve_null_se_nao_existir()
    {
        var repo = new EquipamentoRepositorio(Bd());
        Assert.Equal("EQ-001", (await repo.ObterPorCodigoBarrasAsync("2000000000015"))?.Codigo);
        Assert.Null(await repo.ObterPorCodigoBarrasAsync("0000000000000"));
    }

    [SkippableFact]
    public async Task Criar_requisicao_grava_e_aparece_na_lista_do_professor()
    {
        var bd = Bd();
        var numero = await new RequisicaoRepositorio(bd).CriarAsync(new NovaRequisicao(
            ProfessorId: 2,
            Finalidade: "Teste automático",
            LocalUtilizacao: "Sala 12",
            Observacoes: null,
            DataRecolha: DateTime.Today,
            DataPrevistaDevolucao: DateTime.Today.AddDays(2),
            Itens: [new ItemPedido(2, 1), new ItemPedido(4, 2)]));

        Assert.Matches(@"^REQ-\d{4}-\d{4}$", numero);
        var lista = await new RequisicaoRepositorio(bd).ListarDoProfessorAsync(2);
        var criada = Assert.Single(lista, r => r.Numero == numero);
        Assert.Equal(EstadoRequisicao.Pendente, criada.Estado);
        Assert.Equal(3, criada.TotalUnidades);
        Assert.Equal("Sala 12", criada.LocalUtilizacao);
    }

    [SkippableFact]
    public async Task Pedir_mais_do_que_o_disponivel_da_erro_com_mensagem_em_portugues()
    {
        var ex = await Assert.ThrowsAsync<RegraNegocioException>(() => new RequisicaoRepositorio(Bd()).CriarAsync(
            new NovaRequisicao(2, "Teste", null, null, null, DateTime.Today, [new ItemPedido(3, 999)])));
        Assert.Contains("disponível", ex.Message);
    }

    [SkippableFact]
    public async Task Palavra_passe_errada_do_mysql_da_erro_de_ligacao()
    {
        Skip.If(string.IsNullOrWhiteSpace(Ligacao), "SRGMEE_TEST_CONNECTION não definida.");
        var errada = new BaseDados(Ligacao + ";Password=errada_de_proposito");
        await Assert.ThrowsAsync<BaseDadosIndisponivelException>(errada.TestarLigacaoAsync);
    }
}
