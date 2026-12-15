using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using SRGMEE.Data.Modelos;
using SRGMEE.Data.Repositorios;

namespace SRGMEE.Desktop;

/// <summary>
/// Área do administrador: painel, requisições (aprovar, preparar, entregar,
/// devolver, recusar), equipamentos e stock, utilizadores e movimentos de stock.
/// As regras são verificadas na base de dados; aqui só se mostram os dados e as ações.
/// </summary>
public partial class MainWindow
{
    private IReadOnlyList<RequisicaoResumo> _allRequests = [];
    private IReadOnlyList<Equipamento> _allEquipment = [];
    private IReadOnlyList<Categoria> _categories = [];
    private IReadOnlyList<UtilizadorGestao> _users = [];
    private IReadOnlyList<MovimentoStock> _movements = [];

    private string _requestFilter = "por-analisar";
    private Equipamento? _editingEquipment;
    private TextBox? _equipmentSearch;
    private StackPanel? _equipmentRows;

    private static readonly Brush WarnBg = Brush("#FFF4D9");
    private static readonly Brush WarnFg = Brush("#8A5A00");
    private static readonly Brush DangerBg = Brush("#FDE8E8");
    private static readonly Brush NeutralBg = Brush("#EEF2F6");

    private void AddAdminMenu(StackPanel menu)
    {
        menu.Children.Add(Text("ÁREA DO ADMINISTRADOR", 10, Muted, true, double.NaN, 12));
        menu.Children.Add(NavButton("▦", "Visão geral", "admin-dashboard"));
        menu.Children.Add(NavButton("☷", "Requisições", "admin-requests"));
        menu.Children.Add(NavButton("▣", "Equipamentos", "admin-equipment"));
        menu.Children.Add(NavButton("☺", "Utilizadores", "admin-users"));
        menu.Children.Add(NavButton("◷", "Movimentos de stock", "admin-movements"));
    }

    private async Task LoadAdminDataAsync(string page)
    {
        if (_database is null) return;
        var requests = new RequisicaoRepositorio(_database);
        var equipment = new EquipamentoRepositorio(_database);
        switch (page)
        {
            case "admin-dashboard":
                _allRequests = await requests.ListarTodasAsync();
                _allEquipment = await equipment.ListarTodosAsync();
                break;
            case "admin-requests":
                _allRequests = await requests.ListarTodasAsync();
                break;
            case "admin-equipment":
            case "admin-equipment-form":
                _allEquipment = await equipment.ListarTodosAsync();
                _categories = await equipment.ListarCategoriasAsync();
                break;
            case "admin-users":
                _users = await new UtilizadorRepositorio(_database).ListarAsync();
                break;
            case "admin-movements":
                _movements = await equipment.ListarMovimentosAsync();
                break;
        }
    }

    private UIElement BuildAdminPage(string page) => page switch
    {
        "admin-requests" => BuildAdminRequests(),
        "admin-equipment" => BuildAdminEquipment(),
        "admin-equipment-form" => BuildEquipmentForm(),
        "admin-users" => BuildAdminUsers(),
        "admin-movements" => BuildAdminMovements(),
        _ => BuildAdminDashboard()
    };

    // ------------------------------------------------------------------ Painel

    private static bool ToAnalyse(RequisicaoResumo r) => r.Estado is EstadoRequisicao.Pendente or EstadoRequisicao.EmAnalise;
    private static bool ToDeliver(RequisicaoResumo r) =>
        r.Estado is EstadoRequisicao.Aprovada or EstadoRequisicao.EmPreparacao or EstadoRequisicao.DisponivelLevantamento;

