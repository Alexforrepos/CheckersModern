using System.Text.Json;

namespace Checkers.App;

public enum AgentGameOutcome
{
    WhiteWin,
    BlackWin,
    Draw
}

public sealed class AgentStatistics
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Source { get; set; } = "";
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int Draws { get; set; }
    public int Games => Wins + Losses + Draws;
    public double WinRate => Games == 0 ? 0 : 100.0 * Wins / Games;
}

/// <summary>Сохраняет статистику побед, поражений и ничьих для ИИ-агентов.</summary>
public static class AgentStatisticsStore
{
    private static readonly object Sync = new();
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CheckersModern");
    private static readonly string FilePath = Path.Combine(Folder, "agent-statistics.json");
    private static List<AgentStatistics>? _items;

    public static AgentStatistics Get(AgentDescriptor agent)
    {
        lock (Sync)
        {
            var current = FindOrCreate(agent);
            return new AgentStatistics
            {
                Id = current.Id,
                Name = current.Name,
                Source = current.Source,
                Wins = current.Wins,
                Losses = current.Losses,
                Draws = current.Draws
            };
        }
    }

    public static void RecordGame(AgentDescriptor white, AgentDescriptor black, AgentGameOutcome outcome)
    {
        lock (Sync)
        {
            var whiteStats = FindOrCreate(white);
            var blackStats = FindOrCreate(black);

            switch (outcome)
            {
                case AgentGameOutcome.WhiteWin:
                    whiteStats.Wins++;
                    blackStats.Losses++;
                    break;
                case AgentGameOutcome.BlackWin:
                    blackStats.Wins++;
                    whiteStats.Losses++;
                    break;
                default:
                    whiteStats.Draws++;
                    blackStats.Draws++;
                    break;
            }

            Directory.CreateDirectory(Folder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(_items,
                new JsonSerializerOptions { WriteIndented = true }));
        }
    }

    private static AgentStatistics FindOrCreate(AgentDescriptor agent)
    {
        _items ??= Load();
        var id = $"{agent.Name}|{agent.Source}|{agent.Author}|{agent.Group}|{agent.TypeName}";
        var item = _items.FirstOrDefault(entry => entry.Id == id);
        if (item is not null)
            return item;

        item = new AgentStatistics { Id = id, Name = agent.Name, Source = agent.Source };
        _items.Add(item);
        return item;
    }

    private static List<AgentStatistics> Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return [];
            return JsonSerializer.Deserialize<List<AgentStatistics>>(File.ReadAllText(FilePath)) ?? [];
        }
        catch
        {
            return [];
        }
    }
}
