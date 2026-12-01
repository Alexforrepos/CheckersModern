using System.Text;
using Avalonia.Media;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Checkers.AI;

namespace Checkers.App;

/// <summary>Окно настройки и проведения кругового турнира.</summary>
public sealed class TournamentWindow : Window
{
    private readonly StackPanel _participantChecks = new() { Spacing = 8 };
    private readonly List<(AgentDescriptor Agent, CheckBox Check)> _participantOptions = [];
    private readonly NumericUpDown _gamesPerPair = new()
    {
        Minimum = 1,
        Maximum = 10,
        Value = 2,
        Width = 135
    };
    private readonly NumericUpDown _parallelGames = new()
    {
        Minimum = 1,
        Maximum = 8,
        Value = 2,
        Width = 135
    };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBox _results = new()
    {
        IsReadOnly = true,
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        MinHeight = 220
    };
    private CancellationTokenSource? _cancellation;

    public TournamentWindow(IReadOnlyList<AgentDescriptor> agents)
    {
        Title = "Турнир ИИ-агентов";
        Width = 760;
        Height = 720;
        MinWidth = 620;
        MinHeight = 580;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        foreach (var agent in agents.Where(agent => !agent.IsHuman)
                     .OrderBy(agent => agent.Name, StringComparer.CurrentCulture))
        {
            var check = new CheckBox
            {
                Content = new StackPanel
                {
                    Spacing = 2,
                    Children =
                    {
                        new TextBlock { Text = agent.Name, FontWeight = FontWeight.SemiBold },
                        new TextBlock { Text = agent.Source == "Встроенный" ? "Встроенный агент" : $"Пользовательская DLL: {agent.Source}", FontSize = 12, Opacity = 0.75 }
                    }
                },
                IsChecked = false,
                Padding = new Thickness(8, 5)
            };
            _participantOptions.Add((agent, check));
            _participantChecks.Children.Add(check);
        }

        var savedSettings = AppSettingsStore.Load();
        _gamesPerPair.Value = savedSettings.TournamentGamesPerPair;
        _parallelGames.Value = savedSettings.TournamentParallelGames;

        var start = new Button { Content = "Начать турнир" };
        var cancel = new Button { Content = "Отменить" };
        var export = new Button { Content = "Сохранить результаты" };
        start.Click += async (_, _) => await StartTournamentAsync();
        cancel.Click += (_, _) => _cancellation?.Cancel();
        export.Click += async (_, _) => await ExportResultsAsync();

        var root = new StackPanel { Margin = new Thickness(20), Spacing = 12 };
        root.Children.Add(new TextBlock
        {
            Text = "КРУГОВОЙ ТУРНИР",
            FontSize = 24,
            FontWeight = Avalonia.Media.FontWeight.Bold
        });
        root.Children.Add(new TextBlock
        {
            Text = "Выберите не менее двух ИИ. Каждый сыграет с каждым. Победа приносит 1 очко, ничья — 0,5, поражение — 0.",
            TextWrapping = TextWrapping.Wrap
        });
        root.Children.Add(new TextBlock { Text = $"Участники турнира ({_participantOptions.Count} доступно). Отметьте флажками минимум двух агентов:" });
        root.Children.Add(new Border
        {
            BorderBrush = new SolidColorBrush(Color.Parse("#64748B")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8),
            Child = new ScrollViewer
            {
                Content = _participantChecks,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                MaxHeight = 260
            }
        });
        root.Children.Add(new TextBlock { Text = "Количество партий между каждой парой" });
        root.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            Children =
            {
                _gamesPerPair,
                new TextBlock { Text = "партий на пару", VerticalAlignment = VerticalAlignment.Center }
            }
        });
        root.Children.Add(new TextBlock { Text = "Сколько партий выполнять одновременно" });
        root.Children.Add(new TextBlock { Text = "Это число ограничивает количество игр, которые турнир запускает параллельно. Например, 2 означает не более двух партий в один момент." , TextWrapping = TextWrapping.Wrap, FontSize = 12, Opacity = 0.8 });
        root.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            Children =
            {
                _parallelGames,
                new TextBlock { Text = "партий одновременно", VerticalAlignment = VerticalAlignment.Center }
            }
        });
        root.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children = { start, cancel, export }
        });
        root.Children.Add(_status);
        root.Children.Add(_results);
        Content = new ScrollViewer { Content = root };
    }

    private async Task StartTournamentAsync()
    {
        var selectedAgents = _participantOptions
            .Where(option => option.Check.IsChecked == true)
            .Select(option => option.Agent)
            .ToArray();
        var selected = selectedAgents.Select(agent =>
            new TournamentParticipant($"{agent.Name} [{agent.Source}] ({agent.TypeName})",
                agent.CreateBrain!, agent.AssemblyPath, agent.TypeName)).ToArray();
        if (selected.Length < 2)
        {
            _status.Text = "Сначала выберите хотя бы двух участников.";
            return;
        }

        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();
        try
        {
            var savedSettings = AppSettingsStore.Load();
            AppSettingsStore.Save(savedSettings with
            {
                TournamentGamesPerPair = decimal.ToInt32(_gamesPerPair.Value ?? 2),
                TournamentParallelGames = decimal.ToInt32(_parallelGames.Value ?? 2)
            });
        }
        catch (Exception exception)
        {
            _status.Text = $"Не удалось сохранить настройки турнира: {exception.Message}";
        }
        _status.Text = "Турнир выполняется…";
        _results.Text = string.Empty;

        var progress = new Progress<TournamentProgress>(value =>
            _status.Text = $"{value.Message} ({100 * value.Completed / value.Total}%)");

        try
        {
            var result = await TournamentRunner.RunRoundRobinAsync(
                selected,
                decimal.ToInt32(_gamesPerPair.Value ?? 2),
                decimal.ToInt32(_parallelGames.Value ?? 2),
                progress,
                _cancellation.Token);

            var output = new StringBuilder();
            output.AppendLine("ТАБЛИЦА РЕЗУЛЬТАТОВ");
            output.AppendLine("Место | Участник | Очки | Победы | Ничьи | Поражения");
            var place = 1;
            foreach (var row in result.Standings)
                output.AppendLine($"{place++} | {row.Name} | {row.Points:0.0} | {row.Wins} | {row.Draws} | {row.Losses}");

            output.AppendLine();
            output.AppendLine("ПАРТИИ");
            foreach (var game in result.Games)
            {
                output.AppendLine($"{game.White} (белые) — {game.Black} (чёрные): {game.Result}; ходов: {game.Plies}");
                if (!string.IsNullOrWhiteSpace(game.Reason))
                    output.AppendLine($"  Причина: {game.Reason}");
            }

            _results.Text = output.ToString();

            foreach (var game in result.Games)
            {
                var whiteAgent = selectedAgents.First(agent => $"{agent.Name} [{agent.Source}] ({agent.TypeName})" == game.White);
                var blackAgent = selectedAgents.First(agent => $"{agent.Name} [{agent.Source}] ({agent.TypeName})" == game.Black);
                var outcome = game.Result.StartsWith("Ничья", StringComparison.OrdinalIgnoreCase)
                    ? AgentGameOutcome.Draw
                    : game.Result == game.White ? AgentGameOutcome.WhiteWin : AgentGameOutcome.BlackWin;
                AgentStatisticsStore.RecordGame(whiteAgent, blackAgent, outcome);
            }

            _status.Text = $"Турнир завершён. Сыграно партий: {result.Games.Count}. Статистика агентов обновлена.";
        }
        catch (OperationCanceledException)
        {
            _status.Text = "Турнир отменён.";
        }
        catch (Exception exception)
        {
            _status.Text = $"Ошибка турнира: {exception.Message}";
        }
    }

    private async Task ExportResultsAsync()
    {
        if (string.IsNullOrWhiteSpace(_results.Text))
        {
            _status.Text = "Сначала проведите турнир.";
            return;
        }

        var file = await StorageProvider.SaveFilePickerAsync(new Avalonia.Platform.Storage.FilePickerSaveOptions
        {
            Title = "Сохранить результаты турнира",
            SuggestedFileName = "Результаты турнира.txt",
            FileTypeChoices = [new Avalonia.Platform.Storage.FilePickerFileType("Текстовый файл") { Patterns = ["*.txt"] }]
        });
        if (file is null) return;

        await using var stream = await file.OpenWriteAsync();
        await using var writer = new StreamWriter(stream, Encoding.UTF8);
        await writer.WriteAsync(_results.Text);
        _status.Text = "Результаты сохранены.";
    }
}
