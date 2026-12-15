namespace SRGMEE.Data.Modelos;

/// <summary>Perfis que podem entrar na aplicação.</summary>
public enum Perfil
{
    Professor,
    Administrador
}

/// <summary>Utilizador autenticado (nunca inclui a palavra-passe).</summary>
public sealed record Utilizador(int Id, string Nome, string Email, Perfil Perfil)
{
    public string PerfilDescricao => Perfil == Perfil.Administrador ? "Administrador" : "Professor";
    public string PrimeiroNome => Nome.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? Nome;
}

/// <summary>Equipamento do catálogo, com as quantidades calculadas pela base de dados.</summary>
public sealed record Equipamento(
    int Id,
    string Codigo,
    string Nome,
    string? Descricao,
    string Categoria,
    string? CodigoBarras,
    string? Imagem,
    int Existente,
    int Reservada,
    int EmUso,
    int Disponivel,
    bool Ativo);

/// <summary>Uma linha da lista de requisições.</summary>
public sealed record RequisicaoResumo(
    int Id,
    string Numero,
    EstadoRequisicao Estado,
    string Finalidade,
    string? LocalUtilizacao,
    DateTime DataCriacao,
    DateTime? DataRecolha,
    DateTime DataPrevistaDevolucao,
    DateTime? DataEntrega,
    DateTime? DataDevolucao,
    string? MotivoRecusa,
    int ProfessorId,
    string Professor,
    int TotalUnidades,
    string DescricaoItens,
    bool EmAtraso);

/// <summary>Linha do carrinho a enviar para a base de dados.</summary>
public sealed record ItemPedido(int EquipamentoId, int Quantidade);

/// <summary>Dados de uma nova requisição.</summary>
public sealed record NovaRequisicao(
    int ProfessorId,
    string Finalidade,
    string? LocalUtilizacao,
    string? Observacoes,
    DateTime? DataRecolha,
    DateTime DataPrevistaDevolucao,
    IReadOnlyList<ItemPedido> Itens);

/// <summary>Estados de uma requisição (iguais ao ENUM da tabela requisicoes).</summary>
public enum EstadoRequisicao
{
    Pendente,
    EmAnalise,
    Aprovada,
    EmPreparacao,
    DisponivelLevantamento,
    Entregue,
    Devolvida,
    Recusada
}

public static class EstadoRequisicaoExtensoes
{
    public static string ParaTextoBaseDados(this EstadoRequisicao estado) => estado switch
    {
        EstadoRequisicao.Pendente => "PENDENTE",
        EstadoRequisicao.EmAnalise => "EM_ANALISE",
        EstadoRequisicao.Aprovada => "APROVADA",
        EstadoRequisicao.EmPreparacao => "EM_PREPARACAO",
        EstadoRequisicao.DisponivelLevantamento => "DISPONIVEL_LEVANTAMENTO",
        EstadoRequisicao.Entregue => "ENTREGUE",
        EstadoRequisicao.Devolvida => "DEVOLVIDA",
        EstadoRequisicao.Recusada => "RECUSADA",
        _ => throw new ArgumentOutOfRangeException(nameof(estado))
    };

    public static EstadoRequisicao DeTextoBaseDados(string valor) => valor switch
    {
        "PENDENTE" => EstadoRequisicao.Pendente,
        "EM_ANALISE" => EstadoRequisicao.EmAnalise,
        "APROVADA" => EstadoRequisicao.Aprovada,
        "EM_PREPARACAO" => EstadoRequisicao.EmPreparacao,
        "DISPONIVEL_LEVANTAMENTO" => EstadoRequisicao.DisponivelLevantamento,
        "ENTREGUE" => EstadoRequisicao.Entregue,
        "DEVOLVIDA" => EstadoRequisicao.Devolvida,
        "RECUSADA" => EstadoRequisicao.Recusada,
        _ => throw new ArgumentException($"Estado desconhecido: {valor}", nameof(valor))
    };

    /// <summary>Texto para mostrar ao utilizador.</summary>
    public static string Descricao(this EstadoRequisicao estado) => estado switch
    {
        EstadoRequisicao.Pendente => "Pendente",
        EstadoRequisicao.EmAnalise => "Em análise",
        EstadoRequisicao.Aprovada => "Aprovada",
        EstadoRequisicao.EmPreparacao => "Em preparação",
        EstadoRequisicao.DisponivelLevantamento => "Disponível para levantamento",
        EstadoRequisicao.Entregue => "Em utilização",
        EstadoRequisicao.Devolvida => "Devolvida",
        EstadoRequisicao.Recusada => "Recusada",
        _ => estado.ToString()
    };

    /// <summary>Requisições que ainda não terminaram (nem devolvidas nem recusadas).</summary>
    public static bool EstaAtiva(this EstadoRequisicao estado) =>
        estado is not (EstadoRequisicao.Devolvida or EstadoRequisicao.Recusada);
}

/// <summary>Linha de uma requisição (equipamento e quantidade pedida).</summary>
public sealed record ItemRequisicao(int EquipamentoId, string Codigo, string Nome, int Quantidade, int DisponivelAgora);

/// <summary>Utilizador na lista de gestão (inclui o estado ativo).</summary>
public sealed record UtilizadorGestao(int Id, string Nome, string Email, Perfil Perfil, bool Ativo, DateTime CriadoEm);

public sealed record Categoria(int Id, string Nome);

/// <summary>Dados editáveis de um equipamento (as quantidades só mudam por entradas/abates).</summary>
public sealed record DadosEquipamento(
    string Codigo,
    string Nome,
    string? Descricao,
    int CategoriaId,
    string? CodigoBarras,
    string? Imagem);

public enum TipoMovimento { Entrada, Abate, Reserva, Libertacao, Entrega, Devolucao }

public sealed record MovimentoStock(
    int Id,
    DateTime Data,
    TipoMovimento Tipo,
    int Quantidade,
    string EquipamentoCodigo,
    string EquipamentoNome,
    string? RequisicaoNumero,
    string Utilizador,
    string? Observacao)
{
    public string TipoDescricao => Tipo switch
    {
        TipoMovimento.Entrada => "Entrada",
        TipoMovimento.Abate => "Abate",
        TipoMovimento.Reserva => "Reserva",
        TipoMovimento.Libertacao => "Libertação",
        TipoMovimento.Entrega => "Entrega",
        TipoMovimento.Devolucao => "Devolução",
        _ => Tipo.ToString()
    };
}
