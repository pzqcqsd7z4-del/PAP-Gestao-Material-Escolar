using SRGMEE.Data.Modelos;

namespace SRGMEE.Data.Testes;

/// <summary>Testes do carrinho e do leitor (não precisam de base de dados).</summary>
public class CarrinhoTestes
{
    private static Equipamento Eq(int id, int disponivel, bool ativo = true, string nome = "Tablet") =>
        new(id, $"EQ-{id:000}", nome, null, "Tablets", $"200{id}", null, disponivel, 0, 0, disponivel, ativo);

    [Fact]
    public void Ler_o_mesmo_codigo_duas_vezes_aumenta_a_quantidade()
    {
        var c = new Carrinho();
        Assert.Equal(ResultadoCarrinho.Adicionado, c.Adicionar(Eq(1, 5)));
        Assert.Equal(ResultadoCarrinho.QuantidadeAumentada, c.Adicionar(Eq(1, 5)));
        Assert.Equal(ResultadoCarrinho.Adicionado, c.Adicionar(Eq(2, 1)));
        Assert.Equal(2, c.Linhas.Count);
        Assert.Equal(3, c.TotalUnidades);
    }

    [Fact]
    public void Nao_passa_do_disponivel()
    {
        var c = new Carrinho();
        c.Adicionar(Eq(1, 2));
        c.Adicionar(Eq(1, 2));
        Assert.Equal(ResultadoCarrinho.SemDisponibilidade, c.Adicionar(Eq(1, 2)));
        Assert.Equal(2, c.TotalUnidades);
        Assert.Equal(2, c.AlterarQuantidade(1, 10));
    }

    [Fact]
    public void Esgotado_ou_desativado_nao_entra()
    {
        var c = new Carrinho();
        Assert.Equal(ResultadoCarrinho.SemDisponibilidade, c.Adicionar(Eq(1, 0)));
        Assert.Equal(ResultadoCarrinho.Desativado, c.Adicionar(Eq(2, 5, ativo: false)));
        Assert.True(c.EstaVazio);
    }

    [Fact]
    public void Disponivel_que_baixou_entretanto_reduz_a_linha_ao_ler_de_novo()
    {
        var c = new Carrinho();
        c.Adicionar(Eq(1, 5));
        c.AlterarQuantidade(1, 4);
        // Outro professor levou unidades: o scanner devolve agora só 2 disponíveis.
        Assert.Equal(ResultadoCarrinho.SemDisponibilidade, c.Adicionar(Eq(1, 2)));
        Assert.Equal(2, c.Linhas[0].Quantidade);
    }

    [Fact]
    public void Alterar_para_zero_e_remover_tiram_a_linha()
    {
        var c = new Carrinho();
        c.Adicionar(Eq(1, 5));
        c.Adicionar(Eq(2, 5));
        Assert.Equal(0, c.AlterarQuantidade(1, 0));
        c.Remover(2);
        Assert.True(c.EstaVazio);
        Assert.Equal(0, c.AlterarQuantidade(99, 3));
    }

    [Fact]
    public void Sincronizar_com_o_catalogo_atualiza_e_avisa()
    {
        var c = new Carrinho();
        c.Adicionar(Eq(1, 5, nome: "Tablet"));
        c.AlterarQuantidade(1, 4);
        c.Adicionar(Eq(2, 3, nome: "Projetor"));
        c.Adicionar(Eq(3, 3, nome: "Portátil"));

        var afetados = c.Sincronizar([Eq(1, 2, nome: "Tablet"), Eq(2, 3, nome: "Projetor"), Eq(3, 3, ativo: false, nome: "Portátil")]);

        Assert.Equal(["Tablet", "Portátil"], afetados);
        Assert.Equal([(1, 2), (2, 1)], c.ParaItensPedido().Select(i => (i.EquipamentoId, i.Quantidade)));
    }

    [Theory]
    [InlineData("  2000000000015\r\n", "2000000000015")]
    [InlineData("\t2000000000015", "2000000000015")]
    [InlineData("ABC-123", "ABC-123")]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void Normalizar_o_codigo_lido(string? lido, string? esperado) =>
        Assert.Equal(esperado, LeitorCodigoBarras.Normalizar(lido));

    [Fact]
    public void Codigo_demasiado_longo_e_rejeitado() =>
        Assert.Null(LeitorCodigoBarras.Normalizar(new string('1', 65)));
}
