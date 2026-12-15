using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using SRGMEE.Data;
using SRGMEE.Data.Modelos;
using SRGMEE.Data.Repositorios;

namespace SRGMEE.Desktop;

public partial class MainWindow : Window
{
    private static readonly Brush Green = Brush("#0A630A");
    private static readonly Brush DarkGreen = Brush("#075D17");
    private static readonly Brush LightGreen = Brush("#E4F3E7");
    private static readonly Brush SoftGreen = Brush("#F3FAF4");
    private static readonly Brush MidGreen = Brush("#A7D4B6");
    private static readonly Brush MainText = Brush("#17351C");
    private static readonly Brush Muted = Brush("#64748B");
    private static readonly Brush BorderBrush = Brush("#DCE9DE");
    private static readonly Brush ErrorText = Brush("#B42318");
    private static readonly Brush PlaceholderText = Brush("#94A3B8");

    // Ligação ao MySQL (lida de appsettings.local.json). Se faltar, _configError explica porquê.
    private readonly BaseDados? _database;
    private readonly string? _configError;

    // Utilizador com sessão iniciada e dados lidos da base de dados.
    private Utilizador? _user;
    private IReadOnlyList<Equipamento> _equipment = [];
    private IReadOnlyList<RequisicaoResumo> _requests = [];

    private Grid? _pageHost;
    private TextBox? _searchBox;
    private TextBox? _purposeBox;
    private TextBox? _notesBox;
    private TextBox? _locationBox;
    private DatePicker? _pickupPicker;
    private DatePicker? _returnPicker;
    private ComboBox? _equipmentCombo;
    private TextBlock? _quantityText;
    private TextBlock? _availabilityText;
    private TextBlock? _summaryEquipment;
    private TextBlock? _summaryPickup;
    private TextBlock? _summaryReturn;
    private TextBlock? _summaryLocation;
    private Button? _submitButton;
    private Equipamento? _selected;
    private int _quantity = 1;

    public MainWindow()
    {
        InitializeComponent();
        try
        {
            _database = BaseDados.DaConfiguracao(AppContext.BaseDirectory);
        }
        catch (Exception ex) when (ex is BaseDadosIndisponivelException or System.Text.Json.JsonException)
        {
            _configError = ex.Message;
        }
        RootHost.Children.Add(BuildLogin());
    }

