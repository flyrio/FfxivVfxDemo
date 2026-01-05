using Dalamud.Plugin.Services;

namespace FfxivVfxDemo;

public sealed class EmoteCatalog
{
    private readonly List<EmoteEntry> entries;

    public IReadOnlyList<EmoteEntry> Entries => entries;
    public bool TimelineAvailable { get; }

    public EmoteCatalog(IDataManager dataManager, IPluginLog log)
    {
        (entries, TimelineAvailable) = Load(dataManager, log);
    }

    private static (List<EmoteEntry> Entries, bool TimelineAvailable) Load(IDataManager dataManager, IPluginLog log)
    {
        var sheet = SheetRowHelpers.GetSheet(dataManager, "Emote");
        if (sheet == null)
        {
            log.Warning("Emote sheet is unavailable.");
            return (new List<EmoteEntry>(), false);
        }

        var list = new List<EmoteEntry>();
        var hasTimeline = false;

        foreach (var row in sheet)
        {
            var rowId = SheetRowHelpers.TryGetRowId(row, out var id) ? id : 0u;
            var name = SheetRowHelpers.GetDisplayName(row, $"Emote {rowId}");
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            SheetRowHelpers.TryGetUInt16(row, out var introId, "ActionTimeline", "ActionTimelineId");
            SheetRowHelpers.TryGetUInt16(row, out var loopId, "ActionTimelineLoop", "ActionTimelineLoopId");

            if (introId != 0)
            {
                hasTimeline = true;
            }

            list.Add(new EmoteEntry(rowId, name, introId, loopId));
        }

        list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return (list, hasTimeline);
    }
}

public sealed record EmoteEntry(uint Id, string Name, ushort IntroId, ushort LoopId);
