using System.Text.Json;

namespace Checkers.App;

/// <summary>Параметры, которые пользователь может менять в окне настроек.</summary>
public sealed record AppSettings(
    string BoardTheme = "Классическая",
    int NoCapturePlyLimit = 30,
    int MaximumPlyLimit = 300,
    IReadOnlyList<string>? PluginPaths = null,
    int TournamentGamesPerPair = 2,
    int TournamentParallelGames = 2,
    bool HighlightLegalMoves = true,
    bool ConfirmBeforeNewGame = true,
    bool ShowMoveHistory = true);

/// <summary>Загрузка и сохранение настроек между запусками приложения.</summary>
public static class AppSettingsStore
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CheckersModern");
    private static readonly string FilePath = Path.Combine(Folder, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return new AppSettings();
            var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
            return loaded with
            {
                BoardTheme = loaded.BoardTheme is "Лесная" or "Тёплая" ? loaded.BoardTheme : "Классическая",
                NoCapturePlyLimit = loaded.NoCapturePlyLimit is >= 10 and <= 100 ? loaded.NoCapturePlyLimit : 30,
                MaximumPlyLimit = loaded.MaximumPlyLimit is >= 50 and <= 1000 ? loaded.MaximumPlyLimit : 300,
                PluginPaths = (loaded.PluginPaths ?? []).Where(path => !string.IsNullOrWhiteSpace(path))
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
                TournamentGamesPerPair = loaded.TournamentGamesPerPair is >= 1 and <= 10 ? loaded.TournamentGamesPerPair : 2,
                TournamentParallelGames = loaded.TournamentParallelGames is >= 1 and <= 8 ? loaded.TournamentParallelGames : 2,
                HighlightLegalMoves = loaded.HighlightLegalMoves,
                ConfirmBeforeNewGame = loaded.ConfirmBeforeNewGame,
                ShowMoveHistory = loaded.ShowMoveHistory
            };
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(settings,
            new JsonSerializerOptions { WriteIndented = true }));
    }
}
