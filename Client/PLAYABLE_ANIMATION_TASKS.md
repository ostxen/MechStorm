# PlayableAnimation 轻量迭代与验收

## 第六批：AnimationClipConfig 和 AnimationClipLibrary（2026-12-13）

- 单条配置 `AnimationClipConfig` 直接持有 Id、Clip、Defaults，独立播放不要求 ID。`AnimationClipLibrary` 直接持有配置列表，注册时要求有效且唯一的 ID，不再嵌套条目包装。Inspector、预览、扫描、生成、业务和写入脚本同步迁移。
- 已注册的同一实例与字符串、强类型 ID 共用本层状态；未注册的同名实例独立播放，不覆盖绑定。七库 28 项已扁平化，三份改名脚本与七库的 meta 内容未变。
- [动画 82/82](.codex/runs/20261213T100400Z-53436243/report.md)、[序列和生成 40/40](.codex/runs/20261213T100713Z-eb639f08/report.md)、[关卡 1 1/1](.codex/runs/20261213T101022Z-21c0b96d/report.md)。命中前重战释放旧订阅，四击采样 1.000（主动跨片尾）、.607、.609、.608 秒，仅一次 Result。未人工拖拽或视觉验收，未执行生成写盘或打包。

## 第五批：五种播放入口与可选 ID 生成（历史）

| 任务 | 验收约定 |
|---|---|
| H1–H3 | 库条目组合独立 ClipTransition，共用默认值校验；无库可播原片或配置 |
| H4–H6 | Controller 和 Layer 支持 string、AnimationId、AnimationClip、ClipTransition、AnimationStateHandle；同 ID 共用，直引按对象分离，拒绝错层和失效句柄；事件、重播和显式 0 一致 |
| H7 | TEngine/Animation/Generate Animation IDs 可选目录或库、命名空间、类名与输出，验证后才写入；业务只提供预设 |
| H8–H9 | 独立 Inspector 校验与预览；七库 28 条及写入脚本迁移，不改资源身份 |
| H10 | 运行动画、生成一致性、动作序列及关卡 1 专项，记录未验证项 |

### 第五批执行结果（2026-12-13）

- H1–H6 已完成。裸 Clip 读取导入循环、速度 1、线性 .15 秒；直引与注册状态分开，复用同层句柄。无 ID 时 CurrentId 为空，事件按 State 区分。来源规则和显式覆盖仍走同一套混合逻辑。
- H7 已完成。通用菜单 `TEngine/Animation/Generate Animation IDs`；本项目可用 `MechStorm/Animation/Animation ID Preset` 打开同一窗口并预填正式目录、MechStorm.Runtime、Animations 和原输出位置。五库 19 项全文一致，不需要改写生成文件。第四批的旧菜单及禁用字符串重载约定已被本批取代。
- H8–H9 已完成。七份库 28 项嵌套后反向还原逐字节相同，meta 未变。内联 Inspector、库、临时片段和序列预览复用 Transition。未改动技能表、Hit 序列或战斗结算。
- H10 首次 [79/80](.codex/runs/20261213T093734Z-530bc431/report.md)：先选模型时缺少片段，Unity 未创建预览 Animator。改为目标与模型齐备再创建副本。最终 [动画 80/80](.codex/runs/20261213T094145Z-37bd602a/report.md)、[动作序列与生成 40/40](.codex/runs/20261213T094423Z-ed52c8bc/report.md)、[关卡 1 1/1](.codex/runs/20261213T094709Z-ef2cb3ca/report.md)。重战旧订阅释放，四击采样 1.000（主动跨片尾）、.602、.602、.605 秒，只进入一次 Result。预览窗口和生成配置走自动化，未人工操作拖拽、点击生成写盘、视觉验收或打包。

## 第四批：AnimationId 与项目代码生成（2026-12-13，历史）

