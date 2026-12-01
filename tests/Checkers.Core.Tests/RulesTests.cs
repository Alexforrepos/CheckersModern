using CheckersBase;
using CheckersRules;
using Xunit;
using Matrix;
using CheckersBase.BrainBase;

namespace Checkers.Core.Tests;

public sealed class RulesTests
{
    [Fact]
    public void BuiltInAssemblyContainsNineDemonstrationAgents()
    {
        var agents = typeof(AgentSmith).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(BrainBase).IsAssignableFrom(type))
            .Where(type => type.GetCustomAttributes(typeof(BrainInfoAttribute), false).Length > 0)
            .ToArray();

        Assert.Equal(9, agents.Length);
    }

    [Fact]
    public void StartingBoardContainsTwelvePiecesPerSide()
    {
        var board = Board.CreateStartingBoard();
        var white = 0; var black = 0;
        for (var x = 0; x < 8; x++) for (var y = 0; y < 8; y++) { if (board.IsWhite(x, y)) white++; if (board.IsBlack(x, y)) black++; }
        Assert.Equal(12, white); Assert.Equal(12, black);
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(7, 7, true)]
    [InlineData(-1, 0, false)]
    [InlineData(0, -1, false)]
    [InlineData(8, 0, false)]
    [InlineData(0, 8, false)]
    public void BoardCoordinateValidationRejectsCoordinatesOutsideBoard(int x, int y, bool expected)
    {
        Assert.Equal(expected, Board.IsInside(x, y));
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