    private UIElement BuildLogin()
    {
        var root = new Grid { Background = Brushes.White };
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.9, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });

        var brandPanel = new Border { Background = DarkGreen, Padding = new Thickness(58) };
        var brandContent = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        brandContent.Children.Add(BrandMark());
        brandContent.Children.Add(Text("O próximo grande projeto começa aqui.", 34, Brushes.White, true, 620, 18));
        brandContent.Children.Add(Text("Gestão simples e segura do material eletrónico escolar. Acesso exclusivo a professores e administradores.", 15, Brush("#D9EBDD"), false, 560, 28));
        brandPanel.Child = brandContent;
        Grid.SetColumn(brandPanel, 0);
        root.Children.Add(brandPanel);

        var form = new StackPanel { Width = 390, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        form.Children.Add(Text("BEM-VINDA/O", 11, Green, true, double.NaN, 8));
        form.Children.Add(Text("Iniciar sessão", 30, DarkGreen, true, double.NaN, 8));
        form.Children.Add(Text("Entre com a sua conta institucional.", 14, Muted, false, double.NaN, 28));
        form.Children.Add(FieldLabel("Email institucional"));
        var email = Input("nome@escola.pt");
        form.Children.Add(email);
        form.Children.Add(FieldLabel("Palavra-passe"));
        var password = new PasswordBox { Height = 42, Padding = new Thickness(12, 9, 12, 9), BorderBrush = BorderBrush, BorderThickness = new Thickness(1), Background = Brushes.White, Margin = new Thickness(0, 0, 0, 18) };
        form.Children.Add(password);
        form.Children.Add(Text("Acesso reservado a professores e administradores autorizados.", 12, Muted, false, double.NaN, 18));
        var enter = PrimaryButton("Entrar");
        enter.Margin = new Thickness(0, 10, 0, 12);
        var error = Text(_configError ?? "", 12, ErrorText, false);
        error.Visibility = _configError is null ? Visibility.Collapsed : Visibility.Visible;
        enter.IsEnabled = _database is not null;
        enter.Click += async (_, _) => await LoginAsync(ValueOf(email), password.Password, enter, error);
        password.KeyDown += async (_, e) => { if (e.Key == Key.Enter && enter.IsEnabled) await LoginAsync(ValueOf(email), password.Password, enter, error); };
        form.Children.Add(enter);
        form.Children.Add(error);
        var holder = new Grid();
        holder.Children.Add(form);
        Grid.SetColumn(holder, 1);
        root.Children.Add(holder);
        return root;
    }

    private async Task LoginAsync(string email, string password, Button enter, TextBlock error)
    {
        if (_database is null) return;
        enter.IsEnabled = false;
        enter.Content = "A verificar…";
        error.Visibility = Visibility.Collapsed;
        try
        {
            var user = await new AutenticacaoRepositorio(_database).AutenticarAsync(email, password);
            if (user is null)
            {
                error.Text = "Email ou palavra-passe incorretos.";
                error.Visibility = Visibility.Visible;
                return;
            }
            _user = user;
            ShowApplication();
        }
        catch (Exception ex)
        {
            error.Text = FriendlyError(ex);
            error.Visibility = Visibility.Visible;
        }
        finally
        {
            enter.IsEnabled = true;
            enter.Content = "Entrar";
        }
    }

    private void ShowApplication()
    {
        RootHost.Children.Clear();
        RootHost.Children.Add(BuildShell());
        ShowPage(IsAdmin ? "admin-dashboard" : "dashboard");
    }

    private bool IsAdmin => _user?.Perfil == Perfil.Administrador;

    private void Logout()
    {
        _user = null;
        _equipment = [];
        _requests = [];
        _selected = null;
        RootHost.Children.Clear();
        RootHost.Children.Add(BuildLogin());
    }

    /// <summary>Mensagem para o utilizador; erros inesperados não mostram detalhes técnicos.</summary>
    private static string FriendlyError(Exception ex) => ex switch
    {
        RegraNegocioException or BaseDadosIndisponivelException => ex.Message,
        _ => "Ocorreu um erro inesperado ao comunicar com a base de dados. Tente novamente."
    };

    private UIElement BuildShell()
    {
        var shell = new Grid { Background = Brush("#F8FBF8") };
        shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
        shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var sidebar = new DockPanel { Background = Brushes.White, LastChildFill = true, Margin = new Thickness(0), };
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(20, 28, 20, 36), VerticalAlignment = VerticalAlignment.Center };
        brand.Children.Add(BrandMark());
        brand.Children.Add(Text("SRGMEE", 21, DarkGreen, true, double.NaN, 0));
        DockPanel.SetDock(brand, Dock.Top);
        sidebar.Children.Add(brand);

        var menu = new StackPanel { Margin = new Thickness(14, 0, 14, 0) };
        if (IsAdmin)
        {
            AddAdminMenu(menu);
        }
        else
        {
            menu.Children.Add(Text("ÁREA DO PROFESSOR", 10, Muted, true, double.NaN, 12));
            menu.Children.Add(NavButton("▦", "Visão geral", "dashboard"));
            menu.Children.Add(NavButton("▣", "Material disponível", "catalog"));
            menu.Children.Add(NavButton("☷", "As minhas requisições", "requests"));
            menu.Children.Add(NavButton("◷", "Histórico", "history"));
        }
        DockPanel.SetDock(menu, Dock.Top);
        sidebar.Children.Add(menu);

        var bottom = new StackPanel { Margin = new Thickness(14, 0, 14, 18), VerticalAlignment = VerticalAlignment.Bottom };
        var help = new Border { Background = MidGreen, CornerRadius = new CornerRadius(10), Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 16) };
        var helpStack = new StackPanel();
        helpStack.Children.Add(Text("ⓘ  Estamos aqui para ajudar.", 12, DarkGreen, true, double.NaN, 8));
        helpStack.Children.Add(Text("Fale com o responsável pelo material da sua escola.", 11, Brush("#315F3D"), false));
        helpStack.Children.Add(Text("Contactar responsável  ↗", 11, DarkGreen, true, double.NaN, 0));
        help.Child = helpStack;
        if (!IsAdmin) bottom.Children.Add(help);
        var logout = new Button { Content = "↪  Terminar sessão", HorizontalContentAlignment = HorizontalAlignment.Left, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Muted, Padding = new Thickness(8) };
        logout.Click += (_, _) => Logout();
        bottom.Children.Add(logout);
        DockPanel.SetDock(bottom, Dock.Bottom);
        sidebar.Children.Add(bottom);
        Grid.SetColumn(sidebar, 0);
        shell.Children.Add(sidebar);

        var right = new Grid();
        right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(76) });
        right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var top = new Grid { Background = Brushes.White, Margin = new Thickness(0, 0, 0, 1) };
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var crumb = Text("Área pessoal   /   SRGMEE", 12, Muted, false);
        crumb.Margin = new Thickness(36, 0, 0, 0);
        crumb.VerticalAlignment = VerticalAlignment.Center;
        top.Children.Add(crumb);
        var bell = Text("♧", 18, Muted, false);
        bell.Margin = new Thickness(18);
        bell.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(bell, 1);
        top.Children.Add(bell);
        var profile = new StackPanel { Margin = new Thickness(8, 0, 28, 0), VerticalAlignment = VerticalAlignment.Center };
        profile.Children.Add(Text(_user?.Nome ?? "", 12, DarkGreen, true));
        profile.Children.Add(Text(_user?.PerfilDescricao ?? "", 10, Muted, false));
        Grid.SetColumn(profile, 2);
        top.Children.Add(profile);
        Grid.SetRow(top, 0);
        right.Children.Add(top);

        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Background = Brush("#F8FBF8") };
        _pageHost = new Grid { Margin = new Thickness(36, 28, 36, 28) };
        scroll.Content = _pageHost;
        Grid.SetRow(scroll, 1);
        right.Children.Add(scroll);
        Grid.SetColumn(right, 1);
        shell.Children.Add(right);
        return shell;
    }

    /// <summary>Lê os dados atualizados do MySQL e mostra a página pedida.</summary>
    private async void ShowPage(string page)
    {
        if (_pageHost is null || _database is null || _user is null) return;
        _pageHost.Children.Clear();
        _pageHost.Children.Add(Text("A carregar…", 13, Muted, false));
        try
        {
            if (page.StartsWith("admin-"))
            {
                await LoadAdminDataAsync(page);
            }
            else
            {
                var equipmentTask = new EquipamentoRepositorio(_database).ListarCatalogoAsync();
                var requestsTask = new RequisicaoRepositorio(_database).ListarDoProfessorAsync(_user.Id);
                _equipment = await equipmentTask;
                _requests = await requestsTask;
            }
        }
        catch (Exception ex)
        {
            _pageHost.Children.Clear();
            _pageHost.Children.Add(PanelCard("Não foi possível carregar os dados", new UIElement[]
            {
                Text(FriendlyError(ex), 12, ErrorText, false, double.NaN, 8),
                SecondaryButton("Tentar novamente", () => ShowPage(page))
            }));
            return;
        }
        RenderPage(page);
    }

    private void RenderPage(string page)
    {
        if (_pageHost is null) return;
        _pageHost.Children.Clear();
        _pageHost.Children.Add(page switch
        {
            "catalog" => BuildCatalog(),
            "new-request" => BuildNewRequest(),
            "requests" => BuildRequests(false),
            "history" => BuildRequests(true),
            _ when page.StartsWith("admin-") => BuildAdminPage(page),
            _ => BuildDashboard()
        });
    }

    private UIElement BuildDashboard()
    {
        var root = new StackPanel();
        var heading = new Grid { Margin = new Thickness(0, 0, 0, 22) };
        heading.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        heading.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var intro = new StackPanel();
        intro.Children.Add(Text("O que precisa para a próxima aula?", 27, MainText, true));
        intro.Children.Add(Text($"Olá, {_user?.PrimeiroNome}. Escolha o material e acompanhe os seus pedidos.", 13, Muted, false));
        heading.Children.Add(intro);
        var newRequest = PrimaryButton("Nova requisição  +");
        newRequest.VerticalAlignment = VerticalAlignment.Center;
        newRequest.Click += (_, _) => { _selected = null; RenderPage("new-request"); };
        Grid.SetColumn(newRequest, 1);
        heading.Children.Add(newRequest);
        root.Children.Add(heading);

        var stats = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 24) };
        var available = _equipment.Sum(e => e.Disponivel);
        var inUse = _requests.Count(r => r.Estado == EstadoRequisicao.Entregue);
        var pending = _requests.Count(r => r.Estado is EstadoRequisicao.Pendente or EstadoRequisicao.EmAnalise);
        stats.Children.Add(StatCard("▣", available.ToString("00"), "Equipamentos disponíveis", "Consulte o catálogo da escola"));
        stats.Children.Add(StatCard("☷", inUse.ToString("00"), inUse == 1 ? "Requisição ativa" : "Requisições ativas", "Material em utilização"));
        stats.Children.Add(StatCard("◷", pending.ToString("00"), pending == 1 ? "Pedido pendente" : "Pedidos pendentes", "A aguardar aprovação"));
        root.Children.Add(stats);

        var columns = new Grid();
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var catalog = new StackPanel { Margin = new Thickness(0, 0, 18, 0) };
        catalog.Children.Add(Text("Material disponível", 20, MainText, true, double.NaN, 12));
        var quickSearch = Input("Pesquisar por nome ou código de barras");
        quickSearch.Height = 38;
        quickSearch.Margin = new Thickness(0);
        quickSearch.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            RenderPage("catalog");
            if (_searchBox is null) return;
            _searchBox.Text = ValueOf(quickSearch);
            _searchBox.Foreground = MainText;
            RefreshCatalogList();
        };
        catalog.Children.Add(quickSearch);
        var equipmentGrid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 12, 0, 0) };
        foreach (var item in _equipment.Where(e => e.Disponivel > 0).Take(4)) equipmentGrid.Children.Add(EquipmentCard(item));
        if (equipmentGrid.Children.Count == 0) catalog.Children.Add(Text("Não há equipamento disponível neste momento.", 12, Muted, false, double.NaN, 0));
        catalog.Children.Add(equipmentGrid);
        columns.Children.Add(catalog);

        var requests = new StackPanel();
        Grid.SetColumn(requests, 1);
        var myRequests = new List<UIElement> { Text("Acompanhe cada etapa da requisição.", 12, Muted, false, double.NaN, 14) };
        foreach (var r in _requests.Where(r => r.Estado.EstaAtiva()).Take(3))
        {
            var (bg, fg) = StatusColors(r);
            var when = r.Estado == EstadoRequisicao.Entregue
                ? "Devolver até " + FormatDate(r.DataPrevistaDevolucao)
                : "Pedido a " + FormatDate(r.DataCriacao);
            myRequests.Add(StatusLine(StatusLabel(r), r.DescricaoItens, when, bg, fg));
        }
        if (myRequests.Count == 1) myRequests.Add(Text("Ainda não tem pedidos ativos.", 12, Muted, false, double.NaN, 8));
        myRequests.Add(SecondaryButton("Ver as minhas requisições", () => RenderPage("requests")));
        requests.Children.Add(PanelCard("Os seus pedidos", myRequests));
        columns.Children.Add(requests);
        root.Children.Add(columns);
        root.Children.Add(PanelCard("Pedir. Aprovar. Utilizar.", new UIElement[] { Text("O professor cria o pedido, o administrador valida e o equipamento é levantado após aprovação.", 12, Brush("#315F3D"), false) }, MidGreen));
        return root;
    }

    private UIElement BuildNewRequest()
    {
        var root = new StackPanel();
        var back = new Button { Content = "←  Voltar ao material disponível", Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Muted, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(0), Margin = new Thickness(0, 0, 0, 10) };
        back.Click += (_, _) => RenderPage("catalog");
        root.Children.Add(back);
        root.Children.Add(Text("Nova requisição", 28, DarkGreen, true, double.NaN, 4));
        root.Children.Add(Text("Prepare a sua aula. Indique o material e o período de utilização.", 13, Muted, false, double.NaN, 20));
        root.Children.Add(StepCard());
        var layout = new Grid { Margin = new Thickness(0, 18, 0, 0) };
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var form = new StackPanel { Margin = new Thickness(0, 0, 18, 0) };
        _quantity = 1;
        _locationBox = Input("Sala 12 · Bloco B");
        _pickupPicker = DateField(DateTime.Today);
        _returnPicker = DateField(DateTime.Today.AddDays(1));
        _purposeBox = Input("Indique a finalidade da requisição");
        _notesBox = Input("Acessórios ou indicações adicionais");
        form.Children.Add(PanelCard("Dados de utilização", new UIElement[]
        {
            FieldLabel("Professor responsável"), ReadOnlyField(_user?.Nome ?? ""),
            FieldLabel("Local de utilização *"), _locationBox,
            FieldLabel("Recolha *"), _pickupPicker,
            FieldLabel("Devolução *"), _returnPicker,
            FieldLabel("Finalidade *"), _purposeBox,
            FieldLabel("Material selecionado"), SelectedEquipmentRow(),
            FieldLabel("Observações (opcional)"), _notesBox
        }));
        layout.Children.Add(form);
        var summary = new StackPanel();
        Grid.SetColumn(summary, 1);
        summary.Children.Add(PanelCard("Resumo do pedido", new UIElement[]
        {
            Pill("Por submeter", LightGreen, DarkGreen),
            Text("Equipamento", 11, Muted, false, double.NaN, 3),
            _summaryEquipment = Text("", 12, DarkGreen, true, double.NaN, 12),
            Text("Recolha", 11, Muted, false, double.NaN, 3),
            _summaryPickup = Text("", 12, DarkGreen, true, double.NaN, 12),
            Text("Devolução", 11, Muted, false, double.NaN, 3),
            _summaryReturn = Text("", 12, DarkGreen, true, double.NaN, 12),
            Text("Local de utilização", 11, Muted, false, double.NaN, 3),
            _summaryLocation = Text("", 12, DarkGreen, true, double.NaN, 14),
            PanelCard("ⓘ  Validação", new UIElement[] { Text("A disponibilidade e a atribuição do equipamento são confirmadas por um administrador.", 11, Brush("#315F3D"), false) }, SoftGreen),
            _submitButton = PrimaryButtonWithAction("Enviar pedido para aprovação", () => _ = SubmitRequestAsync())
        }));
        _locationBox.TextChanged += (_, _) => UpdateSummary();
        _pickupPicker.SelectedDateChanged += (_, _) => UpdateSummary();
        _returnPicker.SelectedDateChanged += (_, _) => UpdateSummary();
        UpdateSummary();
        layout.Children.Add(summary);
        root.Children.Add(layout);
        return root;
    }

    private UIElement BuildCatalog()
    {
        var root = new StackPanel();
        root.Children.Add(Text("Material disponível", 28, DarkGreen, true, double.NaN, 6));
        root.Children.Add(Text("Consulte o equipamento disponível para requisição.", 13, Muted, false, double.NaN, 18));
        _searchBox = Input("Pesquisar por nome ou código");
        _searchBox.Margin = new Thickness(0, 0, 0, 16);
        _searchBox.TextChanged += (_, _) => RefreshCatalogList();
        root.Children.Add(_searchBox);
        var list = new StackPanel { Name = "CatalogList" };
        foreach (var item in _equipment) list.Children.Add(EquipmentCard(item));
        if (_equipment.Count == 0) list.Children.Add(Text("O catálogo ainda não tem equipamentos.", 12, Muted, false));
        root.Children.Add(list);
        return root;
    }

    private void RefreshCatalogList()
    {
        if (_searchBox is null || _pageHost is null) return;
        // A pesquisa é aplicada na próxima reconstrução da página, mantendo a navegação simples.
        var query = ValueOf(_searchBox);
        var list = _pageHost.Children.OfType<StackPanel>().FirstOrDefault();
        if (list is null || list.Children.Count < 3) return;
        var panel = list.Children.OfType<StackPanel>().LastOrDefault();
        if (panel is null) return;
        panel.Children.Clear();
        foreach (var item in _equipment.Where(x => x.Nome.Contains(query, StringComparison.OrdinalIgnoreCase)
                                                || x.Codigo.Contains(query, StringComparison.OrdinalIgnoreCase)
                                                || x.Categoria.Contains(query, StringComparison.OrdinalIgnoreCase)
                                                || x.CodigoBarras == query))
            panel.Children.Add(EquipmentCard(item));
        if (panel.Children.Count == 0) panel.Children.Add(Text("Nenhum equipamento corresponde à pesquisa.", 12, Muted, false));
    }

    private UIElement BuildRequests(bool history)
    {
        var root = new StackPanel();
        root.Children.Add(Text(history ? "Histórico" : "As minhas requisições", 28, DarkGreen, true, double.NaN, 6));
        root.Children.Add(Text(history ? "Consulte os movimentos associados às suas requisições." : "Acompanhe o estado dos seus pedidos.", 13, Muted, false, double.NaN, 20));
        var shown = history ? _requests.Where(r => !r.Estado.EstaAtiva()) : _requests.Where(r => r.Estado.EstaAtiva());
        foreach (var request in shown)
        {
            var (bg, fg) = StatusColors(request);
            var details = new List<UIElement>
            {
                Text(request.DescricaoItens, 14, MainText, true, double.NaN, 6),
                Pill(StatusLabel(request), bg, fg),
                Text("Finalidade: " + request.Finalidade, 12, Muted, false, double.NaN, 2)
            };
            if (request.LocalUtilizacao is not null) details.Add(Text("Local: " + request.LocalUtilizacao, 12, Muted, false, double.NaN, 2));
            details.Add(Text("Pedido a " + FormatDate(request.DataCriacao), 12, Muted, false, double.NaN, 2));
            if (request.DataRecolha is { } pickup) details.Add(Text("Recolha: " + FormatDate(pickup), 12, Muted, false, double.NaN, 2));
            if (request.MotivoRecusa is not null) details.Add(Text("Motivo da recusa: " + request.MotivoRecusa, 12, ErrorText, false, double.NaN, 2));
            details.Add(Text(request.DataDevolucao is { } returned
                ? "Devolvido a " + FormatDate(returned)
                : "Data prevista de devolução: " + FormatDate(request.DataPrevistaDevolucao), 12, Muted, false));
            root.Children.Add(PanelCard(request.Numero, details));
        }
        if (!shown.Any())
            root.Children.Add(Text(history ? "Ainda não há requisições terminadas." : "Não tem requisições ativas.", 12, Muted, false));
        return root;
    }

    private async Task SubmitRequestAsync()
    {
        if (_database is null || _user is null || _submitButton is null) return;

        var purpose = _purposeBox is null ? "" : ValueOf(_purposeBox);
        var location = _locationBox is null ? "" : ValueOf(_locationBox);
        var pickup = _pickupPicker?.SelectedDate;
        var returnDate = _returnPicker?.SelectedDate;

        string? problem = null;
        if (_selected is null) problem = "Escolha o material a requisitar.";
        else if (string.IsNullOrWhiteSpace(location)) problem = "Indique o local de utilização.";
        else if (pickup is null) problem = "Indique a data de recolha.";
        else if (returnDate is null) problem = "Indique a data de devolução.";
        else if (returnDate < pickup) problem = "A devolução não pode ser antes da recolha.";
        else if (string.IsNullOrWhiteSpace(purpose)) problem = "Indique a finalidade da requisição.";
        if (problem is not null)
        {
            MessageBox.Show(problem, "Dados em falta", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _submitButton.IsEnabled = false;
        _submitButton.Content = "A enviar…";
        try
        {
            var number = await new RequisicaoRepositorio(_database).CriarAsync(new NovaRequisicao(
                _user.Id,
                purpose,
                location,
                _notesBox is null ? null : ValueOf(_notesBox),
                pickup,
                returnDate!.Value,
                [new ItemPedido(_selected!.Id, _quantity)]));

            MessageBox.Show($"Pedido {number} enviado para aprovação.", "Pedido criado", MessageBoxButton.OK, MessageBoxImage.Information);
            _selected = null;
            ShowPage("requests");
        }
        catch (Exception ex)
        {
            MessageBox.Show(FriendlyError(ex), "Não foi possível criar o pedido", MessageBoxButton.OK, MessageBoxImage.Warning);
            _submitButton.IsEnabled = true;
            _submitButton.Content = "Enviar pedido para aprovação";
        }
    }

    private void UpdateSummary()
    {
        if (_summaryEquipment is not null)
            _summaryEquipment.Text = _selected is null ? "Nenhum material selecionado" : $"{_quantity} × {_selected.Nome}";
        if (_summaryPickup is not null) _summaryPickup.Text = _pickupPicker?.SelectedDate is { } p ? FormatDate(p) : "Por definir";
        if (_summaryReturn is not null) _summaryReturn.Text = _returnPicker?.SelectedDate is { } d ? FormatDate(d) : "Por definir";
        if (_summaryLocation is not null)
        {
            var location = _locationBox is null ? "" : ValueOf(_locationBox);
            _summaryLocation.Text = location.Length > 0 ? location : "Por definir";
        }
        if (_quantityText is not null) _quantityText.Text = _quantity.ToString();
        if (_availabilityText is not null)
            _availabilityText.Text = _selected is null ? "" : $"{_selected.Categoria} · {_selected.Disponivel} unidades disponíveis";
    }

    private static string StatusLabel(RequisicaoResumo r) =>
        r.EmAtraso ? "Devolução em atraso" : r.Estado.Descricao();

    private static (Brush Background, Brush Foreground) StatusColors(RequisicaoResumo r) => r.EmAtraso
        ? (Brush("#FDE8E8"), ErrorText)
        : r.Estado switch
        {
            EstadoRequisicao.Pendente or EstadoRequisicao.EmAnalise => (Brush("#FFF4D9"), Brush("#8A5A00")),
            EstadoRequisicao.Recusada => (Brush("#FDE8E8"), ErrorText),
            EstadoRequisicao.Devolvida => (Brush("#EEF2F6"), Muted),
            _ => (LightGreen, DarkGreen)
        };

    private static readonly System.Globalization.CultureInfo Portuguese = new("pt-PT");
    private static string FormatDate(DateTime date) => date.ToString("dd MMM yyyy", Portuguese);

    private Button NavButton(string icon, string label, string page)
    {
        var button = new Button
        {
            Content = icon + "   " + label,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Height = 42,
            Padding = new Thickness(12, 0, 8, 0),
            Margin = new Thickness(0, 3, 0, 3),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = Muted,
            FontSize = 12,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        button.Click += (_, _) => ShowPage(page);
        return button;
    }

    private UIElement BrandMark()
    {
        var mark = new Border { Width = 34, Height = 34, Background = Green, CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 10, 0), Child = Text("▣", 18, Brushes.White, true) };
        return mark;
    }

    private UIElement StatCard(string icon, string value, string title, string subtitle)
    {
        return PanelCard("", new UIElement[]
        {
            new StackPanel { Orientation = Orientation.Horizontal, Children = { new Border { Width=42, Height=42, Background=LightGreen, CornerRadius=new CornerRadius(9), Child=Text(icon,19,Green,true), Margin=new Thickness(0,0,14,0) }, new StackPanel { Children={ Text(value,27,MainText,true), Text(title,12,DarkGreen,true), Text(subtitle,10,Muted,false) } } } }
        });
    }

    private UIElement EquipmentCard(Equipamento item)
    {
        var card = new Border { Background = Brushes.White, BorderBrush = BorderBrush, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(16), Margin = new Thickness(0, 0, 12, 12) };
        var stack = new StackPanel();
        var hasStock = item.Disponivel > 0;
        stack.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { new Border { Width=40, Height=40, Background=LightGreen, CornerRadius=new CornerRadius(8), Child=Text("▣",18,Green,true), Margin=new Thickness(0,0,10,0) }, hasStock ? Pill(item.Disponivel + " disponíveis", LightGreen, DarkGreen) : Pill("Esgotado", Brush("#FDE8E8"), ErrorText) } });
        stack.Children.Add(Text(item.Nome, 13, MainText, true, double.NaN, 3));
        stack.Children.Add(Text(item.Categoria + " · " + item.Codigo, 10, Muted, false, double.NaN, 10));
        var request = SecondaryButton("Requisitar material  →", () => { _selected = item; RenderPage("new-request"); });
        request.IsEnabled = hasStock;
        stack.Children.Add(request);
        card.Child = stack;
        return card;
    }

    private UIElement SelectedEquipmentRow()
    {
        var row = new Grid { Background = SoftGreen, Margin = new Thickness(0, 4, 0, 14) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var info = new StackPanel { Margin = new Thickness(12) };
        var options = _equipment.Where(e => e.Disponivel > 0).ToList();
        if (_selected is not null && options.All(e => e.Id != _selected.Id)) _selected = null;
        _equipmentCombo = new ComboBox
        {
            ItemsSource = options,
            DisplayMemberPath = nameof(Equipamento.Nome),
            SelectedItem = _selected is null ? null : options.First(e => e.Id == _selected.Id),
            Height = 32,
            FontSize = 12,
            Margin = new Thickness(0, 0, 0, 4)
        };
        _equipmentCombo.SelectionChanged += (_, _) =>
        {
            _selected = _equipmentCombo.SelectedItem as Equipamento;
            _quantity = 1;
            UpdateSummary();
        };
        info.Children.Add(_equipmentCombo);
        info.Children.Add(_availabilityText = Text("", 10, Muted, false));
        row.Children.Add(info);
        var qty = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8) };
        var minus = SecondaryButton("−", () => { _quantity = Math.Max(1, _quantity - 1); UpdateSummary(); });
        var plus = SecondaryButton("+", () => { _quantity = Math.Min(_selected?.Disponivel ?? 1, _quantity + 1); UpdateSummary(); });
        qty.Children.Add(minus);
        _quantityText = Text(_quantity.ToString(), 13, DarkGreen, true);
        _quantityText.Margin = new Thickness(10, 8, 10, 0);
        qty.Children.Add(_quantityText);
        qty.Children.Add(plus);
        Grid.SetColumn(qty, 1);
        row.Children.Add(qty);
        return row;
    }

    private UIElement StepCard()
    {
        var grid = new Grid { Background = Brushes.White, Margin = new Thickness(0, 4, 0, 4) };
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        for (var i = 0; i < 3; i++)
        {
            var step = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14, 10, 6, 10) };
            step.Children.Add(new Border { Width=28, Height=28, CornerRadius=new CornerRadius(14), Background=i==0?Green:LightGreen, Child=Text((i+1).ToString(),12,i==0?Brushes.White:DarkGreen,true), Margin=new Thickness(0,0,8,0) });
            step.Children.Add(new StackPanel { Children={ Text(new[]{"Pedido","Aprovação","Recolha"}[i],12,DarkGreen,true), Text(new[]{"Preencha os dados","Validação do administrador","Levante o equipamento"}[i],10,Muted,false) } });
            Grid.SetColumn(step, i);
            grid.Children.Add(step);
        }
        return new Border { BorderBrush=BorderBrush, BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(10), Child=grid };
    }

    private UIElement StatusLine(string status, string title, string date, Brush bg, Brush fg)
    {
        var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
        stack.Children.Add(Pill(status, bg, fg));
        stack.Children.Add(Text(title, 12, MainText, true, double.NaN, 3));
        stack.Children.Add(Text(date, 11, Muted, false));
        return stack;
    }

    private UIElement PanelCard(string title, IEnumerable<UIElement> children, Brush? background = null)
    {
        var stack = new StackPanel();
        if (!string.IsNullOrWhiteSpace(title)) stack.Children.Add(Text(title, 17, DarkGreen, true, double.NaN, 14));
        foreach (var child in children) stack.Children.Add(child);
        return new Border { Background=background ?? Brushes.White, BorderBrush=background is null?BorderBrush:Brushes.Transparent, BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(11), Padding=new Thickness(20), Margin=new Thickness(0,0,0,16), Child=stack };
    }

    private UIElement Pill(string text, Brush background, Brush foreground)
    {
        return new Border { Background=background, CornerRadius=new CornerRadius(12), Padding=new Thickness(10,5,10,5), Margin=new Thickness(0,0,0,10), HorizontalAlignment=HorizontalAlignment.Left, Child=Text(text,10,foreground,true) };
    }

    private UIElement FieldLabel(string label) => Text(label, 12, DarkGreen, true, double.NaN, 6);
    /// <summary>
    /// Caixa de texto com texto de exemplo (placeholder) em cinzento, que desaparece
    /// quando o utilizador clica. Use ValueOf() para ler o valor real.
    /// </summary>
    private TextBox Input(string placeholder)
    {
        var box = new TextBox { Text=placeholder, Tag=placeholder, Height=40, Padding=new Thickness(12,9,12,9), BorderBrush=BorderBrush, BorderThickness=new Thickness(1), Background=Brushes.White, Foreground=PlaceholderText, Margin=new Thickness(0,0,0,14), FontSize=12 };
        box.GotFocus += (_, _) => { if (box.Foreground == PlaceholderText) { box.Text = ""; box.Foreground = MainText; } };
        box.LostFocus += (_, _) => { if (string.IsNullOrWhiteSpace(box.Text)) { box.Foreground = PlaceholderText; box.Text = placeholder; } };
        return box;
    }
    private static string ValueOf(TextBox box) => box.Foreground == PlaceholderText ? "" : box.Text.Trim();
    private static DatePicker DateField(DateTime initial) => new() { SelectedDate=initial, DisplayDateStart=DateTime.Today, Height=40, Padding=new Thickness(8,6,8,6), BorderBrush=BorderBrush, Margin=new Thickness(0,0,0,14), FontSize=12, SelectedDateFormat=DatePickerFormat.Short };
    private UIElement ReadOnlyField(string value) => new Border { Height=40, Background=Brush("#F8FBF8"), BorderBrush=BorderBrush, BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(6), Padding=new Thickness(12,10,12,10), Margin=new Thickness(0,0,0,14), Child=Text(value,12,MainText,false) };
    private UIElement SecondaryButton(string label, Action action)
    {
        var button = new Button { Content=label, Background=Brushes.White, Foreground=DarkGreen, BorderBrush=BorderBrush, BorderThickness=new Thickness(1), Padding=new Thickness(12,8,12,8), Margin=new Thickness(0,8,0,0), Cursor=System.Windows.Input.Cursors.Hand };
        button.Click += (_, _) => action();
        return button;
    }
    private Button PrimaryButton(string label)
    {
        return new Button { Content=label, Background=Green, Foreground=Brushes.White, BorderThickness=new Thickness(0), Padding=new Thickness(18,11,18,11), FontWeight=FontWeights.SemiBold, Cursor=System.Windows.Input.Cursors.Hand };
    }
    private Button PrimaryButtonWithAction(string label, Action action)
    {
        var button=PrimaryButton(label);
        button.Margin=new Thickness(0,10,0,0);
        button.Click += (_,_)=>action();
        return button;
    }
    private static TextBlock Text(string text, double size, Brush foreground, bool bold=false, double maxWidth=double.PositiveInfinity, double bottom=0)
    {
        var block = new TextBlock { Text=text, FontSize=size, Foreground=foreground, FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal, TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,0,0,bottom), VerticalAlignment=VerticalAlignment.Center };
        if (!double.IsNaN(maxWidth) && !double.IsPositiveInfinity(maxWidth)) block.MaxWidth=maxWidth;
        return block;
    }
    private static Brush Brush(string hex) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
}

