using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SRGMEE.Desktop;

/// <summary>
/// Pequena janela para pedir um texto ao utilizador (ex.: motivo da recusa,
/// quantidade de uma entrada de stock, palavra-passe nova).
/// </summary>
public static class PromptDialog
{
    /// <summary>Devolve o texto escrito, ou null se o utilizador cancelar.</summary>
    public static string? Ask(Window owner, string title, string message, bool required, bool password = false, string initial = "")
    {
        var window = new Window
        {
            Title = title,
            Owner = owner,
            Width = 440,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false,
            FontFamily = new FontFamily("Segoe UI"),
            Background = Brushes.White
        };

        var stack = new StackPanel { Margin = new Thickness(22) };
        stack.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, FontSize = 13, Margin = new Thickness(0, 0, 0, 10) });

        Control input = password
            ? new PasswordBox { Height = 36, Padding = new Thickness(8), FontSize = 13 }
            : new TextBox { Text = initial, Height = 36, Padding = new Thickness(8), FontSize = 13 };
        stack.Children.Add(input);

        var error = new TextBlock { Foreground = new SolidColorBrush(Color.FromRgb(0xB4, 0x23, 0x18)), FontSize = 12, Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed, Text = "Este campo é obrigatório." };
        stack.Children.Add(error);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var cancel = new Button { Content = "Cancelar", Padding = new Thickness(16, 6, 16, 6), Margin = new Thickness(0, 0, 8, 0), IsCancel = true };
        var ok = new Button { Content = "Confirmar", Padding = new Thickness(16, 6, 16, 6), IsDefault = true, Background = new SolidColorBrush(Color.FromRgb(0x0A, 0x63, 0x0A)), Foreground = Brushes.White, BorderThickness = new Thickness(0) };
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        stack.Children.Add(buttons);
        window.Content = stack;

        string Value() => input is PasswordBox p ? p.Password : ((TextBox)input).Text.Trim();
        ok.Click += (_, _) =>
        {
            if (required && Value().Length == 0) { error.Visibility = Visibility.Visible; return; }
            window.DialogResult = true;
        };
        window.Loaded += (_, _) => { input.Focus(); Keyboard.Focus(input); };

        return window.ShowDialog() == true ? Value() : null;
    }

    /// <summary>Pede um número inteiro positivo. Devolve null se cancelar.</summary>
    public static int? AskPositiveNumber(Window owner, string title, string message)
    {
        while (true)
        {
            var text = Ask(owner, title, message, required: true);
            if (text is null) return null;
            if (int.TryParse(text, out var n) && n > 0) return n;
            MessageBox.Show(owner, "Escreva um número inteiro maior do que zero.", title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    public static bool Confirm(Window owner, string title, string message) =>
        MessageBox.Show(owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
}