- 播放、状态、混合树、事件和资源绑定改用 `AnimationId`，层的 `CurrentId` 允许为空，特殊来源为 `FromId`。七库 28 条只迁移字段名称。文本配置 `AttackAnimationKey` 和动作序列 JSON 的 `AnimationKey` 仍是外部数据，不是播放器重载。
- 五份正式库共 19 个 ID。增删改后运行 `MechStorm/Animation/Generate Animation IDs` 更新 `Assets/GameScripts/HotFix/GameLogic/MechStorm/Runtime/Animations.g.cs`，不手改生成文件。`AnimationIdGenerator` 与机兵编辑器共用资产扫描，排除实验库。按 `Group.Action` 两段命名，各段以大写英文字母开头，其余为英文、数字、下划线。拒绝重复、非法成员、命名冲突和未收录过渡来源。
- 固定动作使用 `player.Play(Animations.Common.Run)`，技能读取后显式构造 ID。武器库地址和待机姿势仍按攻击前缀推导，未引入新武器表现表、序列 ID 或全量技能表审计。
- 首次编译工作流中止，测试未启动。核对编译完成无错后重跑：[动画 75/75](.codex/runs/20261213T084020Z-85b6043e/report.md)，新增区分大小写、默认无效值和无隐式字符串播放验证；[动作序列 39/39](.codex/runs/20261213T084312Z-9b4e8350/report.md)，新增正式库生成结果全文一致、排序和非法标识拒绝测试；[关卡 1 1/1](.codex/runs/20261213T084629Z-6ebfc126/report.md)，重战旧订阅清除、四次命中与耐久同步、一次 Result。验证了生成内容，未手工执行菜单写盘，未打包。

## 第三批：按需创建 Layer，资源和播放实例分离

借鉴 Animancer 8.4.1 `AnimancerComponent` 默认层、`AnimancerLayerList` 按需索引和 `AnimancerLayer` 层内播放。复用现有图、Mixer、事件队列和 Provider，不引入依赖、不保留旧版入口。层决定姿势贡献，库只存资源与播放默认值，状态身份为 (层, Key)。普通播放不改变层权重。正式战斗仍直接切权重，不改事件时间或表现门控。

| 步骤 | 顺序执行 | 验收条件 |
|---|---|---|
| F1 | 核查 Controller、资源、业务、监控与测试 | 明确固定层、资源查找和状态查找各自迁移点 |
| F2 | LayerCollection 初始一层；索引补齐、Add 追加、TryGet 只读 | 越界保护、重复访问复用、扩容不破坏旧层 |
| F3 | Layer 管权重、遮罩、叠加、播放、停止、当前状态 | 上层初始静音，操作不串层 |
| F4 | Controller 绑定资源，层按需建状态；HasClip 与 TryGetState 分开 | 同 Key 跨层独立，同层复用；重绑保留层配置、释放旧节点和租约 |
| F5 | 移除固定层数、层设置、条目层号、旧层操作 | Inspector 仅 Animator/Library，普通 Play/GetState 指向层 0 |
| F6 | Layer.StartFade 在图更新中单独推进 | 同步 Clip Fade、打断、反向、重复、立即、暂停恢复、零权重不停止 |
| F7 | 来源按本层 CurrentKey 解析；树叶直接引用资源 | 树与 Clip 互切、事件与完成监听隔离，旧队列失效 |
| F8 | 去掉预览和校验的资源层约束，更新监控及快照 | 前后动作可选；同名状态按层定位，显示层目标权重 |
| F9 | 七库去除层号；生成器和机兵迁移 | 保留 GUID/Clip；持械显式层 1，移动及全身动作层 0 |
| F10 | 迁移原断言，增加分层与分配实测；跑动画、动作序列和关卡 1 | 核对实际数量、失败与跳过、重战订阅、血条、退出状态和旧入口 |

不做层删除/重排、跨层状态迁移、自动改权重、额外配置资产、多层预览器、IK 或 FSM。F 系列取代下方历史记录中的固定层约定。

### 第三批验收（2026-12-13）

首次 [编译检查](.codex/runs/20261213T080451Z-a372fa62/report.md) 因 E6 预览断言仍调用旧层 Update 中止，测试未启动。改为推进对应 Mixer 后重跑。以下为本轮实际结果，三组均无失败、跳过或不确定。

