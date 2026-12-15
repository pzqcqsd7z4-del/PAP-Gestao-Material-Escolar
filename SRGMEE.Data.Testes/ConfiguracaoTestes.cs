namespace SRGMEE.Data.Testes;

/// <summary>Leitura de appsettings.local.json (sem base de dados).</summary>
public sealed class ConfiguracaoTestes : IDisposable
{
    private readonly string _a = Directory.CreateTempSubdirectory("srgmee-a").FullName;
    private readonly string _b = Directory.CreateTempSubdirectory("srgmee-b").FullName;

    public void Dispose()
    {
        Directory.Delete(_a, true);
        Directory.Delete(_b, true);
    }

    private static void Escrever(string pasta, string json) =>
        File.WriteAllText(Path.Combine(pasta, BaseDados.FicheiroConfiguracao), json);

    [Fact]
    public void Sem_ficheiro_explica_onde_procurou()
    {
        var ex = Assert.Throws<BaseDadosIndisponivelException>(() => BaseDados.DaConfiguracao([_a, _b]));
        Assert.Contains(_a, ex.Message);
        Assert.Contains(_b, ex.Message);
    }

    [Fact]
    public void Usa_a_segunda_pasta_quando_a_primeira_nao_tem_ficheiro()
    {
        Escrever(_b, """{ "ConnectionStrings": { "Srgmee": "Server=b" } }""");
        BaseDados.DaConfiguracao([_a, _b]); // não lança
    }

    [Fact]
    public void A_pasta_da_aplicacao_tem_prioridade()
    {
        Escrever(_a, """{ "ConnectionStrings": { "Srgmee": "" } }""");
        Escrever(_b, """{ "ConnectionStrings": { "Srgmee": "Server=b" } }""");
        // O ficheiro de _a é usado (e está vazio), por isso dá erro em vez de usar _b.
        var ex = Assert.Throws<BaseDadosIndisponivelException>(() => BaseDados.DaConfiguracao([_a, _b]));
        Assert.Contains(_a, ex.Message);
    }

    [Fact]
    public void Inclui_ProgramData_na_lista_de_pastas()
    {
        var pastas = BaseDados.PastasConfiguracao(_a);
        Assert.Equal(_a, pastas[0]);
        Assert.EndsWith("SRGMEE", pastas[1]);
    }
}
