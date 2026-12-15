namespace SRGMEE.Data.Modelos;

/// <summary>Resultado de tentar pôr um equipamento no carrinho.</summary>
public enum ResultadoCarrinho
{
    /// <summary>Equipamento novo no carrinho.</summary>
    Adicionado,
    /// <summary>Já estava no carrinho; a quantidade aumentou.</summary>
    QuantidadeAumentada,
    /// <summary>Não há mais unidades disponíveis (nada mudou).</summary>
    SemDisponibilidade,
    /// <summary>Equipamento desativado (nada mudou).</summary>
    Desativado
}

/// <summary>Uma linha do carrinho.</summary>
public sealed class LinhaCarrinho(Equipamento equipamento, int quantidade)
{
    public Equipamento Equipamento { get; internal set; } = equipamento;
    public int Quantidade { get; internal set; } = quantidade;
    public bool PodeAumentar => Quantidade < Equipamento.Disponivel;
}

/// <summary>
/// Carrinho da requisição. Guarda os equipamentos escolhidos (pelo scanner,
/// pelo catálogo ou pela lista) e nunca deixa pedir mais unidades do que as
/// disponíveis. A base de dados volta a confirmar tudo ao submeter.
/// </summary>
public sealed class Carrinho
{
    private readonly List<LinhaCarrinho> _linhas = [];

    public IReadOnlyList<LinhaCarrinho> Linhas => _linhas;
    public int TotalUnidades => _linhas.Sum(l => l.Quantidade);
    public bool EstaVazio => _linhas.Count == 0;

    /// <summary>Adiciona uma unidade (ou aumenta a quantidade se já estiver no carrinho).</summary>
    public ResultadoCarrinho Adicionar(Equipamento equipamento)
    {
        if (!equipamento.Ativo) return ResultadoCarrinho.Desativado;

        var linha = _linhas.FirstOrDefault(l => l.Equipamento.Id == equipamento.Id);
        if (linha is null)
        {
            if (equipamento.Disponivel < 1) return ResultadoCarrinho.SemDisponibilidade;
            _linhas.Add(new LinhaCarrinho(equipamento, 1));
            return ResultadoCarrinho.Adicionado;
        }

        linha.Equipamento = equipamento; // dados mais recentes (ex.: acabados de ler pelo scanner)
        if (linha.Quantidade >= equipamento.Disponivel)
        {
            linha.Quantidade = Math.Max(0, equipamento.Disponivel);
            if (linha.Quantidade == 0) _linhas.Remove(linha);
            return ResultadoCarrinho.SemDisponibilidade;
        }
        linha.Quantidade++;
        return ResultadoCarrinho.QuantidadeAumentada;
    }

    /// <summary>
    /// Define a quantidade de um equipamento. É limitada entre 1 e o disponível;
    /// devolve a quantidade que ficou. Com 0 ou menos, remove a linha.
    /// </summary>
    public int AlterarQuantidade(int equipamentoId, int quantidade)
    {
        var linha = _linhas.FirstOrDefault(l => l.Equipamento.Id == equipamentoId);
        if (linha is null) return 0;
        if (quantidade <= 0)
        {
            _linhas.Remove(linha);
            return 0;
        }
        linha.Quantidade = Math.Min(quantidade, linha.Equipamento.Disponivel);
        if (linha.Quantidade <= 0) _linhas.Remove(linha);
        return linha.Quantidade;
    }

    public void Remover(int equipamentoId) => _linhas.RemoveAll(l => l.Equipamento.Id == equipamentoId);

    public void Limpar() => _linhas.Clear();

    /// <summary>
    /// Atualiza os dados de cada linha com o catálogo atual. Linhas de equipamentos
    /// desativados, inexistentes ou esgotados saem; as quantidades descem se preciso.
    /// Devolve os nomes dos equipamentos afetados (para avisar o utilizador).
    /// </summary>
    public IReadOnlyList<string> Sincronizar(IEnumerable<Equipamento> catalogo)
    {
        var porId = catalogo.ToDictionary(e => e.Id);
        var afetados = new List<string>();
        foreach (var linha in _linhas.ToList())
        {
            if (!porId.TryGetValue(linha.Equipamento.Id, out var atual) || !atual.Ativo || atual.Disponivel < 1)
            {
                afetados.Add(linha.Equipamento.Nome);
                _linhas.Remove(linha);
                continue;
            }
            linha.Equipamento = atual;
            if (linha.Quantidade > atual.Disponivel)
            {
                linha.Quantidade = atual.Disponivel;
                afetados.Add(atual.Nome);
            }
        }
        return afetados;
    }

    /// <summary>Linhas no formato que a base de dados recebe.</summary>
    public IReadOnlyList<ItemPedido> ParaItensPedido() =>
        _linhas.Select(l => new ItemPedido(l.Equipamento.Id, l.Quantidade)).ToList();
}

/// <summary>Ajuda a tratar o texto enviado por um leitor de códigos de barras USB (HID).</summary>
public static class LeitorCodigoBarras
{
    public const int TamanhoMaximo = 64;

    /// <summary>
    /// Limpa o que o leitor escreveu: tira espaços e caracteres de controlo
    /// (alguns leitores enviam Tab, prefixos ou sufixos invisíveis).
    /// Devolve null se não sobrar um código válido.
    /// </summary>
    public static string? Normalizar(string? lido)
    {
        if (string.IsNullOrWhiteSpace(lido)) return null;
        var limpo = new string(lido.Where(c => !char.IsControl(c)).ToArray()).Trim();
        return limpo.Length is > 0 and <= TamanhoMaximo ? limpo : null;
    }
}
