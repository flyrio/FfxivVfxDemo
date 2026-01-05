using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using FfxivGameObjectId = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObjectId;
using FfxivBattleChara = FFXIVClientStructs.FFXIV.Client.Game.Character.BattleChara;

namespace FfxivVfxDemo;

public sealed unsafe class LocalStatusPlayer
{
    private readonly IClientState clientState;

    public LocalStatusPlayer(IClientState clientState, IPluginLog log)
    {
        this.clientState = clientState;
        _ = log;
    }

    public bool TryApply(uint statusId, IGameObject? target, float durationSeconds, out string message)
    {
        if (!TryResolveTarget(target, out var battleChara, out var targetName, out message))
        {
            return false;
        }

        if (statusId > ushort.MaxValue)
        {
            message = "Status id is out of range.";
            return false;
        }

        var clampedDuration = Math.Clamp(durationSeconds, 0.5f, 3600f);
        var statusManager = &battleChara->StatusManager;
        var index = statusManager->GetStatusIndex(statusId, 0xE0000000);
        if (index < 0)
        {
            statusManager->AddStatus((ushort)statusId, 0, null);
            index = statusManager->GetStatusIndex(statusId, 0xE0000000);
        }

        if (index < 0)
        {
            message = "Failed to apply status locally.";
            return false;
        }

        var source = (FfxivGameObjectId)clientState.LocalPlayer!.GameObjectId;
        var statuses = statusManager->Status;
        if ((uint)index >= (uint)statuses.Length)
        {
            message = "Failed to apply status locally.";
            return false;
        }

        ref var status = ref statuses[index];
        status.StatusId = (ushort)statusId;
        status.Param = 0;
        status.StackCount = 1;
        status.RemainingTime = clampedDuration;
        status.SourceId = source.ObjectId;

        message = $"Applied status {statusId} to {targetName} ({clampedDuration:0.0}s).";
        return true;
    }

    public bool TryRemove(uint statusId, IGameObject? target, out string message)
    {
        if (!TryResolveTarget(target, out var battleChara, out var targetName, out message))
        {
            return false;
        }

        var statusManager = &battleChara->StatusManager;
        var index = statusManager->GetStatusIndex(statusId, 0xE0000000);
        if (index < 0)
        {
            message = "Status is not present.";
            return false;
        }

        statusManager->RemoveStatus(index, 0);
        message = $"Removed status {statusId} from {targetName}.";
        return true;
    }

    private bool TryResolveTarget(IGameObject? target, out FfxivBattleChara* battleChara, out string targetName, out string message)
    {
        battleChara = null;
        targetName = "Unknown";

        var player = clientState.LocalPlayer;
        if (player == null)
        {
            message = "Local player is not available.";
            return false;
        }

        var targetObject = target ?? player;
        targetName = targetObject.Name.ToString();
        if (targetName.Length == 0)
        {
            targetName = "Target";
        }

        if (targetObject is not IBattleChara targetBattle)
        {
            message = "Target is not a battle character.";
            return false;
        }

        battleChara = (FfxivBattleChara*)targetBattle.Address;
        if (battleChara == null)
        {
            message = "Target does not support status updates.";
            return false;
        }

        message = string.Empty;
        return true;
    }
}
