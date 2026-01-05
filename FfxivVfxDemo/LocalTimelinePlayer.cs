using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;

namespace FfxivVfxDemo;

public sealed unsafe class LocalTimelinePlayer
{
    private readonly IClientState clientState;

    public LocalTimelinePlayer(IClientState clientState, IPluginLog log)
    {
        this.clientState = clientState;
        _ = log;
    }

    public bool IsActorAvailable(PreviewActor actor)
    {
        var player = clientState.LocalPlayer;
        if (player == null)
        {
            return false;
        }

        var playerPtr = (Character*)player.Address;
        if (playerPtr == null)
        {
            return false;
        }

        return ResolveActor(playerPtr, actor, out _ ) != null;
    }

    public bool TryPlay(ushort introId, ushort loopId, PreviewActor actor, out string message)
    {
        if (introId == 0)
        {
            message = "Timeline id is 0.";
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

        var targetPtr = ResolveActor(playerPtr, actor, out var actorLabel);
        if (targetPtr == null)
        {
            message = $"Selected actor is not available: {actorLabel}.";
            return false;
        }

        var sequencer = &targetPtr->Timeline.TimelineSequencer;
        if (loopId != 0)
        {
            sequencer->SetSlotTimeline(1, loopId);
        }

        sequencer->PlayTimeline(introId, null);

        message = $"Played timeline {introId}/{loopId} on {actorLabel}.";
        return true;
    }

    private static Character* ResolveActor(Character* playerPtr, PreviewActor actor, out string label)
    {
        switch (actor)
        {
            case PreviewActor.Mount:
                label = "Mount";
                return playerPtr->Mount.MountObject;
            case PreviewActor.Companion:
                label = "Companion";
                return (Character*)playerPtr->CompanionData.CompanionObject;
            case PreviewActor.Ornament:
                label = "Ornament";
                return (Character*)playerPtr->OrnamentData.OrnamentObject;
            case PreviewActor.Player:
            default:
                label = "Player";
                return playerPtr;
        }
    }
}
