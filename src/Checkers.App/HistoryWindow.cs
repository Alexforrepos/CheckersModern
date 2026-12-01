using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Checkers.App;

/// <summary>Просмотр партий с отдельной прокручиваемой областью полного протокола ходов.</summary>
public sealed class HistoryWindow : Window
{
    private sealed record HistoryRow(GameHistoryEntry Entry)
    {
        public override string ToString()
            => $"{Entry.FinishedAt.LocalDateTime:dd.MM.yyyy HH:mm} — {Entry.WhitePlayer} против {Entry.BlackPlayer} — {Entry.Result}";
    }

    private readonly TextBox _moves = new()
    {
        IsReadOnly = true,
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        MinHeight = 260,
        FontFamily = FontFamily.Parse("monospace")
    };

    public HistoryWindow()
    {
        Title = "История партий";
        Width = 1000;
        Height = 760;
        MinWidth = 680;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var entries = GameHistoryStore.Load()
            .OrderByDescending(entry => entry.FinishedAt)
            .Select(entry => new HistoryRow(entry))
            .ToArray();

        var list = new ListBox
        {
            ItemsSource = entries,
            MinHeight = 150,
            MaxHeight = 220
        };
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedItem is not HistoryRow row)
                return;

            var entry = row.Entry;
            _moves.Text =
                $"Дата: {entry.FinishedAt.LocalDateTime:dd.MM.yyyy HH:mm:ss}\n" +
                $"Белые: {entry.WhitePlayer}\n" +
                $"Чёрные: {entry.BlackPlayer}\n" +
                $"Результат: {entry.Result}\n" +
                $"Количество ходов: {entry.Moves.Count}\n\n" +
                "ПОЛНАЯ ЗАПИСЬ ПАРТИИ\n" +
                string.Join(Environment.NewLine, entry.Moves.Select((move, index) => $"{index + 1,3}. {move}"));
            _moves.CaretIndex = 0;
        };

        var root = new Grid
        {
            Margin = new Thickness(22),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,*"),
            RowSpacing = 10
        };
        root.Children.Add(new TextBlock
        {
            Text = "ИСТОРИЯ ЗАВЕРШЁННЫХ ПАРТИЙ",
            FontSize = 24,
            FontWeight = FontWeight.Bold
        });
        var count = new TextBlock
        {
            Text = entries.Length == 0
                ? "Сохранённых партий пока нет."
                : $"Найдено партий: {entries.Length}. Выберите партию, чтобы просмотреть полный протокол.",
            TextWrapping = TextWrapping.Wrap
        };
        Grid.SetRow(count, 1);
        root.Children.Add(count);
        Grid.SetRow(list, 2);
        root.Children.Add(list);
        var label = new TextBlock { Text = "ПОЛНАЯ ЗАПИСЬ ПАРТИИ", FontWeight = FontWeight.Bold, FontSize = 15 };
        Grid.SetRow(label, 3);
        root.Children.Add(label);
        var movesScroll = new ScrollViewer
        {
            Content = _moves,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
        };
        Grid.SetRow(movesScroll, 4);
        root.Children.Add(movesScroll);
        Content = root;

        if (entries.Length > 0)
            list.SelectedIndex = 0;
    }
}
