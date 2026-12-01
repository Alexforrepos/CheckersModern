using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Checkers.App;

/// <summary>Показывает каждый ИИ отдельной видимой карточкой.</summary>
public sealed class AgentLibraryWindow : Window
{
    private readonly TextBlock _details = new() { TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel _agentCards = new() { Spacing = 8 };

    public AgentLibraryWindow(IReadOnlyList<AgentDescriptor> agents)
    {
        Title = "Библиотека ИИ-агентов";
        Width = 900;
        Height = 720;
        MinWidth = 680;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var ordered = agents
            .OrderBy(agent => agent.Source == "Встроенный" ? 0 : 1)
            .ThenBy(agent => agent.Name, StringComparer.CurrentCulture)
            .ToArray();

        foreach (var agent in ordered)
        {
            var stats = AgentStatisticsStore.Get(agent);
            var sourceLabel = agent.Source == "Встроенный" ? "ВСТРОЕННЫЙ" : "ПОЛЬЗОВАТЕЛЬСКАЯ DLL";
            var card = new Button
            {
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(12),
                Background = new SolidColorBrush(Color.Parse("#26364A")),
                BorderBrush = new SolidColorBrush(Color.Parse("#52677F")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Content = new StackPanel
                {
                    Spacing = 4,
                    Children =
                    {
                        new TextBlock { Text = agent.Name, FontSize = 17, FontWeight = FontWeight.Bold, Foreground = Brushes.White },
                        new TextBlock { Text = $"{sourceLabel}  •  {agent.Source}", FontSize = 12, Foreground = Brushes.LightGray },
                        new TextBlock { Text = $"Игр: {stats.Games}  |  Побед: {stats.Wins}  |  Ничьих: {stats.Draws}  |  Поражений: {stats.Losses}", FontSize = 12, Foreground = Brushes.White }
                    }
                }
            };
            card.Click += (_, _) => ShowAgent(agent);
            _agentCards.Children.Add(card);
        }

        var root = new Grid
        {
            Margin = new Thickness(20),
            RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto,Auto"),
            RowSpacing = 10
        };
        var title = new TextBlock { Text = "БИБЛИОТЕКА ИИ-АГЕНТОВ", FontSize = 24, FontWeight = FontWeight.Bold };
        root.Children.Add(title);
        var summary = new TextBlock
        {
            Text = $"Доступно агентов: {ordered.Length}. Нажмите на карточку, чтобы посмотреть сведения и статистику.",
            TextWrapping = TextWrapping.Wrap
        };
        Grid.SetRow(summary, 1);
        root.Children.Add(summary);

        var cardsScroll = new ScrollViewer
        {
            Content = _agentCards,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        };
        Grid.SetRow(cardsScroll, 2);
        root.Children.Add(cardsScroll);

        var separator = new Separator();
        Grid.SetRow(separator, 3);
        root.Children.Add(separator);

        var detailsPanel = new StackPanel { Spacing = 5 };
        detailsPanel.Children.Add(new TextBlock { Text = "СВЕДЕНИЯ ОБ АГЕНТЕ", FontWeight = FontWeight.Bold, FontSize = 15 });
        detailsPanel.Children.Add(_details);
        Grid.SetRow(detailsPanel, 4);
        root.Children.Add(detailsPanel);

        Content = root;
        if (ordered.Length > 0)
            ShowAgent(ordered[0]);
        else
            _details.Text = "Агенты пока не подключены.";
    }

    private void ShowAgent(AgentDescriptor agent)
    {
        var stats = AgentStatisticsStore.Get(agent);
        _details.Text =
            $"Название: {agent.Name}\nИсточник: {agent.Source}\nКласс: {agent.TypeName}\n" +
            $"Автор: {DisplayMetadata(agent.Author)}\nГруппа: {DisplayMetadata(agent.Group)}\n\n" +
            $"Сыграно партий: {stats.Games}\nПобед: {stats.Wins}\nПоражений: {stats.Losses}\n" +
            $"Ничьих: {stats.Draws}\nПроцент побед: {stats.WinRate:0.0}%";
    }

    private static string DisplayMetadata(string value)
        => string.IsNullOrWhiteSpace(value) || value.Equals("/dev/null", StringComparison.OrdinalIgnoreCase)
            ? "Не указана"
            : value;
}
