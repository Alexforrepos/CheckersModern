using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using CheckersBase;
using CheckersBase.BrainBase;
using CheckersRules;
using Matrix;
using GamePoint = CheckersBase.Point;

namespace Checkers.App;

public sealed class MainWindow : Window
{
    private Board _board = Board.CreateStartingBoard();
    private bool _whiteTurn = true;
    private readonly Button[,] _cells = new Button[8, 8];
    private readonly TextBlock _status = new() { FontSize = 18, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _hint = new() { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.LightGray };
    private readonly ComboBox _opponent = new() { ItemsSource = new[] { "Локальный ИИ — Agent Smith", "Два игрока" }, SelectedIndex = 0, MinWidth = 210 };
    private readonly Button _newGame = new() { Content = "Новая игра" };
    private readonly List<GamePoint> _path = [];
    private List<Motion> _legalMoves = [];
    private bool _busy;

    public MainWindow()
    {
        Title = "Checkers — Cross-platform AI Board";
        Width = 900; Height = 760; MinWidth = 650; MinHeight = 620;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        BuildLayout();
        _newGame.Click += (_, _) => NewGame();
        _opponent.SelectionChanged += (_, _) => NewGame();
        RefreshBoard();
    }

    private void BuildLayout()
    {
        var root = new Grid { Margin = new Thickness(24), RowDefinitions = new RowDefinitions("Auto,*,Auto"), ColumnDefinitions = new ColumnDefinitions("*,280"), RowSpacing = 18, ColumnSpacing = 24 };
        var header = new StackPanel { Spacing = 5 };
        header.Children.Add(new TextBlock { Text = "CHECKERS", FontSize = 30, FontWeight = FontWeight.Bold, LetterSpacing = 3 });
        header.Children.Add(new TextBlock { Text = "Russian draughts · AI opponent · .NET 10", Foreground = Brushes.LightGray });
        root.Children.Add(header); Grid.SetColumnSpan(header, 2);

        var boardGrid = new Grid { RowSpacing = 0, ColumnSpacing = 0, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Center };
        for (var i = 0; i < 8; i++) { boardGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star)); boardGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star)); }
        for (var y = 0; y < 8; y++) for (var x = 0; x < 8; x++)
        {
            var button = new Button { Padding = new Thickness(0), CornerRadius = new CornerRadius(0), FontSize = 38, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, MinHeight = 48 };
            button.Click += (_, _) => OnCellClicked(x, y);
            _cells[x, y] = button; boardGrid.Children.Add(button); Grid.SetRow(button, y); Grid.SetColumn(button, x);
        }
        root.Children.Add(boardGrid); Grid.SetRow(boardGrid, 1);

        var side = new StackPanel { Spacing = 16, VerticalAlignment = VerticalAlignment.Center };
        side.Children.Add(new TextBlock { Text = "GAME STATUS", FontSize = 12, FontWeight = FontWeight.Bold, Foreground = Brushes.LightGray });
        side.Children.Add(_status);
        side.Children.Add(new Separator());
        side.Children.Add(new TextBlock { Text = "OPPONENT", FontSize = 12, FontWeight = FontWeight.Bold, Foreground = Brushes.LightGray });
        side.Children.Add(_opponent);
        side.Children.Add(_newGame);
        side.Children.Add(new Separator());
        side.Children.Add(new TextBlock { Text = "HOW TO PLAY", FontSize = 12, FontWeight = FontWeight.Bold, Foreground = Brushes.LightGray });
        side.Children.Add(new TextBlock { Text = "Select one of your pieces, then select a highlighted destination. Captures and multi-jumps are enforced by the original Russian draughts rules engine.", TextWrapping = TextWrapping.Wrap });
        side.Children.Add(_hint);
        root.Children.Add(side); Grid.SetColumn(side, 1); Grid.SetRow(side, 1);
        var footer = new TextBlock { Text = "Cross-platform desktop · Windows / Linux / macOS", Foreground = Brushes.Gray, HorizontalAlignment = HorizontalAlignment.Center };
        root.Children.Add(footer); Grid.SetRow(footer, 2); Grid.SetColumnSpan(footer, 2);
        Content = root;
    }

    private void NewGame()
    {
        _board = Board.CreateStartingBoard(); _whiteTurn = true; _path.Clear(); _busy = false; _hint.Text = "Выберите белую шашку."; RefreshBoard();
    }

    private void OnCellClicked(int x, int y)
    {
        if (_busy || (!_whiteTurn && _opponent.SelectedIndex == 0)) return;
        var legal = Rules.FindValidMotions(_board, _whiteTurn).GetAllMotions();
        if (_path.Count == 0)
        {
            if ((_whiteTurn && !_board.IsWhite(x, y)) || (!_whiteTurn && !_board.IsBlack(x, y))) return;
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
                _path.Clear(); _legalMoves.Clear();
                if ((_whiteTurn && _board.IsWhite(x, y)) || (!_whiteTurn && _board.IsBlack(x, y))) { _path.Add(candidate); _legalMoves = legal.Where(m => m.Moves[0].Equals(candidate)).ToList(); }
            }
            else
            {
                _path.Add(candidate);
                var complete = matching.FirstOrDefault(m => m.Moves.Count == _path.Count);
                if (complete is not null) { ApplyMove(complete); return; }
            }
        }
        RefreshBoard();
    }

    private static bool IsPrefix(IReadOnlyList<GamePoint> prefix, IReadOnlyList<GamePoint> move)
        => prefix.Count <= move.Count && prefix.Select((p, i) => p.Equals(move[i])).All(x => x);

    private async void ApplyMove(Motion move)
    {
        var previous = _board;
        _board = Rules.ApplyMotion(_board, move, _whiteTurn, out _);
        _path.Clear(); _legalMoves.Clear(); _whiteTurn = !_whiteTurn;
        var result = Rules.CheckGameOver(_board);
        if (result != EndGameEnum.EG_NONE || Rules.FindValidMotions(_board, _whiteTurn).NoValidMotions())
        {
            if (result == EndGameEnum.EG_NONE) result = _whiteTurn ? EndGameEnum.EG_WIN_BLACK : EndGameEnum.EG_WIN_WHITE;
            _status.Text = result == EndGameEnum.EG_DRAW ? "Ничья" : result == EndGameEnum.EG_WIN_WHITE ? "Победили белые" : "Победили чёрные";
            _hint.Text = "Партия завершена. Нажмите «Новая игра»."; RefreshBoard(); return;
        }
        RefreshBoard();
        if (!_whiteTurn && _opponent.SelectedIndex == 0)
        {
            _busy = true; _status.Text = "ИИ думает…"; _hint.Text = "Agent Smith анализирует позицию (minimax + alpha-beta)."; RefreshBoard();
            try
            {
                var ai = await Task.Run(() => new AgentSmith().FindMotion(_board, false));
                if (ai is not null) { _board = Rules.ApplyMotion(_board, ai, false); _whiteTurn = true; }
                else { _status.Text = "ИИ не нашёл ход"; }
            }
            finally { _busy = false; }
            var aiResult = Rules.CheckGameOver(_board);
            if (aiResult != EndGameEnum.EG_NONE || Rules.FindValidMotions(_board, true).NoValidMotions())
                _status.Text = aiResult == EndGameEnum.EG_DRAW ? "Ничья" : aiResult == EndGameEnum.EG_WIN_WHITE ? "Победили белые" : aiResult == EndGameEnum.EG_WIN_BLACK ? "Победили чёрные" : "Победили чёрные";
            RefreshBoard();
        }
    }

    private void RefreshBoard()
    {
        var legalTargets = _legalMoves.SelectMany(m => m.Moves.Skip(_path.Count == 0 ? 1 : _path.Count)).Select(p => (p.X, p.Y)).ToHashSet();
        for (var y = 0; y < 8; y++) for (var x = 0; x < 8; x++)
        {
            var piece = _board[x, y].Type;
            _cells[x, y].Content = piece switch { PieceTypes.WhitePawn => "⛀", PieceTypes.WhiteKing => "♔", PieceTypes.BlackPawn => "⛂", PieceTypes.BlackKing => "♚", _ => "" };
            var dark = (x + y) % 2 == 1;
            _cells[x, y].Background = _path.Any(p => p.X == x && p.Y == y) ? Brushes.Goldenrod : legalTargets.Contains((x, y)) ? Brushes.ForestGreen : dark ? new SolidColorBrush(Color.Parse("#46546B")) : new SolidColorBrush(Color.Parse("#DCE4EF"));
            _cells[x, y].Foreground = piece is PieceTypes.WhitePawn or PieceTypes.WhiteKing ? Brushes.White : Brushes.Black;
            _cells[x, y].IsEnabled = !_busy;
        }
        if (!_busy && _status.Text != "Победили белые" && _status.Text != "Победили чёрные" && _status.Text != "Ничья") _status.Text = _whiteTurn ? "Ход белых" : "Ход чёрных";
        if (_path.Count == 0) _hint.Text = _whiteTurn ? "Ваш ход. Выберите белую шашку." : _opponent.SelectedIndex == 0 ? "Ход компьютера." : "Выберите чёрную шашку.";
    }
}