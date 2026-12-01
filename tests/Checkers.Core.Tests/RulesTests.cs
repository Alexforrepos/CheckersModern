using CheckersBase;
using CheckersRules;
using Xunit;

namespace Checkers.Core.Tests;

public sealed class RulesTests
{
    [Fact]
    public void StartingBoardContainsTwelvePiecesPerSide()
    {
        var board = Board.CreateStartingBoard();
        var white = 0; var black = 0;
        for (var x = 0; x < 8; x++) for (var y = 0; y < 8; y++) { if (board.IsWhite(x, y)) white++; if (board.IsBlack(x, y)) black++; }
        Assert.Equal(12, white); Assert.Equal(12, black);
    }

    [Fact]
    public void WhiteHasSevenInitialMoves()
    {
        var moves = Rules.FindValidMotions(Board.CreateStartingBoard(), true).GetAllMotions();
        Assert.Equal(7, moves.Count);
    }

    [Fact]
    public void MandatoryCaptureIsEnforced()
    {
        var board = EmptyBoard(); board[2, 5] = new WhitePawn(); board[3, 4] = new BlackPawn(); board[7, 6] = new WhitePawn();
        var validator = Rules.FindValidMotions(board, true);
        Assert.All(validator.GetAllMotions(), move => Assert.Equal(2, move.Moves.Count));
    }

    [Fact]
    public void KingCanCaptureAndCapturedPieceIsRemoved()
    {
        var board = EmptyBoard(); board[4, 0] = new WhiteKing(); board[3, 1] = new BlackPawn();
        var move = new Motion(new Point(4, 0), new Point(0, 4));
        var validator = Rules.FindValidMotions(board, true);
        Assert.Equal(MotionValidationEnum.VALID, validator.ValidateMotion(move));
        var result = Rules.ApplyMotion(board, move, true);
        Assert.True(result.IsEmpty(3, 1));
        Assert.True(result.IsKing(0, 4));
    }

    private static Board EmptyBoard()
    {
        var board = Board.CreateStartingBoard();
        for (var x = 0; x < 8; x++) for (var y = 0; y < 8; y++) board[x, y] = new BlankPiece();
        return board;
    }
}