| 项 | 核查或测试 | 结果 |
|---|---|---|
| F1 | 盘点播放入口、树、层设置、七库及生成器 | 找到实验场景树需显式时长、Prefab 生成器两处固定层写入，均已改调用 |
| F2 | `F2_OnlyExplicitAccessCreatesLayersAndStates` | 初始一层，查询不创建，补到索引 4 并追加，重复访问复用，拒绝负数和极大跳号。单次最多补 256 层，不限制逐层追加 |
| F3 | `F3_GrowingAndRebindingPreserveLayerSettings`、`Layers_DefaultMutedAndPlayIndependently` | 扩层保留时间和实例，重绑后旧状态失效，遮罩引用、权重、叠加设置保留，停止不串层 |
| F4 | `F4_SameClipHasIndependentTimeSpeedMarkersAndCompletion`、`F4_OneCatalogLeaseSharedAcrossLayersIsReleasedOnce` | 两层同键独立播放、完成、重播；测试 Provider 加载一次、释放一次，原取消用例通过 |
| F5 | `RebindInvalidatesHandleAndDoesNotRetainChildren`、七库加载 | 重绑后零子节点，首次取状态后一个。Controller 仅序列化 Animator/Library，条目不再指定层 |
| F6 | `F6_LayerFadeAndClipFadeOverlapPauseAndReverse` | 0.25 秒时层权重 0.25、片段 0.125；重复、暂停、反向、立即与直接赋值均通过 |
| F7 | `F7_TreeSourceRuleBelongsOnlyToThePlayingLayer`、E4、E5、A 系列 | 仅树所在层匹配 0.4 秒，另一层用 0.8 秒；事件版本、清理与淡出回归通过 |
| F8 | `F8_SameKeyLabelsAndSnapshotsIdentifyBothLayers`、E6 | 同键标签和快照区分层，显示层目标；实际打开预览，检查权重、播放暂停、循环及关窗清理 |
| F9 | `E7_AllProjectLibrariesBindAndCombatActionsTerminate`、关卡 1 | 七库 28 条只移除层字段，元数据逐份一致，代码显式分配姿势层和全身层。层脚本携元数据改名，哈希一致，新集合脚本由 Editor 生成元数据 |
| F10 | `F10_MeasureFirstUseAndRepeatedPlay`、D3 及下列三组 | 两条资源绑定后 2 个 Playable，首次新增层并播放后 4 个，预热后重复 256 次仍为 4 个。线程计数首次和重复均报 0 B，但首次确有新对象，计数无法证明无分配；不推断整图、原生内存或打包性能 |

- [动画与预览 74/74](.codex/runs/20261213T080640Z-291d2c12/report.md)，原 66 项适配后加 8 项；[动作序列 37/37](.codex/runs/20261213T080922Z-cbc20af1/report.md)；[关卡 1 1/1](.codex/runs/20261213T081203Z-f4e45ae3/report.md)。复验按下方命令使用上述程序集及关卡测试名。
- 命中前重战释放结果和监听；首击故意跨片尾采样 1.000 秒，其余 0.600、0.605、0.609 秒，耐久 200→50→0、300→150→0，仅一次进入 Result。退出后 MechAnimationLab 停止、无脏改动。未保存场景/Prefab，实验场景旧层字段不再读取。未手工检查骨骼姿势、Inspector 或监控排版，未运行重建菜单、远程资源包或全量测试。

## 第二批：直接升级 AnimationClipLibrary

借鉴 Animancer 8.4.1 的 TransitionLibrary 和 TransitionModifierGroup。只取目标默认配置和按当前层来源查找的稀疏规则，不引入依赖、矩阵或第二套时间轴。一次迁移，不读取旧格式，保留资产身份。表现只消费结果，不改变 Hit 时点和战斗规则。

