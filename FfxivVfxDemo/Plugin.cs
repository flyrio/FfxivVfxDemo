using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using Dalamud.Game.Command;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace FfxivVfxDemo;

public sealed class Plugin : IDalamudPlugin
{
    private static bool resolverInstalled;
    public string Name => "FFXIV VFX Demo";

    private const string CommandName = "/vfxdemo";

    [PluginService] private static IDalamudPluginInterface PluginInterface { get; set; } = null!;
    [PluginService] private static ICommandManager CommandManager { get; set; } = null!;
    [PluginService] private static IDataManager DataManager { get; set; } = null!;
    [PluginService] private static IClientState ClientState { get; set; } = null!;
    [PluginService] private static IObjectTable ObjectTable { get; set; } = null!;
    [PluginService] private static IPluginLog Log { get; set; } = null!;

    private readonly VfxDemoWindow window;

    public Plugin()
    {
        EnsureAssemblyResolver();

        var actionCatalog = new ActionCatalog(DataManager, Log);
        var emoteCatalog = new EmoteCatalog(DataManager, Log);
        var timelineCatalog = new ActionTimelineCatalog(DataManager, Log);
        var modelCatalog = new ModelCatalog(DataManager, Log);
        var statusCatalog = new StatusCatalog(DataManager, Log);
        var bgmCatalog = new BgmCatalog(DataManager, Log);
        var bgmSceneCatalog = new BgmSceneCatalog(DataManager, Log);

        var actionPlayer = new LocalActionEffectPlayer(ClientState, Log);
        var timelinePlayer = new LocalTimelinePlayer(ClientState, Log);
        var modelSpawner = new LocalModelSpawner(ClientState, Log);
        var statusPlayer = new LocalStatusPlayer(ClientState, Log);
        var bgmPlayer = new LocalBgmPlayer(ClientState, Log);

        window = new VfxDemoWindow(
            actionCatalog,
            emoteCatalog,
            timelineCatalog,
            modelCatalog,
            statusCatalog,
            bgmCatalog,
            bgmSceneCatalog,
            actionPlayer,
            timelinePlayer,
            modelSpawner,
            statusPlayer,
            bgmPlayer,
            ObjectTable,
            Log);
        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open the local VFX demo window."
        });

        PluginInterface.UiBuilder.Draw += DrawUi;
        PluginInterface.UiBuilder.OpenConfigUi += OpenUi;
    }

    public void Dispose()
    {
        PluginInterface.UiBuilder.Draw -= DrawUi;
        PluginInterface.UiBuilder.OpenConfigUi -= OpenUi;

        CommandManager.RemoveHandler(CommandName);
        window.Dispose();
    }

    private void OnCommand(string command, string args)
    {
        OpenUi();
    }

    private void DrawUi()
    {
        window.Draw();
    }

    private void OpenUi()
    {
        window.IsOpen = true;
    }

    private static void EnsureAssemblyResolver()
    {
        if (resolverInstalled)
        {
            return;
        }

        resolverInstalled = true;
        var loadContext = AssemblyLoadContext.GetLoadContext(Assembly.GetExecutingAssembly());
        if (loadContext != null)
        {
            loadContext.Resolving += ResolveAssembly;
        }

        AppDomain.CurrentDomain.AssemblyResolve += ResolveAssembly;

        if (!IsImGuiLoaded())
        {
            TryLoadImGui(loadContext);
        }
    }

    private static Assembly? ResolveAssembly(AssemblyLoadContext context, AssemblyName name)
    {
        if (!string.Equals(name.Name, "ImGui.NET", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return TryLoadImGui(context);
    }

    private static Assembly? ResolveAssembly(object? sender, ResolveEventArgs args)
    {
        var requested = new AssemblyName(args.Name).Name;
        if (!string.Equals(requested, "ImGui.NET", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var loadContext = AssemblyLoadContext.GetLoadContext(Assembly.GetExecutingAssembly());
        return TryLoadImGui(loadContext);
    }

    private static bool IsImGuiLoaded()
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Any(assembly => string.Equals(assembly.GetName().Name, "ImGui.NET", StringComparison.OrdinalIgnoreCase));
    }

    private static Assembly? TryLoadImGui(AssemblyLoadContext? loadContext)
    {
        foreach (var path in EnumerateImGuiPaths())
        {
            if (!File.Exists(path))
            {
                continue;
            }

            try
            {
                return loadContext?.LoadFromAssemblyPath(path) ?? Assembly.LoadFrom(path);
            }
            catch
            {
                // Ignore and continue searching.
            }
        }

        return null;
    }

    private static IEnumerable<string> EnumerateImGuiPaths()
    {
        foreach (var dir in EnumerateImGuiSearchDirs())
        {
            if (string.IsNullOrWhiteSpace(dir))
            {
                continue;
            }

            yield return Path.Combine(dir, "ImGui.NET.dll");
        }
    }

    private static IEnumerable<string> EnumerateImGuiSearchDirs()
    {
        yield return Path.GetDirectoryName(typeof(IDalamudPluginInterface).Assembly.Location);
        yield return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        yield return Environment.GetEnvironmentVariable("DALAMUD_HOME");
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
    }
}
