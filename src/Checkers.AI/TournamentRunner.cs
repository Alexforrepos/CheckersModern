using System.Collections.Concurrent;
using CheckersBase;
using CheckersBase.BrainBase;
using CheckersRules;
using CheckersGame;

namespace Checkers.AI;

public sealed record TournamentParticipant(string Name, Func<BrainBase> CreateBrain, string AssemblyPath = "", string TypeName = "");
public sealed record TournamentGameRecord(string White, string Black, string Result, int Plies, string? Reason = null);
public sealed record TournamentStanding(string Name, double Points, int Wins, int Draws, int Losses, int Games);
public sealed record TournamentProgress(int Completed, int Total, string Message);
public sealed record TournamentResult(IReadOnlyList<TournamentStanding> Standings, IReadOnlyList<TournamentGameRecord> Games);

/// <summary>
/// Проводит круговой турнир. Каждый участник играет с каждым указанное число раз,
/// а цвета распределяются по очереди. Каждый матч использует отдельные экземпляры ИИ.
/// </summary>
public static class TournamentRunner
{
    private sealed class Score
    {
        public int Wins;
        public int Draws;
        public int Losses;
        public double Points;
    }

    public static async Task<TournamentResult> RunRoundRobinAsync(
        IReadOnlyList<TournamentParticipant> participants,
        int gamesPerPair,
        int maxConcurrentGames,
        IProgress<TournamentProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (participants.Count < 2)
            throw new ArgumentException("Для турнира нужны хотя бы два участника.", nameof(participants));
        if (gamesPerPair < 1)
            throw new ArgumentOutOfRangeException(nameof(gamesPerPair));
        if (maxConcurrentGames < 1)
            throw new ArgumentOutOfRangeException(nameof(maxConcurrentGames));

        var schedule = new List<(TournamentParticipant White, TournamentParticipant Black)>();
        for (var first = 0; first < participants.Count - 1; first++)
        for (var second = first + 1; second < participants.Count; second++)
        for (var game = 0; game < gamesPerPair; game++)
        {
            var white = game % 2 == 0 ? participants[first] : participants[second];
            var black = game % 2 == 0 ? participants[second] : participants[first];
            schedule.Add((white, black));
        }

        var scores = participants.ToDictionary(item => item.Name, _ => new Score(), StringComparer.Ordinal);
        var records = new ConcurrentBag<TournamentGameRecord>();
        var completed = 0;
        using var semaphore = new SemaphoreSlim(maxConcurrentGames, maxConcurrentGames);

        var tasks = schedule.Select(async pair =>
        {
            await semaphore.WaitAsync(cancellationToken);
            try
            {
                var record = await PlayGameAsync(pair.White, pair.Black, cancellationToken);
                records.Add(record);

                lock (scores)
                {
                    var white = scores[pair.White.Name];
                    var black = scores[pair.Black.Name];
                    if (record.Result == "Ничья")
                    {
                        white.Draws++;
                        black.Draws++;
                        white.Points += 0.5;
                        black.Points += 0.5;
                    }
                    else if (record.Result == pair.White.Name)
                    {
                        white.Wins++;
                        white.Points += 1;
                        black.Losses++;
                    }
                    else
                    {
                        black.Wins++;
                        black.Points += 1;
                        white.Losses++;
                    }
                }

                var done = Interlocked.Increment(ref completed);
                progress?.Report(new TournamentProgress(done, schedule.Count,
                    $"Завершено партий: {done} из {schedule.Count}"));
            }
            finally
            {
                semaphore.Release();
            }
        }).ToArray();

        await Task.WhenAll(tasks);
        cancellationToken.ThrowIfCancellationRequested();

        var standings = scores.Select(pair =>
                new TournamentStanding(pair.Key, pair.Value.Points, pair.Value.Wins,
                    pair.Value.Draws, pair.Value.Losses,
                    pair.Value.Wins + pair.Value.Draws + pair.Value.Losses))
            .OrderByDescending(item => item.Points)
            .ThenByDescending(item => item.Wins)
            .ThenBy(item => item.Name, StringComparer.CurrentCulture)
            .ToArray();

        return new TournamentResult(standings, records.OrderBy(item => item.White)
            .ThenBy(item => item.Black).ToArray());
    }

    private static async Task<TournamentGameRecord> PlayGameAsync(
        TournamentParticipant white,
        TournamentParticipant black,
        CancellationToken cancellationToken)
    {
        var session = new GameSession();

        while (!session.IsFinished)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var participant = session.WhiteTurn ? white : black;
            var isWhite = session.WhiteTurn;
            var legal = session.GetLegalMoves();

            if (legal.NoValidMotions())
                break;

            Motion? motion;
            try
            {
                var snapshot = (Board)session.Board.Clone();
                if (!string.IsNullOrWhiteSpace(participant.AssemblyPath) &&
                    !string.IsNullOrWhiteSpace(participant.TypeName))
                {
                    motion = await AgentProcessRunner.FindMotionAsync(
                        participant.AssemblyPath, participant.TypeName, snapshot, isWhite,
                        cancellationToken: cancellationToken);
                }
                else
                {
                    // Совместимость с тестовыми агентами и программными участниками турнира.
                    var brain = participant.CreateBrain();
                    motion = await Task.Run(() => brain.FindMotion(snapshot, isWhite), cancellationToken);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (AgentTimeoutException exception)
            {
                return new TournamentGameRecord(white.Name, black.Name,
                    isWhite ? black.Name : white.Name, session.PlyCount,
                    $"{participant.Name}: превышено время на ход ({exception.Message})");
            }
            catch (Exception exception)
            {
                return new TournamentGameRecord(white.Name, black.Name,
                    isWhite ? black.Name : white.Name, session.PlyCount,
                    $"{participant.Name}: ошибка ИИ ({exception.Message})");
            }

            if (motion is null || legal.ValidateMotion(motion) != MotionValidationEnum.VALID)
                return new TournamentGameRecord(white.Name, black.Name,
                    isWhite ? black.Name : white.Name, session.PlyCount,
                    motion is null ? $"{participant.Name}: агент не вернул ход." : $"{participant.Name}: агент вернул недопустимый ход.");

            session.TryApplyMove(motion);
        }

        var winner = session.Result switch
        {
            EndGameEnum.EG_WIN_WHITE => white.Name,
            EndGameEnum.EG_WIN_BLACK => black.Name,
            _ => "Ничья"
        };

        return new TournamentGameRecord(white.Name, black.Name, winner, session.PlyCount);
    }
}