| 项 | 改动 | 验收 |
|---|---|---|
| E1 | 区分绑定配置与本次请求 | 查清静态库、动态挂载、Catalog、BlendTree、生成器和预览 |
| E2 | 目标配置包含层、循环、速度、重播、时长、曲线 | 配置缺失明确失败，普通重复播放不延长淡入 |
| E3 | 统一静态和动态注册 | 显式 0 生效；重绑不残留，异步释放不退化 |
| E4 | 从同层当前动作选择来源规则 | 逐字段显式值优先，其次跨库来源规则，最后目标默认值 |
| E5 | 复用 Inspector、校验器 | 可编辑；错误指出条目和来源，不误拒跨库 |
| E6 | 原窗口双动画预览 | 可暂停、重播、循环，权重与正式混合一致，退出释放 |
| E7 | 迁移七库、业务与写入脚本 | 保持引用、上身姿势和攻击完成语义，无旧调用 |
| E8 | 专项复验并记录证据 | 动画、资源、预览、关卡 1 及重战回归 |

### 第二批验收（2026-12-13）

- E1：5 份正式库、2 份实验库，19 + 9 条。原独立预设集脚本的 GUID 在资产、场景、Prefab 中没有引用，脚本与元数据成对改名为 AnimationPlaybackDefaults，元数据哈希未变。原预览已有前后动作，直接复用。没有新增播放器或编辑器。
- E2–E5：[动画专项 66/66](.codex/runs/20261213T073309Z-c1726e70/report.md)，含原有 60 项。`E2_DefaultsRestoreAfterPartialRequestAndCompletedOnceReplays` 检查定位、倍速恢复、单次重播；`E3_ExplicitZeroOverridesRuleAndNegativeDurationFails` 验证显式 0 与非法负值；`E4_DynamicRuleUsesOwnLayerAndPartialRequestsKeepCurve` 验证动态绑定、同层选择、只改时长保留曲线；`E5_InvalidEntriesFailBeforeReplacingBindings` 验证无效配置不替换原状态、空和重复来源、跨层及后挂载、非法曲线/速度。目录取消后租约释放、树切换继续通过；未用真实远程包加载。
- E6：`E6_PreviewWindowUsesLiveRulesAndReleasesCopy` 实际打开预览窗口，选前置 Common.Run、目标 Common.Idle，0.25 秒 SmoothStep 在 1/4 时目标权重 0.15625，检查来源权重、暂停/播放、整段循环和关闭销毁副本。手动覆盖只改预览，不保存。未人工确认视觉质量和布局；下拉列表仅列当前库同层动作，跨库由运行时支持。
- E7：`E7_AllProjectLibrariesBindAndCombatActionsTerminate` 加载并绑定七库全部条目，检查武器待机层和攻击、受击、死亡的单次完成。保留原 Clip、库 GUID，武器待机移至层 1，MachineGun.Fire 按战斗用途改 Once。速度 1；Common.Idle/Walk/Run 淡入 0.20/0.18/0.15 秒平滑，Walk→Run 0.10、Run→Idle 0.25；Hit/Death 和双剑攻击 0.05/0.10/0.08 秒线性，实验库 0.10 秒。这些为初始混合参数，未做美术标定。未执行重建资产菜单。
- E8：[动作序列 37/37](.codex/runs/20261213T073735Z-23c86566/report.md)，复验同下方命令，程序集换成 `MechStorm.ActionSequence.Tests`。[关卡 1 1/1](.codex/runs/20261213T074000Z-4c340b28/report.md)：命中前重战清除旧订阅，首击故意跨片尾 1.000 秒，后三次采样 0.600、0.604、0.609 秒；耐久 200→50→0、300→150→0，仅一次进入 Result。三个报告均无失败、跳过或不确定。Editor 停止，实验场景干净。旧预设、旧 AddClip 签名、旧默认读取和旧生成入口均未检出。唯一序列化残留为 MechAnimationLab.unity 的 `_defaultFadeDuration: 0.1`，代码不读取，未授权保存场景，未改此文件。未打包或全量回归。

## 第一批：A–D

