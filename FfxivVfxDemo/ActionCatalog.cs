using Dalamud.Plugin.Services;

namespace FfxivVfxDemo;

public sealed class ActionCatalog
{
    private readonly List<ActionEntry> entries;
    private readonly List<ActionEntry> groundEntries;

    public IReadOnlyList<ActionEntry> Entries => entries;
    public IReadOnlyList<ActionEntry> GroundEntries => groundEntries;
    public bool GroundFilterAvailable { get; }

    public ActionCatalog(IDataManager dataManager, IPluginLog log)
    {
        (entries, groundEntries, GroundFilterAvailable) = Load(dataManager, log);
    }

    private static (List<ActionEntry> Entries, List<ActionEntry> GroundEntries, bool GroundFilterAvailable) Load(IDataManager dataManager, IPluginLog log)
    {
        var sheet = SheetRowHelpers.GetSheet(dataManager, "Action");
        if (sheet == null)
        {
            log.Warning("Action sheet is unavailable.");
            return (new List<ActionEntry>(), new List<ActionEntry>(), false);
        }

        Func<object, bool>? groundSelector = null;
        var groundFilterAvailable = false;
        var list = new List<ActionEntry>();
        var groundList = new List<ActionEntry>();
        foreach (var row in sheet)
        {
            var rowId = SheetRowHelpers.TryGetRowId(row, out var id) ? id : 0u;
            var name = SheetRowHelpers.GetDisplayName(row, $"Action {rowId}");
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            if (groundSelector == null)
            {
                groundSelector = BuildGroundSelector(row.GetType(), out groundFilterAvailable);
            }

            var isGround = groundSelector?.Invoke(row) ?? false;
            var entry = new ActionEntry(rowId, name, isGround);
            list.Add(entry);
            if (isGround)
            {
                groundList.Add(entry);
            }
        }

        list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        groundList.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));

        if (!groundFilterAvailable)
        {
            groundList = new List<ActionEntry>(list);
        }

        return (list, groundList, groundFilterAvailable);
    }

    private static Func<object, bool>? BuildGroundSelector(Type rowType, out bool groundFilterAvailable)
    {
        var property = FindProperty(rowType, "TargetArea")
            ?? FindProperty(rowType, "AreaTarget")
            ?? FindProperty(rowType, "IsAreaTarget")
            ?? FindProperty(rowType, "IsTargetArea");

        if (property == null)
        {
            groundFilterAvailable = false;
            return null;
        }

        groundFilterAvailable = true;
        return row => ToBool(property.GetValue(row));
    }

    private static System.Reflection.PropertyInfo? FindProperty(Type type, string name)
    {
        return type.GetProperty(name);
    }

    private static bool ToBool(object? value)
    {
        if (value == null)
        {
            return false;
        }

        return value switch
        {
            bool b => b,
            byte b => b != 0,
            sbyte b => b != 0,
            short s => s != 0,
            ushort s => s != 0,
            int i => i != 0,
            uint i => i != 0,
            long l => l != 0,
            ulong l => l != 0,
            _ => false
        };
    }
}

public sealed record ActionEntry(uint Id, string Name, bool IsGround);
