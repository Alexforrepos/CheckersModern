using System.Text.Json;

namespace Checkers.App;

public sealed record GameHistoryEntry(
    DateTimeOffset FinishedAt,
    string WhitePlayer,
    string BlackPlayer,
    string Result,
    IReadOnlyList<string> Moves);

/// <summary>Хранит завершённые партии в пользовательской папке приложения.</summary>
public static class GameHistoryStore
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CheckersModern");
    private static readonly string FilePath = Path.Combine(Folder, "history.json");

    public static IReadOnlyList<GameHistoryEntry> Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return [];
            return JsonSerializer.Deserialize<List<GameHistoryEntry>>(File.ReadAllText(FilePath)) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public static void Add(GameHistoryEntry entry)
    {
        Directory.CreateDirectory(Folder);
        var entries = Load().ToList();
        entries.Add(entry);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(entries,
            new JsonSerializerOptions { WriteIndented = true }));
    }
}