## 结论与范围

现有 Controller、Graph、分层和遮罩、1D/2D 混合、选择器、序列、资源 Lease 和独立预览已经覆盖当前战棋场景。差距在播放替换时的边界、过渡重复启动、缺少排查信息与可避免的分配。只借鉴本项目 `Packages/com.kybernetik.animancer` 8.4.1 的处理思路，不引入依赖，不复制框架。序列编辑仍由 ActionSequenceEditor 负责；业务只展示已结算结果，动画不决定伤害。

对照入口：`Runtime/Core/Events/AnimancerState.Events.cs`（状态事件与淡出）、`AnimancerEvent.Dispatcher.cs`（时间跳转与事件扫描）、`AnimancerEvent.Invocation.cs`（事件来源）、`Runtime/Core/Nodes/AnimancerLayer.cs`（重复淡入与活动状态）、`Runtime/Core/Fades/FadeGroup.cs`（目标与剩余时间）。项目入口为 `Assets/TEngine.Extensions/Runtime/Animation/PlayableAnimation`，回归位于 `Assets/TEngine.Extensions/Tests/PlaybackRegression`。

## 执行清单

按编号执行；一项一个独立断言场景。共享程序集统一编译，按用例逐项核对，不能用总数代替。以下为实施与判定标准，实际通过情况见末尾。

| 编号 | 改动与操作 | 验收标准 |
|---|---|---|
| A1 | Marker 入队带来源和 PlayVersion；同帧跨两个点，在首个事件中重播 | 原第二个 Marker 与原完成失效，新播放仍可派发 |
| A2 | 句柄提供本次播放的 Marker 和完成监听，配置仍随绑定 | 暂停恢复不丢失，重播、停止、重新绑定和自然结束不继承旧监听；播放器级监听保留 |
| A3 | 在混合器切换目标时区分被打断与主动保留事件 | 默认不派发退出动作的点；显式允许时只在实际淡出期间继续，结束后清理；不误伤其他层 |
| A4 | 机兵改用攻击状态订阅；退出时解绑 | 命中前重战无残留，新局四击各一次，文字、条宽、死亡、镜头、输入和结算不退化 |
| B1 | 同层重复普通 Play 不延长更短的剩余过渡 | 半途重复请求仍按原时间抵达；短请求可加速，显式重播仍重置播放头 |
| B2 | 句柄暴露当前状态、淡入淡出、目标权重、剩余过渡及片段时间 | 中间权重与时间正确，暂停不前进；循环和零速无有限自然结束 |
| B3 | Mixer 直接传入已有子节点集合，由 FadeGroup 筛选 | 无每次切换的临时 List；三段连续切换从现有权重接续，其他层不变 |
| C1 | 扩展 AnimationStateSnapshot，显示层、帧、播放版本、过渡、下个 Marker | 快照值不可随播放变化，循环正确回绕；已结束不显示下一点 |
| C2 | 复用 BuildMonitorLabelTable 和现有监控适配器 | 标签含关键状态；最近派发的点只在显式启用记录时保留，关闭清空。手工检查时选择运行机兵并打开现有图监控 |
| D1 | AnimationPlaybackOptions 可选 SmoothStep | 默认线性；1/4 时线性 0.25、平滑 0.15625，端点一致 |
| D2 | 无标记快速跳过，有序标记超过区间提前结束；避免每帧创建委托 | (起点, 终点]；跨多圈不漏、不重复，定位不补发，普通事件先于完成 |
| D3 | 用真实 Mixer 切换和 Clip 采样检查托管分配 | 区分首次使用与预热后重复；只报告实测路径，不推断全游戏帧率 |

不做完整 FSM、Transition Library、克隆、多调度器、倒放、IK、对象池或新的时间轴。活跃节点索引、事件游标、更多曲线仅在实际规模及 Profiler 证据支持时再做。保持现有正时间 Marker 约定。

## 复验入口

