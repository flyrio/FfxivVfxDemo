FFXIV VFX Demo（Dalamud 插件）
=============================

本项目是一个简单的 Dalamud 插件，用于列出 Action 条目并在本地触发视觉特效预览，
包括地面特效。还支持表情与动作时间轴播放、本地状态预览、BGM 预览（若可用），
以及可选的本地模型生成（坐骑/宠物/饰品）。

构建
----
- 需要 .NET 10 SDK。
- 确保 Dalamud 至少运行过一次，`AppData\\Roaming\\XIVLauncher\\addon\\Hooks\\dev` 已存在，
  或设置 `DALAMUD_HOME` 指向包含 `Dalamud.dll` 的开发目录。
- 运行 `dotnet restore` 和 `dotnet build`（NuGet 仅用于 DalamudPackager）。

使用
----
- 在 Dalamud 中加载插件。
- 使用 `/vfxdemo` 打开窗口。
- 按名称或 ID 搜索，选择目标或演员后点击 Play。
- 如时间轴需要特定模型，可在 Models 标签生成本地坐骑/宠物/饰品。
- 在 Statuses 标签对自己或目标应用/移除本地状态。
- 在 BGM 标签按场景预览并重置（若当前构建支持 BGM）。

备注
----
- 预览使用 `ActionEffectHandler.Receive` 触发客户端特效。
- 效果仅本地生效，不应影响服务器状态。
- 模型生成与时间轴播放为 best-effort，如异常可尝试恢复或切换区域。

验证清单
--------
- dotnet build（在默认路径或 `DALAMUD_HOME` 下可找到 Dalamud 开发库）。
- /vfxdemo 能打开窗口。
- Actions 标签：对自己/目标播放几个动作。
- Ground Effects 标签：在自己/目标位置播放地面动作。
- Emotes 标签：在选定演员上播放表情时间轴。
- Timelines 标签：播放时间轴并测试可选循环。
- Models 标签：生成并恢复坐骑/宠物/饰品。
- Statuses 标签：应用并移除本地状态。
- BGM 标签：播放 BGM 并重置场景（若可用）。

已知限制
--------
- 地面筛选依赖反射；若 Action 表字段变更，地面列表会退化为全部动作。
- 表情时间轴 ID 依赖反射；部分 Lumina 构建可能缺失。
- 时间轴播放使用 ushort，ID > 65535 会被跳过。
- 状态播放为客户端侧写入，可能与服务器状态不同步，仅用于预览。
- BGM 预览为本地效果，可能随场景/区域变更而重置（且部分构建不可用/无可用 API）。
- 本地模型生成为 best-effort，可能需要恢复或切换区域清理。

项目说明
--------
实现细节、风险与扩展思路请见 AGENTS.md。
