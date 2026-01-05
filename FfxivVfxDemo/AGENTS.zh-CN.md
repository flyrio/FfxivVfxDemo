# Agent 说明（FFXIV VFX Demo）

目的
- 提供用于 FFXIV（Dalamud）的本地演示插件，预览动作特效、地面特效、表情时间轴与动作时间轴。
- 允许临时在本地生成坐骑/宠物/饰品模型，用于需要特定演员的时间轴播放。

已实现能力
- 动作：列出 Action 表行，并通过 ActionEffectHandler.Receive 播放客户端特效。
- 地面特效：反射识别地面目标动作（best-effort），在玩家/目标位置播放。
- 表情：列出 Emote 表行；若存在时间轴，播放 Intro/Loop。
- 时间轴：列出 ActionTimeline 表行并在所选演员上播放，可覆盖循环。
- 模型：本地生成坐骑/宠物/饰品用于播放；提供恢复尝试。
- 状态：列出 Status 表行并本地应用/移除状态。
- BGM：当前构建未暴露 BGMSystem，BGM 功能不可用（界面会提示）。

关键文件
- FfxivVfxDemo/Plugin.cs：服务接入与窗口初始化。
- FfxivVfxDemo/ActionCatalog.cs：动作列表与地面筛选检测。
- FfxivVfxDemo/LocalActionEffectPlayer.cs：ActionEffectHandler.Receive 封装（本地特效）。
- FfxivVfxDemo/EmoteCatalog.cs：表情列表与时间轴 ID（反射）。
- FfxivVfxDemo/ActionTimelineCatalog.cs：时间轴列表。
- FfxivVfxDemo/LocalTimelinePlayer.cs：时间轴播放。
- FfxivVfxDemo/ModelCatalog.cs：坐骑/宠物/饰品列表。
- FfxivVfxDemo/LocalModelSpawner.cs：本地模型生成/恢复。
- FfxivVfxDemo/StatusCatalog.cs：状态列表。
- FfxivVfxDemo/LocalStatusPlayer.cs：本地状态应用/移除。
- FfxivVfxDemo/BgmCatalog.cs：BGM 列表。
- FfxivVfxDemo/BgmSceneCatalog.cs：BGM 场景列表。
- FfxivVfxDemo/LocalBgmPlayer.cs：BGM 播放/重置（当前构建不可用）。
- FfxivVfxDemo/VfxDemoWindow.cs：UI 选项卡与交互。
- FfxivVfxDemo/SheetRowHelpers.cs：名称/ID 反射辅助。

已知限制 / 风险
- 地面筛选依赖反射；若 Action 表字段变更，地面列表会退化为全部动作。
- 表情时间轴 ID 依赖反射；部分 Lumina 构建可能缺失。
- 时间轴播放使用 ushort；ID > 65535 会失败（ID 变 0）。
- 状态写入为客户端侧，可能与服务器状态不同步，仅用于本地预览。
- BGM 功能依赖客户端 API；当前构建不可用。
- 本地模型生成为 best-effort，可能需要恢复或切换区域清理。
- 暂未支持牵引线、天气覆盖或屏幕/镜头特效。

验证清单
- dotnet build（默认路径或 `DALAMUD_HOME` 下可找到 Dalamud 开发库）。
- 在 Dalamud 中加载插件并通过 /vfxdemo 打开界面。
- Actions 标签：对自己/目标播放几个动作。
- Ground Effects 标签：在自己/目标位置播放地面动作。
- Models 标签：生成并恢复坐骑/宠物/饰品。
- Emotes 标签：播放带时间轴的表情。
- Timelines 标签：播放时间轴并测试循环覆盖。
- Statuses 标签：对自己或目标应用/移除状态。
- BGM 标签：若可用，播放并重置场景。

建议扩展方向
- 若 API 可用，添加牵引线/连接效果（VfxContainer/Tether）。
- 若有安全接口，加入音效或语音预览。
- 若 Dalamud 暴露安全调用，加入屏幕/镜头效果预览。
