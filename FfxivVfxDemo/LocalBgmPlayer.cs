using Dalamud.Plugin.Services;

namespace FfxivVfxDemo;

public sealed class LocalBgmPlayer
{
    private readonly IClientState clientState;

    public bool IsAvailable { get; }

    public LocalBgmPlayer(IClientState clientState, IPluginLog log)
    {
        this.clientState = clientState;
        _ = log;
        IsAvailable = false;
    }

    public bool TryPlay(uint bgmId, uint sceneId, float volume, bool useCustomFade, uint fadeOutMs, uint fadeInMs, uint fadeInStartMs, out string message)
    {
        if (clientState.LocalPlayer == null)
        {
            message = "Local player is not available.";
            return false;
        }

        if (bgmId > ushort.MaxValue)
        {
            message = "BGM id is out of range.";
            return false;
        }

        message = "BGM system is unavailable in this client build.";
        return false;
    }

    public bool TryReset(uint sceneId, out string message)
    {
        if (clientState.LocalPlayer == null)
        {
            message = "Local player is not available.";
            return false;
        }

        message = "BGM system is unavailable in this client build.";
        return false;
    }
}
