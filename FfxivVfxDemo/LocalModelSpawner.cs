using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;

namespace FfxivVfxDemo;

public sealed unsafe class LocalModelSpawner
{
    private readonly IClientState clientState;
    private readonly Dictionary<ModelType, ushort> originalIds = new();
    private readonly Dictionary<ModelType, ushort> spawnedIds = new();

    public LocalModelSpawner(IClientState clientState, IPluginLog log)
    {
        this.clientState = clientState;
        _ = log;
    }

    public ushort? GetSpawnedId(ModelType type)
    {
        return spawnedIds.TryGetValue(type, out var id) ? id : null;
    }

    public ushort? GetOriginalId(ModelType type)
    {
        return originalIds.TryGetValue(type, out var id) ? id : null;
    }

    public bool TrySpawn(ModelEntry entry, out string message)
    {
        var player = clientState.LocalPlayer;
        if (player == null)
        {
            message = "Local player is not available.";
            return false;
        }

        var playerPtr = (Character*)player.Address;
        if (playerPtr == null)
        {
            message = "Player character pointer is not available.";
            return false;
        }

        if (!TryConvertId(entry.Id, out var id, out message))
        {
            return false;
        }

        switch (entry.Type)
        {
            case ModelType.Mount:
                if (playerPtr->Mount.MountId != 0)
                {
                    message = "Mount already present. Dismount first if you want to override.";
                    return false;
                }

                CaptureOriginal(ModelType.Mount, playerPtr->Mount.MountId);
                playerPtr->Mount.CreateAndSetupMount(id, 0, 0, 0, 0, 0, 0);
                spawnedIds[ModelType.Mount] = (ushort)id;
                message = $"Spawned local mount {entry.Name} ({entry.Id}).";
                return true;
            case ModelType.Companion:
                CaptureOriginal(ModelType.Companion, playerPtr->CompanionData.CompanionId);
                playerPtr->CompanionData.SetupCompanion(id, 0);
                spawnedIds[ModelType.Companion] = (ushort)id;
                message = $"Spawned local companion {entry.Name} ({entry.Id}).";
                return true;
            case ModelType.Ornament:
                CaptureOriginal(ModelType.Ornament, playerPtr->OrnamentData.OrnamentId);
                playerPtr->OrnamentData.SetupOrnament(id, 0);
                spawnedIds[ModelType.Ornament] = (ushort)id;
                message = $"Spawned local ornament {entry.Name} ({entry.Id}).";
                return true;
            default:
                message = "Unsupported model type.";
                return false;
        }
    }

    public bool TryRestore(ModelType type, out string message)
    {
        if (!originalIds.TryGetValue(type, out var originalId))
        {
            message = "No original state captured for this model type.";
            return false;
        }

        var player = clientState.LocalPlayer;
        if (player == null)
        {
            message = "Local player is not available.";
            return false;
        }

        var playerPtr = (Character*)player.Address;
        if (playerPtr == null)
        {
            message = "Player character pointer is not available.";
            return false;
        }

        switch (type)
        {
            case ModelType.Mount:
                playerPtr->Mount.SetupMount((short)originalId, 0, 0, 0, 0);
                spawnedIds.Remove(ModelType.Mount);
                message = "Restored mount state (best-effort).";
                return true;
            case ModelType.Companion:
                playerPtr->CompanionData.SetupCompanion((short)originalId, 0);
                spawnedIds.Remove(ModelType.Companion);
                message = "Restored companion state (best-effort).";
                return true;
            case ModelType.Ornament:
                playerPtr->OrnamentData.SetupOrnament((short)originalId, 0);
                spawnedIds.Remove(ModelType.Ornament);
                message = "Restored ornament state (best-effort).";
                return true;
            default:
                message = "Unsupported model type.";
                return false;
        }
    }

    private static bool TryConvertId(uint rawId, out short id, out string message)
    {
        if (rawId > short.MaxValue)
        {
            message = "Id is out of range for this model type.";
            id = 0;
            return false;
        }

        id = (short)rawId;
        message = string.Empty;
        return true;
    }

    private void CaptureOriginal(ModelType type, ushort currentId)
    {
        if (!originalIds.ContainsKey(type))
        {
            originalIds[type] = currentId;
        }
    }
}
