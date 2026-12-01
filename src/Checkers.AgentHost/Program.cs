using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using CheckersBase;
using CheckersBase.BrainBase;

try
{
    var input = await Console.In.ReadToEndAsync();
    var request = JsonSerializer.Deserialize<AgentRequest>(input)
        ?? throw new InvalidOperationException("Не удалось прочитать запрос игрового приложения.");

    // Сохраняем чистый канал ответа и перенаправляем вывод библиотеки в поток ошибок
    // до загрузки её кода и вызова конструктора.
    var responseWriter = Console.Out;
    Console.SetOut(Console.Error);

    var assemblyPath = Path.GetFullPath(request.AssemblyPath);
    if (!File.Exists(assemblyPath))
        throw new FileNotFoundException("Файл библиотеки ИИ не найден.", assemblyPath);

    var loadContext = new AgentLoadContext(assemblyPath);
    var assembly = loadContext.LoadFromAssemblyPath(assemblyPath);
    var agentType = assembly.GetType(request.TypeName, throwOnError: true, ignoreCase: false)!;

    if (agentType.IsAbstract || !typeof(BrainBase).IsAssignableFrom(agentType))
        throw new InvalidOperationException("Указанный класс не является допустимым ИИ-агентом.");

    var brain = (BrainBase?)Activator.CreateInstance(agentType)
        ?? throw new InvalidOperationException("Не удалось создать экземпляр ИИ-агента.");

    var board = Board.CreateStartingBoard();
    for (var x = 0; x < Board.BOARD_SIZE; x++)
    for (var y = 0; y < Board.BOARD_SIZE; y++)
    {
        board[x, y] = (PieceTypes)request.Cells[x][y] switch
        {
            PieceTypes.None => new BlankPiece(),
            PieceTypes.WhitePawn => new WhitePawn(),
            PieceTypes.BlackPawn => new BlackPawn(),
            PieceTypes.WhiteKing => new WhiteKing(),
            PieceTypes.BlackKing => new BlackKing(),
            _ => throw new InvalidDataException("Получено неизвестное состояние клетки.")
        };
    }

    var motion = brain.FindMotion(board, request.IsWhite);
    var response = new AgentResponse(
        motion?.Moves.Select(point => new Coordinate(point.X, point.Y)).ToArray());

    responseWriter.Write(JsonSerializer.Serialize(response));
    return 0;
}
catch (Exception exception)
{
    Console.Error.Write(exception.ToString());
    return 1;
}

internal sealed record AgentRequest(string AssemblyPath, string TypeName, bool IsWhite, int[][] Cells);
internal sealed record AgentResponse(Coordinate[]? Moves);
internal sealed record Coordinate(int X, int Y);

internal sealed class AgentLoadContext : AssemblyLoadContext
{
    private readonly AssemblyDependencyResolver _resolver;
    private static readonly Assembly SharedCore = typeof(BrainBase).Assembly;

    public AgentLoadContext(string assemblyPath) : base(isCollectible: true)
        => _resolver = new AssemblyDependencyResolver(assemblyPath);

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        if (AssemblyName.ReferenceMatchesDefinition(assemblyName, SharedCore.GetName()))
            return SharedCore;

        var path = _resolver.ResolveAssemblyToPath(assemblyName);
        return path is null ? null : LoadFromAssemblyPath(path);
    }

    protected override nint LoadUnmanagedDll(string unmanagedDllName)
    {
        var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        return path is null ? nint.Zero : LoadUnmanagedDllFromPath(path);
    }
}
