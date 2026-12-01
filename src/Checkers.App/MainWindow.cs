using System.Reflection;
using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using CheckersBase;
using CheckersBase.BrainBase;
using CheckersRules;
using CheckersGame;
using Checkers.AI;
using Matrix;
using GamePoint = CheckersBase.Point;

namespace Checkers.App;

/// <summary>
/// Главное окно игры. Интерфейс отвечает за отображение и ввод,
/// а законность ходов проверяет отдельный игровой движок.
/// </summary>
public sealed class MainWindow : Window
{
    private sealed record PlayerOption(string Name, Func<BrainBase>? CreateBrain, AgentDescriptor? Descriptor = null)
    {
        public override string ToString() => Name;
        public bool IsHuman => CreateBrain is null;
    }

    private GameSession _session = new();
    private Board _board => _session.Board;
    private bool _whiteTurn => _session.WhiteTurn;
    private readonly Border[,] _cells = new Border[8, 8];
    private readonly TextBlock _status = new() { FontSize = 18, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _hint = new() { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.LightGray };
    private readonly Button _whitePlayerButton = CreateActionButton("Белые: Человек");
    private readonly Button _blackPlayerButton = CreateActionButton("Чёрные: Агент Смит");
    private string _whitePlayerName = "Человек";
    private string _blackPlayerName = "Агент Смит";
    private readonly Button _newGame = CreateActionButton("Новая партия");
    private readonly Button _loadAgent = CreateActionButton("Подключить ИИ из DLL");
    private readonly Button _tournament = CreateActionButton("Турнир");
    private readonly Button _library = CreateActionButton("Библиотека ИИ");
    private readonly Button _learning = CreateActionButton("Обучение");
    private readonly Button _historyButton = CreateActionButton("История партий");
    private readonly Button _settingsButton = CreateActionButton("Настройки");
    private AppSettings _settings = AppSettingsStore.Load();
    private readonly List<string> _currentMoves = [];
    private readonly List<AgentDescriptor> _agentDescriptors = [];
    private readonly ObservableCollection<PlayerOption> _playerOptions = [];
    private readonly ListBox _history = new() { MinHeight = 120, MaxHeight = 220 };
    private readonly List<GamePoint> _path = [];
    private List<Motion> _legalMoves = [];
    private bool _busy;
    private bool _gameFinished;
    private int _generation;
    private bool _currentGameSaved;
    private CancellationTokenSource? _agentTurnCancellation;


    public MainWindow()
    {
        Title = "Русские шашки — игра и изучение искусственного интеллекта";
        Width = 1100;
        Height = 820;
        MinWidth = 820;
        MinHeight = 680;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        _playerOptions.Add(new PlayerOption("Человек", null, null));
        foreach (var agent in AgentCatalog.DiscoverBuiltIn())
            AddAgentDescriptor(agent);

        var startupWarnings = new List<string>();
        foreach (var pluginPath in _settings.PluginPaths ?? [])
        {
            try
            {
                foreach (var agent in AgentCatalog.LoadPlugin(pluginPath))
                    AddAgentDescriptor(agent);
            }
            catch (Exception exception)
            {
                startupWarnings.Add($"{Path.GetFileName(pluginPath)}: {exception.Message}");
            }
        }

        var smith = _playerOptions.FirstOrDefault(option => option.Name == "Агент Смит");
        _blackPlayerName = smith?.Name ?? _playerOptions[Math.Min(1, _playerOptions.Count - 1)].Name;
        UpdatePlayerButtons();

        BuildLayout();
        _newGame.Click += (_, _) => NewGame();
        _loadAgent.Click += async (_, _) => await LoadAgentAsync();
        _tournament.Click += (_, _) => new TournamentWindow(_agentDescriptors).Show(this);
        _library.Click += (_, _) => new AgentLibraryWindow(_agentDescriptors).Show(this);
        _learning.Click += (_, _) => new LearningWindow().Show(this);
        _historyButton.Click += (_, _) => new HistoryWindow().Show(this);
        _settingsButton.Click += async (_, _) => await OpenSettingsAsync();
        _whitePlayerButton.Click += async (_, _) => await ChoosePlayerAsync(white: true);
        _blackPlayerButton.Click += async (_, _) => await ChoosePlayerAsync(white: false);
        NewGame();
        var pluginCount = _agentDescriptors.Count(agent => agent.Source != "Встроенный");
        _hint.Text = startupWarnings.Count > 0
            ? "Загружено ИИ: " + _agentDescriptors.Count + $" (пользовательских: {pluginCount}). Ошибки библиотек: " + string.Join("; ", startupWarnings)
            : $"Доступно ИИ: {_agentDescriptors.Count}. Пользовательских агентов из DLL: {pluginCount}. Откройте «Библиотека ИИ», чтобы увидеть их.";
    }

    private void AddAgentDescriptor(AgentDescriptor agent)
    {
        var displayName = _playerOptions.Any(option => option.Name == agent.Name)
            ? $"{agent.Name} ({agent.Source}: {agent.TypeName})"
            : agent.Name;
        if (_playerOptions.Any(option => option.Name == displayName))
            displayName = $"{displayName} #{_playerOptions.Count + 1}";

        _playerOptions.Add(new PlayerOption(displayName, agent.CreateBrain, agent));
        _agentDescriptors.Add(agent);
    }

    private void BuildLayout()
    {
        var root = new Grid
        {
            Margin = new Thickness(22),
            RowDefinitions = new RowDefinitions("Auto,*,Auto"),
            ColumnDefinitions = new ColumnDefinitions("*,280"),
            RowSpacing = 16,
            ColumnSpacing = 22
        };

        var header = new StackPanel { Spacing = 5 };
        header.Children.Add(new TextBlock
        {
            Text = "РУССКИЕ ШАШКИ",
            FontSize = 30,
            FontWeight = FontWeight.Bold,
            LetterSpacing = 3
        });
        header.Children.Add(new TextBlock
        {
            Text = "Играйте сами, тренируйтесь против ИИ или наблюдайте за партией двух компьютеров",
            Foreground = Brushes.LightGray,
            TextWrapping = TextWrapping.Wrap
        });
        root.Children.Add(header);
        Grid.SetColumnSpan(header, 2);

        // Viewbox сохраняет исходные пропорции: доска всегда квадратная.
        // При изменении окна меняется масштаб доски, но не форма клеток.
        var boardGrid = new Grid
        {
            Width = 640,
            Height = 640,
            RowSpacing = 0,
            ColumnSpacing = 0,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        for (var i = 0; i < 8; i++)
        {
            boardGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            boardGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        for (var y = 0; y < 8; y++)
        for (var x = 0; x < 8; x++)
        {
            // Клетка — Border, а не Button: Fluent Theme не должна менять
            // внешний вид и обработку ввода игрового поля.
            var cell = new Border
            {
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(0),
                BorderThickness = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                Background = Brushes.Transparent
            };

            // Координаты сохраняются отдельно для каждой клетки.
            var cellX = x;
            var cellY = y;
            cell.PointerPressed += (_, _) => OnCellClicked(cellX, cellY);
            _cells[x, y] = cell;
            boardGrid.Children.Add(cell);
            Grid.SetRow(cell, y);
            Grid.SetColumn(cell, x);
        }

        var boardView = new Viewbox
        {
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Child = boardGrid
        };
        root.Children.Add(boardView);
        Grid.SetRow(boardView, 1);

        var side = new StackPanel { Spacing = 13, VerticalAlignment = VerticalAlignment.Center };
        side.Children.Add(new TextBlock
        {
            Text = "СОСТОЯНИЕ ПАРТИИ",
            FontSize = 12,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.LightGray
        });
        side.Children.Add(_status);
        side.Children.Add(new Separator());
        side.Children.Add(new TextBlock
        {
            Text = "БЕЛЫЕ",
            FontSize = 12,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.LightGray
        });
        side.Children.Add(_whitePlayerButton);
        side.Children.Add(new TextBlock
        {
            Text = "ЧЁРНЫЕ",
            FontSize = 12,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.LightGray
        });
        side.Children.Add(_blackPlayerButton);
        side.Children.Add(_newGame);
        side.Children.Add(_loadAgent);
        side.Children.Add(_tournament);
        side.Children.Add(_library);
        side.Children.Add(_learning);
        side.Children.Add(_historyButton);
        side.Children.Add(_settingsButton);
        side.Children.Add(new Separator());
        side.Children.Add(new TextBlock
        {
            Text = "КАК ИГРАТЬ",
            FontSize = 12,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.LightGray
        });
        side.Children.Add(new TextBlock
        {
            Text = "1. Выберите свою шашку.\n2. Выберите подсвеченную клетку.\n3. Если можно бить — взятие обязательно.\n4. При серии взятий продолжайте той же шашкой.",
            TextWrapping = TextWrapping.Wrap
        });
        side.Children.Add(_hint);
        side.Children.Add(new Separator());
        side.Children.Add(new TextBlock
        {
            Text = "ИСТОРИЯ ХОДОВ",
            FontSize = 12,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.LightGray
        });
        side.Children.Add(_history);
        _history.IsVisible = _settings.ShowMoveHistory;

        var sideScroll = new ScrollViewer
        {
            Content = side,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
        };
        root.Children.Add(sideScroll);
        Grid.SetColumn(sideScroll, 1);
        Grid.SetRow(sideScroll, 1);

        var footer = new TextBlock
        {
            Text = "Кроссплатформенное приложение · Windows / Linux / macOS",
            Foreground = Brushes.Gray,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        root.Children.Add(footer);
        Grid.SetRow(footer, 2);
        Grid.SetColumnSpan(footer, 2);

        Content = root;
    }

    private async Task LoadAgentAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Выберите библиотеку ИИ-агента",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Библиотеки .NET") { Patterns = ["*.dll"] }]
        });

