using System.Diagnostics;
using System.Text.Json;
using CheckersBase;

namespace Checkers.AI;

/// <summary>Запускает ход ИИ в отдельном процессе и принудительно завершает его по тайм-ауту.</summary>
public static class AgentProcessRunner
{
    public static readonly TimeSpan DefaultMoveTimeLimit = TimeSpan.FromSeconds(5);

    public static async Task<Motion?> FindMotionAsync(
        string assemblyPath,
        string typeName,
        Board board,
        bool isWhite,
        TimeSpan? timeLimit = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assemblyPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(typeName);
        ArgumentNullException.ThrowIfNull(board);

        var hostPath = Path.Combine(AppContext.BaseDirectory, "AgentHost", "Checkers.AgentHost.dll");
        if (!File.Exists(hostPath))
            throw new FileNotFoundException("Не найден изолированный исполнитель ИИ-агентов.", hostPath);

        var cells = new int[Board.BOARD_SIZE][];
        for (var x = 0; x < Board.BOARD_SIZE; x++)
        {
            cells[x] = new int[Board.BOARD_SIZE];
            for (var y = 0; y < Board.BOARD_SIZE; y++)
                cells[x][y] = (int)board[x, y].Type;
        }

        var request = new AgentRequest(Path.GetFullPath(assemblyPath), typeName, isWhite, cells);
        var json = JsonSerializer.Serialize(request);
        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add(hostPath);

        using var process = new Process { StartInfo = startInfo };
        if (!process.Start())
            throw new InvalidOperationException("Не удалось запустить отдельный процесс ИИ.");

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();

        try
        {
            await process.StandardInput.WriteAsync(json);
            process.StandardInput.Close();

            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(timeLimit ?? DefaultMoveTimeLimit);

            try
            {
                await process.WaitForExitAsync(timeoutSource.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                Terminate(process);
                throw new AgentTimeoutException(timeLimit ?? DefaultMoveTimeLimit);
            }
            catch (OperationCanceledException)
            {
                Terminate(process);
                throw;
            }

            var output = await outputTask;
            var error = await errorTask;
            if (process.ExitCode != 0)
                throw new AgentExecutionException(string.IsNullOrWhiteSpace(error)
                    ? $"Процесс ИИ завершился с кодом {process.ExitCode}."
                    : error.Trim());

            var response = JsonSerializer.Deserialize<AgentResponse>(output)
                ?? throw new AgentExecutionException("ИИ вернул пустой или неверный ответ.");

            if (response.Moves is null)
                return null;

            return new Motion(response.Moves.Select(point => new Point(point.X, point.Y)).ToArray());
        }
        finally
        {
            if (!process.HasExited)
                Terminate(process);
        }
    }

    private static void Terminate(Process process)
    {
        try
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception) { }
    }

    private sealed record AgentRequest(string AssemblyPath, string TypeName, bool IsWhite, int[][] Cells);
    private sealed record AgentResponse(Coordinate[]? Moves);
    private sealed record Coordinate(int X, int Y);
}

public sealed class AgentTimeoutException(TimeSpan limit)
    : TimeoutException($"ИИ не успел выбрать ход за {limit.TotalSeconds:0.#} секунд.");

public sealed class AgentExecutionException(string message) : Exception(message);
