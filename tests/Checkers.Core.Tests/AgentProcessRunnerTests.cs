using Checkers.AI;
using CheckersBase;
using CheckersBase.BrainBase;
using CheckersRules;
using Matrix;
using Xunit;

namespace Checkers.Core.Tests;

public sealed class AgentProcessRunnerTests
{
    [Fact]
    public async Task BuiltInAgentRunsInSeparateProcessAndReturnsLegalMove()
    {
        var board = Board.CreateStartingBoard();

        var motion = await AgentProcessRunner.FindMotionAsync(
            typeof(AgentSmith).Assembly.Location,
            typeof(AgentSmith).FullName!,
            board,
            isWhite: true);

        Assert.NotNull(motion);
        Assert.Equal(MotionValidationEnum.VALID,
            Rules.FindValidMotions(board, true).ValidateMotion(motion!));
    }

    [Fact]
    public async Task ExternalPluginRunsInSeparateProcessAndReturnsLegalMove()
    {
        var board = Board.CreateStartingBoard();

        var motion = await AgentProcessRunner.FindMotionAsync(
            typeof(ExampleAgent.MyFirstAgent).Assembly.Location,
            typeof(ExampleAgent.MyFirstAgent).FullName!,
            board,
            isWhite: true);

        Assert.NotNull(motion);
        Assert.Equal(MotionValidationEnum.VALID,
            Rules.FindValidMotions(board, true).ValidateMotion(motion!));
    }

    [Fact]
    public async Task IllegalMoveFromExternalAgentIsStillRejectedByGameRules()
    {
        var board = Board.CreateStartingBoard();

        var motion = await AgentProcessRunner.FindMotionAsync(
            typeof(AgentProcessRunnerTests).Assembly.Location,
            typeof(IllegalTestAgent).FullName!,
            board,
            isWhite: true);

        Assert.NotNull(motion);
        Assert.Equal(MotionValidationEnum.INVALID,
            Rules.FindValidMotions(board, true).ValidateMotion(motion!));
    }

    [Fact]
    public async Task AgentProcessIsKilledWhenTimeLimitExpires()
    {
        var board = Board.CreateStartingBoard();
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        await Assert.ThrowsAsync<AgentTimeoutException>(() =>
            AgentProcessRunner.FindMotionAsync(
                typeof(AgentProcessRunnerTests).Assembly.Location,
                typeof(SlowTestAgent).FullName!,
                board,
                isWhite: true,
                timeLimit: TimeSpan.FromMilliseconds(300)));

        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(5),
            $"Процесс не был остановлен вовремя: {stopwatch.Elapsed}.");
    }
}

public sealed class SlowTestAgent : BrainBase
{
    public override Motion? FindMotion(Board board, bool isWhite)
    {
        Thread.Sleep(TimeSpan.FromSeconds(15));
        return null;
    }
}

public sealed class IllegalTestAgent : BrainBase
{
    public override Motion? FindMotion(Board board, bool isWhite)
        => new(new Point(7, 6), new Point(7, 5));
}
