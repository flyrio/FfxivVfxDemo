using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FfxivGameObjectId = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObjectId;

namespace FfxivVfxDemo;

public sealed unsafe class LocalActionEffectPlayer
{
    private readonly IClientState clientState;
    private readonly IPluginLog log;
    private uint sequence;

    public LocalActionEffectPlayer(IClientState clientState, IPluginLog log)
    {
        this.clientState = clientState;
        this.log = log;
    }

    public bool TryPlay(uint actionId, IGameObject? target, out string message)
    {
        return TryPlayInternal(actionId, target, null, out message, isGround: false);
    }

    public bool TryPlayGround(uint actionId, IGameObject? target, bool useTargetPosition, out string message)
    {
        var player = clientState.LocalPlayer;
        if (player == null)
        {
            message = "Local player is not available.";
            return false;
        }

        var location = useTargetPosition && target != null ? target.Position : player.Position;
        return TryPlayInternal(actionId, target, location, out message, isGround: true);
    }

    private bool TryPlayInternal(uint actionId, IGameObject? target, Vector3? groundLocation, out string message, bool isGround)
    {
        var player = clientState.LocalPlayer;
        if (player == null)
        {
            message = "Local player is not available.";
            return false;
        }

        var targetObject = target ?? player;
        var casterPtr = (Character*)player.Address;
        if (casterPtr == null)
        {
            message = "Player character pointer is not available.";
            return false;
        }

        var targetId = (FfxivGameObjectId)targetObject.GameObjectId;
        var header = new ActionEffectHandler.Header
        {
            AnimationTargetId = targetId,
            ActionId = actionId,
            GlobalSequence = ++sequence,
            AnimationLock = 0.1f,
            SourceSequence = 0,
            RotationInt = RotationToUInt16(player.Rotation),
            SpellId = (ushort)ActionManager.GetSpellIdForAction(ActionType.Action, actionId),
            AnimationVariation = 0,
            ActionType = ActionType.Action,
            Flags = 0,
            NumTargets = 1,
        };

        var effects = stackalloc ActionEffectHandler.TargetEffects[1];
        effects[0] = default;

        var targets = stackalloc FfxivGameObjectId[1];
        targets[0] = targetId;

        Vector3 location = default;
        Vector3* locationPtr = null;
        if (groundLocation.HasValue)
        {
            location = groundLocation.Value;
            locationPtr = &location;
        }

        ActionEffectHandler.Receive(player.EntityId, casterPtr, locationPtr, &header, effects, targets);

        if (isGround)
        {
            message = $"Played ground effect {actionId} near {targetObject.Name}.";
        }
        else
        {
            message = $"Played action {actionId} on {targetObject.Name}.";
        }
        return true;
    }

    private static ushort RotationToUInt16(float radians)
    {
        var normalized = (radians + MathF.PI) / (2f * MathF.PI);
        normalized = Math.Clamp(normalized, 0f, 1f);
        return (ushort)MathF.Round(normalized * ushort.MaxValue);
    }
}