在 Client 的空闲 Unity Editor 中，执行 `python .codex/scripts/workflow.py verify --profile unity --test-filter TEngine.Extensions.PlaybackRegression.Tests --filter-type assembly --timeout 260`；再以 `--test-filter MechStorm.Config.Tests.BattlePresentationTimingTests.LastHitWaitsForBothUnitsAndRestartIsClean --filter-type testName` 验证关卡。重战中断由流程入口触发，不等同于开放表现期间的菜单。

## 验收记录

2026-12-13，Unity 2022.3.62f3。首次工作流在编译检查处中止，未启动测试（[报告](.codex/runs/20261213T065728Z-0a37c720/report.md)）。随后 Editor 报告 `completed`、`errors=[]`、`compilationFailed=false`。重新验证后，按下表逐项核对测试身份和终态。

| 编号 | 实际验收证据 | 结果 |
|---|---|---|
| A1 | `A1_ReplayInFirstMarkerDiscardsQueuedTailAndCompletion`：第一轮只有 Hit，新轮 Hit、Tail、End | 1/1 |
| A2 | `A2_PlaybackListenersRespectLifetime`：complete、stop、rebind、restart，含暂停恢复 | 4/4 |
| A3 | `A3_FadeOutMarkerPolicyIsPerState`：默认抑制和显式保留，另一层继续播放 | 2/2 |
| A4 | `LastHitWaitsForBothUnitsAndRestartIsClean`：命中前重战解绑，新局首击跨过片尾，其余三击在 0.609、0.606、0.606 秒；200→50→0、300→150→0，最终仅一次进入 Result | 1/1 |
| B1 | `B1_DuplicatePlayDoesNotExtendFadeOrPreventExplicitRestart`：保持、加速、显式重播 | 1/1 |
| B2 | `B2_QueryFadeAndPlaybackSeconds`：暂停保留 0.75 秒，恢复至过渡完成；循环和零速为正无穷 | 1/1 |
| B3 | `B3_ThirdClipContinuesFromCurrentWeights`：权重 0.375、0.125、0.5，另一层 1；分配见 D3 | 1/1 |
| C1 | `C1_SnapshotReportsFramesFadeAndLoopWrap`：帧数、循环下一点、旧快照与重播代次 | 1/1 |
| C2 | `C2_MonitorLabelsAndOptInHistory`：图监控标签数据与历史开关；未手工打开窗口检查排版 | 1/1 数据通过 |
| D1 | `D1_FadeCurveChangesOnlyWeights`：默认线性和 SmoothStep 分别达到 0.25、0.15625 | 2/2 |
| D2 | `D2_SeekSkipsPastMarkersAndLoopCrossingsStayOrdered`：定位后跨两圈依次 B、A、B、A，同一时间再采样不重复 | 1/1 |
| D3 | `D3_MeasureWarmedMixerAndMarkerAllocations`：当前 Editor 线程单次 0 B，预热 16 次后 256 次共 0 B，合计 273 次事件 | 1/1 局部测量 |

证据：[动画专项 60/60](.codex/runs/20261213T065946Z-894a9d33/report.md)（原 44 项和新增 16 项）、[关卡 1 专项 1/1](.codex/runs/20261213T070219Z-4b418448/report.md)。无失败、跳过或不确定项。D3 只测现有 Editor 中 Mixer 切换、层权重更新、单 Clip 采样头推进和队列派发，不是冷启动、全图求值、整场战斗或播放器构建的性能结论。未进行全游戏回归。

## 使用约定

先通过 `state.AddMarker` 配置，再调用 `Play`，最后订阅 `state.MarkerReached` 或 `state.Completed`。每次显式重播后重新订阅；暂停恢复不重新订阅。`EventQueue.EventReceived` 仍可用于观察整个控制器。需要淡出尾段事件时，在切换前给源状态设置 `RaiseEventsDuringFadeOut = true`。`TraceMarkers` 默认关闭，调试时在目标状态上开启，关闭即清空最近标记。`AnimationPlaybackOptions.FadeCurve` 默认 Linear；选择 SmoothStep 只改变权重，不改变命中时间。