        if (files.Count == 0)
            return;

        try
        {
            var fullPath = Path.GetFullPath(files[0].Path.LocalPath);
            if ((_settings.PluginPaths ?? []).Contains(fullPath, StringComparer.OrdinalIgnoreCase))
            {
                _hint.Text = "Эта библиотека уже подключена.";
                return;
            }

            var loaded = AgentCatalog.LoadPlugin(fullPath);
            if (loaded.Count == 0)
                throw new InvalidOperationException("В DLL не найдено совместимых агентов.");
            foreach (var agent in loaded)
                AddAgentDescriptor(agent);

            var pluginPaths = (_settings.PluginPaths ?? []).Append(fullPath)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            _settings = _settings with { PluginPaths = pluginPaths };
            AppSettingsStore.Save(_settings);

            UpdatePlayerButtons();
            _hint.Text = $"Успешно подключено агентов: {loaded.Count}. Всего доступно ИИ: {_agentDescriptors.Count}. Откройте «Библиотека ИИ», чтобы увидеть список.";
            NewGame();
        }
        catch (Exception exception)
        {
            _hint.Text = $"Не удалось подключить библиотеку: {exception.Message}";
        }
    }

    private async Task OpenSettingsAsync()
    {
        _settings = AppSettingsStore.Load();
        var dialog = new SettingsWindow(_settings);
        var updated = await dialog.ShowDialog<AppSettings?>(this);
        if (updated is null)
            return;

        _settings = updated;
        try
        {
            AppSettingsStore.Save(_settings);
            _history.IsVisible = _settings.ShowMoveHistory;
            _hint.Text = "Настройки сохранены. Новые параметры применятся в следующей партии.";
            RefreshBoard();
        }
        catch (Exception exception)
        {
            _hint.Text = $"Не удалось сохранить настройки: {exception.Message}";
        }
    }

    private void UpdatePlayerButtons()
    {
        _whitePlayerButton.Content = $"Белые: {_whitePlayerName}";
        _blackPlayerButton.Content = $"Чёрные: {_blackPlayerName}";
    }

    private async Task ChoosePlayerAsync(bool white)
    {
        var current = white ? _whitePlayerName : _blackPlayerName;
        var names = _playerOptions.Select(option => option.Name).ToArray();
        var dialog = new PlayerSelectionWindow(names, current);
        var selected = await dialog.ShowDialog<string?>(this);
        if (selected is null)
            return;

        // Не принимаем имя, которого нет в актуальном каталоге агентов.
        if (!_playerOptions.Any(option => option.Name == selected))
            return;

        if (white)
            _whitePlayerName = selected;
        else
            _blackPlayerName = selected;

        UpdatePlayerButtons();
        // Смена состава игроков сама начинает новую партию: старый диалог
        // подтверждения незавершённой партии не должен отменять применение выбора.
        StartNewGameCore();
    }

    private void NewGame()
    {
        if (_settings.ConfirmBeforeNewGame && !_currentGameSaved && _currentMoves.Count > 0)
        {
            var confirmation = new Window
            {
                Title = "Начать новую партию?",
                Width = 420,
                Height = 190,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Content = new StackPanel
                {
                    Margin = new Thickness(20),
                    Spacing = 14,
                    Children =
                    {
                        new TextBlock { Text = "Текущая партия ещё не завершена. Начать новую и оставить её без записи в истории?", TextWrapping = TextWrapping.Wrap },
                        new StackPanel
                        {
                            Orientation = Orientation.Horizontal,
                            HorizontalAlignment = HorizontalAlignment.Right,
                            Spacing = 8,
                            Children =
                            {
                                new Button { Content = "Продолжить текущую" },
                                new Button { Content = "Начать новую" }
                            }
                        }
                    }
                }
            };
            var buttons = ((StackPanel)((StackPanel)confirmation.Content!).Children[1]).Children;
            ((Button)buttons[0]).Click += (_, _) => confirmation.Close(false);
            ((Button)buttons[1]).Click += (_, _) => confirmation.Close(true);
            _ = ConfirmAndStartNewGameAsync(confirmation);
            return;
        }

        StartNewGameCore();
    }

    private async Task ConfirmAndStartNewGameAsync(Window confirmation)
    {
        var startNew = await confirmation.ShowDialog<bool>(this);
        if (startNew)
            StartNewGameCore();
    }

    private void StartNewGameCore()
    {
        // При запуске новой партии старый расчёт ИИ больше не нужен.
        _agentTurnCancellation?.Cancel();
        _agentTurnCancellation = null;
        _generation++;
        _session = new GameSession(noCapturePlyLimit: _settings.NoCapturePlyLimit, maximumPlyLimit: _settings.MaximumPlyLimit);
        _path.Clear();
        _legalMoves.Clear();
        _busy = false;
        _gameFinished = false;
        _history.ItemsSource = new List<string>();
        _currentMoves.Clear();
        _currentGameSaved = false;
        _status.Text = "Ход белых";
        _hint.Text = "Выберите белую шашку.";
        RefreshBoard();

        _ = RunComputerTurnsAsync(_generation);
    }

    private void OnCellClicked(int x, int y)
    {
        if (!Board.IsInside(x, y) || _busy || _gameFinished || !IsHumanTurn)
            return;

        var legal = Rules.FindValidMotions(_board, _whiteTurn).GetAllMotions();

        if (_path.Count == 0)
        {
            if ((_whiteTurn && !_board.IsWhite(x, y)) || (!_whiteTurn && !_board.IsBlack(x, y)))
                return;

            _path.Add(new GamePoint(x, y));
            _legalMoves = legal.Where(m => m.Moves[0].X == x && m.Moves[0].Y == y).ToList();
        }
        else
        {
            var candidate = new GamePoint(x, y);
            var prefix = _path.Append(candidate).ToList();
            var matching = _legalMoves.Where(m => IsPrefix(prefix, m.Moves)).ToList();

            if (matching.Count == 0)
            {
                _path.Clear();
                _legalMoves.Clear();

                if ((_whiteTurn && _board.IsWhite(x, y)) || (!_whiteTurn && _board.IsBlack(x, y)))
                {
                    _path.Add(candidate);
                    _legalMoves = legal.Where(m => m.Moves[0].Equals(candidate)).ToList();
                }
            }
            else
            {
                _path.Add(candidate);
                var complete = matching.FirstOrDefault(m => m.Moves.Count == _path.Count);
                if (complete is not null)
                {
                    _ = ApplyMoveAsync(complete, _generation);
                    return;
                }
            }
        }

        RefreshBoard();
    }

    private PlayerOption CurrentPlayer()
        => _playerOptions.First(option => option.Name == (_whiteTurn ? _whitePlayerName : _blackPlayerName));

    /// <summary>Ручной ввод разрешён только тогда, когда ход принадлежит человеку.</summary>
    private bool IsHumanTurn => CurrentPlayer().IsHuman;

    private static bool IsPrefix(IReadOnlyList<GamePoint> prefix, IReadOnlyList<GamePoint> move)
        => prefix.Count <= move.Count && prefix.Select((point, index) => point.Equals(move[index])).All(equal => equal);

    private async Task ApplyMoveAsync(Motion move, int generation)
    {
        var movingWhite = _session.WhiteTurn;
        var validation = _session.TryApplyMove(move);
        if (validation != MotionValidationEnum.VALID)
        {
            _hint.Text = "Этот ход не подходит по правилам. Выберите подсвеченную клетку.";
            _path.Clear();
            _legalMoves.Clear();
            RefreshBoard();
            return;
        }

        _path.Clear();
        _legalMoves.Clear();
        AddHistory($"{(movingWhite ? "Белые" : "Чёрные")}: {FormatMove(move)}");

        if (CheckGameFinished())
        {
            RefreshBoard();
            return;
        }

        RefreshBoard();
        await RunComputerTurnsAsync(generation);
    }

    private async Task RunComputerTurnsAsync(int generation)
    {
        while (generation == _generation && !_gameFinished)
        {
            var player = CurrentPlayer();
            // Если агент описан сборкой и классом, не создаём его в UI-процессе:
            // даже конструктор стороннего агента может зависнуть.
            var brain = player.Descriptor is null ? player.CreateBrain?.Invoke() : null;
            if (player.Descriptor is null && brain is null)
                break;

            _busy = true;
            _status.Text = $"{player.Name} думает…";
            _hint.Text = "Компьютер перебирает возможные ходы и оценивает позиции.";
            RefreshBoard();

            Motion? motion;
            var isWhite = _session.WhiteTurn;
            using var turnCancellation = new CancellationTokenSource();
            _agentTurnCancellation = turnCancellation;
            try
            {
                var boardSnapshot = (Board)_session.Board.Clone();
                if (player.Descriptor is { } descriptor)
                {
                    motion = await AgentProcessRunner.FindMotionAsync(
                        descriptor.AssemblyPath, descriptor.TypeName, boardSnapshot, isWhite,
                        cancellationToken: turnCancellation.Token);
                }
                else
                {
                    // Резервный путь для агентов без информации о сборке.
                    motion = await Task.Run(() => brain!.FindMotion(boardSnapshot, isWhite));
                }
            }
            catch (OperationCanceledException) when (generation != _generation)
            {
                return;
            }
            catch (AgentTimeoutException exception)
            {
                _busy = false;
                FinishGame(isWhite ? "Белые проиграли: ИИ превысил лимит времени." : "Чёрные проиграли: ИИ превысил лимит времени.",
                    $"Агент {player.Name} не выбрал ход за 5 секунд. Партия завершена поражением агента.\n{exception.Message}");
                return;
            }
            catch (Exception exception)
            {
                _busy = false;
                FinishGame(isWhite ? "Белые проиграли: ошибка ИИ." : "Чёрные проиграли: ошибка ИИ.", exception.Message);
                return;
            }
            finally
            {
                if (ReferenceEquals(_agentTurnCancellation, turnCancellation))
                    _agentTurnCancellation = null;
            }

            if (generation != _generation)
                return;

            _busy = false;
            var legal = _session.GetLegalMoves();
            if (motion is null || legal.ValidateMotion(motion) != MotionValidationEnum.VALID)
            {
                FinishGame(isWhite ? "Белые проиграли: ИИ вернул недопустимый ход." : "Чёрные проиграли: ИИ вернул недопустимый ход.",
                    "Агент не смог предоставить допустимый ход.");
                return;
            }

            var movingWhite = _session.WhiteTurn;
            if (_session.TryApplyMove(motion) != MotionValidationEnum.VALID)
            {
                FinishGame(isWhite ? "Белые проиграли: ход ИИ отклонён." : "Чёрные проиграли: ход ИИ отклонён.",
                    "Игровой движок отклонил ход агента.");
                return;
            }

            AddHistory($"{(movingWhite ? "Белые" : "Чёрные")} ({player.Name}): {FormatMove(motion)}");

            if (CheckGameFinished())
            {
                RefreshBoard();
                return;
            }
        }

        _busy = false;
        RefreshBoard();
    }

    private bool CheckGameFinished()
    {
        if (_session.Result == EndGameEnum.EG_NONE)
            return false;

        var message = _session.Result switch
        {
            EndGameEnum.EG_WIN_WHITE => "Победили белые!",
            EndGameEnum.EG_WIN_BLACK => "Победили чёрные!",
            EndGameEnum.EG_DRAW => "Ничья!",
            _ => "Партия завершена."
        };

        FinishGame(message, "Партия завершена. Нажмите «Новая партия», чтобы сыграть ещё раз.");
        return true;
    }

    private void FinishGame(string result, string details)
    {
        _gameFinished = true;
        _busy = false;
        if (!_currentGameSaved)
        {
            try
            {
                GameHistoryStore.Add(new GameHistoryEntry(DateTimeOffset.Now, _whitePlayerName, _blackPlayerName, result, _currentMoves.ToArray()));

                var whiteAgent = _playerOptions.First(option => option.Name == _whitePlayerName).Descriptor;
                var blackAgent = _playerOptions.First(option => option.Name == _blackPlayerName).Descriptor;
                if (whiteAgent is not null && blackAgent is not null)
                {
                    if (result.Contains("Ничья", StringComparison.OrdinalIgnoreCase))
                        AgentStatisticsStore.RecordGame(whiteAgent, blackAgent, AgentGameOutcome.Draw);
                    else if (result.Contains("Победили белые", StringComparison.OrdinalIgnoreCase) ||
                             result.StartsWith("Чёрные проиграли", StringComparison.OrdinalIgnoreCase))
                        AgentStatisticsStore.RecordGame(whiteAgent, blackAgent, AgentGameOutcome.WhiteWin);
                    else if (result.Contains("Победили чёрные", StringComparison.OrdinalIgnoreCase) ||
                             result.StartsWith("Белые проиграли", StringComparison.OrdinalIgnoreCase))
                        AgentStatisticsStore.RecordGame(whiteAgent, blackAgent, AgentGameOutcome.BlackWin);
                }
            }
            catch (Exception exception)
            {
                _hint.Text = $"Партия завершена, но историю не удалось сохранить: {exception.Message}";
            }
            _currentGameSaved = true;
        }
        _status.Text = result;
        _hint.Text = details;
        RefreshBoard();
    }

    private void AddHistory(string entry)
    {
        var items = (_history.ItemsSource as IEnumerable<string>)?.ToList() ?? [];
        items.Add($"{items.Count + 1}. {entry}");
        _currentMoves.Add(entry);
        _history.ItemsSource = items;
        _history.ScrollIntoView(items[^1]);
    }

    private static string FormatMove(Motion motion)
        => string.Join(" → ", motion.Moves.Select(point => $"{(char)('a' + point.X)}{8 - point.Y}"));

    private static Button CreateActionButton(string text) => new()
    {
        Content = text,
        Padding = new Thickness(12, 8),
        CornerRadius = new CornerRadius(7),
        Background = new SolidColorBrush(Color.Parse("#315D91")),
        Foreground = Brushes.White,
        HorizontalContentAlignment = HorizontalAlignment.Center
    };

    private static Control? CreatePieceContent(PieceTypes piece)
    {
        if (piece == PieceTypes.None)
            return null;

        var isWhite = piece is PieceTypes.WhitePawn or PieceTypes.WhiteKing;
        var isKing = piece is PieceTypes.WhiteKing or PieceTypes.BlackKing;
        var pieceView = new Grid
        {
            Width = 58,
            Height = 58,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        pieceView.Children.Add(new Avalonia.Controls.Shapes.Ellipse
        {
            Width = 48,
            Height = 48,
            Fill = new SolidColorBrush(Color.Parse(isWhite ? "#F5F7FA" : "#202A39")),
            Stroke = new SolidColorBrush(Color.Parse(isWhite ? "#66758A" : "#D4DCE7")),
            StrokeThickness = 3,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });

        if (isKing)
        {
            pieceView.Children.Add(new TextBlock
            {
                Text = "Д",
                FontSize = 25,
                FontWeight = FontWeight.Bold,
                Foreground = new SolidColorBrush(Color.Parse(isWhite ? "#263448" : "#FFFFFF")),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
        }

        return pieceView;
    }

    private void RefreshBoard()
    {
        var legalTargets = _legalMoves
            .SelectMany(move => move.Moves.Skip(_path.Count == 0 ? 1 : _path.Count))
            .Select(point => (point.X, point.Y))
            .ToHashSet();

        for (var y = 0; y < 8; y++)
        for (var x = 0; x < 8; x++)
        {
            var piece = _board[x, y].Type;
            _cells[x, y].Child = CreatePieceContent(piece);

            var dark = (x + y) % 2 == 1;
            var (darkColor, lightColor) = _settings.BoardTheme switch
            {
                "Лесная" => ("#355C4D", "#E5E3C9"),
                "Тёплая" => ("#775B45", "#F1E0C6"),
                _ => ("#46546B", "#DCE4EF")
            };
            _cells[x, y].Background =
                _path.Any(point => point.X == x && point.Y == y) ? Brushes.Goldenrod :
                (_settings.HighlightLegalMoves && legalTargets.Contains((x, y))) ? Brushes.ForestGreen :
                dark ? new SolidColorBrush(Color.Parse(darkColor)) :
                new SolidColorBrush(Color.Parse(lightColor));

            // Ввод доступен только человеку, когда партия не завершена и ИИ не думает.
            // В режиме ИИ против ИИ все клетки остаются недоступны для ручного управления.
            _cells[x, y].IsHitTestVisible = !_busy && !_gameFinished && IsHumanTurn;
        }

        if (!_busy && !_gameFinished)
            _status.Text = _whiteTurn ? "Ход белых" : "Ход чёрных";

        if (!_busy && !_gameFinished && _path.Count == 0)
            _hint.Text = CurrentPlayer().IsHuman ? "Выберите шашку, которой хотите походить." : "Сейчас ход компьютера.";
    }
}
