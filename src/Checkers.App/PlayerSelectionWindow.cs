using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Checkers.App;

/// <summary>Окно явного выбора человека или ИИ для одной стороны доски.</summary>
public sealed class PlayerSelectionWindow : Window
{
    private readonly ComboBox _players;

    public PlayerSelectionWindow(IReadOnlyList<string> players, string selected)
    {
        Title = "Выбор игрока";
        Width = 460;
        Height = 260;
        MinWidth = 400;
        MinHeight = 240;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        CanResize = false;

        _players = new ComboBox
        {
            ItemsSource = players.ToArray(),
            SelectedIndex = Array.IndexOf(players.ToArray(), selected),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            MinHeight = 42,
            MaxDropDownHeight = 320,
            PlaceholderText = "Выберите игрока"
        };

        var choose = new Button
        {
            Content = "Подтвердить выбор",
            MinWidth = 150,
            Padding = new Thickness(14, 9),
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        var cancel = new Button
        {
            Content = "Отмена",
            MinWidth = 100,
            Padding = new Thickness(14, 9)
        };

        choose.Click += (_, _) =>
        {
            if (_players.SelectedItem is string name)
                Close(name);
        };
        cancel.Click += (_, _) => Close(null);

        var root = new StackPanel
        {
            Margin = new Thickness(22),
            Spacing = 16,
            VerticalAlignment = VerticalAlignment.Center
        };
        root.Children.Add(new TextBlock
        {
            Text = "КТО БУДЕТ ИГРАТЬ?",
            FontSize = 21,
            FontWeight = FontWeight.Bold
        });
        root.Children.Add(new TextBlock
        {
            Text = $"Доступно игроков: {players.Count}. Выберите человека или ИИ-агента из списка.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Gray
        });
        root.Children.Add(_players);
        root.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 10,
            Children = { choose, cancel }
        });
        Content = root;
    }
}
