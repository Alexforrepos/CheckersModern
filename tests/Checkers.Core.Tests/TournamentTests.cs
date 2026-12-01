using Checkers.AI;
using CheckersBase;
using CheckersBase.BrainBase;
using CheckersRules;
using Xunit;

namespace Checkers.Core.Tests;

public sealed class TournamentTests
{
    private sealed class FirstLegalMoveAgent : BrainBase
    {
        public override Motion? FindMotion(Board board, bool isWhite)
            => Rules.FindValidMotions(board, isWhite).GetAllMotions().FirstOrDefault();
    }

    [Fact]
    public async Task RoundRobinSchedulesEveryPairAndAwardsOnePointPerGame()
    {
        var participants = new[]
        {
            new TournamentParticipant("Первый", () => new FirstLegalMoveAgent()),
            new TournamentParticipant("Второй", () => new FirstLegalMoveAgent()),
            new TournamentParticipant("Третий", () => new FirstLegalMoveAgent())
        };

        var result = await TournamentRunner.RunRoundRobinAsync(
            participants,
            gamesPerPair: 2,
            maxConcurrentGames: 2);

        Assert.Equal(6, result.Games.Count);
        Assert.Equal(3, result.Standings.Count);
        Assert.Equal(6.0, result.Standings.Sum(row => row.Points));
        Assert.All(result.Standings, row => Assert.Equal(4, row.Games));
    }

    [Fact]
    public async Task RoundRobinRejectsLessThanTwoParticipants()
    {
        var participant = new TournamentParticipant("Один", () => new FirstLegalMoveAgent());
        await Assert.ThrowsAsync<ArgumentException>(() =>
            TournamentRunner.RunRoundRobinAsync([participant], 2, 1));
    }
}

[executed on device: AlexMachine (96868d23-4684-4f1a-9775-43a1789925b4)]