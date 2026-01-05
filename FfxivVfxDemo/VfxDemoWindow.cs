using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using ImGuiNET;

namespace FfxivVfxDemo;

public sealed class VfxDemoWindow : IDisposable
{
    private static readonly Vector2 WindowMinSize = new(560, 420);
    private static readonly Vector2 WindowMaxSize = new(2000, 2000);

    private readonly ActionCatalog catalog;
    private readonly EmoteCatalog emoteCatalog;
    private readonly ActionTimelineCatalog timelineCatalog;
    private readonly ModelCatalog modelCatalog;
    private readonly StatusCatalog statusCatalog;
    private readonly BgmCatalog bgmCatalog;
    private readonly BgmSceneCatalog bgmSceneCatalog;
    private readonly LocalActionEffectPlayer player;
    private readonly LocalTimelinePlayer timelinePlayer;
    private readonly LocalModelSpawner modelSpawner;
    private readonly LocalStatusPlayer statusPlayer;
    private readonly LocalBgmPlayer bgmPlayer;
    private readonly IObjectTable objectTable;

    private string searchText = string.Empty;
    private int maxResults = 300;
    private TargetMode targetMode = TargetMode.Self;
    private PreviewActor previewActor = PreviewActor.Player;
    private int timelineLoopOverride;

    private string modelSearchText = string.Empty;
    private int modelMaxResults = 200;
    private string statusSearchText = string.Empty;
    private int statusMaxResults = 300;
    private float statusDurationSeconds = 30f;

    private string bgmSearchText = string.Empty;
    private int bgmMaxResults = 200;
    private int bgmSceneIndex;
    private uint bgmSceneId;
    private float bgmVolume = 1f;
    private bool bgmCustomFade;
    private int bgmFadeOutMs = 500;
    private int bgmFadeInMs = 500;
    private int bgmFadeInStartMs = 0;

    private string statusMessage = string.Empty;
    private bool statusOk = true;

    private static readonly string[] ActorLabels = { "Player", "Mount", "Companion", "Ornament" };
    private string[]? bgmSceneLabels;

    public bool IsOpen { get; set; }

    public VfxDemoWindow(
        ActionCatalog catalog,
        EmoteCatalog emoteCatalog,
        ActionTimelineCatalog timelineCatalog,
        ModelCatalog modelCatalog,
        StatusCatalog statusCatalog,
        BgmCatalog bgmCatalog,
        BgmSceneCatalog bgmSceneCatalog,
        LocalActionEffectPlayer player,
        LocalTimelinePlayer timelinePlayer,
        LocalModelSpawner modelSpawner,
        LocalStatusPlayer statusPlayer,
        LocalBgmPlayer bgmPlayer,
        IObjectTable objectTable,
        IPluginLog log)
    {
        this.catalog = catalog;
        this.emoteCatalog = emoteCatalog;
        this.timelineCatalog = timelineCatalog;
        this.modelCatalog = modelCatalog;
        this.statusCatalog = statusCatalog;
        this.bgmCatalog = bgmCatalog;
        this.bgmSceneCatalog = bgmSceneCatalog;
        this.player = player;
        this.timelinePlayer = timelinePlayer;
        this.modelSpawner = modelSpawner;
        this.statusPlayer = statusPlayer;
        this.bgmPlayer = bgmPlayer;
        this.objectTable = objectTable;
        _ = log;

        if (bgmSceneCatalog.Entries.Count > 0)
        {
            bgmSceneId = bgmSceneCatalog.Entries[0].Id;
        }
    }

    public void Dispose()
    {
    }

    public void Draw()
    {
        if (!IsOpen)
        {
            return;
        }

        var isOpen = IsOpen;
        ImGui.SetNextWindowSizeConstraints(WindowMinSize, WindowMaxSize);
        if (!ImGui.Begin("VFX Demo", ref isOpen, ImGuiWindowFlags.None))
        {
            ImGui.End();
            IsOpen = isOpen;
            return;
        }

        if (ImGui.BeginTabBar("VfxDemoTabs"))
        {
            if (ImGui.BeginTabItem("Actions"))
            {
                DrawActionToolbar(isGround: false);
                DrawActionTable(catalog.Entries, isGround: false);
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("Ground Effects"))
            {
                DrawActionToolbar(isGround: true);
                DrawActionTable(catalog.GroundEntries, isGround: true);
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("Emotes"))
            {
                DrawActorToolbar();
                DrawEmoteTable();
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("Timelines"))
            {
                DrawActorToolbar();
                DrawTimelineControls();
                DrawTimelineTable();
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("Models"))
            {
                DrawModelToolbar();
                DrawModelTabs();
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("Statuses"))
            {
                DrawStatusToolbar();
                DrawStatusTable();
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("BGM"))
            {
                DrawBgmToolbar();
                DrawBgmTable();
                ImGui.EndTabItem();
            }

            ImGui.EndTabBar();
        }

        DrawStatus();

        ImGui.End();
        IsOpen = isOpen;
    }

