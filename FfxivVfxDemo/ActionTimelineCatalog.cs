using Dalamud.Plugin.Services;

namespace FfxivVfxDemo;

public sealed class ActionTimelineCatalog
{
    private readonly List<ActionTimelineEntry> entries;

    public IReadOnlyList<ActionTimelineEntry> Entries => entries;

    public ActionTimelineCatalog(IDataManager dataManager, IPluginLog log)
    {
        entries = Load(dataManager, log);
    }

    private static List<ActionTimelineEntry> Load(IDataManager dataManager, IPluginLog log)
    {
        var sheet = SheetRowHelpers.GetSheet(dataManager, "ActionTimeline");
        if (sheet == null)
        {
            log.Warning("ActionTimeline sheet is unavailable.");
            return new List<ActionTimelineEntry>();
        }

        var list = new List<ActionTimelineEntry>();
        foreach (var row in sheet)
        {
            var rowId = SheetRowHelpers.TryGetRowId(row, out var id) ? id : 0u;
            var name = SheetRowHelpers.GetDisplayName(row, $"Timeline {rowId}");
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            list.Add(new ActionTimelineEntry(rowId, name));
        }

        list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return list;
    }
}

public sealed record ActionTimelineEntry(uint Id, string Name);
