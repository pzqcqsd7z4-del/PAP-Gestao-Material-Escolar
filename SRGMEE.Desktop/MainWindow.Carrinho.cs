using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SRGMEE.Data.Modelos;
using SRGMEE.Data.Repositorios;

namespace SRGMEE.Desktop;

/// <summary>
/// Carrinho da requisição e leitor de códigos de barras USB.
///
/// O leitor funciona como um teclado (HID): escreve o código no campo
/// "Leitor de códigos de barras" e carrega em Enter. A aplicação procura o
/// código na base de dados, junta o equipamento ao carrinho (ou aumenta a
/// quantidade) e deixa o campo pronto para a leitura seguinte.
/// </summary>
public partial class MainWindow
{
    private readonly Carrinho _cart = new();

    private TextBox? _scannerBox;
    private TextBlock? _scannerStatus;
    private Border? _scannerFeedback;
    private StackPanel? _cartLines;
    private TextBlock? _cartTotal;
    private ComboBox? _manualCombo;
    private bool _scanning;
    // Leituras feitas enquanto a anterior ainda está a ser procurada na base de dados.
    private readonly Queue<string> _pendingScans = new();

    private static readonly Brush ScanOkBg = Brush("#E4F3E7");
    private static readonly Brush ScanErrorBg = Brush("#FDE8E8");

    private UIElement BuildCartCard()
    {
        // --- Leitor de códigos de barras ---
        _scannerBox = new TextBox
        {
            Height = 46,
            FontSize = 16,
            Padding = new Thickness(12, 10, 12, 10),
            BorderBrush = Green,
            BorderThickness = new Thickness(2),
            Background = Brushes.White,
            Foreground = MainText,
            MaxLength = LeitorCodigoBarras.TamanhoMaximo + 4
        };
        _scannerStatus = Text("", 11, Muted, true, double.NaN, 6);
        _scannerBox.GotKeyboardFocus += (_, _) => SetScannerReady(true);
        _scannerBox.LostKeyboardFocus += (_, _) => SetScannerReady(false);
        _scannerBox.PreviewKeyDown += async (_, e) =>
        {
            // A maioria dos leitores termina com Enter; alguns estão configurados com Tab.
            var isTerminator = e.Key is Key.Enter or Key.Return || (e.Key == Key.Tab && _scannerBox.Text.Length > 0);
            if (!isTerminator) return;
            e.Handled = true;
            var code = _scannerBox.Text;
            _scannerBox.Clear();
            await ScanAsync(code);
        };

        _scannerFeedback = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };

