FFXIV VFX Demo (Dalamud Plugin)
================================

This project is a simple Dalamud plugin that lists action entries and lets you
trigger their visual effects locally for preview, including ground effects.
It also includes emote and action timeline playback, local status preview,
BGM playback, and optional local model spawning for mounts, companions, and ornaments.

Build
-----
- Requires .NET 10 SDK.
- Ensure Dalamud has run once so `AppData\\Roaming\\XIVLauncher\\addon\\Hooks\\dev` exists,
  or set `DALAMUD_HOME` to a custom dev folder containing `Dalamud.dll`.
- Run `dotnet restore` and `dotnet build` (NuGet is only used for DalamudPackager).

Usage
-----
- Load the plugin in Dalamud.
- Use `/vfxdemo` to open the window.
- Search by name or id, select a target or actor, and click Play.
- Use the Models tab to spawn local mounts/companions/ornaments if a timeline
  requires a specific model type.
- Use the Statuses tab to apply/remove a local status on self or target.
- Use the BGM tab to preview tracks by scene and reset afterward (if supported by the client build).

Notes
-----
- The preview uses ActionEffectHandler.Receive to trigger client-side effects.
- Effects are local-only and should not impact server state.
- Model spawning and timeline playback are best-effort and may require restoring
  or reloading the zone if a model gets stuck.

Validation Checklist
--------------------
- dotnet build (local Dalamud dev libs found via default path or `DALAMUD_HOME`).
- /vfxdemo opens the window.
- Actions tab: play a few actions on self/target.
- Ground Effects tab: play area-targeted action at self/target position.
- Emotes tab: play an emote timeline on selected actor.
- Timelines tab: play a timeline with optional loop override.
- Models tab: spawn and restore a mount/companion/ornament.
- Statuses tab: apply and remove a local status.
- BGM tab: play a BGM and reset the scene.

Known Limitations
-----------------
- Ground filter relies on reflection; if Action sheet property names differ,
  the ground list falls back to all actions.
- Emote timeline ids rely on reflection; may be missing in some Lumina builds.
- Timeline playback uses ushort ids; ids > 65535 are skipped.
- Status playback is client-side and may desync with server state; use only for preview.
- BGM playback is local-only and may reset on zone change; some client builds do not expose a usable API.
- Local model spawning is best-effort and may require restore or zone reload.

Project Notes
-------------
See AGENTS.md for implementation notes, known risks, and extension ideas.
