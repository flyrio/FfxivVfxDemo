using Dalamud.Plugin.Services;

namespace FfxivVfxDemo;

public sealed class BgmCatalog
{
    private readonly List<BgmEntry> entries;

    public IReadOnlyList<BgmEntry> Entries => entries;

    public BgmCatalog(IDataManager dataManager, IPluginLog log)
    {
        entries = Load(dataManager, log);
    }

    private static List<BgmEntry> Load(IDataManager dataManager, IPluginLog log)
    {
        var sheet = SheetRowHelpers.GetSheet(dataManager, "BGM");
        if (sheet == null)
        {
            log.Warning("BGM sheet is unavailable.");
            return new List<BgmEntry>();
        }

        var list = new List<BgmEntry>();
        foreach (var row in sheet)
        {
            var rowId = SheetRowHelpers.TryGetRowId(row, out var id) ? id : 0u;
            var name = SheetRowHelpers.GetDisplayName(row, $"BGM {rowId}");
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            list.Add(new BgmEntry(rowId, name));
        }

        list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return list;
    }
}

public sealed record BgmEntry(uint Id, string Name);