    private UIElement BuildAdminDashboard()
    {
        var root = new StackPanel();
        root.Children.Add(Text("Gestão do material eletrónico", 27, MainText, true));
        root.Children.Add(Text($"Olá, {_user?.PrimeiroNome}. Estes são os pedidos e o stock que precisam de atenção.", 13, Muted, false, double.NaN, 22));

        var late = _allRequests.Count(r => r.EmAtraso);
        var stats = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 24) };
        stats.Children.Add(ClickableStat("◷", _allRequests.Count(ToAnalyse), "Por analisar", "Pendentes ou em análise", "por-analisar"));
        stats.Children.Add(ClickableStat("▣", _allRequests.Count(ToDeliver), "Por entregar", "Aprovadas", "por-entregar"));
        stats.Children.Add(ClickableStat("☷", _allRequests.Count(r => r.Estado == EstadoRequisicao.Entregue), "Em utilização", "Material entregue", "em-uso"));
        stats.Children.Add(ClickableStat("!", late, "Em atraso", "Devolução já passou", "em-atraso"));
        root.Children.Add(stats);

        var columns = new Grid();
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var attention = new StackPanel { Margin = new Thickness(0, 0, 18, 0) };
        attention.Children.Add(Text("Precisam da sua atenção", 20, MainText, true, double.NaN, 12));
        var urgent = _allRequests.Where(r => r.EmAtraso).Concat(_allRequests.Where(ToAnalyse).OrderBy(r => r.DataCriacao)).Take(5).ToList();
        foreach (var r in urgent) attention.Children.Add(AdminRequestCard(r, "admin-dashboard"));
        if (urgent.Count == 0) attention.Children.Add(PanelCard("", new UIElement[] { Text("Não há pedidos à espera nem devoluções em atraso.", 12, Muted, false) }));
        columns.Children.Add(attention);

        var side = new StackPanel();
        Grid.SetColumn(side, 1);
        var noStock = _allEquipment.Where(e => e.Ativo && e.Disponivel == 0).ToList();
        var stockLines = new List<UIElement> { Text("Equipamentos ativos sem unidades disponíveis.", 12, Muted, false, double.NaN, 12) };
        foreach (var e in noStock.Take(6))
            stockLines.Add(StatusLine("Esgotado", e.Nome, $"{e.Codigo} · {e.Reservada} reservadas · {e.EmUso} em uso", DangerBg, ErrorText));
        if (noStock.Count == 0) stockLines.Add(Text("Todos os equipamentos ativos têm unidades disponíveis.", 12, DarkGreen, false, double.NaN, 8));
        stockLines.Add(SecondaryButton("Gerir equipamentos", () => ShowPage("admin-equipment")));
        side.Children.Add(PanelCard("Stock", stockLines));
        side.Children.Add(PanelCard("Totais", new UIElement[]
        {
            Text($"{_allEquipment.Count(e => e.Ativo)} equipamentos ativos", 12, MainText, false, double.NaN, 4),
            Text($"{_allEquipment.Where(e => e.Ativo).Sum(e => e.Existente)} unidades no inventário", 12, MainText, false, double.NaN, 4),
            Text($"{_allEquipment.Where(e => e.Ativo).Sum(e => e.Disponivel)} unidades disponíveis", 12, MainText, false)
        }, SoftGreen));
        columns.Children.Add(side);
        root.Children.Add(columns);
        return root;
    }

    private UIElement ClickableStat(string icon, int value, string title, string subtitle, string filter)
    {
        var button = new Button { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0), Margin = new Thickness(0, 0, 12, 0), Cursor = System.Windows.Input.Cursors.Hand, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        button.Content = StatCard(icon, value.ToString("00"), title, subtitle);
        button.Click += (_, _) => { _requestFilter = filter; ShowPage("admin-requests"); };
        return button;
    }

    // ------------------------------------------------------------- Requisições

    private static readonly (string Key, string Label, Func<RequisicaoResumo, bool> Match)[] RequestFilters =
    [
        ("por-analisar", "Por analisar", ToAnalyse),
        ("por-entregar", "Por entregar", ToDeliver),
        ("em-uso", "Em utilização", r => r.Estado == EstadoRequisicao.Entregue),
        ("em-atraso", "Em atraso", r => r.EmAtraso),
        ("terminadas", "Terminadas", r => !r.Estado.EstaAtiva()),
        ("todas", "Todas", _ => true)
    ];

    private UIElement BuildAdminRequests()
    {
        var root = new StackPanel();
        root.Children.Add(Text("Requisições", 28, DarkGreen, true, double.NaN, 6));
        root.Children.Add(Text("Analise, aprove, prepare, entregue e registe as devoluções do material.", 13, Muted, false, double.NaN, 16));

        var filters = new WrapPanel { Margin = new Thickness(0, 0, 0, 16) };
        foreach (var (key, label, match) in RequestFilters)
        {
            var count = _allRequests.Count(match);
            var active = key == _requestFilter;
            var b = new Button
            {
                Content = $"{label} ({count})",
                Background = active ? Green : Brushes.White,
                Foreground = active ? Brushes.White : DarkGreen,
                BorderBrush = BorderBrush,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 0, 8, 8),
                FontSize = 12,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            b.Click += (_, _) => { _requestFilter = key; RenderPage("admin-requests"); };
            filters.Children.Add(b);
        }
        root.Children.Add(filters);

        var selected = RequestFilters.FirstOrDefault(f => f.Key == _requestFilter);
        var list = _allRequests.Where(selected.Match ?? (_ => true)).ToList();
        foreach (var r in list) root.Children.Add(AdminRequestCard(r, "admin-requests"));
        if (list.Count == 0) root.Children.Add(Text("Não há requisições neste filtro.", 12, Muted, false));
        return root;
    }

    private UIElement AdminRequestCard(RequisicaoResumo r, string returnPage)
    {
        var (bg, fg) = StatusColors(r);
        var lines = new List<UIElement>
        {
            Text(r.DescricaoItens, 14, MainText, true, double.NaN, 6),
            Pill(StatusLabel(r), bg, fg),
            Text($"Professor: {r.Professor} · pedido a {FormatDate(r.DataCriacao)}", 12, Muted, false, double.NaN, 2),
            Text("Finalidade: " + r.Finalidade + (r.LocalUtilizacao is null ? "" : " · Local: " + r.LocalUtilizacao), 12, Muted, false, double.NaN, 2),
            Text((r.DataRecolha is { } p ? "Recolha: " + FormatDate(p) + " · " : "") +
                 (r.DataDevolucao is { } d ? "Devolvido a " + FormatDate(d) : "Devolução prevista: " + FormatDate(r.DataPrevistaDevolucao)),
                 12, r.EmAtraso ? ErrorText : Muted, false, double.NaN, 4)
        };
        if (r.MotivoRecusa is not null) lines.Add(Text("Motivo da recusa: " + r.MotivoRecusa, 12, ErrorText, false, double.NaN, 4));

        var actions = new WrapPanel();
        var repo = new RequisicaoRepositorio(_database!);
        var admin = _user!.Id;
        void Add(string label, Func<Task?> action, bool primary = false, bool danger = false)
        {
            var button = ActionButton(label, () => RunAdminActionAsync(action, returnPage), primary, danger);
            // Nome lido pelos leitores de ecrã (e pelo teste automático): diz a que pedido se refere.
            System.Windows.Automation.AutomationProperties.SetName(button, $"{label} {r.Numero}");
            actions.Children.Add(button);
        }

        switch (r.Estado)
        {
            case EstadoRequisicao.Pendente:
                Add("Iniciar análise", () => repo.AnalisarAsync(r.Id, admin));
                Add("Aprovar", () => repo.AprovarAsync(r.Id, admin), primary: true);
                Add("Recusar", () => AskRefusal(repo, r), danger: true);
                break;
            case EstadoRequisicao.EmAnalise:
                Add("Aprovar", () => repo.AprovarAsync(r.Id, admin), primary: true);
                Add("Recusar", () => AskRefusal(repo, r), danger: true);
                break;
            case EstadoRequisicao.Aprovada:
                Add("Em preparação", () => repo.PrepararAsync(r.Id, admin));
                Add("Entregar", () => ConfirmDelivery(repo, r), primary: true);
                Add("Recusar", () => AskRefusal(repo, r), danger: true);
                break;
            case EstadoRequisicao.EmPreparacao:
                Add("Pronto para levantamento", () => repo.DisponibilizarAsync(r.Id, admin));
                Add("Entregar", () => ConfirmDelivery(repo, r), primary: true);
                Add("Recusar", () => AskRefusal(repo, r), danger: true);
                break;
            case EstadoRequisicao.DisponivelLevantamento:
                Add("Entregar", () => ConfirmDelivery(repo, r), primary: true);
                Add("Recusar", () => AskRefusal(repo, r), danger: true);
                break;
            case EstadoRequisicao.Entregue:
                Add("Registar devolução", () => AskReturn(repo, r), primary: true);
                break;
        }
        if (actions.Children.Count > 0) lines.Add(actions);
        return PanelCard(r.Numero, lines);
    }

    private Task? AskRefusal(RequisicaoRepositorio repo, RequisicaoResumo r)
    {
        var reason = PromptDialog.Ask(this, "Recusar " + r.Numero, "Indique o motivo da recusa (o professor vai vê-lo):", required: true);
        return reason is null ? null : repo.RecusarAsync(r.Id, _user!.Id, reason);
    }

    private Task? ConfirmDelivery(RequisicaoRepositorio repo, RequisicaoResumo r) =>
        PromptDialog.Confirm(this, "Entregar " + r.Numero, $"Confirma a entrega a {r.Professor}?\n\n{r.DescricaoItens}")
            ? repo.EntregarAsync(r.Id, _user!.Id)
            : null;

    private Task? AskReturn(RequisicaoRepositorio repo, RequisicaoResumo r)
    {
        var note = PromptDialog.Ask(this, "Devolução de " + r.Numero, "Observações sobre o estado do material (opcional):", required: false);
        return note is null ? null : repo.DevolverAsync(r.Id, _user!.Id, note);
    }

    /// <summary>
    /// Corre uma ação do administrador. Se a ação devolver null, o utilizador cancelou.
    /// Em caso de erro mostra a mensagem; no fim recarrega a página com os dados novos.
    /// </summary>
    private async void RunAdminActionAsync(Func<Task?> action, string returnPage)
    {
        try
        {
            var task = action();
            if (task is null) return;
            await task;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, FriendlyError(ex), "Não foi possível concluir", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        ShowPage(returnPage);
    }

    private Button ActionButton(string label, Action action, bool primary = false, bool danger = false)
    {
        var b = new Button
        {
            Content = label,
            Background = primary ? Green : Brushes.White,
            Foreground = primary ? Brushes.White : danger ? ErrorText : DarkGreen,
            BorderBrush = danger ? ErrorText : BorderBrush,
            BorderThickness = new Thickness(primary ? 0 : 1),
            Padding = new Thickness(12, 7, 12, 7),
            Margin = new Thickness(0, 8, 8, 0),
            FontSize = 12,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        b.Click += (_, _) => action();
        return b;
    }

    // ------------------------------------------------------------ Equipamentos

    private UIElement BuildAdminEquipment()
    {
        var root = new StackPanel();
        var heading = new Grid { Margin = new Thickness(0, 0, 0, 16) };
        heading.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        heading.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var intro = new StackPanel();
        intro.Children.Add(Text("Equipamentos", 28, DarkGreen, true, double.NaN, 6));
        intro.Children.Add(Text("Crie e edite equipamentos e registe entradas e abates de stock.", 13, Muted, false));
        heading.Children.Add(intro);
        var add = PrimaryButton("Novo equipamento  +");
        add.VerticalAlignment = VerticalAlignment.Center;
        add.Click += (_, _) => { _editingEquipment = null; RenderPage("admin-equipment-form"); };
        Grid.SetColumn(add, 1);
        heading.Children.Add(add);
        root.Children.Add(heading);

        _equipmentSearch = Input("Pesquisar por nome, código ou código de barras");
        _equipmentSearch.TextChanged += (_, _) => FillEquipmentRows();
        root.Children.Add(_equipmentSearch);

        root.Children.Add(EquipmentRow(null));
        _equipmentRows = new StackPanel();
        root.Children.Add(_equipmentRows);
        FillEquipmentRows();
        return root;
    }

    private void FillEquipmentRows()
    {
        if (_equipmentRows is null) return;
        var q = _equipmentSearch is null ? "" : ValueOf(_equipmentSearch);
        _equipmentRows.Children.Clear();
        foreach (var e in _allEquipment.Where(e => q.Length == 0
                     || e.Nome.Contains(q, StringComparison.OrdinalIgnoreCase)
                     || e.Codigo.Contains(q, StringComparison.OrdinalIgnoreCase)
                     || e.Categoria.Contains(q, StringComparison.OrdinalIgnoreCase)
                     || e.CodigoBarras == q))
            _equipmentRows.Children.Add(EquipmentRow(e));
        if (_equipmentRows.Children.Count == 0) _equipmentRows.Children.Add(Text("Nenhum equipamento encontrado.", 12, Muted, false));
    }

    /// <summary>Linha da tabela de equipamentos; com e = null desenha o cabeçalho.</summary>
    private UIElement EquipmentRow(Equipamento? e)
    {
        var grid = new Grid();
        foreach (var w in new[] { 90.0, -2, 70, 70, 70, 80, 90, -3 })
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = w < 0 ? new GridLength(-w, GridUnitType.Star) : new GridLength(w) });

        void Cell(int col, UIElement content) { Grid.SetColumn(content, col); grid.Children.Add(content); }

        if (e is null)
        {
            string[] headers = ["Código", "Equipamento", "Total", "Reserv.", "Em uso", "Dispon.", "Estado", ""];
            for (var i = 0; i < headers.Length; i++) Cell(i, Text(headers[i], 11, Muted, true));
            return new Border { Padding = new Thickness(14, 6, 14, 6), Child = grid };
        }

        Cell(0, Text(e.Codigo, 12, MainText, true));
        var name = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
        name.Children.Add(Text(e.Nome, 12, MainText, true));
        name.Children.Add(Text(e.Categoria + (e.CodigoBarras is null ? "" : " · " + e.CodigoBarras), 10, Muted, false));
        Cell(1, name);
        Cell(2, Text(e.Existente.ToString(), 12, MainText, false));
        Cell(3, Text(e.Reservada.ToString(), 12, MainText, false));
        Cell(4, Text(e.EmUso.ToString(), 12, MainText, false));
        Cell(5, Text(e.Disponivel.ToString(), 12, e.Disponivel == 0 && e.Ativo ? ErrorText : DarkGreen, true));
        var state = Pill(e.Ativo ? "Ativo" : "Desativado", e.Ativo ? LightGreen : NeutralBg, e.Ativo ? DarkGreen : Muted);
        ((FrameworkElement)state).Margin = new Thickness(0);
        ((FrameworkElement)state).VerticalAlignment = VerticalAlignment.Center;
        Cell(6, state);

        var repo = new EquipamentoRepositorio(_database!);
        var admin = _user!.Id;
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        actions.Children.Add(SmallButton("Editar", () => { _editingEquipment = e; RenderPage("admin-equipment-form"); }));
        actions.Children.Add(SmallButton("+ Entrada", () => RunAdminActionAsync(() =>
        {
            var n = PromptDialog.AskPositiveNumber(this, "Entrada de stock", $"Quantas unidades novas de «{e.Nome}» deram entrada?");
            return n is null ? null : repo.AjustarStockAsync(e.Id, true, n.Value, PromptDialog.Ask(this, "Entrada de stock", "Observação (opcional, ex.: fatura, doação):", false), admin);
        }, "admin-equipment")));
        actions.Children.Add(SmallButton("− Abate", () => RunAdminActionAsync(() =>
        {
            var n = PromptDialog.AskPositiveNumber(this, "Abate de stock", $"Quantas unidades de «{e.Nome}» saem do inventário (avaria, perda)? Disponíveis: {e.Disponivel}.");
            if (n is null) return null;
            var reason = PromptDialog.Ask(this, "Abate de stock", "Motivo do abate:", true);
            return reason is null ? null : repo.AjustarStockAsync(e.Id, false, n.Value, reason, admin);
        }, "admin-equipment"), danger: true));
        actions.Children.Add(SmallButton(e.Ativo ? "Desativar" : "Ativar", () => RunAdminActionAsync(() =>
            !e.Ativo || PromptDialog.Confirm(this, "Desativar equipamento", $"«{e.Nome}» deixa de aparecer no catálogo dos professores. Continuar?")
                ? repo.DefinirAtivoAsync(e.Id, !e.Ativo, admin)
                : null, "admin-equipment")));
        Cell(7, actions);

        return new Border
        {
            Background = e.Ativo ? Brushes.White : Brush("#FAFAFA"),
            BorderBrush = BorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14, 10, 14, 10),
            Margin = new Thickness(0, 0, 0, 6),
            Child = grid
        };
    }

    private Button SmallButton(string label, Action action, bool danger = false)
    {
        var b = ActionButton(label, action, danger: danger);
        b.Margin = new Thickness(4, 2, 0, 2);
        b.Padding = new Thickness(8, 4, 8, 4);
        b.FontSize = 11;
        return b;
    }

    private UIElement BuildEquipmentForm()
    {
        var editing = _editingEquipment;
        var root = new StackPanel { MaxWidth = 720, HorizontalAlignment = HorizontalAlignment.Left };
        var back = new Button { Content = "←  Voltar aos equipamentos", Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Muted, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(0), Margin = new Thickness(0, 0, 0, 10) };
        back.Click += (_, _) => RenderPage("admin-equipment");
        root.Children.Add(back);
        root.Children.Add(Text(editing is null ? "Novo equipamento" : "Editar " + editing.Codigo, 28, DarkGreen, true, double.NaN, 16));

        TextBox Field(string placeholder, string? value)
        {
            var box = Input(placeholder);
            if (!string.IsNullOrEmpty(value)) { box.Text = value; box.Foreground = MainText; }
            return box;
        }

        var code = Field("EQ-060", editing?.Codigo);
        var name = Field("Portátil HP ProBook 450", editing?.Nome);
        var barcode = Field("Ler com o scanner ou escrever (opcional)", editing?.CodigoBarras);
        var image = Field("Caminho ou endereço da imagem (opcional)", editing?.Imagem);
        var description = Field("Características principais (opcional)", editing?.Descricao);
        var quantity = Field("0", null);

        var category = new ComboBox { ItemsSource = _categories, DisplayMemberPath = nameof(Categoria.Nome), Height = 36, FontSize = 12, Margin = new Thickness(0, 0, 8, 14), MinWidth = 260 };
        category.SelectedItem = _categories.FirstOrDefault(c => c.Nome == editing?.Categoria);
        var newCategory = SmallButton("+ Nova categoria", () => RunNewCategory(category));
        newCategory.VerticalAlignment = VerticalAlignment.Top;
        var categoryRow = new StackPanel { Orientation = Orientation.Horizontal };
        categoryRow.Children.Add(category);
        categoryRow.Children.Add(newCategory);

        var fields = new List<UIElement>
        {
            FieldLabel("Código interno *"), code,
            FieldLabel("Nome *"), name,
            FieldLabel("Categoria *"), categoryRow,
            FieldLabel("Código de barras"), barcode,
            FieldLabel("Imagem"), image,
            FieldLabel("Descrição"), description
        };
        if (editing is null)
        {
            fields.Add(FieldLabel("Unidades iniciais"));
            fields.Add(quantity);
        }
        else
        {
            fields.Add(Text($"Quantidades: {editing.Existente} no total, {editing.Disponivel} disponíveis. Para as alterar use «Entrada» ou «Abate» na lista.", 12, Muted, false, double.NaN, 8));
        }

        var save = PrimaryButtonWithAction(editing is null ? "Criar equipamento" : "Guardar alterações", () => { });
        save.HorizontalAlignment = HorizontalAlignment.Left;
        save.Click += async (_, _) =>
        {
            var initial = 0;
            if (editing is null && ValueOf(quantity).Length > 0 && (!int.TryParse(ValueOf(quantity), out initial) || initial < 0))
            {
                MessageBox.Show(this, "As unidades iniciais têm de ser um número inteiro (0 ou mais).", "Dados inválidos", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var data = new DadosEquipamento(ValueOf(code), ValueOf(name), ValueOf(description),
                (category.SelectedItem as Categoria)?.Id ?? 0, ValueOf(barcode), ValueOf(image));
            save.IsEnabled = false;
            try
            {
                var repo = new EquipamentoRepositorio(_database!);
                if (editing is null) await repo.CriarAsync(data, initial, _user!.Id);
                else await repo.AtualizarAsync(editing.Id, data, _user!.Id);
                ShowPage("admin-equipment");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, FriendlyError(ex), "Não foi possível guardar", MessageBoxButton.OK, MessageBoxImage.Warning);
                save.IsEnabled = true;
            }
        };
        fields.Add(save);
        root.Children.Add(PanelCard("Dados do equipamento", fields));
        return root;
    }

    private async void RunNewCategory(ComboBox combo)
    {
        var name = PromptDialog.Ask(this, "Nova categoria", "Nome da categoria (ex.: Câmaras):", required: true);
        if (name is null) return;
        try
        {
            var repo = new EquipamentoRepositorio(_database!);
            var created = await repo.CriarCategoriaAsync(name, _user!.Id);
            _categories = await repo.ListarCategoriasAsync();
            combo.ItemsSource = _categories;
            combo.SelectedItem = _categories.FirstOrDefault(c => c.Id == created.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, FriendlyError(ex), "Não foi possível criar a categoria", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // ------------------------------------------------------------ Utilizadores

    private UIElement BuildAdminUsers()
    {
        var root = new StackPanel();
        root.Children.Add(Text("Utilizadores", 28, DarkGreen, true, double.NaN, 6));
        root.Children.Add(Text("Contas de professores e administradores. As palavras-passe são guardadas cifradas (hash).", 13, Muted, false, double.NaN, 18));

        var layout = new Grid();
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var list = new StackPanel { Margin = new Thickness(0, 0, 18, 0) };
        foreach (var u in _users) list.Children.Add(UserRow(u));
        layout.Children.Add(list);

        var name = Input("Nome completo");
        var email = Input("nome@escola.pt");
        var profile = new ComboBox { ItemsSource = new[] { "Professor", "Administrador" }, SelectedIndex = 0, Height = 36, FontSize = 12, Margin = new Thickness(0, 0, 0, 14) };
        var password = new PasswordBox { Height = 40, Padding = new Thickness(12, 9, 12, 9), BorderBrush = BorderBrush, BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 6) };
        var create = PrimaryButtonWithAction("Criar conta", () => { });
        create.Click += async (_, _) =>
        {
            create.IsEnabled = false;
            try
            {
                await new UtilizadorRepositorio(_database!).CriarAsync(ValueOf(name), ValueOf(email),
                    profile.SelectedIndex == 1 ? Perfil.Administrador : Perfil.Professor, password.Password, _user!.Id);
                MessageBox.Show(this, "Conta criada. Comunique a palavra-passe ao utilizador por um meio seguro.", "Conta criada", MessageBoxButton.OK, MessageBoxImage.Information);
                ShowPage("admin-users");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, FriendlyError(ex), "Não foi possível criar a conta", MessageBoxButton.OK, MessageBoxImage.Warning);
                create.IsEnabled = true;
            }
        };
        var form = PanelCard("Nova conta", new UIElement[]
        {
            FieldLabel("Nome *"), name,
            FieldLabel("Email institucional *"), email,
            FieldLabel("Perfil *"), profile,
            FieldLabel("Palavra-passe inicial *"), password,
            Text($"Mínimo {UtilizadorRepositorio.TamanhoMinimoPalavraPasse} caracteres.", 11, Muted, false, double.NaN, 4),
            create
        });
        Grid.SetColumn(form, 1);
        layout.Children.Add(form);
        root.Children.Add(layout);
        return root;
    }

    private UIElement UserRow(UtilizadorGestao u)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var info = new StackPanel();
        info.Children.Add(Text(u.Nome + (u.Id == _user?.Id ? "  (a sua conta)" : ""), 13, MainText, true));
        info.Children.Add(Text(u.Email, 11, Muted, false, double.NaN, 6));
        var pills = new StackPanel { Orientation = Orientation.Horizontal };
        var role = Pill(u.Perfil == Perfil.Administrador ? "Administrador" : "Professor", u.Perfil == Perfil.Administrador ? Brush("#E0ECFF") : LightGreen, u.Perfil == Perfil.Administrador ? Brush("#1D4ED8") : DarkGreen);
        ((FrameworkElement)role).Margin = new Thickness(0, 0, 6, 0);
        pills.Children.Add(role);
        if (!u.Ativo) pills.Children.Add(Pill("Desativada", NeutralBg, Muted));
        info.Children.Add(pills);
        grid.Children.Add(info);

        var repo = new UtilizadorRepositorio(_database!);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        actions.Children.Add(SmallButton("Redefinir palavra-passe", () => RunAdminActionAsync(() =>
        {
            var pw = PromptDialog.Ask(this, "Redefinir palavra-passe", $"Nova palavra-passe para {u.Nome} (mínimo {UtilizadorRepositorio.TamanhoMinimoPalavraPasse} caracteres):", true, password: true);
            return pw is null ? null : repo.RedefinirPalavraPasseAsync(u.Id, pw, _user!.Id);
        }, "admin-users")));
        if (u.Id != _user?.Id)
        {
            actions.Children.Add(SmallButton(u.Ativo ? "Desativar" : "Ativar", () => RunAdminActionAsync(() =>
                !u.Ativo || PromptDialog.Confirm(this, "Desativar conta", $"{u.Nome} deixa de conseguir entrar na aplicação. Continuar?")
                    ? repo.DefinirAtivoAsync(u.Id, !u.Ativo, _user!.Id)
                    : null, "admin-users"), danger: u.Ativo));
        }
        Grid.SetColumn(actions, 1);
        grid.Children.Add(actions);

        return new Border
        {
            Background = u.Ativo ? Brushes.White : Brush("#FAFAFA"),
            BorderBrush = BorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16, 12, 16, 6),
            Margin = new Thickness(0, 0, 0, 8),
            Child = grid
        };
    }

    // ------------------------------------------------------ Movimentos de stock

    private UIElement BuildAdminMovements()
    {
        var root = new StackPanel();
        root.Children.Add(Text("Movimentos de stock", 28, DarkGreen, true, double.NaN, 6));
        root.Children.Add(Text("Todas as alterações às quantidades, das mais recentes para as mais antigas (últimas 300).", 13, Muted, false, double.NaN, 18));

        var grid = new Grid();
        foreach (var w in new[] { 130.0, 100, 50, -2, 130, -1.2, -2 })
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = w < 0 ? new GridLength(-w, GridUnitType.Star) : new GridLength(w) });
        var row = 0;
        void AddRow(params UIElement[] cells)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (var c = 0; c < cells.Length; c++)
            {
                if (cells[c] is FrameworkElement fe) fe.Margin = new Thickness(0, 6, 10, 6);
                Grid.SetRow(cells[c], row);
                Grid.SetColumn(cells[c], c);
                grid.Children.Add(cells[c]);
            }
            row++;
        }
        AddRow(new[] { "Data", "Tipo", "Qtd.", "Equipamento", "Requisição", "Por", "Observação" }.Select(h => (UIElement)Text(h, 11, Muted, true)).ToArray());
        foreach (var m in _movements)
        {
            var (bg, fg) = m.Tipo switch
            {
                TipoMovimento.Entrada or TipoMovimento.Devolucao => (LightGreen, DarkGreen),
                TipoMovimento.Abate => (DangerBg, ErrorText),
                TipoMovimento.Reserva or TipoMovimento.Entrega => (WarnBg, WarnFg),
                _ => (NeutralBg, Muted)
            };
            var pill = (FrameworkElement)Pill(m.TipoDescricao, bg, fg);
            AddRow(
                Text(m.Data.ToString("dd/MM/yyyy HH:mm"), 11, MainText, false),
                pill,
                Text(m.Quantidade.ToString(), 12, MainText, true),
                Text($"{m.EquipamentoCodigo} · {m.EquipamentoNome}", 11, MainText, false),
                Text(m.RequisicaoNumero ?? "—", 11, Muted, false),
                Text(m.Utilizador, 11, Muted, false),
                Text(m.Observacao ?? "", 11, Muted, false));
        }
        root.Children.Add(PanelCard("", new UIElement[] { grid }));
        if (_movements.Count == 0) root.Children.Add(Text("Ainda não há movimentos.", 12, Muted, false));
        return root;
    }
}
