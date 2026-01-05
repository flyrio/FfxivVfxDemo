using Dalamud.Plugin.Services;

namespace FfxivVfxDemo;

public sealed class BgmSceneCatalog
{
    private readonly List<BgmSceneEntry> entries;

    public IReadOnlyList<BgmSceneEntry> Entries => entries;

    public BgmSceneCatalog(IDataManager dataManager, IPluginLog log)
    {
        entries = Load(dataManager, log);
    }

    private static List<BgmSceneEntry> Load(IDataManager dataManager, IPluginLog log)
    {
        var sheet = SheetRowHelpers.GetSheet(dataManager, "BGMScene");
        if (sheet == null)
        {
            log.Warning("BGMScene sheet is unavailable.");
            return new List<BgmSceneEntry>();
        }

        var list = new List<BgmSceneEntry>();
        foreach (var row in sheet)
        {
            var rowId = SheetRowHelpers.TryGetRowId(row, out var id) ? id : 0u;
            var name = SheetRowHelpers.GetDisplayName(row, $"Scene {rowId}");
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            list.Add(new BgmSceneEntry(rowId, name));
        }

        list.Sort((a, b) => a.Id.CompareTo(b.Id));
        return list;
    }
}

public sealed record BgmSceneEntry(uint Id, string Name);