        // --- Adicionar sem scanner ---
        _manualCombo = new ComboBox
        {
            ItemsSource = _equipment.Where(e => e.Disponivel > 0).ToList(),
            DisplayMemberPath = nameof(Equipamento.Nome),
            Height = 34,
            FontSize = 12,
            MinWidth = 280,
            Margin = new Thickness(0, 0, 8, 0)
        };
        var manualAdd = SecondaryButton("Adicionar", () =>
        {
            if (_manualCombo.SelectedItem is Equipamento e) AddToCart(e, fromScanner: false);
        });
        ((FrameworkElement)manualAdd).Margin = new Thickness(0);
        var manualRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 16) };
        manualRow.Children.Add(_manualCombo);
        manualRow.Children.Add(manualAdd);

        // --- Linhas do carrinho ---
        _cartLines = new StackPanel();
        _cartTotal = Text("", 13, DarkGreen, true);
        _cartTotal.HorizontalAlignment = HorizontalAlignment.Right;
        _cartTotal.Margin = new Thickness(0, 8, 0, 0);

        var card = PanelCard("Material a requisitar", new UIElement[]
        {
            FieldLabel("Leitor de códigos de barras"),
            _scannerStatus,
            _scannerBox,
            _scannerFeedback,
            Text("Também pode escolher da lista:", 11, Muted, false, double.NaN, 4).WithTopMargin(14),
            manualRow,
            _cartLines,
            _cartTotal
        });

        RefreshCart();
        SetScannerReady(false);
        // Deixa o leitor pronto assim que a página aparece.
        _scannerBox.Loaded += (_, _) => _scannerBox.Focus();
        return card;
    }

    private void SetScannerReady(bool ready)
    {
        if (_scannerStatus is null || _scannerBox is null) return;
        _scannerStatus.Text = ready
            ? "●  Leitor pronto: leia o código de barras do equipamento"
            : "○  Clique no campo abaixo para usar o leitor";
        _scannerStatus.Foreground = ready ? Green : Muted;
        _scannerBox.BorderBrush = ready ? Green : BorderBrush;
    }

    /// <summary>Trata um código lido pelo scanner (ou escrito à mão e confirmado com Enter).</summary>
    private async Task ScanAsync(string read)
    {
        if (_database is null) return;
        var code = LeitorCodigoBarras.Normalizar(read);
        if (code is null)
        {
            ShowScanFeedback(false, "Código de barras inválido. Leia de novo.");
            return;
        }

        // Se ainda estamos a tratar uma leitura, esta fica em fila (nada se perde).
        _pendingScans.Enqueue(code);
        if (_scanning) return;

        _scanning = true;
        try
        {
            while (_pendingScans.TryDequeue(out var next))
            {
                try
                {
                    var equipment = await new EquipamentoRepositorio(_database).ObterPorCodigoBarrasAsync(next);
                    if (equipment is null)
                        ShowScanFeedback(false, $"Nenhum equipamento tem o código {next}.");
                    else
                        AddToCart(equipment, fromScanner: true);
                }
                catch (Exception ex)
                {
                    ShowScanFeedback(false, FriendlyError(ex));
                }
            }
        }
        finally
        {
            _scanning = false;
            _scannerBox?.Focus();
        }
    }

    private void AddToCart(Equipamento equipment, bool fromScanner)
    {
        var result = _cart.Adicionar(equipment);
        var line = _cart.Linhas.FirstOrDefault(l => l.Equipamento.Id == equipment.Id);
        switch (result)
        {
            case ResultadoCarrinho.Adicionado:
                ShowScanFeedback(true, $"✓  {equipment.Nome} adicionado ao carrinho.");
                break;
            case ResultadoCarrinho.QuantidadeAumentada:
                ShowScanFeedback(true, $"✓  {equipment.Nome}: agora {line?.Quantidade} no carrinho.");
                break;
            case ResultadoCarrinho.SemDisponibilidade:
                ShowScanFeedback(false, equipment.Disponivel < 1
                    ? $"{equipment.Nome} não tem unidades disponíveis."
                    : $"{equipment.Nome}: só há {equipment.Disponivel} disponíveis e já estão todas no carrinho.");
                break;
            case ResultadoCarrinho.Desativado:
                ShowScanFeedback(false, $"{equipment.Nome} está desativado e não pode ser requisitado.");
                break;
        }
        RefreshCart();
        if (fromScanner) _scannerBox?.Focus();
    }

    private void ShowScanFeedback(bool ok, string message)
    {
        if (ok) SystemSounds.Asterisk.Play(); else SystemSounds.Hand.Play();
        if (_scannerFeedback is null) return;
        _scannerFeedback.Background = ok ? ScanOkBg : ScanErrorBg;
        _scannerFeedback.Child = Text(message, 12, ok ? DarkGreen : ErrorText, true);
        _scannerFeedback.Visibility = Visibility.Visible;
    }

    private void RefreshCart()
    {
        if (_cartLines is null || _cartTotal is null) return;
        _cartLines.Children.Clear();
        if (_cart.EstaVazio)
        {
            _cartLines.Children.Add(new Border
            {
                Background = SoftGreen,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14),
                Child = Text("O carrinho está vazio. Leia o código de barras de um equipamento ou escolha-o da lista.", 12, Muted, false)
            });
        }
        foreach (var line in _cart.Linhas) _cartLines.Children.Add(CartLine(line));

        var units = _cart.TotalUnidades;
        _cartTotal.Text = _cart.EstaVazio ? "" : $"Total: {units} {(units == 1 ? "unidade" : "unidades")} de {_cart.Linhas.Count} {(_cart.Linhas.Count == 1 ? "equipamento" : "equipamentos")}";
        UpdateSummary();
    }

    private UIElement CartLine(LinhaCarrinho line)
    {
        var e = line.Equipamento;
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        grid.Children.Add(EquipmentImage(e));

        var info = new StackPanel { Margin = new Thickness(10, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        info.Children.Add(Text(e.Nome, 13, MainText, true, double.NaN, 2));
        info.Children.Add(Text($"{e.Codigo} · código de barras {e.CodigoBarras ?? "—"}", 10, Muted, false, double.NaN, 2));
        info.Children.Add(Text($"{e.Disponivel} {(e.Disponivel == 1 ? "unidade disponível" : "unidades disponíveis")}", 10, line.PodeAumentar ? DarkGreen : WarnText, true));
        Grid.SetColumn(info, 1);
        grid.Children.Add(info);

        var qty = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var minus = QtyButton("−", () => { _cart.AlterarQuantidade(e.Id, line.Quantidade - 1); RefreshCart(); });
        var box = new TextBox { Text = line.Quantidade.ToString(), Width = 44, Height = 30, FontSize = 13, TextAlignment = TextAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) };
        void Commit()
        {
            if (!int.TryParse(box.Text, out var n)) n = line.Quantidade;
            var kept = _cart.AlterarQuantidade(e.Id, n);
            if (n > e.Disponivel) ShowScanFeedback(false, $"{e.Nome}: só há {e.Disponivel} disponíveis.");
            if (kept != n || n <= 0) RefreshCart(); else { box.Text = kept.ToString(); RefreshCartTotalsOnly(); }
        }
        box.LostFocus += (_, _) => Commit();
        box.KeyDown += (_, k) => { if (k.Key == Key.Enter) { Commit(); _scannerBox?.Focus(); } };
        var plus = QtyButton("+", () =>
        {
            if (!line.PodeAumentar) ShowScanFeedback(false, $"{e.Nome}: só há {e.Disponivel} disponíveis.");
            _cart.AlterarQuantidade(e.Id, line.Quantidade + 1);
            RefreshCart();
        });
        plus.IsEnabled = line.PodeAumentar;
        qty.Children.Add(minus);
        qty.Children.Add(box);
        qty.Children.Add(plus);
        Grid.SetColumn(qty, 2);
        grid.Children.Add(qty);

        var remove = new Button { Content = "✕", ToolTip = "Remover do carrinho", Width = 30, Height = 30, Margin = new Thickness(10, 0, 0, 0), Background = Brushes.White, Foreground = ErrorText, BorderBrush = BorderBrush, Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center };
        remove.Click += (_, _) => { _cart.Remover(e.Id); RefreshCart(); _scannerBox?.Focus(); };
        Grid.SetColumn(remove, 3);
        grid.Children.Add(remove);

        return new Border
        {
            Background = Brushes.White,
            BorderBrush = BorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10),
            Margin = new Thickness(0, 0, 0, 8),
            Child = grid
        };
    }

    private void RefreshCartTotalsOnly()
    {
        if (_cartTotal is null) return;
        var units = _cart.TotalUnidades;
        _cartTotal.Text = $"Total: {units} {(units == 1 ? "unidade" : "unidades")} de {_cart.Linhas.Count} {(_cart.Linhas.Count == 1 ? "equipamento" : "equipamentos")}";
        UpdateSummary();
    }

    private Button QtyButton(string label, Action action)
    {
        var b = new Button { Content = label, Width = 30, Height = 30, FontSize = 14, Background = Brushes.White, Foreground = DarkGreen, BorderBrush = BorderBrush, Cursor = Cursors.Hand };
        b.Click += (_, _) => action();
        return b;
    }

    private static readonly Brush WarnText = Brush("#8A5A00");

    /// <summary>
    /// Imagem do equipamento (caminho no disco ou endereço http/https). Se não existir
    /// ou não abrir, mostra o ícone verde do design.
    /// </summary>
    private UIElement EquipmentImage(Equipamento e)
    {
        var fallback = new Border { Width = 52, Height = 52, Background = LightGreen, CornerRadius = new CornerRadius(8), Child = Text("▣", 22, Green, true), VerticalAlignment = VerticalAlignment.Center };
        ((TextBlock)fallback.Child).HorizontalAlignment = HorizontalAlignment.Center;
        if (string.IsNullOrWhiteSpace(e.Imagem)) return fallback;
        try
        {
            var path = e.Imagem.Trim();
            Uri uri;
            if (Uri.TryCreate(path, UriKind.Absolute, out var absolute) && (absolute.Scheme is "http" or "https" || absolute.IsFile)) uri = absolute;
            else
            {
                var local = Path.IsPathRooted(path) ? path : Path.Combine(AppContext.BaseDirectory, path);
                if (!File.Exists(local)) return fallback;
                uri = new Uri(local);
            }
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = uri;
            bitmap.DecodePixelWidth = 104;
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            var image = new Image { Source = bitmap, Width = 52, Height = 52, Stretch = Stretch.UniformToFill };
            var holder = new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(8), Background = LightGreen, ClipToBounds = true, Child = image, VerticalAlignment = VerticalAlignment.Center };
            bitmap.DownloadFailed += (_, _) => holder.Child = Text("▣", 22, Green, true);
            bitmap.DecodeFailed += (_, _) => holder.Child = Text("▣", 22, Green, true);
            return holder;
        }
        catch (Exception ex) when (ex is UriFormatException or NotSupportedException or IOException or ArgumentException)
        {
            return fallback;
        }
    }
}

internal static class ElementExtensions
{
    public static T WithTopMargin<T>(this T element, double top) where T : FrameworkElement
    {
        var m = element.Margin;
        element.Margin = new Thickness(m.Left, top, m.Right, m.Bottom);
        return element;
    }
}
