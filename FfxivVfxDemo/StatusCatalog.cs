using Dalamud.Plugin.Services;

namespace FfxivVfxDemo;

public sealed class StatusCatalog
{
    private readonly List<StatusEntry> entries;

    public IReadOnlyList<StatusEntry> Entries => entries;

    public StatusCatalog(IDataManager dataManager, IPluginLog log)
    {
        entries = Load(dataManager, log);
    }

    private static List<StatusEntry> Load(IDataManager dataManager, IPluginLog log)
    {
        var sheet = SheetRowHelpers.GetSheet(dataManager, "Status");
        if (sheet == null)
        {
            log.Warning("Status sheet is unavailable.");
            return new List<StatusEntry>();
        }

        var list = new List<StatusEntry>();
        foreach (var row in sheet)
        {
            var rowId = SheetRowHelpers.TryGetRowId(row, out var id) ? id : 0u;
            var name = SheetRowHelpers.GetDisplayName(row, $"Status {rowId}");
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            list.Add(new StatusEntry(rowId, name));
        }

        list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return list;
    }
}

public sealed record StatusEntry(uint Id, string Name);
