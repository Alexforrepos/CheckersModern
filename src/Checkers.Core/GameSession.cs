using CheckersBase;
using CheckersRules;

namespace CheckersGame;

/// <summary>
/// Управляет состоянием одной партии независимо от графического интерфейса.
/// Этот же класс используется обычной игрой и турнирами, поэтому правила завершения и применения ходов едины.
/// </summary>
public sealed class GameSession
{
    private readonly int _noCapturePlyLimit;
    private readonly int _maximumPlyLimit;

    /// <summary>Текущая доска. Не изменяйте её напрямую — используйте TryApplyMove.</summary>
    public Board Board { get; private set; }

    /// <summary>Чей сейчас ход: true — белые, false — чёрные.</summary>
    public bool WhiteTurn { get; private set; } = true;

    /// <summary>Число ходов обеих сторон подряд без взятия.</summary>
    public int PliesWithoutCapture { get; private set; }

    /// <summary>Общее количество выполненных ходов.</summary>
    public int PlyCount { get; private set; }

    /// <summary>Результат партии. EG_NONE означает, что партия продолжается.</summary>
    public EndGameEnum Result { get; private set; } = EndGameEnum.EG_NONE;

    public bool IsFinished => Result != EndGameEnum.EG_NONE;

    public GameSession(Board? startingBoard = null, int noCapturePlyLimit = 30, int maximumPlyLimit = 300)
    {
        if (noCapturePlyLimit < 1)
            throw new ArgumentOutOfRangeException(nameof(noCapturePlyLimit));
        if (maximumPlyLimit < 1)
            throw new ArgumentOutOfRangeException(nameof(maximumPlyLimit));

        _noCapturePlyLimit = noCapturePlyLimit;
        _maximumPlyLimit = maximumPlyLimit;
        Board = startingBoard is null
            ? Board.CreateStartingBoard()
            : (Board)startingBoard.Clone();

        UpdateResult();
    }

    /// <summary>Возвращает все допустимые ходы текущего игрока.</summary>
    public MotionValidator GetLegalMoves() => Rules.FindValidMotions(Board, WhiteTurn);

    /// <summary>
    /// Проверяет и выполняет ход текущего игрока.
    /// При недопустимом ходе состояние партии не меняется.
    /// После допустимого хода автоматически переключает цвет и проверяет завершение партии.
    /// </summary>
    public MotionValidationEnum TryApplyMove(Motion motion)
    {
        ArgumentNullException.ThrowIfNull(motion);

        if (IsFinished)
            return MotionValidationEnum.INVALID;

        var validation = GetLegalMoves().ValidateMotion(motion);
        if (validation != MotionValidationEnum.VALID)
            return validation;

        Board = Rules.ApplyMotion(Board, motion, WhiteTurn, out var captured);
        PlyCount++;
        PliesWithoutCapture = captured ? 0 : PliesWithoutCapture + 1;
        WhiteTurn = !WhiteTurn;
        UpdateResult();

        return MotionValidationEnum.VALID;
    }

    private void UpdateResult()
    {
        Result = Rules.CheckGameOver(Board);
        if (Result != EndGameEnum.EG_NONE)
            return;

        if (Rules.FindValidMotions(Board, WhiteTurn).NoValidMotions())
        {
            Result = WhiteTurn ? EndGameEnum.EG_WIN_BLACK : EndGameEnum.EG_WIN_WHITE;
            return;
        }

        if (PliesWithoutCapture >= _noCapturePlyLimit || PlyCount >= _maximumPlyLimit)
            Result = EndGameEnum.EG_DRAW;
    }
}
