using CheckersBase;
using CheckersGame;
using CheckersRules;
using Xunit;

namespace Checkers.Core.Tests;

public sealed class GameSessionTests
{
    [Fact]
    public void LegalMoveChangesTurnAndIncrementsPlyCount()
    {
        var session = new GameSession();
        var move = session.GetLegalMoves().GetAllMotions().First();

        Assert.Equal(MotionValidationEnum.VALID, session.TryApplyMove(move));
        Assert.False(session.WhiteTurn);
        Assert.Equal(1, session.PlyCount);
        Assert.Equal(EndGameEnum.EG_NONE, session.Result);
    }

    [Fact]
    public void InvalidMoveDoesNotChangeGameState()
    {
        var session = new GameSession();
        var invalid = new Motion(new Point(0, 0), new Point(1, 1));

        Assert.Equal(MotionValidationEnum.INVALID, session.TryApplyMove(invalid));
        Assert.True(session.WhiteTurn);
        Assert.Equal(0, session.PlyCount);
        Assert.Equal(12, CountPieces(session.Board, true));
    }

    [Fact]
    public void NoCaptureLimitProducesDraw()
    {
        var session = new GameSession(noCapturePlyLimit: 1, maximumPlyLimit: 20);
        var move = session.GetLegalMoves().GetAllMotions().First();

        session.TryApplyMove(move);

        Assert.Equal(EndGameEnum.EG_DRAW, session.Result);
        Assert.True(session.IsFinished);
    }

    [Fact]
    public void CapturingMoveResetsNoCaptureCounter()
    {
        var board = EmptyBoard();
        board[2, 5] = new WhitePawn();
        board[3, 4] = new BlackPawn();
        board[7, 2] = new BlackPawn();
        board[0, 5] = new WhitePawn();

        var session = new GameSession(board, noCapturePlyLimit: 1);
        var capture = session.GetLegalMoves().GetAllMotions().Single();

        session.TryApplyMove(capture);

        Assert.Equal(0, session.PliesWithoutCapture);
        Assert.Equal(EndGameEnum.EG_NONE, session.Result);
    }

    [Fact]
    public void StartingPositionIsCopiedAndCannotBeChangedFromOutside()
    {
        var initial = Board.CreateStartingBoard();
        var session = new GameSession(initial);
        initial[0, 5] = new BlankPiece();

        Assert.True(session.Board.IsWhite(0, 5));
    }

    private static int CountPieces(Board board, bool white)
    {
        var count = 0;
        for (var x = 0; x < Board.BOARD_SIZE; x++)
        for (var y = 0; y < Board.BOARD_SIZE; y++)
            if (white ? board.IsWhite(x, y) : board.IsBlack(x, y))
                count++;
        return count;
    }

    private static Board EmptyBoard()
    {
        var board = Board.CreateStartingBoard();
        for (var x = 0; x < Board.BOARD_SIZE; x++)
        for (var y = 0; y < Board.BOARD_SIZE; y++)
            board[x, y] = new BlankPiece();
        return board;
    }
}
