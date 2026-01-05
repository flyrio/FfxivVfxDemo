# Agent Notes (FFXIV VFX Demo)

Purpose
- Provide a local-only demo plugin for FFXIV (Dalamud) to preview action VFX, ground effects, emote timelines, and action timelines.
- Allow temporary local spawning of mount/companion/ornament models for timeline playback that requires specific actors.

Capabilities Implemented
- Actions: List Action sheet rows and play client-side effects via ActionEffectHandler.Receive.
- Ground Effects: Filter Action rows that are area-targeted (best-effort via reflection) and play at player/target position.
- Emotes: List Emote sheet rows; if timelines exist, play ActionTimeline intro/loop on a selected actor.
- Timelines: List ActionTimeline sheet rows and play on a selected actor with optional loop override.
- Models: Spawn local mount/companion/ornament models (best-effort) to serve as playback actors; restore attempts available.
- Statuses: List Status sheet rows and apply/remove locally via BattleChara.StatusManager.
- BGM: List BGM sheet rows; playback/reset requires BGMSystem and is unavailable in some client builds.

Key Files
- FfxivVfxDemo/Plugin.cs: Service wiring and window setup.
- FfxivVfxDemo/ActionCatalog.cs: Action list + ground filter detection.
- FfxivVfxDemo/LocalActionEffectPlayer.cs: ActionEffectHandler.Receive wrapper (local VFX).
- FfxivVfxDemo/EmoteCatalog.cs: Emote list + timeline ids (reflection helper).
- FfxivVfxDemo/ActionTimelineCatalog.cs: Timeline list.
- FfxivVfxDemo/LocalTimelinePlayer.cs: Timeline playback on actor.
- FfxivVfxDemo/ModelCatalog.cs: Mount/companion/ornament lists.
- FfxivVfxDemo/LocalModelSpawner.cs: Local model spawn/restore.
- FfxivVfxDemo/StatusCatalog.cs: Status list.
- FfxivVfxDemo/LocalStatusPlayer.cs: Local status apply/remove.
- FfxivVfxDemo/BgmCatalog.cs: BGM list.
- FfxivVfxDemo/BgmSceneCatalog.cs: BGM scenes list.
- FfxivVfxDemo/LocalBgmPlayer.cs: BGM playback/reset.
- FfxivVfxDemo/VfxDemoWindow.cs: UI tabs and actions.
- FfxivVfxDemo/SheetRowHelpers.cs: Reflection helpers for names/ids.

Known Limitations / Risks
- Ground filter is reflection-based; if the Action sheet property name differs, ground list falls back to all actions.
- Emote timeline ids are reflection-based; may be missing in certain Lumina versions.
- Timeline playback uses ushort ids; ids > 65535 are skipped (playback fails with id 0).
- Status playback uses client-side StatusManager and may desync with server state; use for local preview only.
- BGM playback is local-only and may reset on zone change or scene updates; some client builds do not expose a usable API.
- Local model spawning is best-effort and may require restore or zone reload to clean up.
- No explicit support yet for tethers, weather overrides, or camera/screen effects.

Verification Checklist
- dotnet build (local Dalamud dev libs found via default path or `DALAMUD_HOME`).
- Load plugin in Dalamud and open via /vfxdemo.
- Actions tab: search and play a few actions on self/target.
- Ground Effects tab: play area-targeted action at self/target position.
- Models tab: spawn a mount/companion/ornament and restore.
- Emotes tab: pick an emote with timeline ids and play on selected actor.
- Timelines tab: pick a timeline and play with/without loop override.
- Statuses tab: apply and remove a local status on self or target.
- BGM tab: play a BGM on a selected scene and reset it.

Suggested Next Extensions
- Tethers/visual links via VfxContainer/Tether if API exposure is available.
- Sound effect or voice preview if a safe API is available.
- Screen effects / camera effects if Dalamud exposes safe calls.
