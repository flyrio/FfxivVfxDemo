using Dalamud.Plugin.Services;

namespace FfxivVfxDemo;

public sealed class ModelCatalog
{
    private readonly List<ModelEntry> mounts;
    private readonly List<ModelEntry> companions;
    private readonly List<ModelEntry> ornaments;

    public IReadOnlyList<ModelEntry> Mounts => mounts;
    public IReadOnlyList<ModelEntry> Companions => companions;
    public IReadOnlyList<ModelEntry> Ornaments => ornaments;

    public ModelCatalog(IDataManager dataManager, IPluginLog log)
    {
        mounts = LoadSheet(log, ModelType.Mount, "Mount", SheetRowHelpers.GetSheet(dataManager, "Mount"));
        companions = LoadSheet(log, ModelType.Companion, "Companion", SheetRowHelpers.GetSheet(dataManager, "Companion"));
        ornaments = LoadSheet(log, ModelType.Ornament, "Ornament", SheetRowHelpers.GetSheet(dataManager, "Ornament"));
    }

    private static List<ModelEntry> LoadSheet(IPluginLog log, ModelType type, string fallbackPrefix, System.Collections.IEnumerable? sheet)
    {
        if (sheet == null)
        {
            log.Warning($"{fallbackPrefix} sheet is unavailable.");
            return new List<ModelEntry>();
        }

        var list = new List<ModelEntry>();
        foreach (var row in sheet)
        {
            var rowId = SheetRowHelpers.TryGetRowId(row, out var id) ? id : 0u;
            var name = SheetRowHelpers.GetDisplayName(row, $"{fallbackPrefix} {rowId}");
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            list.Add(new ModelEntry(rowId, name, type));
        }

        list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return list;
    }
}

public enum ModelType
{
    Mount,
    Companion,
    Ornament
}

public sealed record ModelEntry(uint Id, string Name, ModelType Type);
