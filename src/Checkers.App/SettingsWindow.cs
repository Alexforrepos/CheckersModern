using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Checkers.App;

/// <summary>Понятное окно с видимыми элементами настройки партии и интерфейса.</summary>
public sealed class SettingsWindow : Window
{
    private readonly ComboBox _themes = new()
    {
        ItemsSource = new[] { "Классическая", "Лесная", "Тёплая" },
        MinWidth = 240,
        HorizontalAlignment = HorizontalAlignment.Stretch
    };
    private readonly NumericUpDown _noCapture = new()
    {
        Minimum = 10, Maximum = 100, Increment = 5, Width = 150
    };
    private readonly NumericUpDown _maximumPlies = new()
    {
        Minimum = 50, Maximum = 1000, Increment = 50, Width = 150
    };
    private readonly CheckBox _highlightMoves = new() { Content = "Подсвечивать клетки, куда разрешено пойти" };
    private readonly CheckBox _confirmNewGame = new() { Content = "Спрашивать подтверждение перед началом новой партии" };
    private readonly CheckBox _showHistory = new() { Content = "Показывать список ходов рядом с доской" };

    public SettingsWindow(AppSettings current)
    {
        Title = "Настройки игры";
        Width = 620;
        Height = 680;
        MinWidth = 520;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _themes.SelectedItem = current.BoardTheme;
        _noCapture.Value = current.NoCapturePlyLimit;
        _maximumPlies.Value = current.MaximumPlyLimit;
        _highlightMoves.IsChecked = current.HighlightLegalMoves;
        _confirmNewGame.IsChecked = current.ConfirmBeforeNewGame;
        _showHistory.IsChecked = current.ShowMoveHistory;

        var save = new Button { Content = "Сохранить настройки", MinWidth = 190, Padding = new Thickness(14, 9) };
        var cancel = new Button { Content = "Отмена", MinWidth = 110, Padding = new Thickness(14, 9) };
        save.Click += (_, _) => Close(new AppSettings(
            _themes.SelectedItem?.ToString() ?? "Классическая",
            decimal.ToInt32(_noCapture.Value ?? 30),
            decimal.ToInt32(_maximumPlies.Value ?? 300),
            current.PluginPaths,
            current.TournamentGamesPerPair,
            current.TournamentParallelGames,
            _highlightMoves.IsChecked ?? true,
            _confirmNewGame.IsChecked ?? true,
            _showHistory.IsChecked ?? true));
        cancel.Click += (_, _) => Close(null);

        var root = new StackPanel { Margin = new Thickness(24), Spacing = 14 };
        root.Children.Add(new TextBlock { Text = "НАСТРОЙКИ ИГРЫ", FontSize = 25, FontWeight = Avalonia.Media.FontWeight.Bold });
        root.Children.Add(Section("ВНЕШНИЙ ВИД"));
        root.Children.Add(new TextBlock { Text = "Цвета клеток доски" });
        root.Children.Add(_themes);
        root.Children.Add(Section("ПОВЕДЕНИЕ ИНТЕРФЕЙСА"));
        root.Children.Add(_highlightMoves);
        root.Children.Add(_confirmNewGame);
        root.Children.Add(_showHistory);
        root.Children.Add(Section("ПРАВИЛА ЗАВЕРШЕНИЯ ПАРТИИ"));
        root.Children.Add(new TextBlock { Text = "Количество ходов подряд без взятия до объявления ничьей" });
        root.Children.Add(_noCapture);
        root.Children.Add(new TextBlock { Text = "Максимальное количество полуходов в партии" });
        root.Children.Add(_maximumPlies);
        root.Children.Add(new TextBlock
        {
            Text = "Настройки сохраняются на компьютере. Новые правила применяются к следующей партии.",
            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            Opacity = 0.8
        });
        root.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 10,
            Children = { save, cancel }
        });
        Content = new ScrollViewer { Content = root, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
    }

    private static TextBlock Section(string title) => new()
    {
        Text = title,
        FontSize = 13,
        FontWeight = Avalonia.Media.FontWeight.Bold,
        Margin = new Thickness(0, 8, 0, 0)
    };
}