    private void DrawActionToolbar(bool isGround)
    {
        DrawSearchControls("actions", ref searchText, ref maxResults);

        ImGui.Separator();

        ImGui.TextUnformatted(isGround ? "Location" : "Target");
        ImGui.SameLine();

        if (ImGui.RadioButton("Self", targetMode == TargetMode.Self))
        {
            targetMode = TargetMode.Self;
        }

        ImGui.SameLine();
        if (ImGui.RadioButton("Current", targetMode == TargetMode.CurrentTarget))
        {
            targetMode = TargetMode.CurrentTarget;
        }

        var currentTarget = GetCurrentTarget();
        if (currentTarget != null)
        {
            ImGui.SameLine();
            ImGui.TextUnformatted($"({currentTarget.Name})");
        }

        ImGui.Separator();

        if (isGround && !catalog.GroundFilterAvailable)
        {
            ImGui.TextColored(new Vector4(0.9f, 0.8f, 0.3f, 1f), "Ground filter unavailable; showing all actions.");
            ImGui.Separator();
        }
    }

    private void DrawActionTable(IReadOnlyList<ActionEntry> entries, bool isGround)
    {
        const ImGuiTableFlags flags = ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInner | ImGuiTableFlags.ScrollY;
        var tableSize = new Vector2(0, -ImGui.GetTextLineHeightWithSpacing() * 3f);

        if (!ImGui.BeginTable(isGround ? "GroundTable" : "ActionTable", 3, flags, tableSize))
        {
            return;
        }

        ImGui.TableSetupColumn("Id", ImGuiTableColumnFlags.WidthFixed, 80f);
        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableSetupColumn("Play", ImGuiTableColumnFlags.WidthFixed, 80f);
        ImGui.TableHeadersRow();

        var shown = 0;
        foreach (var entry in entries)
        {
            if (!MatchesSearch(entry.Name, entry.Id, searchText))
            {
                continue;
            }

            if (shown++ >= maxResults)
            {
                break;
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(entry.Id.ToString());

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(entry.Name);

            ImGui.TableNextColumn();
            if (ImGui.SmallButton($"Play##{entry.Id}"))
            {
                var target = ResolveTarget();
                var ok = isGround
                    ? player.TryPlayGround(entry.Id, target, targetMode == TargetMode.CurrentTarget, out var message)
                    : player.TryPlay(entry.Id, target, out message);

                if (ok)
                {
                    statusOk = true;
                    statusMessage = message;
                }
                else
                {
                    statusOk = false;
                    statusMessage = message;
                }
            }
        }

        ImGui.EndTable();
    }

    private void DrawActorToolbar()
    {
        DrawSearchControls("actor", ref searchText, ref maxResults);

        ImGui.Separator();
        ImGui.TextUnformatted("Actor");
        ImGui.SameLine();

        var actorIndex = (int)previewActor;
        ImGui.SetNextItemWidth(160);
        if (ImGui.Combo("##actor", ref actorIndex, ActorLabels, ActorLabels.Length))
        {
            previewActor = (PreviewActor)actorIndex;
        }

        if (!timelinePlayer.IsActorAvailable(previewActor))
        {
            ImGui.SameLine();
            ImGui.TextColored(new Vector4(0.9f, 0.6f, 0.2f, 1f), "Actor missing. Spawn in Models tab.");
        }

        ImGui.Separator();
    }

    private void DrawTimelineControls()
    {
        ImGui.TextUnformatted("Loop Override");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(120);
        ImGui.InputInt("##loopOverride", ref timelineLoopOverride, 1, 10);
        if (timelineLoopOverride < 0)
        {
            timelineLoopOverride = 0;
        }

        ImGui.SameLine();
        ImGui.TextUnformatted("(0 = no loop)");
        ImGui.Separator();
    }

    private void DrawEmoteTable()
    {
        if (!emoteCatalog.TimelineAvailable)
        {
            ImGui.TextColored(new Vector4(0.9f, 0.6f, 0.2f, 1f), "Emote timeline data not available in this build.");
        }

        const ImGuiTableFlags flags = ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInner | ImGuiTableFlags.ScrollY;
        var tableSize = new Vector2(0, -ImGui.GetTextLineHeightWithSpacing() * 3f);

        if (!ImGui.BeginTable("EmoteTable", 4, flags, tableSize))
        {
            return;
        }

        ImGui.TableSetupColumn("Id", ImGuiTableColumnFlags.WidthFixed, 80f);
        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableSetupColumn("Timeline", ImGuiTableColumnFlags.WidthFixed, 140f);
        ImGui.TableSetupColumn("Play", ImGuiTableColumnFlags.WidthFixed, 80f);
        ImGui.TableHeadersRow();

        var shown = 0;
        foreach (var entry in emoteCatalog.Entries)
        {
            if (!MatchesSearch(entry.Name, entry.Id, searchText))
            {
                continue;
            }

            if (shown++ >= maxResults)
            {
                break;
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(entry.Id.ToString());

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(entry.Name);

            ImGui.TableNextColumn();
            if (entry.IntroId == 0)
            {
                ImGui.TextUnformatted("-");
            }
            else
            {
                ImGui.TextUnformatted($"{entry.IntroId}/{entry.LoopId}");
            }

            ImGui.TableNextColumn();
            var disabled = entry.IntroId == 0;
            if (disabled)
            {
                ImGui.BeginDisabled();
            }

            if (ImGui.SmallButton($"Play##emote-{entry.Id}"))
            {
                if (timelinePlayer.TryPlay(entry.IntroId, entry.LoopId, previewActor, out var message))
                {
                    statusOk = true;
                    statusMessage = message;
                }
                else
                {
                    statusOk = false;
                    statusMessage = message;
                }
            }

            if (disabled)
            {
                ImGui.EndDisabled();
            }
        }

        ImGui.EndTable();
    }

    private void DrawTimelineTable()
    {
        const ImGuiTableFlags flags = ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInner | ImGuiTableFlags.ScrollY;
        var tableSize = new Vector2(0, -ImGui.GetTextLineHeightWithSpacing() * 3f);

        if (!ImGui.BeginTable("TimelineTable", 3, flags, tableSize))
        {
            return;
        }

        ImGui.TableSetupColumn("Id", ImGuiTableColumnFlags.WidthFixed, 80f);
        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableSetupColumn("Play", ImGuiTableColumnFlags.WidthFixed, 80f);
        ImGui.TableHeadersRow();

        var shown = 0;
        foreach (var entry in timelineCatalog.Entries)
        {
            if (!MatchesSearch(entry.Name, entry.Id, searchText))
            {
                continue;
            }

            if (shown++ >= maxResults)
            {
                break;
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(entry.Id.ToString());

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(entry.Name);

            ImGui.TableNextColumn();
            if (ImGui.SmallButton($"Play##timeline-{entry.Id}"))
            {
                var loopId = timelineLoopOverride > 0 && timelineLoopOverride <= ushort.MaxValue
                    ? (ushort)timelineLoopOverride
                    : (ushort)0;
                var introId = entry.Id <= ushort.MaxValue ? (ushort)entry.Id : (ushort)0;
                if (timelinePlayer.TryPlay(introId, loopId, previewActor, out var message))
                {
                    statusOk = true;
                    statusMessage = message;
                }
                else
                {
                    statusOk = false;
                    statusMessage = message;
                }
            }
        }

        ImGui.EndTable();
    }

    private void DrawModelToolbar()
    {
        DrawSearchControls("models", ref modelSearchText, ref modelMaxResults);
        ImGui.Separator();
        ImGui.TextColored(new Vector4(0.9f, 0.8f, 0.3f, 1f), "Model spawning is local-only and best-effort. Restore or zone change if needed.");
        ImGui.Separator();
    }

    private void DrawModelTabs()
    {
        if (!ImGui.BeginTabBar("ModelTabs"))
        {
            return;
        }

        if (ImGui.BeginTabItem("Mounts"))
        {
            DrawModelControls(ModelType.Mount);
            DrawModelTable(modelCatalog.Mounts, ModelType.Mount, "MountTable");
            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem("Companions"))
        {
            DrawModelControls(ModelType.Companion);
            DrawModelTable(modelCatalog.Companions, ModelType.Companion, "CompanionTable");
            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem("Ornaments"))
        {
            DrawModelControls(ModelType.Ornament);
            DrawModelTable(modelCatalog.Ornaments, ModelType.Ornament, "OrnamentTable");
            ImGui.EndTabItem();
        }

        ImGui.EndTabBar();
    }

    private void DrawStatusToolbar()
    {
        DrawSearchControls("status", ref statusSearchText, ref statusMaxResults);

        ImGui.Separator();
        ImGui.TextUnformatted("Target");
        ImGui.SameLine();

        if (ImGui.RadioButton("Self", targetMode == TargetMode.Self))
        {
            targetMode = TargetMode.Self;
        }

        ImGui.SameLine();
        if (ImGui.RadioButton("Current", targetMode == TargetMode.CurrentTarget))
        {
            targetMode = TargetMode.CurrentTarget;
        }

        var currentTarget = GetCurrentTarget();
        if (currentTarget != null)
        {
            ImGui.SameLine();
            ImGui.TextUnformatted($"({currentTarget.Name})");
        }

        ImGui.Separator();
        ImGui.TextUnformatted("Duration");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(120);
        ImGui.InputFloat("##statusDuration", ref statusDurationSeconds, 5f, 10f, "%.1f");
        if (statusDurationSeconds < 0.5f)
        {
            statusDurationSeconds = 0.5f;
        }

        ImGui.Separator();
    }

    private void DrawStatusTable()
    {
        const ImGuiTableFlags flags = ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInner | ImGuiTableFlags.ScrollY;
        var tableSize = new Vector2(0, -ImGui.GetTextLineHeightWithSpacing() * 3f);

        if (!ImGui.BeginTable("StatusTable", 4, flags, tableSize))
        {
            return;
        }

        ImGui.TableSetupColumn("Id", ImGuiTableColumnFlags.WidthFixed, 80f);
        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableSetupColumn("Apply", ImGuiTableColumnFlags.WidthFixed, 80f);
        ImGui.TableSetupColumn("Remove", ImGuiTableColumnFlags.WidthFixed, 80f);
        ImGui.TableHeadersRow();

        var shown = 0;
        foreach (var entry in statusCatalog.Entries)
        {
            if (!MatchesSearch(entry.Name, entry.Id, statusSearchText))
            {
                continue;
            }

            if (shown++ >= statusMaxResults)
            {
                break;
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(entry.Id.ToString());

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(entry.Name);

            ImGui.TableNextColumn();
            if (ImGui.SmallButton($"Apply##status-{entry.Id}"))
            {
                var target = ResolveTarget();
                if (statusPlayer.TryApply(entry.Id, target, statusDurationSeconds, out var message))
                {
                    statusOk = true;
                    statusMessage = message;
                }
                else
                {
                    statusOk = false;
                    statusMessage = message;
                }
            }

            ImGui.TableNextColumn();
            if (ImGui.SmallButton($"Remove##status-{entry.Id}"))
            {
                var target = ResolveTarget();
                if (statusPlayer.TryRemove(entry.Id, target, out var message))
                {
                    statusOk = true;
                    statusMessage = message;
                }
                else
                {
                    statusOk = false;
                    statusMessage = message;
                }
            }
        }

        ImGui.EndTable();
    }

    private void DrawBgmToolbar()
    {
        if (!bgmPlayer.IsAvailable)
        {
            ImGui.TextColored(new Vector4(0.9f, 0.6f, 0.2f, 1f), "BGM system unavailable in this client build.");
            ImGui.Separator();
            return;
        }

        DrawSearchControls("bgm", ref bgmSearchText, ref bgmMaxResults);

        ImGui.Separator();
        ImGui.TextUnformatted("Scene");
        ImGui.SameLine();

        if (bgmSceneCatalog.Entries.Count == 0)
        {
            var sceneId = (int)bgmSceneId;
            ImGui.SetNextItemWidth(120);
            ImGui.InputInt("##bgmScene", ref sceneId, 1, 5);
            if (sceneId < 0)
            {
                sceneId = 0;
            }

            bgmSceneId = (uint)sceneId;
        }
        else
        {
            if (bgmSceneIndex < 0 || bgmSceneIndex >= bgmSceneCatalog.Entries.Count)
            {
                bgmSceneIndex = 0;
            }

            var labels = GetBgmSceneLabels();
            ImGui.SetNextItemWidth(240);
            if (ImGui.Combo("##bgmScene", ref bgmSceneIndex, labels, labels.Length))
            {
                bgmSceneId = bgmSceneCatalog.Entries[bgmSceneIndex].Id;
            }

            if (labels.Length > 0 && bgmSceneId == 0)
            {
                bgmSceneId = bgmSceneCatalog.Entries[bgmSceneIndex].Id;
            }
        }

        ImGui.SameLine();
        if (ImGui.SmallButton("Reset Scene"))
        {
            if (bgmPlayer.TryReset(bgmSceneId, out var message))
            {
                statusOk = true;
                statusMessage = message;
            }
            else
            {
                statusOk = false;
                statusMessage = message;
            }
        }

        ImGui.Separator();
        ImGui.TextUnformatted("Volume");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(120);
        ImGui.SliderFloat("##bgmVolume", ref bgmVolume, 0f, 1f, "%.2f");

        ImGui.SameLine();
        ImGui.Checkbox("Custom Fade", ref bgmCustomFade);

        if (bgmCustomFade)
        {
            ImGui.TextUnformatted("Fade Out (ms)");
            ImGui.SameLine();
            ImGui.SetNextItemWidth(120);
            ImGui.InputInt("##fadeOut", ref bgmFadeOutMs, 100, 500);
            if (bgmFadeOutMs < 0)
            {
                bgmFadeOutMs = 0;
            }

            ImGui.SameLine();
            ImGui.TextUnformatted("Fade In (ms)");
            ImGui.SameLine();
            ImGui.SetNextItemWidth(120);
            ImGui.InputInt("##fadeIn", ref bgmFadeInMs, 100, 500);
            if (bgmFadeInMs < 0)
            {
                bgmFadeInMs = 0;
            }

            ImGui.SameLine();
            ImGui.TextUnformatted("Start (ms)");
            ImGui.SameLine();
            ImGui.SetNextItemWidth(120);
            ImGui.InputInt("##fadeInStart", ref bgmFadeInStartMs, 100, 500);
            if (bgmFadeInStartMs < 0)
            {
                bgmFadeInStartMs = 0;
            }
        }

        ImGui.Separator();
        ImGui.TextColored(new Vector4(0.9f, 0.8f, 0.3f, 1f), "BGM changes are local and will reset on zone change.");
        ImGui.Separator();
    }

    private void DrawBgmTable()
    {
        if (!bgmPlayer.IsAvailable)
        {
            return;
        }

        const ImGuiTableFlags flags = ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInner | ImGuiTableFlags.ScrollY;
        var tableSize = new Vector2(0, -ImGui.GetTextLineHeightWithSpacing() * 3f);

        if (!ImGui.BeginTable("BgmTable", 3, flags, tableSize))
        {
            return;
        }

        ImGui.TableSetupColumn("Id", ImGuiTableColumnFlags.WidthFixed, 80f);
        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableSetupColumn("Play", ImGuiTableColumnFlags.WidthFixed, 80f);
        ImGui.TableHeadersRow();

        var shown = 0;
        foreach (var entry in bgmCatalog.Entries)
        {
            if (!MatchesSearch(entry.Name, entry.Id, bgmSearchText))
            {
                continue;
            }

            if (shown++ >= bgmMaxResults)
            {
                break;
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(entry.Id.ToString());

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(entry.Name);

            ImGui.TableNextColumn();
            if (ImGui.SmallButton($"Play##bgm-{entry.Id}"))
            {
                if (bgmPlayer.TryPlay(entry.Id, bgmSceneId, bgmVolume, bgmCustomFade, (uint)bgmFadeOutMs, (uint)bgmFadeInMs, (uint)bgmFadeInStartMs, out var message))
                {
                    statusOk = true;
                    statusMessage = message;
                }
                else
                {
                    statusOk = false;
                    statusMessage = message;
                }
            }
        }

        ImGui.EndTable();
    }

    private string[] GetBgmSceneLabels()
    {
        if (bgmSceneLabels != null && bgmSceneLabels.Length == bgmSceneCatalog.Entries.Count)
        {
            return bgmSceneLabels;
        }

        var labels = new string[bgmSceneCatalog.Entries.Count];
        for (var i = 0; i < labels.Length; i++)
        {
            var entry = bgmSceneCatalog.Entries[i];
            labels[i] = $"{entry.Id}: {entry.Name}";
        }

        bgmSceneLabels = labels;
        return labels;
    }

    private void DrawModelControls(ModelType type)
    {
        var spawnedId = modelSpawner.GetSpawnedId(type);
        if (spawnedId.HasValue)
        {
            ImGui.TextUnformatted($"Spawned: {spawnedId.Value}");
        }
        else
        {
            ImGui.TextUnformatted("Spawned: none");
        }

        ImGui.SameLine();
        if (ImGui.SmallButton($"Restore##{type}"))
        {
            if (modelSpawner.TryRestore(type, out var message))
            {
                statusOk = true;
                statusMessage = message;
            }
            else
            {
                statusOk = false;
                statusMessage = message;
            }
        }

        ImGui.Separator();
    }

    private void DrawModelTable(IReadOnlyList<ModelEntry> entries, ModelType type, string tableId)
    {
        const ImGuiTableFlags flags = ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInner | ImGuiTableFlags.ScrollY;
        var tableSize = new Vector2(0, -ImGui.GetTextLineHeightWithSpacing() * 3f);

        if (!ImGui.BeginTable(tableId, 3, flags, tableSize))
        {
            return;
        }

        ImGui.TableSetupColumn("Id", ImGuiTableColumnFlags.WidthFixed, 80f);
        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableSetupColumn("Spawn", ImGuiTableColumnFlags.WidthFixed, 80f);
        ImGui.TableHeadersRow();

        var shown = 0;
        foreach (var entry in entries)
        {
            if (!MatchesSearch(entry.Name, entry.Id, modelSearchText))
            {
                continue;
            }

            if (shown++ >= modelMaxResults)
            {
                break;
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(entry.Id.ToString());

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(entry.Name);

            ImGui.TableNextColumn();
            if (ImGui.SmallButton($"Spawn##{type}-{entry.Id}"))
            {
                if (modelSpawner.TrySpawn(entry, out var message))
                {
                    statusOk = true;
                    statusMessage = message;
                }
                else
                {
                    statusOk = false;
                    statusMessage = message;
                }
            }
        }

        ImGui.EndTable();
    }

    private static void DrawSearchControls(string id, ref string text, ref int max)
    {
        ImGui.TextUnformatted("Search");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(260);
        ImGui.InputTextWithHint($"##search-{id}", "name or id", ref text, 128);

        ImGui.SameLine();
        ImGui.SetNextItemWidth(90);
        ImGui.InputInt($"Max##{id}", ref max, 50, 200);
        max = Math.Clamp(max, 1, 5000);
    }

    private void DrawStatus()
    {
        if (string.IsNullOrWhiteSpace(statusMessage))
        {
            return;
        }

        var color = statusOk ? new Vector4(0.2f, 0.8f, 0.3f, 1f) : new Vector4(0.9f, 0.3f, 0.3f, 1f);
        ImGui.TextColored(color, statusMessage);
    }

    private static bool MatchesSearch(string name, uint id, string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        if (uint.TryParse(query, out var parsed))
        {
            return id == parsed;
        }

        return name.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private IGameObject? ResolveTarget()
    {
        return targetMode == TargetMode.CurrentTarget ? GetCurrentTarget() : null;
    }

    private unsafe IGameObject? GetCurrentTarget()
    {
        var targetSystem = TargetSystem.Instance();
        if (targetSystem == null)
        {
            return null;
        }

        var target = targetSystem->Target;
        if (target == null)
        {
            return null;
        }

        var targetAddress = (nint)target;
        for (var i = 0; i < objectTable.Length; i++)
        {
            var obj = objectTable[i];
            if (obj != null && obj.Address == targetAddress)
            {
                return obj;
            }
        }

        return null;
    }

    private enum TargetMode
    {
        Self,
        CurrentTarget
    }

}
