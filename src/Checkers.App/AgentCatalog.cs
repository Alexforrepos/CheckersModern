using System.Reflection;
using System.Runtime.Loader;
using CheckersBase;
using CheckersBase.BrainBase;
using Matrix;

namespace Checkers.App;

/// <summary>
/// Описание одного доступного игрока. Для человека фабрика ИИ отсутствует.
/// Для бота фабрика создаёт новый экземпляр перед каждой партией.
/// </summary>
public sealed record AgentDescriptor(string Name, Func<BrainBase>? CreateBrain, string Source, string Author = "", string Group = "", string TypeName = "", string AssemblyPath = "")
{
    public bool IsHuman => CreateBrain is null;
    public override string ToString() => Name;
}

/// <summary>
/// Находит встроенных агентов и подключает доверенные пользовательские DLL.
/// Загруженные контексты удерживаются до закрытия приложения, чтобы типы плагинов оставались доступны.
/// </summary>
public static class AgentCatalog
{
    private static readonly List<PluginLoadContext> PluginContexts = [];

    public static IReadOnlyList<AgentDescriptor> DiscoverBuiltIn()
    {
        return typeof(AgentSmith).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(BrainBase).IsAssignableFrom(type))
            .Where(type => type.GetConstructor(Type.EmptyTypes) is not null)
            .Select(type =>
            {
                var metadata = type.GetCustomAttribute<BrainInfoAttribute>();
                var name = string.IsNullOrWhiteSpace(metadata?.BrainName) ? type.Name : metadata.BrainName;
                return new AgentDescriptor(name, () => (BrainBase)Activator.CreateInstance(type)!, "Встроенный", metadata?.Student ?? "", metadata?.StudentGroup ?? "", type.FullName ?? type.Name, typeof(AgentSmith).Assembly.Location);
            })
            .OrderBy(agent => agent.Name, StringComparer.CurrentCulture)
            .ToArray();
    }

    public static IReadOnlyList<AgentDescriptor> LoadPlugin(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("Файл библиотеки не найден.", path);

        var fullPath = Path.GetFullPath(path);
        var context = new PluginLoadContext(fullPath);
        try
        {
            var assembly = context.LoadFromAssemblyPath(fullPath);
            var types = GetLoadableTypes(assembly);
            var agents = types
                .Where(type => type is { IsAbstract: false, IsClass: true } && typeof(BrainBase).IsAssignableFrom(type))
                .Where(type => type.GetConstructor(Type.EmptyTypes) is not null)
                .Select(type =>
                {
                    var metadata = type.GetCustomAttribute<BrainInfoAttribute>();
                    var name = string.IsNullOrWhiteSpace(metadata?.BrainName) ? type.Name : metadata.BrainName;
                    return new AgentDescriptor(name, () => (BrainBase)Activator.CreateInstance(type)!, Path.GetFileName(fullPath), metadata?.Student ?? "", metadata?.StudentGroup ?? "", type.FullName ?? type.Name, fullPath);
                })
                .ToArray();

            if (agents.Length == 0)
                throw new InvalidOperationException("В библиотеке не найдено ни одного совместимого ИИ-агента с открытым конструктором без параметров.");

            PluginContexts.Add(context);
            return agents;
        }
        catch
        {
            context.Unload();
            throw;
        }
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.OfType<Type>();
        }
    }

    private sealed class PluginLoadContext : AssemblyLoadContext
    {
        private readonly AssemblyDependencyResolver _resolver;
        private static readonly Assembly SharedCoreAssembly = typeof(BrainBase).Assembly;

        public PluginLoadContext(string pluginPath) : base(isCollectible: true)
        {
            _resolver = new AssemblyDependencyResolver(pluginPath);
        }

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            // Контракт игры должен быть единым: плагин и приложение используют один и тот же BrainBase.
            if (AssemblyName.ReferenceMatchesDefinition(assemblyName, SharedCoreAssembly.GetName()))
                return SharedCoreAssembly;

            var path = _resolver.ResolveAssemblyToPath(assemblyName);
            return path is null ? null : LoadFromAssemblyPath(path);
        }

        protected override nint LoadUnmanagedDll(string unmanagedDllName)
        {
            var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
            return path is null ? nint.Zero : LoadUnmanagedDllFromPath(path);
        }
    }
}
