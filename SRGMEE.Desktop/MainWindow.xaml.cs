using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;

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
    private readonly ObservableCollection<Equipment> _equipment =
    [
        new("EQ-001", "Portátil Lenovo ThinkPad E14", "Portáteis", 18),
        new("EQ-025", "Tablet Samsung Galaxy Tab A9", "Tablets", 12),
        new("EQ-045", "Projetor Epson EB-W06", "Projetores", 6),
        new("EQ-053", "Auscultadores Logitech H390", "Áudio", 15)
    ];
    private readonly ObservableCollection<RequestRecord> _requests =
    [
        new("REQ-2026-0142", "Portátil Lenovo ThinkPad E14", "Em utilização", "08/12/2026"),
        new("REQ-2026-0156", "Projetor Epson EB-W06", "Pendente", "04/12/2026")
    ];

    private Grid? _pageHost;
    private TextBox? _searchBox;
    private TextBox? _purposeBox;
    private TextBox? _notesBox;
    private int _quantity = 1;

    public MainWindow()
    {
        InitializeComponent();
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
        enter.Click += (_, _) => ShowApplication();
        form.Children.Add(enter);
        form.Children.Add(Text("Modo de demonstração: o início de sessão ainda não está ligado à base de dados.", 11, Muted, false));
        var holder = new Grid();
        holder.Children.Add(form);
        Grid.SetColumn(holder, 1);
        root.Children.Add(holder);
        return root;
    }

    private void ShowApplication()
    {
        RootHost.Children.Clear();
        RootHost.Children.Add(BuildShell());
        ShowPage("dashboard");
    }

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
        menu.Children.Add(Text("ÁREA DO PROFESSOR", 10, Muted, true, double.NaN, 12));
        menu.Children.Add(NavButton("▦", "Visão geral", "dashboard"));
        menu.Children.Add(NavButton("▣", "Material disponível", "catalog"));
        menu.Children.Add(NavButton("☷", "As minhas requisições", "requests"));
        menu.Children.Add(NavButton("◷", "Histórico", "history"));
        DockPanel.SetDock(menu, Dock.Top);
        sidebar.Children.Add(menu);

        var bottom = new StackPanel { Margin = new Thickness(14, 0, 14, 18), VerticalAlignment = VerticalAlignment.Bottom };
        var help = new Border { Background = MidGreen, CornerRadius = new CornerRadius(10), Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 16) };
        var helpStack = new StackPanel();
        helpStack.Children.Add(Text("ⓘ  Estamos aqui para ajudar.", 12, DarkGreen, true, double.NaN, 8));
        helpStack.Children.Add(Text("Fale com o responsável pelo material da sua escola.", 11, Brush("#315F3D"), false));
        helpStack.Children.Add(Text("Contactar responsável  ↗", 11, DarkGreen, true, double.NaN, 0));
        help.Child = helpStack;
        bottom.Children.Add(help);
        var logout = new Button { Content = "↪  Terminar sessão", HorizontalContentAlignment = HorizontalAlignment.Left, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Muted, Padding = new Thickness(8) };
        logout.Click += (_, _) => { RootHost.Children.Clear(); RootHost.Children.Add(BuildLogin()); };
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
        profile.Children.Add(Text("Mariana Silva", 12, DarkGreen, true));
        profile.Children.Add(Text("Professora", 10, Muted, false));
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

    private void ShowPage(string page)
    {
        if (_pageHost is null) return;
        _pageHost.Children.Clear();
        _pageHost.Children.Add(page switch
        {
            "catalog" => BuildCatalog(),
            "new-request" => BuildNewRequest(),
            "requests" => BuildRequests(false),
            "history" => BuildRequests(true),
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
        intro.Children.Add(Text("Olá, Mariana. Escolha o material e acompanhe os seus pedidos.", 13, Muted, false));
        heading.Children.Add(intro);
        var newRequest = PrimaryButton("Nova requisição  +");
        newRequest.VerticalAlignment = VerticalAlignment.Center;
        newRequest.Click += (_, _) => ShowPage("new-request");
        Grid.SetColumn(newRequest, 1);
        heading.Children.Add(newRequest);
        root.Children.Add(heading);

        var stats = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 24) };
        stats.Children.Add(StatCard("▣", "128", "Equipamentos disponíveis", "Consulte o catálogo da escola"));
        stats.Children.Add(StatCard("☷", "02", "Requisições ativas", "Material em utilização"));
        stats.Children.Add(StatCard("◷", "01", "Pedido pendente", "A aguardar aprovação"));
        root.Children.Add(stats);

        var columns = new Grid();
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var catalog = new StackPanel { Margin = new Thickness(0, 0, 18, 0) };
        catalog.Children.Add(Text("Material disponível", 20, MainText, true, double.NaN, 12));
        catalog.Children.Add(new TextBox { Height = 38, Padding = new Thickness(12, 8, 12, 8), BorderBrush = BorderBrush, BorderThickness = new Thickness(1), Background = Brushes.White, Text = "Pesquisar por nome ou código de barras" });
        var equipmentGrid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 12, 0, 0) };
        foreach (var item in _equipment) equipmentGrid.Children.Add(EquipmentCard(item));
        catalog.Children.Add(equipmentGrid);
        columns.Children.Add(catalog);

        var requests = new StackPanel();
        Grid.SetColumn(requests, 1);
        requests.Children.Add(PanelCard("Os seus pedidos", new UIElement[]
        {
            Text("Acompanhe cada etapa da requisição.", 12, Muted, false, double.NaN, 14),
            StatusLine("Em utilização", "Portátil Lenovo ThinkPad E14", "Devolver até 08 dez. 2026", LightGreen, DarkGreen),
            StatusLine("Pendente", "Projetor Epson EB-W06", "Pedido a 04 dez. 2026", Brush("#FFF4D9"), Brush("#8A5A00")),
            SecondaryButton("Ver as minhas requisições", () => ShowPage("requests"))
        }));
        columns.Children.Add(requests);
        root.Children.Add(columns);
        root.Children.Add(PanelCard("Pedir. Aprovar. Utilizar.", new UIElement[] { Text("O professor cria o pedido, o administrador valida e o equipamento é levantado após aprovação.", 12, Brush("#315F3D"), false) }, MidGreen));
        return root;
    }

    private UIElement BuildNewRequest()
    {
        var root = new StackPanel();
        var back = new Button { Content = "←  Voltar ao material disponível", Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Muted, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(0), Margin = new Thickness(0, 0, 0, 10) };
        back.Click += (_, _) => ShowPage("catalog");
        root.Children.Add(back);
        root.Children.Add(Text("Nova requisição", 28, DarkGreen, true, double.NaN, 4));
        root.Children.Add(Text("Prepare a sua aula. Indique o material e o período de utilização.", 13, Muted, false, double.NaN, 20));
        root.Children.Add(StepCard());
        var layout = new Grid { Margin = new Thickness(0, 18, 0, 0) };
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var form = new StackPanel { Margin = new Thickness(0, 0, 18, 0) };
        form.Children.Add(PanelCard("Dados de utilização", new UIElement[]
        {
            FieldLabel("Professor responsável"), ReadOnlyField("Mariana Silva"),
            FieldLabel("Local de utilização *"), Input("Sala 12 · Bloco B"),
            FieldLabel("Recolha *"), Input("07/12/2026 · 09:00"),
            FieldLabel("Devolução *"), Input("08/12/2026 · 17:00"),
            FieldLabel("Finalidade *"), _purposeBox = Input("Indique a finalidade da requisição"),
            FieldLabel("Material selecionado"), SelectedEquipmentRow(),
            FieldLabel("Observações (opcional)"), _notesBox = Input("Acessórios ou indicações adicionais")
        }));
        layout.Children.Add(form);
        var summary = new StackPanel();
        Grid.SetColumn(summary, 1);
        summary.Children.Add(PanelCard("Resumo do pedido", new UIElement[]
        {
            Pill("Por submeter", LightGreen, DarkGreen),
            Text("Equipamento", 11, Muted, false, double.NaN, 3),
            Text("1 × Lenovo ThinkPad E14", 12, DarkGreen, true, double.NaN, 12),
            Text("Recolha", 11, Muted, false, double.NaN, 3),
            Text("07 dez. 2026 · 09:00", 12, DarkGreen, true, double.NaN, 12),
            Text("Devolução", 11, Muted, false, double.NaN, 3),
            Text("08 dez. 2026 · 17:00", 12, DarkGreen, true, double.NaN, 12),
            Text("Local de utilização", 11, Muted, false, double.NaN, 3),
            Text("Sala 12 · Bloco B", 12, DarkGreen, true, double.NaN, 14),
            PanelCard("ⓘ  Validação", new UIElement[] { Text("A disponibilidade e a atribuição do equipamento são confirmadas por um administrador.", 11, Brush("#315F3D"), false) }, SoftGreen),
            PrimaryButtonWithAction("Enviar pedido para aprovação", SubmitRequest)
        }));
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
        root.Children.Add(list);
        return root;
    }

    private void RefreshCatalogList()
    {
        if (_searchBox is null || _pageHost is null) return;
        // A pesquisa é aplicada na próxima reconstrução da página, mantendo a navegação simples.
        var query = _searchBox.Text.Trim();
        var list = _pageHost.Children.OfType<StackPanel>().FirstOrDefault();
        if (list is null || list.Children.Count < 3) return;
        var panel = list.Children.OfType<StackPanel>().LastOrDefault();
        if (panel is null) return;
        panel.Children.Clear();
        foreach (var item in _equipment.Where(x => x.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || x.Code.Contains(query, StringComparison.OrdinalIgnoreCase)))
            panel.Children.Add(EquipmentCard(item));
    }

    private UIElement BuildRequests(bool history)
    {
        var root = new StackPanel();
        root.Children.Add(Text(history ? "Histórico" : "As minhas requisições", 28, DarkGreen, true, double.NaN, 6));
        root.Children.Add(Text(history ? "Consulte os movimentos associados às suas requisições." : "Acompanhe o estado dos seus pedidos.", 13, Muted, false, double.NaN, 20));
        foreach (var request in _requests)
            root.Children.Add(PanelCard(request.Code, new UIElement[]
            {
                Text(request.Equipment, 14, MainText, true, double.NaN, 6),
                Pill(request.Status, request.Status == "Pendente" ? Brush("#FFF4D9") : LightGreen, request.Status == "Pendente" ? Brush("#8A5A00") : DarkGreen),
                Text("Data prevista de devolução: " + request.ReturnDate, 12, Muted, false)
            }));
        return root;
    }

    private void SubmitRequest()
    {
        if (_purposeBox is null || string.IsNullOrWhiteSpace(_purposeBox.Text) || _purposeBox.Text == "Indique a finalidade da requisição")
        {
            MessageBox.Show("Indique a finalidade da requisição.", "Dados em falta", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var code = "REQ-" + DateTime.Now.ToString("yyyy") + "-" + (_requests.Count + 157).ToString("0000");
        _requests.Insert(0, new RequestRecord(code, "Lenovo ThinkPad E14 × " + _quantity, "Por submeter", "Por definir"));
        MessageBox.Show("Pedido registado nesta demonstração. A gravação na base de dados será integrada numa fase seguinte.", "Pedido criado", MessageBoxButton.OK, MessageBoxImage.Information);
        ShowPage("requests");
    }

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

    private UIElement EquipmentCard(Equipment item)
    {
        var card = new Border { Background = Brushes.White, BorderBrush = BorderBrush, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(16), Margin = new Thickness(0, 0, 12, 12) };
        var stack = new StackPanel();
        stack.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { new Border { Width=40, Height=40, Background=LightGreen, CornerRadius=new CornerRadius(8), Child=Text("▣",18,Green,true), Margin=new Thickness(0,0,10,0) }, Pill(item.Available + " disponíveis", LightGreen, DarkGreen) } });
        stack.Children.Add(Text(item.Name, 13, MainText, true, double.NaN, 3));
        stack.Children.Add(Text(item.Category + " · " + item.Code, 10, Muted, false, double.NaN, 10));
        var request = SecondaryButton("Requisitar material  →", () => ShowPage("new-request"));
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
        info.Children.Add(Text("Lenovo ThinkPad E14", 13, DarkGreen, true));
        info.Children.Add(Text("Portátil · 18 unidades disponíveis", 10, Muted, false));
        row.Children.Add(info);
        var qty = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8) };
        var minus = SecondaryButton("−", () => { _quantity = Math.Max(1, _quantity - 1); });
        var plus = SecondaryButton("+", () => { _quantity++; });
        qty.Children.Add(minus);
        qty.Children.Add(Text(_quantity.ToString(), 13, DarkGreen, true));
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
    private TextBox Input(string placeholder) => new() { Text=placeholder, Height=40, Padding=new Thickness(12,9,12,9), BorderBrush=BorderBrush, BorderThickness=new Thickness(1), Background=Brushes.White, Foreground=MainText, Margin=new Thickness(0,0,0,14), FontSize=12 };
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

public record Equipment(string Code, string Name, string Category, int Available);
public record RequestRecord(string Code, string Equipment, string Status, string ReturnDate);
