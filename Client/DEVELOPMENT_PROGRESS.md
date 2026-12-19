# MechStorm 开发进度

### 战斗字形渲染器命名与注释（2026-12-19）
- `UpdateMesh` 更新网格，`OnCameraPostRender` 响应相机回调，`ScreenToRenderPosition` 转换屏幕像素坐标。保留 `DrawScreenMesh`，补充投影范围、视图矩阵抵消与绘制时机说明。仅改名、注释和相关调用，未改绘制算法。
- Unity 编译状态无错误，EditorMode `DamageTextRenderingTests` 16/16 通过。

### 战斗位图度量、排版与混排预览（2026-12-19）
- 逐项清单与操作路径见 BATTLE_COMBAT_GLYPH_TASKS.md。CombatGlyphStyle 增加制作像素修正；CombatGlyphLayout 统一测宽、对齐和回收，CombatGlyphRenderer 仅绘制，右侧宽度由汇总管理。预览「字形」页用独立副本显示基线、步进和原画布。
- Unity 编译成功。首次渲染 16/16、预览 20/21，页签点击用例仍按三个页签定位。仅修正测试点击坐标并覆盖第四个页签，单独复验通过。战斗时序 1/1。合计 38 个不同用例最终全部通过。 保留原有脚本 GUID，未修改正式配置和战斗结算。右侧中文标签待美术确认后再决定位图化，未做设备性能或美术验收。

### 战斗飘字配置缺失处理与独立样式（2026-12-19）
- 正式战斗直接加载并释放 `FloatingCombatTextStyles`，缺失即报错。预览只复制明确选择的资产，来源缺失时停止预览，不再自动创建配置或补默认曲线。只允许手动向已有正式资产应用颜色。
- 保留强类型字段及原序列化路径，免疫、无效、暴击、弱点不再借用未命中或强调样式。预览共用九项字段清单，可切换到「按单条样式」调节独立时长、分散和上浮，也可继续用共享预设。仅真实模拟伤害参与统计，未改结算。
- 未写正式样式资产，新字段为代码初始值，尚未单独保存或目视确认。补充独立样式、缺失来源和颜色应用用例，仅静态核对，未跑用例、主动编译或运行预览。

### 战斗字形改为 CombatGlyphStyle 配置（2026-12-19）
- 保留原脚本 GUID，改为 `CombatGlyphStyle`。`Assets/AssetRaw/Configs/CombatGlyphStyle.asset` 直接引用 10 个数字和 9 个扩展 Sprite，制作字号 216；编辑器用配置中的图集检查绑定。已按原顺序核对词条、图片 GUID 和图集引用。
- 正式战斗按配置名加载，释放配置而不单独释放它引用的 Sprite。预览和用例读取同一份配置。扩展词条取最长匹配，缺字仍在创建时抛错，不使用代码默认映射。未改收集规则，未主动编译、运行测试、预览或打包，实际包依赖及绘制效果未验收。

### 战斗字形业务定义与通用飘字分离（2026-12-19）
- `Presentation/Config/CombatGlyphCatalog` 维护战斗词条、资源地址、制作字号及匹配规则。正式战斗与预览共用目录创建绘制缓存，并将匹配方法传给飘字系统。通用飘字不引用具体目录，`CombatGlyphCache` 只处理贴图绑定、矩形、UV 和步进。
- 保留纯数字等宽直绘。未知词条或当前缓存缺少符号时，在创建飘字时报告原始位置，不回退到字体。静态核对原 19 项顺序、资源路径和调用点。未主动编译、运行测试或预览。

### 战斗飘字缺字直接报错（2026-12-19）
- 局部飘字只使用 `CombatGlyph` 位图。创建时遇到未收录的文字或正负号，撤回本条已解析的前缀并抛出 `InvalidOperationException`，包含原文、首个无法匹配的索引和剩余内容。失败记录不入队、不影响终局等待。
- 移除局部飘字的动态字体参数、字体网格及绘制分支。右侧「连击」「总伤害」仍直接使用思源黑体。补充未知文字和仅加载数字时缺少符号的用例。已静态核对调用和差异，未主动编译、运行测试或预览。

### 战斗飘字位图网格按通道更新（2026-12-19）
- 局部飘字和右侧汇总数字按可见字形顺序复用上帧结果。顶点数不变时只重算有变化的字形矩形，位置、颜色和 UV 分别按需提交；变化通道提交全部有效顶点。顶点数变化时重建网格，清空后保留 CPU 列表用于重播。
- 保留逐帧投影、动画采样与相机绘制，动态字体使用独立暂存并在绘制时重新取字形。新增暂停、调色、镜头移动、等长替换及清空重用的回归用例。已静态核对调用与差异，未主动编译、测试或运行预览，实际性能与 GPU 传输量未测。

### 战斗飘字字形预解析与排版复用（2026-12-19）
- `FloatingCombatTextSystem` 在创建文字或数字符号时匹配字形，缓存单位字号的相对中心。记录共享一份排版列表，过期时同步回收；实时字距按字形数居中。纯数字仍按等宽步进直接绘制，未收录的文字整条走动态字体。
- 静态核对了创建、过期、离开视野、清空及绘制调用。补充混排在前条过期、相机移动和修改字距后的回归用例。未主动编译、运行测试或预览，性能收益未测量。
- 用户已手动应用图集设置，复核磁盘上 19 项引用不重复，Allow Rotation 和 Tight Packing 均已关闭。TE 再生成后仍需复核。

### 战斗字形 PNG 迁移与 CombatGlyph 图集（2026-12-19）
- 九张 B 版字形由 TGA 无损转为 PNG，保留十张数字。源图、图集、运行时寻址、预览和测试统一为 `CombatGlyph`。核对了 19 张 PNG 的内容、尺寸及 Sprite 导入类型。
- 首次导入时 Unity 重新分配了 21 个 GUID。确认旧路径不再有效后已恢复原 GUID，逐项核对新路径。恢复时再次通知了 TE 增量生成，可能再次保存其他脏资源，已告知用户。图集一度保留 19 条临时 GUID。经单独确认，仅通过 Unity API 重存该图集引用，未改导入设置。磁盘与 Unity 现在均为 19 张有效源图，无重复或遗漏。
- Allow Rotation 开启，Tight Packing 开启。需手动关闭已开启的选项并 Apply。后续 TE 再生成时需要复核两项设置。未主动编译项目、运行预览或测试，实际打包同页及视觉效果待验收。

### 战斗字形缓存统一命名（2026-12-19，正式资源迁移待处理）
- 缓存类改为 `CombatGlyphCache`，同步渲染、汇总、运行时句柄、预览和测试引用。原脚本 GUID 不变，保持当前 `DamageNumber` 资源地址和 PNG/TGA 路径配对。九张 B 版字形已在 Assets 外转换，独立解码与原始像素一致。
- 编辑器存在未保存的字体等资源，自动图集生成会调用全局保存并开启旋转和紧密打包。按约定暂停正式资源迁移，未改全局配置、未主动编译或运行测试。

### 战斗字形 B 版与无效提示（2026-12-19）
- 按确认样张替换八张字形，加入独立整词 `无效`，与免疫共用未命中样式。保留原数字、已有字形 GUID 和图集设置；混合预览现为 10 项、22 个四边形，仅伤害参与汇总。未改结算。
- Unity 定向导入后图集登记 19 项，已静态核对画布、位图边缘、原始文件哈希、映射和用例。未主动编译项目、运行预览或测试。重建自动图集时仍需单独收录九张 TGA。

### 战斗飘字字形对照初稿（2026-12-19）
- `CombatGlyph-Study-01.png` 对照原字形与新提案，包括 32 px 小样。保留原数字，按其字高和倾角重绘 MISS 与符号、调整思源黑体中文提示。仅为静态样张，待确认；未替换正式资源、未编译或运行测试。

### 战斗位图飘字扩展（2026-12-19）
- 原数字图集定向收录八张白色透明字形（`+ - %`、MISS、闪避、免疫、暴击、弱点），18 个源图 GUID 已静态核对。数字与固定提示共用网格，其他文字整条走动态字体。混合预览扩至九项，只有实际模拟伤害参与汇总，不改权威战斗逻辑。
- 已补位图 UV、未知文本和预览回放用例，未主动编译项目、运行测试或预览。TGA 不在 TEngine 自动扫描范围内，重建图集时需保留这八项；实际同页绑定和视觉效果待验收。

### 数字字形缓存绘制注释（2026-12-19）
- 在 `DigitGlyphCache` 中说明单位字号、等宽步进、裁边定位和顶点与 UV 的对应关系，以数字 1 的下标 4～7 为例。静态比对确认非注释代码未变，未编译或运行测试。

### 数字字形缓存命名与注释（2026-12-19）
- 将 `DigitAtlas` 改为 `DigitGlyphCache`，同步战斗、预览和测试引用。补充等宽步进、裁边偏移、顶点与 UV 顺序及纹理生命周期说明。脚本 GUID 不变，沿用原有 Sprite 加载与图集打包方式。已静态比对改名前后代码，未调用项目编译或测试。

### 状态飘条资源与战斗飘字反射名同步（2026-12-19）
- 样式脚本与资源统一为 `BattleUnitStatusPopupStyle`，独立预制体与头顶窗口隐藏模板统一为 `BattleUnitStatusPopup`。同步预览菜单、加载路径、`BattleUnitStatusPopupTests` 和命名示例，保留 GUID、样式参数及布局。
- `BattlePresentationTimingTests` 四处反射读取改为 `Content`，不改断言值和时序。已静态核对文件、引用和差异，未主动调用项目编译、预览或测试。

### 数字图集命名与反馈记录去重（2026-12-19）
- `DigitAtlas` 保留原数字图集脚本 GUID。正式战斗与预览分别持有 `HashSet<int> _consumedFeedbackIds`，使用 `Add` 去重，按原时机在攻击开始、重播或定位重建时清空。同步引用及反射字段，删除冗余包装。仅静态核对，未调用编译或测试。

### 战斗飘字系统与伤害汇总叠加层命名（2026-12-19）
- `FloatingCombatTextSystem` 负责局部飘字运行，`DamageSummaryOverlay` 负责右侧汇总显示，`AttackDamageSummary` 仍负责统计。同步字段、预览工具、反射引用和任务说明；`naming-rules.md` 新增按职责选择后缀的约定。已静态核对旧类型引用、两份脚本 GUID 与差异格式，未调用编译或测试。

### 战斗飘字配置地址统一（2026-12-19）
- 正式配置迁移为 `Assets/AssetRaw/Configs/FloatingCombatTextStyles.asset`，按文件名寻址，运行时与预览共用 `FloatingCombatTextStyles.Address`。保留资产 GUID 和样式参数。仅静态核对，未编译、重建资源包或运行测试。

### 通用战斗飘字第一阶段（2026-12-19，代码已调整，待用户确认后测试）
- 任务及验收条件见 `BATTLE_DAMAGE_FEEDBACK_TASKS.md` 顶部 FCT-01～11。FCT-01～09 已完成源码调整及静态核对；未主动调用 Unity 编译、运行预览或执行测试。FCT-10 等用户确认迭代完成后再进行，FCT-11 按真实结算契约另行接入。
- `FloatingCombatTextManager` 统一管理局部数字、带符号数值和文字。`FloatingCombatTextRenderer` 使用数字图集与动态字体两条绘制路径。`CombatFeedbackRecords` 在分发前去重，`AttackDamageSummary` 累计正伤害，`DamageSummaryDisplay` 仅处理右侧显示。正式战斗沿用实际耐久差，保留命中时点、双时钟和末击等待；状态飘条保持独立。
- 预览菜单 `MechStorm/Battle/Floating Feedback/Floating Combat Text Preview` 增加治疗、MISS、闪避、混合对照。仅模拟，不新增战斗规则。原六个脚本 GUID 保留，样式仍由 `DamageTextStyles` 地址加载，未改正式资产内容。待验证字形对齐、动画、拖动、去重、汇总、性能、末击和重战。

### 伤害反馈显示类命名（2026-12-19）
- 机兵伤害飘字与攻击汇总分别改名为 `DamageTextDisplay`、`DamageSummaryDisplay`，区分 MVP 展示决策与底层 `DamageTextRenderer` 绘制。同步运行时、播放、预览及测试的类型引用。静态核对两个脚本 GUID 不变，源码仅替换类型标识符，未调用编译和测试。

### 战斗 Presenter 目录整理（2026-12-19）
- 将 `BattleHUDPresenter`、`BattleUnitOverheadPresenter`、`BattleActionLogPresenter` 迁入 `GameLogic/Presenter/Battle/`，同步 UI 目录规范。已静态核对原脚本和配套 `.meta` 内容不变，未调用编译或测试。

### 短时通知播放流命名（2026-12-19）
- 通知流基类统一为 `NotificationFeed`、`StackedNotificationFeed`，测试类同步为 `NotificationFeedTests`。保留 `Presentation` 目录和三个脚本 GUID。仅静态核对名称与引用，未运行测试。

### 机兵状态飘条管理器命名（2026-12-19）
- 窗口级管理器改名为 `BattleUnitStatusPopupManager`，单台机兵的播放流改名为 `UnitStatusPopupFeed`。同步头顶窗口、预览工具和测试的引用，保留原脚本 GUID，不改飘条样式与播放逻辑。Unity 编译通过，`BattleUnitStatusChangeTests` 28/28 通过。

### 战斗头顶窗口 MVP 分层（2026-12-19）

- `ProcedureBattle` 创建并释放 `BattleUnitOverheadPresenter`。Presenter 订阅单位命中和状态变化，决定耐久、AP 和已行动标记的刷新时机。命中前不提前刷新目标耐久，行动表现和阵营提示结束后才按结算记录显示实际恢复的 AP。
- `BattleUnitOverheadUI` 按单位 ID 接收显示数据，保留铭牌、飘条通道、对象池、投影与显示资源。开发版 F8 开关和更新由窗口转发给 `BattleActionLogPresenter`，调试日志与 AP 提示各自维护读取进度。
- Unity 编译通过。关卡一 `BattlePresentationTimingTests.LastHitWaitsForBothUnitsAndRestartIsClean` 通过（1/1），覆盖命中、回合交接、AP 飘条、重战和离场；新增调试回调开关及旧订阅解除断言。通过回调验证，未模拟物理按键。退出后 `MechAnimationLab` 场景未变脏。

### 短时通知表现目录（2026-12-19）
- 将 TransientNotifications/Display 与对应命名空间恢复为 Presentation，保留精简的 Notification 类型名。目录及三个脚本 GUID 不变，Unity 编译通过，NotificationPresenterTests 8/8 通过。

### 短时通知内部命名精简（2026-12-19）
- 保留 TransientNotifications 领域名，内部 Presentation 改为 Display。调度器、表现基类、堆叠表现、条目、溢出策略、堆叠运动与方向、调试流统一使用 Notification 作为核心词；保持 TContent/TView、业务类和 MechStorm/Presentation 不变。
- 原目录、5 个运行时脚本和 2 个测试脚本 GUID 均保留。Unity 编译通过，NotificationSchedulerTests 11、NotificationPresenterTests 8、BattleUnitStatusChangeTests 28 项全部通过。

### 飘条图文视图命名（2026-12-19）
- BattleUnitStatusChangePopup 的私有嵌套类改名 PopupContentView，显露区与覆盖区分别使用 _revealedView 和 _coveredView，内部透明度组件改为 _canvasGroup。仅修改标识符，保留双层裁剪、动画和预制体。Unity 编译通过，BattleUnitStatusChangeTests 28/28 通过。

### 战斗状态飘条脚本归类（2026-12-19）
- 将 BattleUnitStatusChangePopup、BattleUnitStatusChangeContent、BattleUnitStatusChangeFeed 集中到 GameLogic/UI/UIWidget/Battle/StatusPopup/。常驻铭牌、头顶窗口、表现配置与编辑器工具仍按原职责存放。
- 三份源码和各自的 .meta 内容不变，原路径引用核对通过，Unity 编译状态无错误。仅同程序集目录调整，未重跑用例。

### 战斗表现配置归类（2026-12-18）
- BattleCameraSettings、BattleGridOverlayStyle、DamageTextStyles、BattleUnitStatusChangeStyle 及同文件辅助类型统一至 MechStorm/Presentation/Config，命名空间 MechStorm.Presentation.Config。飘条样式转入既有表现程序集；镜头保留场景内嵌参数，三份样式资产路径及内容不变。更新调用端和命名规则。
- Unity 编译、四个脚本 GUID、三份样式绑定通过；镜头参数、镜头控制、飘字渲染、飘字预览、状态飘条、关卡一回归依次通过 27、38、8、17、28、1 项。场景未脏。

### 职业天赋恢复 AP 接入战斗飘条（2026-12-18）
- 第二回合起，在阵营提示及前一行动表现完成后，BattleUnitOverheadUI 按顺序消费已提交的 ActionPointRestored 记录。按 NextUnitId 定位机兵，使用 AP 前后值的正差展示「职业天赋 AP +N ↑」。满 AP 不显示，普通刷新不重播，与 F8 调试日志独立。不改变回合、AP 结算或样式资源。
- Unity 编译通过。关卡一 BattlePresentationTimingTests.LastHitWaitsForBothUnitsAndRestartIsClean 1/1 通过：仅测试中在首轮预先消耗 1 AP，第二轮核对实际恢复、飘条文本、铭牌位置、自然退场与刷新不重复；满 AP 对照只保留隐藏模板。测试后原场景干净。

### 战斗状态变化飘条改用 Popup（2026-12-18）
- 命名规范区分跟随单位短暂出现的非阻塞 Popup 与用于公告、重要事件或宣传的 Banner。BattleUnitStatusChangePopup 已同步脚本、类名、注释、预制体、窗口内嵌模板、提示流和预览加载路径，保留 GUID。
- Unity 编译通过，隐藏模板引用正确，独立预览前进、倒拖和末帧可见行数 1/2/3/2/0，BattleUnitStatusChangeTests 28/28 通过，原场景未脏。

### UIWidget 按主要职责命名（2026-12-18）
- 在 `.claude/skills/tengine-dev/references/naming-rules.md` 明确专用控件名优先，其次是集合条目 Item、复合组件 Widget。Bar 用于资源/进度条或功能栏，m_item_ 仍是框架节点前缀。
- 常驻铭牌 BattleUnitNameplate、变化横幅 BattleUnitStatusChangeBanner、状态组件 BattleUnitStatusWidget、行动顺序 BattleActionSequenceWidget / BattleActionSequenceItem、操作按钮 BattleActionButton / ActionControlButton / CancelCommandButton、技能组件 BattleAbilitiesWidget。行动顺序条目拆为同名文件。同步资源地址、镜像变体、绑定类名、生成 partial、预览和测试；移动 15 个脚本和 6 个预制体均保留 GUID。
- Unity 编译通过；实际 HUD、准备界面与镜像绑定类型及隐藏模板已核对，预览推进、倒拖和末帧可见行数 1/2/3/2/0。BattleUnitNameplateTests 4、BattleUnitStatusChangeTests 28、BattlePresentationTimingTests.LastHitWaitsForBothUnitsAndRestartIsClean 1 共 33 项通过，测试后原场景未脏。未执行全量绑定重新生成或打包。

### 战斗单位头顶 UI 业务命名（2026-12-18）
- BattleUnitOverheadUI 统一管理常驻铭牌 BattleUnitNameplateWidget 和状态变化飘条 BattleUnitStatusChangeItem。BattleUnitStatusChangeFeed 按机兵维护 UnitStatusChangeFeed；内容与样式分别为 BattleUnitStatusChangeContent、BattleUnitStatusChangeStyle。通用短时通知系统和战斗结算不变。
- 同步更新窗口注册、加载地址、嵌套模板、测试与 BattleUnitStatusChangePreviewWindow，菜单 MechStorm/Battle/Floating Feedback/Battle Unit Status Change Preview。9 个脚本、3 个预制体、1 份样式资产 GUID 均保留，未改正式样式参数。
- Unity 编译无错误。铭牌 4、状态变化 28、BattlePresentationTimingTests.LastHitWaitsForBothUnitsAndRestartIsClean 1 项全部通过。真实预览前进、倒拖、到末帧可见行数 1/2/3/2/0，已恢复多条连播，原场景干净。

### TransientNotifications 短时通知命名（2026-12-18）
- 统一目录 GameLogic/TransientNotifications 及命名空间 MechStorm.TransientNotifications.{Core,Presentation,Debugging}。通用类型写全领域词：TransientNotificationScheduler<TContent>、TransientNotificationPresenter<TContent,TView>、StackedTransientNotificationPresenter、TransientNotificationEntry、TransientNotificationStackMotion、TransientNotificationStackDirection、TransientNotificationOverflowPolicy 和 DebugTransientNotificationFeed。战斗载荷改名为 StatusPopupContent，保留 BattleStatusFeed、BattleActionLogPresenter 和 UnitStatusPopup。
- Unity 移动目录并改名 8 个脚本，GUID 核对一致。历史进度保留原名称。编译通过，TransientNotificationSchedulerTests 11/11、TransientNotificationPresenterTests 8/8、StatusPopupTests 28/28。未改正式资源、预制体或程序集，未跑整关或打包。

### MessageFeed 消息流命名统一（2026-12-18）
- GameLogic/MessageFeed 下 Core/MessageScheduler 负责调度，Presentation/MessageFeedPresenter、StackedMessageFeedPresenter、MessageStackMotion 负责视图绑定、堆叠和运动，Debug/DebugMessageFeed 负责调试文本。对应命名空间为 MechStorm.MessageFeed.Core、.Presentation、.Debugging，未变更程序集。
- 战斗适配使用 BattleStatusFeed、BattleActionLogPresenter、StatusPopupMessage。统一枚举、条目和关键方法命名，预览、测试引用同步更新；旧进度条目保留当时名称。10 个改名脚本的 Unity GUID 已核对，未改预制体和样式配置。
- Unity 编译通过，MessageSchedulerTests 11/11、MessageFeedPresenterTests 8/8、StatusPopupTests 28/28。未手动运行整关、F8 或打包。

### 通知流调度、布局与视图解耦（2026-12-18）
- Notifications/Core/NotificationScheduler 保持纯 C#，统一入场与结束的微秒容差，发布单次操作有序变化记录，移除同步回调。等长批次估时复用调度推进，预览用双精度终点与实际空闲状态结束。UI/Notifications 统一管理绑定；堆叠行保留自身布局状态，跳转只绑定存活项、只提交最终帧。
- CombatStatusFeed 替代 StatusPopupQueue，单机兵通道与同窗实例池不变。移除 PP/AP 双资源入口，按单资源提交。BattleActionFeedback 读取增量日志，DebugFeed 只接收文本，开发环境状态窗口通过资源系统加载并释放思源黑体。无额外热更程序集，移动的 5 个脚本保留 GUID。
- 全部迭代后集中验证：Unity 编译通过，NotificationSchedulerTests 11/11、NotificationFeedTests 8/8、StatusPopupTests 28/28。真实预览临时关闭上飘，半程上推 26、全程 52、三条间距 52、回跳一致，末帧空闲；Debug 使用独立字体和模拟移动记录，8 条留 6 条、清空重开未补播。原场景干净。未进整关实按 F8 或打包。

### 通知流显示泛型命名（2026-12-18）
- NotificationFeed 与 StackedNotificationFeed 的显示类型参数统一为 TView，仅改名。静态核对通过，未修改或运行测试用例。

### 通知调度与显示实例分离（2026-12-18）
- NotificationScheduler<TMessage> 是只用 System 的独立调度器，保留消息队列、时间、首条身份与满载规则，活动项只存起止时间。通过 Started、Ended 和 Advanced 同步通知，回调不重入。NotificationFeed<TMessage,TItem> 组合调度器，按活动顺序绑定和释放实例。布局、机兵投影和 Debug 回显仍在表现层。不引入兼容调度路径，未改伤害飘字或正式配置。
- Unity 编译通过；直接调度测试 5/5（包括无监听、重复消息同刻到期），绑定及堆叠 6/6，战斗飘条 28/28。独立预览临时关闭自身上飘，半程 26、全程 52、三条间距 52，回跳一致；Debug 同帧八留六，关闭清空。未手动按 F8、未跑整关或打包。

### 通知流共享堆叠布局（2026-12-18）
- StackedNotificationFeed 在通道时钟上计算向上或向下的偏移，支持固定或逐条行距、即时排列、平滑让位与补位。调度器即使无待播消息也按退场点分步，避免大步跳转错过补位。StatusPopupQueue 保留原接口、投影及窗口实例池，向上让位与展开同步；Debug 回显向下即时排布，避免同帧文字重叠。未改伤害飘字、正式配置或预制体。
- Unity 编译通过。NotificationFeedTests 9/9（含中断、异高、提前退场和即时淘汰），StatusPopupTests 28/28。独立预览临时关闭自身上飘，核对半程 26、全程 52、三条间距 52 和回跳一致；Debug 同帧八条保留最新六条、间距 30、关闭清空。未跑整关或打包。

### Floating Feedback 与 Notification Feed（2026-12-18）
- 统一术语：战斗浮动反馈（Floating Feedback）包括战斗飘字（Floating Combat Text，FCT，伤害子类 Damage Text）和状态飘条（Status Popup）。沿用 MechStorm/Battle/Floating Feedback 下的两个预览入口。伤害仍由命中时点驱动，不进入通知队列，不改战斗等待条件。
- 通用通知消息流（Notification Feed）：UI/NotificationFeed.cs 中每个 NotificationFeed<TMessage,TItem> 实例是一条独立通道，调用方提供时间、消息寿命与 Enter/Sample/Exit。等待模式（Wait）按间隔与容量放行，容量一可串行；实时模式（DropOldest）满载替换最旧项。可按需用于世界公告和淘汰播报，未新增其业务入口、网络、模板或历史记录。
- StatusPopupQueue 按机兵各持一个通道，保留同窗共享池、首条扫光、堆叠和投影。开发版或 Unity 编辑器运行时，在战斗状态窗口按 F8 开关 Debug Feed（默认关闭）。只读取开启后新增的 ActionLogs，显示移动坐标、切换操作机兵、攻击、技能、结束行动/回合和失败原因；无独立换位事件。左侧最新在上，最多六条，六秒后消失，关闭清屏，不阻挡点击。
- Unity 编译成功。NotificationFeedTests 4/4，StatusPopupTests 28/28。独立预览场景用真实窗口模板和模拟移动日志验证开关、跳过历史、8 留 6、末段半透明、关闭重开不补播。原场景仍干净。未实际按键、整关回归或打包。

### 状态飘条通用数值（2026-12-18）
- “数值”页调整颜色、字号和停留期间的位移、淡入与缩放。字号默认随标题，取消跟随后独立设置 14～32。模拟页分固定数值和数值变化，战斗仍用 ShowValuePopup 传结算快照；PP/AP 沿用增减量，不改结算或正式资产。
- Unity 编译成功，StatusPopupTests 28/28 通过，含双层独立字号、9→10 和复用为固定值。预览窗暂停在 0.65 秒核对 2→3 与固定 2，B 与正式样式一致且未标脏。独立窗口取消跟随后从 22 调到 27.5，实际数值字号上限同步。未跑整关或打包。

### 飘条数字页试播入口整理（2026-12-18）
- 移除数字页“试播：再行动 1 → 0”按钮，保留模拟页“再行动消耗”预设。Unity 编译通过，独立窗口验证数字页、模拟页切换和预设单条 1→0，正式样式未脏。未改战斗代码和数值配置。

### 飘条预览编辑布局（2026-12-17）
- Status Popup Preview 左栏按时序、背景、扫光、图文、数字、模拟分组，各页独立滚动。扫光页集中色段颜色、权重、占比及选中段的不透明度、增长窗口与曲线。顶部区分临时方案、载入和写入；右侧固定图层、画面、播放、时间轴、首条阶段和定位点，窄栏定位键分两行。不改正式配置或运行时。
- Unity 2022.3 编译成功。实测 960×620 与 800×530 窗口，六页切换、A/B、背景开关及分隔条拖动保持暂停在 0.185 秒，正式样式未脏。窄栏上下排分别定位到半展和数字。窄栏调节普通金不透明度后实际渲染为 26.6%，色段顺序、正式资产和 B 不变。临时窗口未聚焦，未获得可供目视复核的窗口截图。本轮仅验编辑器交互，未重跑战斗或打包。

### 首条扫光背景跟随与铺满停留（2026-12-17）
- 预览 A 已恢复正式底色与两段金色，不改正式资产或 B。0.04 秒同帧对照确认扫光下方能透出纯色底板，未覆盖区不露底；当前未指定背景贴图。
- 正式样式默认按实际色段合成前沿裁剪完整底图，铺满后不随扫光收回。动画页可选跟随扫光、始终完整、独立动画；独立模式支持起点、时长和增长曲线。图文入场时即赋值，渐入起点支持展开开始、展开指定进度、扫光铺满、收束开始，可调延迟、时长、覆盖区不透明度及曲线。
- 默认阶段时长（秒）：展开 0.16、铺满停留 0.05、收束 0.16、停留 0.8、退场 0.25，单条 1.42，混合五条 3.14。铺满后 0.05 秒内图文从透明渐至 20%。总时长缩放同步调整渐入窗口，不改变入场间隔。铺满停留可设零；数字切换和定位按收束结束计算。不改战斗触发或结算。
- Unity 编译通过，StatusPopupTests 初跑 24/27，收束边界浮点误差约 4e-12，增加中段精确检查并以 1e-6 画布单位比较交界，复跑 27/27 通过。独立窗口实点“铺满停留”暂停在 0.185 秒，验证三种背景、图文渐入、零停顿、混合队列和 A/B 回跳同帧。正式配置已保存并回读，原场景未脏。实录 .factory/task-state/popup-fill/。未跑整关或打包。

### 飘条扫光覆盖区图文动画（2026-12-17）
- 图标、标题及数字入场时就按同一快照和宽度排好，首条扫光下的图文和左侧已扫过的图文按边界分别采样。不再等收束才让文字出现。预览「动画」可调覆盖区图文 0～100%、展开图文渐入、扫过后渐显。覆盖区默认 20%，展开阶段最后 30% 渐入；100% 仍保留上层色段的遮挡。后续条目、数字结算与队列时序不变。
- Unity 编译及 StatusPopupTests 21/21 通过。使用真实模板和预览相机核对 0%、20%、100% 的铺满帧，0% 与关闭图文同帧一致；检查收束、停留数字和跨条复用。关键帧保留在 .factory/task-state/covered-popup/。动画页完成布局后实点滑杆，草稿与渲染不透明度均从 20% 变为 59.6%，播放保持暂停在 0.16 秒，正式值不变。本轮未跑整关或打包。

### 状态飘条底板与扫光分层（2026-12-17）
- 首条从第一帧显示完整底板，底色不透明度 71.4%，BackOpacity 默认恒为 1，仍可自定义。普通金、高亮金不透明度调整为 69.8%、79.2%，保留 75:25 及原时长。左边界实际开始收束后才按裁剪和透明度曲线显露图标、文字和数字。
- 外观支持可选背景 Sprite（带边框使用九宫格），底色作为乘色，正式样式仍为空贴图。预览画面上方的背景、扫光和图文开关只影响播放副本。已保存正式配置。开发环境直接切换到正式样式，不备份临时 A/B 草稿。
- Unity 编译、StatusPopupTests 18/18 通过。正式配置回读及独立窗口三开关实际点击通过，暂停检查半展、收束、显露，实录在 .factory/task-state/popup-layers/。原场景未脏；未跑整关或打包。

### 战斗浮动反馈工具：多色飘条与数字变化（2026-12-17）
- 菜单统一到 MechStorm/Battle/Floating Feedback，Status Popup Preview 编辑状态飘条，Damage Text Preview 仍独立预览伤害飘字。外观、动画、数字和模拟分栏，可拖分隔条、暂停逐帧、整串定位及按同一秒数切换 A/B。选取其他样式后点“载入方案”只替换当前副本；“另存为”保存新资产，“应用到正式配置”才写入 Assets/AssetRaw/Configs/StatusPopupStyle.asset。临时方案应在关窗、脚本重载或运行前保存，模拟输入及播放倍率不写入样式。
- 已保留并迁移当前样式及模板，首条默认普通金/高亮金 75:25，可增删、复制、排序，按权重划分最终宽度。色段从上一段实时右边界增长，起始、时长和增长曲线分别可调；预览以秒编辑，按展开阶段比例保存。单条默认 1.37 秒，总时长等比调整四阶段，不缩放入场间隔。默认混合五条 3.04 秒。只有同一机兵一串的首条扫光。
- PP/AP 分别入队，零变化跳过；普通、固定数字、次数切换共用单条模板。再行动示例 1→0 在停留期内 0.52～0.68 秒切换，数字区域预留宽度。只消费表现快照，不新增天赋、回合次数、战斗触发或结算规则。
- Unity 2022.3 编译通过；StatusPopupTests 16/16、DamageTextPreviewTests 17/17、LastHitWaitsForBothUnitsAndRestartIsClean 1/1 通过。窗口实测切页、拖动和 A/B 后保持暂停在 0.60 秒；单、双、三色预览与回跳同帧比对通过。用隔离的内存目标验证应用、脏保护、另存副本及载入，未实点磁盘保存对话框或用试验配置覆盖正式资源。重战后恢复原场景且未脏。实录 .factory/task-state/float-preview/FloatingFeedback.png（93 帧 APNG）。未打包或做真机验收。

### 状态飘条双色占比（2026-12-17）
- StatusPopupStyle.GoldRatio 独立控制首条展开及铺满时普通金占比，默认 75%，高亮为余下的 25%。GoldAdvance 只控制收束期剩余高亮向普通金转换的速度，取代原 GoldFront 全程分界曲线。预览窗口的百分比滑杆编辑同一份配置，支持撤销、暂停原位刷新。不改预制体、连播或战斗触发。
- Unity 编译及 StatusPopupTests 14/14 通过，覆盖 0%、70%、75%、80%、100% 以及不同收束曲线。实测双行铺满、暂停调整占比、半展开及收束。未跑完整关卡或打包。

### 飘条独立装饰边清理（2026-12-17）
- 清除 UnitStatusPopup 对 LeftDecoration 和 Reveal/Edge 的依赖及对应颜色和尺寸计算，移除样式 Edge 字段。边缘细节交由背景贴图表达，保留普通金、高亮金及首条揭示规则。单双行测试改查 Reveal、Gold 和 Highlight 高度。
- 首次预览发现预制体再次包含两条装饰线，经确认后用 Unity 移除并复核原预制体和窗口内嵌模板。清理后 StatusPopupTests 9/9 通过，实测混合、图文连播、双行资源预览，未打包或做真机验证。

### 状态飘条首条双色扫光与预览时间轴（2026-12-17）
- UnitStatusPopup 的底板、左线独立于图文裁剪；首条前 0.16 秒普通金和近白浅金共同展开，铺满时分界 52%，再用 0.16 秒让普通金继续右移并从左侧收束，图文同步裁剪渐显。配置 StatusPopupStyle 可调颜色、透明度、前沿、分界和收束曲线。保留每台机兵首条扫光、后续淡入及双行资源成组规则，未改战斗触发顺序。
- 「MechStorm/战斗/状态飘条预览」增加首条时间轴和六个阶段按钮。实测三种模式往返定位，核对起始底板、双色展开、收束、完整图文、双行和续条淡入，导出 152 帧 APNG。Unity 编译、StatusPopupTests 9/9、BattlePresentationTimingTests 1/1 通过，原场景无修改。未打包或做真机验收。

### 状态飘条连续入场（2026-12-17）
- 以每台机兵入队时没有活动和等待提示为首条条件，首条展开金色遮罩并揭示图文或资源，后续整体淡入，直到整串播完。双行资源仍是同一组，复用时重置裁剪与扫光高度。未改变战斗触发与排序。
- 实录发现模板裁剪默认关闭，改为首条实例启用 RectMask2D。Unity 编译通过，StatusPopupTests 8/8、关卡一流程 1/1 通过。录制三种预览共 180 帧，菜单「MechStorm/战斗/状态飘条预览」。未打包或真机验证。

### 状态飘条多样式（2026-12-17，初版记录，入场规则以上方为准）
- 参考 001～011：图文按内容宽度金色展开揭示，单行或双行资源变化整体淡入淡出，PP 青色、AP 金色，数值按正负独立着色并带箭头。ShowResourcePopup 接收同来源 PP/AP 差值；每台最多三行，双行同进同出，保留传入顺序。不接入 Buff、职业或天赋触发。
- 原预览增加混合演示、图文连播和资源变化模式。使用项目 Roslyn 和 Bee 引用在临时目录离线编译 GameLogic、预览和专项测试源码通过。编辑器未连接，本轮未检查实际画面、未运行 Unity 测试或关卡。

### 战场状态飘条与多条预览（2026-12-17）
- BattleUnitStatusUI 在 PopupLayer 复用 UnitStatusPopup，按单位独立排队，默认间隔 0.30 秒、每台最多三条同时显示。ShowStatusPopup 接收目标、名称及可选图标；未接真实 Buff 判定，不从常驻条刷新推断状态。StatusPopupStyle 配置展开、揭示、停留、淡出、上飘和间距。
- Unity 菜单「MechStorm/战斗/状态飘条预览」使用独立预览场景及正式预制体、队列，默认五条循环，可改文字、指定图标、调速、暂停和单步。检查 86 帧连播中的展开、图文揭示、上移与退场，修正首字徽标偏移。关卡首次运行发现常驻条磁盘节点仍为 Background，恢复 Durability 并复核布局；飘条专项 2/2、常驻条 4/4、关卡一 1/1 通过，含连续提示、共享投影、重战释放。未做设备或打包验收。

### P2 耐久容器命名（2026-12-17）
- UnitStatusBar 的耐久容器统一为 Durability，已同步绑定和测试路径。预制体仅节点名发生变化，GUID 与布局不变，未重跑测试。

### P2 单机兵状态条命名（2026-12-17）
- 预制体、脚本、Widget 类及加载地址统一为 UnitStatusBar，专项测试类同步为 UnitStatusBarTests。核对三个资源 GUID 不变和项目旧名引用清零；仅改名，按要求未重跑测试。

### P2 独立战场状态窗口与开始按钮（2026-12-17）
- ProcedureBattle 在机兵模型、初始姿态和镜头装配后打开 BattleUnitStatusUI（UILayer.Bottom，无射线检测），逐台绑定 UnitStatusBar，完成首轮耐久、AP 刷新及投影再进入准备阶段。准备列表完成且关闭 Loading 后才显示并启用开始按钮。BattleHUDUI 延至目标和首回合提示结束后加载，不再持有头顶条，战斗期间复用准备阶段的窗口和条目。
- Unity 状态条专项 4/4、关卡一流程 1/1 通过，检查开始按钮、准备阶段操作面板未加载、开战前后实例、八方向近远投影、命中刷新、重战和离场释放。未做设备或打包验收。

### P2 头顶条接入框架 UIWidget（2026-12-17）
- BattleHUDUI 在准备前加载，操作面板仍在 Playing 阶段开启。窗口持有 BattleUnitStatusLayer，通过 UIModule.Resource 按战斗取消令牌加载各 UnitStatusBar 并使用 CreateWidget 注册。控件在 BindMemberProperty 绑定。共享画布保留在根画布下，由窗口统一回收，状态层解除命中、交互与投影订阅。
- 首次关卡测试发现根节点仍有旧脚本引用。通过 Unity 保留子节点并替换无效根，复查磁盘布局和 GUID。编译通过，修复后状态条 4/4、关卡一流程 1/1 通过，覆盖准备阶段父子归属、八方向近远投影、命中时序、重战与撤退释放。未做设备或打包验收。

### P2 头顶状态条：分段刷新与双色耐久（2026-12-16）
- UnitStatusBar 保留保存前的外部布局和 GUID，编号、E、调试读数改用项目 TMP 字体。移除独立读数底板，Durability/DebugValue 默认关闭，可单独删除。躯干在左、其他部位合计在右，均按总上限换算，躯干受伤时右段左移但不缩短。正式战斗仍只显示已结算的躯干耐久，没有接入部位伤害规则。
- SegmentedSlider 自动依赖 CanvasRenderer，保留外部裁剪监听，同值不重复提交，单改数值不重建网格，切换方向同步材质。Unity EditMode 分段 12/12、状态条 4/4、关卡一命中与重战 1/1 通过。离屏渲染五组预制体检查编号、双色、AP、已行动和调试叠层；400＋600 为模拟数据。未做设备、打包或性能基准测试。

### P2 UnitStatusBar 预制体（2026-12-16）
- `Assets/AssetRaw/UI/UIWdiget/Battle/UnitStatusBar.prefab` 使用内置 UGUI 图形和字体，编号、耐久、已行动标记与 AP 均通过根节点 UnitHealthBarView 绑定。战斗从 UIModule.Resource 按地址加载每台机兵的实例，共用屏幕状态层。AP 节点使用现有 SegmentedSlider，编辑预览 5/8、间距 2；战斗按真实当前值及上限显示，无逐点 Image。
- 首次离屏预览发现 AP 节点缺 CanvasRenderer，值正确但没有可见分段；经 Unity 补齐后从磁盘重载，5/8、4/8、3/4 三组画面正确。新增组件断言。修正后 Unity EditMode 预制体专项 1/1、关卡一时序专项 1/1 通过（含八方向近远投影、命中、重战与离场）。未做设备或打包验收。

### P2 机兵头顶状态条：屏幕空间 UGUI（2026-12-16）
- 战斗 UI 根画布下共享一个状态层，低于 BattleHUDUI。屏幕位置取原固定挂点与头部上方位置的中点，画布提交前更新；近、中、远按实际镜头距离统一缩放至 120%、100%、85%。不改变飘字起点和结算。耐久按 Hit 更新，展示值归零时隐藏。阵营色、单位编号、耐久数值和分段 AP 为现有真实数据；E 读取本阵营行动记录，不按 AP 推断。
- [状态条专项 1/1](.codex/runs/20261216T153826Z-b8eb4b2c/report.md) 覆盖耐久读数、AP 分段、E 与射线属性。关卡一外层 verify 命令超时，单独回读 Unity test status：MechStorm.Config.Tests.BattlePresentationTimingTests.LastHitWaitsForBothUnitsAndRestartIsClean 已完成，1/1 通过，包括八方向×近远投影、HUD 排序、命中时序与重战释放。编译终态无错误，已停止 Play，MechAnimationLab 干净。
- 当前布局由代码创建，未保存独立美术 Prefab，未接头像、职业、PP、Buff 或状态飘字。尚未人工验收画面、密集遮挡、目标分辨率和设备性能。

### UGUI 按钮空闲与交互耗时（2026-12-15）
- Unity 2022.3.62f3 Editor Play 临时 RectTransform + ButtonEx + PressScaleFeedback，关闭导航和原生过渡，无 Canvas 绘制。ProfilerRecorder 测 Update.ScriptRunBehaviourUpdate，丢弃 Count=0 的编辑器记录，14 组各预热 6 帧、采样 48 帧，逐组核对实际调用 48 次。
- 空闲组按升序/降序分别减去同一方向两组件均禁用的对照组中位数（0.0990/0.0871 ms），每帧增量（ms）为 50 个：0.0302/0.0275，100 个：0.0407/0.0488，1000 个：0.3974/0.4692。1000 组中单个反复按放、单个连续长按、大批量缩放的脚本更新阶段中位数分别为 0.5193、0.5896、1.0042 ms（未扣基线），核对 6 次点击、48 次长按和缩放值变化。不是单个回调耗时，也不代表目标设备、渲染或整帧性能。
- 现有界面规模下保留两个独立 Update，不合并组件或引入调度器，不替换缩放动画。大列表先限制激活实例，若目标设备仍出现热点再评估按需更新。临时对象已销毁，退出 Play 后原场景干净；未改运行时代码。

### UGUI 反馈交互与音效配置（2026-12-15）
- PressScaleFeedback 移至 Feedback，六个音频脚本移至 Feedback/Audio，原 meta 不变。按压缩放在拖拽、失焦和多指切换时恢复；原生 Button 的点击音效跟随 onClick，ButtonEx 不重复播放。移除 UIFeedback 转发与按 Profile 解绑，绑定者独立释放句柄。
- Inspector 提示子节点误挂、无设备和完整遮挡；新增规则默认 Click/All，Silent 隐藏但保留规则，多选只编辑共有项。挂载与路由说明见 Assets/TEngine.Extensions/README.md。
- 首轮 20261215T150744Z-e87b4a3b 因场景弹窗阻塞，恢复后核实 21/22。EditMode 失焦模拟由 SendMessage 改为显式调用两个生命周期入口，补测不同长度的 Profile 与混合模式 Override 多选实窗。Unity 编译通过，UGUI EditMode 22/22（.codex/runs/20261215T151950Z-99f8f697/report.md）。未替换正式 UI，未做实体设备与 Player 验收。

### ButtonEx 与 UGUI 反馈硬切（2026-12-15）
- 普通单击恢复原生同步调用，双击等待、长按和业务冷却分离，禁用与 CanvasGroup 限制交互但保留悬停提示。拖拽交给独立 DragHandler；统一音频规则、修复失效绑定和按压缩放恢复，Inspector 支持多选和条件展示。接口见 Assets/TEngine.Extensions/README.md。
- 首轮 13/14，修正零冷却仍保留时间门槛后 Unity 编译、UGUI EditMode 15/15（.codex/runs/20261215T144241Z-68902ba0/report.md），含多选 Inspector 实窗重绘。未替换正式 UI，未做实体触摸、手柄和 Player 验收。

### 编辑器制作工具整理（2026-12-15）
- Editor/MechStorm 下的七个脚本按 Map、Animation、Prefab、UI 分类，保留原 GUID；清退四个已完成的一次性工具和旧迁移入口。地图使用 BattleMap 宽、高、格宽；四机变体统一补齐空挂点，播放组件由运行时装配。实验场景生成器复用现有动画库、机兵 01、单种地板与双剑握姿，不覆盖本地场景。
- Unity 编译通过；临时预览验证 20×20 格宽 5、3×2 非方形铺设及碰撞体、两侧偏移和四台机兵挂点。动作编辑器专项 10/10（.codex/runs/20261215T132151Z-ff096da2/report.md）。未运行正式保存菜单。
- 现有本地实验场景及地板 02～04 依赖共 7 项，三套非剑配装及源模型共 9 项，均连同 .meta 未跟踪。只做依赖盘点，第三方资源入库许可与提交范围另行确认。

### P1.4 飘字预览强调模式（2026-12-15）
- 「模拟」页支持关闭、全部强调、固定间隔和随机概率。下次播放生效；跨目标去重后，间隔 1 为普通、强调交替，0 关闭。概率模式每轮重新抽取，拖动与轨迹刷新复用本轮结果。仅影响预览。
- [窗口专项 17/17](.codex/runs/20261215T123712Z-ad97b132/report.md)：覆盖模式、去重、间隔 0/1/2、概率边界和回拖复现。

### P1.4 飘字预览窗口布局（2026-12-15）
- 保留 IMGUI，配置固定在顶部，左侧按外观、动画、模拟分页，右侧保留常用发射入口，时间轴和统计置底。应用仍仅保存五种颜色。
- [Unity 窗口专项 15/15](.codex/runs/20261215T121414Z-07bfaa7a/report.md)：含窗口切页、拖动分隔条、最小尺寸重绘、暂停快照保留。未改正式战斗或保存资产。

### P1.4 飘字统一配色（2026-12-15）
- 正式与预览共用 DamageTextStyles 的普通、强调、连击、总伤和中文标签颜色。在 Damage Text Preview 可先试色，再点「创建正式配置」或「应用颜色到正式配置」。创建路径为 Assets/AssetRaw/Configs/DamageTextStyles.asset。未创建时使用同一套默认颜色。
- [预览与渲染 22/22](.codex/runs/20261214T161723Z-98878ac0/report.md)，覆盖五色、暂停改色、淡出及仅复制颜色。[关卡一 1/1](.codex/runs/20261214T162011Z-276a71d9/report.md) 使用默认配置。未实际创建、保存或加载持久化资产。

### P1.4 相机绘制伤害反馈（2026-12-14）
- [专项第 21 节](BATTLE_DAMAGE_FEEDBACK_TASKS.md)：局部、连击与总伤数字共用 Oxanium Sprite 图集，中文标签使用思源字体网格。正式战斗与预览不再依赖 TMP 或 HUD 画布，保留两套计时和原结算。
- [预览与渲染复验 21/21](.codex/runs/20261214T154518Z-6891420a/report.md)，[正式关卡 1/1](.codex/runs/20261214T154835Z-3928a863/report.md)。仅验证当前 Editor，未打包或重启验证图集设置。

### P1.4 分阶段飘字预览（2026-12-14）
- [专项第 20 节](BATTLE_DAMAGE_FEEDBACK_TASKS.md)：独立预览局部数字已改用 Oxanium Medium 500 的 10 张白色 Sprite 和同一张打包纹理，不创建 TMP 模板。右侧汇总和正式战斗仍走旧路径。专项首轮 20/21，仅修正 Mesh 身份断言，失败项单独复验 1/1。
- 从预览移除「原版上浮」，默认改为「垂直上浮」。[窗口专项 12/12](.codex/runs/20261214T124953Z-b040bccb/report.md) 通过，覆盖五项映射、切换和重置。未改正式战斗。
- [操作和测量见专项第 17 节](BATTLE_DAMAGE_FEEDBACK_TASKS.md)。可组合定向、扩散、停留和弹道，新增溅射停顿上浮预设、慢放与时间拖动。正式战斗仍用原版上浮，未改结算或统计。
- [Unity Editor 首轮 18/19](.codex/runs/20261214T123551Z-22e36e70/report.md)，延长停留后的测试混淆了字形缩放与位置。分开断言后[失败项复验 1/1](.codex/runs/20261214T124026Z-6307f3ed/report.md)。未逐控件人工验收或复跑正式关卡。

### P1.4 飘字轨迹对比预览（2026-12-14）
- [专项第 16 节](BATTLE_DAMAGE_FEEDBACK_TASKS.md)：独立预览新增垂直、扇形、全向四散与抛物线，保留原版上浮。支持暂停时实时调整轨迹，不重播或重算连击。正式战斗仍用原有上浮与横向分散。
- [Unity Editor 飘字专项 15/15](.codex/runs/20261214T120406Z-e8e19991/report.md)：核对窗口网格、四象限、重力、重播及多目标倍速模拟。未逐控件人工验收，未复跑正式关卡。

### P1.4-G 本机综合验收（2026-12-14）
- 用户认可当前正式战斗效果。[关卡与边界 1/1](.codex/runs/20261213T164647Z-fadeb5ad/report.md)：核对输入门控、AP、死亡与战后统计；另用模拟结果检查零伤、即时反馈及 16 组镜头投影。
- [飘字与预览 13/13](.codex/runs/20261213T165105Z-b0d58c99/report.md)：25×14、间隔 0.08 秒，生成并回收 350 条，峰值 225 条。详见[专项第 15 节](BATTLE_DAMAGE_FEEDBACK_TASKS.md)。仅 Editor，未逐视角人工验收或测目标设备。G 批只补测试与记录。

### P1.4-F 正式战斗命中反馈（2026-12-14）
- [接入与边界见专项第 14 节](BATTLE_DAMAGE_FEEDBACK_TASKS.md)：双剑沿用 Hit，同步实际扣减飘字与本次攻击汇总。普通行动不额外等待，终局等待动画与反馈结束。不改战斗结算。
- Unity 2022.3.62f3 [关卡 1 正式流程 1/1](.codex/runs/20261213T161610Z-2b481a83/report.md)，四次各 1 连击，伤害 150、50、150、150；[飘字和预览 12/12](.codex/runs/20261213T162040Z-c69bce8d/report.md)。已退出 Play，MechAnimationLab 未变脏。正式画面与设备性能待验收。

### P1.4-E 本次攻击连击与总伤害（2026-12-13）
- [右侧汇总与预览操作](BATTLE_DAMAGE_FEEDBACK_TASKS.md)：运行时 Presenter 统一去重和计数，预览按命中更新，最后一段后保留 1.2 秒再淡出 0.25 秒，不受倍速缩短。零伤暂不计连击。
- [Unity 2022.3.62f3 Editor 专项 12/12](.codex/runs/20261213T155638Z-519015ab/report.md)，含实际预览窗口、像素和跨行动重置。MechAnimationLab 未变脏。尚未接入正式 Hit，未改结算，未进行人工视觉和设备验收。

### P1.4-D 多段多目标飘字预览（2026-12-13）
- [操作及边界见专项第 12 节](BATTLE_DAMAGE_FEEDBACK_TASKS.md)。编辑模式打开 MechStorm → Battle → Damage Text Preview。使用独立预览场景、临时样式和模拟记录，不接正式 Hit，不改结算。
- [Unity Editor 专项 3/3](.codex/runs/20261213T154503Z-f3e34fef/report.md)：真实窗口默认 9×14、暂停恢复、清空与关闭，记录去重、三种倍速、最多 1000 条同帧模拟。未做逐按钮人工验收或设备性能测试。正式连击与累计伤害 UI 留给 E 批。

### P1.4-C 飘字动画与样式（2026-12-13）
- [专项第 11 节](BATTLE_DAMAGE_FEEDBACK_TASKS.md)：按单条寿命采样上浮、回弹和透明度曲线。普通白字和预览强调红字共用 Mesh，分散不消耗战斗随机数。不判定暴击、不改结算、未接正式 Hit。
- [Unity Editor 离屏专项 7/7](.codex/runs/20261213T153553Z-9eb2f032/report.md)，含 350 条同帧动画分散和 A/B 批回归。未做实际关卡、人工视觉或目标设备验证。

### P1.4-B 战斗伤害数字基础绘制（2026-12-13）
- [专项第 10 节](BATTLE_DAMAGE_FEEDBACK_TASKS.md)：集中动态 Mesh 复用 TMP 数字字形，支持位置快照投影、独立到期、批量清空和复用。正式 Hit、动画和统计尚未接入，未改结算。
- 首轮 3/4，纠正替换数字的测试寿命后 [Editor 离屏复验 4/4](.codex/runs/20261213T152509Z-4fe04eaa/report.md)，含 350、1000 条。MechAnimationLab 未变脏。未做真实关卡、设备性能和人工视觉验收。

### P1.4-A 战斗伤害反馈渲染对照（2026-12-13）
- [九档基线与选型](BATTLE_DAMAGE_FEEDBACK_TASKS.md)：局部数字采用集中动态 Mesh 复用 TMP 图集，主要降低批量建节点开销，并非热帧全面更快。仅 Editor 测试，尚无正式飘字、连击或结算改动。
- 首轮单条画面差异 35.04%，修正三角形索引后 [专项复验](.codex/runs/20261213T145642Z-8fab6f8e/report.md) 1/1 通过。MechAnimationLab 未变脏；未做设备性能、Frame Debugger 或人工视觉验收。下一步 P1.4-B 基础绘制。

### PlayableAnimation 第六批：AnimationClipConfig 和 AnimationClipLibrary（2026-12-13）
- 单条配置合并为 AnimationClipConfig，既可独立播放，也可由 AnimationClipLibrary 按 ID 管理。七库 28 条扁平迁移，保留资源与脚本 GUID。[专项记录](PLAYABLE_ANIMATION_TASKS.md)。
- [动画 82/82](.codex/runs/20261213T100400Z-53436243/report.md)、[序列及生成 40/40](.codex/runs/20261213T100713Z-eb639f08/report.md)、[关卡 1 1/1](.codex/runs/20261213T101022Z-21c0b96d/report.md)。编辑器已退出 Play，MechAnimationLab 无脏标记。未人工视觉验收、保存场景或 Prefab、打包或提交。

### PlayableAnimation 第五批：通用播放入口与可选生成（2026-12-13）
- [H1–H10 执行及证据](PLAYABLE_ANIMATION_TASKS.md)：Controller 和 Layer 支持字符串、AnimationId、AnimationClip、ClipTransition 与本层状态。直接资源不依赖库；七库 28 条改为组合 Transition，五正式库生成的 19 项内容一致。生成器在 TEngine Editor，机兵只提供预设。
- 首次动画 79/80，修正先选模型时空片段创建预览的问题。最终 [动画 80/80](.codex/runs/20261213T094145Z-37bd602a/report.md)、[序列及生成 40/40](.codex/runs/20261213T094423Z-ed52c8bc/report.md)、[关卡 1 1/1](.codex/runs/20261213T094709Z-ef2cb3ca/report.md)。已退出 Play，MechAnimationLab 无脏标记。未手动视觉验收或生成写盘，未保存场景或 Prefab、打包或提交。

### PlayableAnimation：AnimationId 与 Animations（2026-12-13）
- 框架改用强类型动画标识、CurrentId 与 FromId，业务固定动作引用生成成员。七库字段迁移，五份正式库生成 19 个标识。使用及边界见 [第四批记录](PLAYABLE_ANIMATION_TASKS.md)。技能表与动作序列外部格式不变。
- 首次工作流编译检查中止，编译终态无错误；复验 [动画 75/75](.codex/runs/20261213T084020Z-85b6043e/report.md)、[动作序列 39/39](.codex/runs/20261213T084312Z-9b4e8350/report.md)、[关卡 1 1/1](.codex/runs/20261213T084629Z-6ebfc126/report.md)。退出后 MechAnimationLab 干净。未打包、未提交。

### PlayableAnimation 第三批：按需分层与资源共享（2026-12-13）
- [F1–F10 执行与验收](PLAYABLE_ANIMATION_TASKS.md)：默认一层，资源绑定不创建 Clip 状态；按层独立播放、监听与渐变，重绑保留层配置。七库 28 条移除固定层号，机兵显式使用上身层 1，战斗仍直接切层权重。未改命中时点与规则。
- 首次编译中止于预览测试旧调用，修正后 [动画 74/74](.codex/runs/20261213T080640Z-291d2c12/report.md)、[动作序列 37/37](.codex/runs/20261213T080922Z-cbc20af1/report.md)、[关卡 1 1/1](.codex/runs/20261213T081203Z-f4e45ae3/report.md)。图节点实测 2→4→4，分配计数不足以证明零分配。退出后 MechAnimationLab 干净。未人工视觉验收、保存场景/Prefab、打包或提交。

### PlayableAnimation 第二批：动画库与过渡规则（2026-12-13）
- [E1–E8 变更和证据](PLAYABLE_ANIMATION_TASKS.md)：七库 28 条迁移，统一静态与动态绑定、异步目录默认值，逐字段按本次请求、同层来源规则、目标默认值解析。原窗口显示时长、曲线与权重。无旧格式兼容，不改 Hit 或权威结算。
- Unity EditMode [动画与预览 66/66](.codex/runs/20261213T073309Z-c1726e70/report.md)、[动作序列 37/37](.codex/runs/20261213T073735Z-23c86566/report.md)、[关卡 1 1/1](.codex/runs/20261213T074000Z-4c340b28/report.md)。退出后 MechAnimationLab 干净。未保存场景，其旧时长序列化行已无读取方；未人工视觉校准、未打包或提交。

### PlayableAnimation 轻量迭代与专项验收（2026-12-13）
- [执行清单、接口约定及逐项证据](PLAYABLE_ANIMATION_TASKS.md)：A1–A4 播放版本、状态监听、淡出策略、双剑适配；B1–B3 重复播放、剩余时间和复用过渡集合；C1–C2 快照与监控标签；D1–D3 可选平滑过渡、事件扫描和局部分配测量。未引入 Animancer 依赖，未改权威结算。
- 首次工作流编译检查中止，未启动测试；确认编译终态后重跑。[动画专项](.codex/runs/20261213T065946Z-894a9d33/report.md) 60/60，[关卡 1](.codex/runs/20261213T070219Z-4b418448/report.md) 1/1。退出后 MechAnimationLab 干净。监控仅验证标签数据，未手工检查排版；分配数字只适用于 Editor 局部测试。未打包、未提交。

### 动画模块统一命名为 PlayableAnimation（2026-12-13）
- 模块目录 `Assets/TEngine.Extensions/Runtime/Animation/PlayableAnimation`，命名空间 `TEngine.Extensions.PlayableAnimation`。同步运行时、编辑器、实验场景脚本、测试与架构文档，类名、程序集和播放逻辑不变。
- Unity 刷新后核对 73 份 `.meta`，与移动前一致。`TEngine.Extensions.PlaybackRegression.Tests` EditMode 44/44 通过，报告 `.codex/runs/20261213T064109Z-0b1f2f8e/report.md`。MechAnimationLab 未变脏，未运行整场战斗，未提交。

### 双剑 Hit 改用 PlayableAnimation 事件（2026-12-13）
- `MechAnimationDriver` 首次绑定攻击片段时注册序列中的 `AnimationEventMarker`，复用动画状态时不重复添加。`BattleRuntime` 不再逐帧比较命中时间，仅订阅本次攻击者的队列，收到对应标记后先解绑，再播放受击或死亡并同步头顶耐久条。离场清理未消费结果和订阅。未改编辑器、动画框架、资源、战斗结算或飘字。
- 首轮 `.codex/runs/20261213T062657Z-d1a31c04/report.md` 在 Play 后直接大步求值未观察到 Hit。测试补充零步长起始采样后，再用一次求值跨过 Hit 和片尾，断言片尾完成且无需战斗 Tick 即触发受击和血条刷新。未给正式播放增加额外采样。
- Unity 关卡 1 `BattlePresentationTimingTests.LastHitWaitsForBothUnitsAndRestartIsClean` 1/1 通过，报告 `.codex/runs/20261213T063206Z-24eb59f0/report.md`。起手后、命中前直接调用流程重战入口，确认旧订阅和结果释放。新局两台机兵各攻击两次，每次只派发一个 Hit。首击跨帧观测 1.000 秒，其余自然播放 0.602、0.600、0.607 秒；血条与双方完成状态通过，仅一次进入结算。退出后 MechAnimationLab 干净。未验证中途强制撤退、人工视觉或打包版本，未提交。

### P1.3 双剑命中时同步头顶耐久条（2026-12-13）
- 关卡 1 第 5 次行动复现：HUD 确认后全量刷新，起手就显示 50/200，预期仍为 200/200。失败报告 `.codex/runs/20261213T055901Z-bcab8fc1/report.md`。
- `BattleUnitStatusPresenter` 通过 `BattleRuntime` 现有待命中结果识别目标，命中前仅保留该目标的耐久显示，AP 和其他单位照常刷新。消费 Hit 时同步启动受击或死亡并刷新目标。不改战斗结算、动画配置或飘字。
- 同一 Unity 专项 `BattlePresentationTimingTests.LastHitWaitsForBothUnitsAndRestartIsClean` 修复后 1/1 通过，报告 `.codex/runs/20261213T060341Z-d1352cea/report.md`。断言确认时已结算，逐帧核对实际头顶文字与填充比例；四次命中分别在 0.608、0.615、0.611、0.613 秒观察到 200→50、50→0、300→150、150→0，双方动画完成后才放行，日志仅一次 Playing → Result。退出后 MechAnimationLab 干净。未做人工视觉或打包验证，未提交。

### P1.2 双剑单次命中（2026-12-13）
- 新增 `Assets/AssetRaw/Actor/Animations/MechDualSwordAttack01.json`，原 `Assets/MechAction.json` 不动。正式序列为 1 秒单动画、一个启用的 Hit，暂定 0.6 秒（30 FPS 第 18 帧），待人工校准。`MechAttackTiming` 使用运行时序列格式解析；只支持与源动画同长、从零开始的单片段，命中时间必须为正且在片段和序列内。
- `BattleRuntime` 预加载时读取序列并释放文本资源，确认后保留本次攻击句柄和已结算结果；播放时间到达或跨过标记时消费一次，再处理片尾。离场清除未消费结果。其他动作沿用原表现，不改结算、血条、飘字和通用编辑器。
- Unity 2022.3.62f3 关卡 1 `BattlePresentationTimingTests.LastHitWaitsForBothUnitsAndRestartIsClean` 1/1 通过，报告 `.codex/runs/20261213T055053Z-5faecd2b/report.md`。四次观察到受击/死亡启动时的攻击时间依次为 0.613、0.616、0.609、0.616 秒；分别为受击、死亡、受击、死亡。验证起手未受击、受击期间未观察到重播、放行时双方句柄均已完成，仅一次 Playing → Result。准备阶段重战和撤退、胜利返回通过，退出后 MechAnimationLab 未变脏。未人工逐帧验收、未测试动作中强制中断或打包版本，未提交。

### P1.1 战斗表现时序（2026-12-13）
- 现有 `ProcedureBattle.Flow`、`BattleRuntime` 和 `MechAnimationDriver` 等待逻辑在关卡 1 未复现提前切镜头或提前结算，保留原改动。复现并修复退出 Play 时 `GridOverlayRenderer.Dispose` 对已销毁节点执行 `SetActive` 的异常，保留自建网格释放。未改战斗结算、Hit、血条或飘字。
- 新增 `BattlePresentationTimingTests.LastHitWaitsForBothUnitsAndRestartIsClean`。前期验证修正了测试域重载、菜单事件绑定和技能选择路径。最终 Unity EditMode 内进入实际 Play 运行，1/1 通过，报告 `.codex/runs/20261213T053207Z-22573599/report.md`。准备阶段重战、撤退并重新出战，九次行动含移动中待机拒绝、无动作待机、技能、普攻、重复确认和致胜一击。等待期间检查输入、相机焦点和结算窗口，日志仅一次 Playing → Result，胜利返回主界面。退出后恢复 MechAnimationLab，未保存场景。
- 棋盘和 HUD 使用控制器及 Presenter 入口，不代表物理鼠标、手工视觉或每个动画末帧验收。未验证动作中强制重战/撤退，现有等待仍遍历所有单位，未做无关并行动作隔离验证。未提交。

### ActionSequenceEditor 异常处理（2026-12-13）
- 专项收尾：核对剩余 67 处。播放采样故障由 `Faulted` 停播，`Played` 订阅异常直接传播，不回滚已开始的播放。属性输入换代时取消旧草稿。移除 IMGUI 整窗绘制的手势取消兜底、两处已有外层颜色恢复的 `finally` 和 Toolkit 画布释放失败时强行清树的 `finally`。对象预览只保护 `HasPreviewGUI`，释放本身失败不再重复释放。
- 产品目录本次 `try/catch/finally` 从 67/43/24 降至 61/40/21，净减 18 行；相对 `71e26d6` 的 103/69/40，累计 36 文件 +205/-295，净减 90 行，不含测试。保留编辑回滚、文件提交结果、原生资源释放、共享状态恢复和必要的输入反馈。
- Unity EditMode `MechStorm.ActionSequence.Tests` 37/37 通过，含范围播放起始采样失败、播放回调失败和旧草稿失效。报告 `.codex/runs/20261212T190708Z-71cf5c0d/report.md`。限路径 `git diff --check` 通过。未做手工视觉验收、全量故障注入或全游戏回归。

#### 时间轴指针释放记录
- UI Toolkit 时间轴主动释放捕获前已清空指针编号，移除重复的 `releasing` 状态及其 `try/finally`。产品代码 `try` 68 → 67、`catch` 43 不变、`finally` 25 → 24。
- Unity EditMode `MechStorm.ActionSequence.Tests` 35/35 通过。新增窗口回归验证正常松开标尺保留定位，外部释放指针捕获恢复原位置。报告 `.codex/runs/20261212T185213Z-33f8d760/report.md`。限路径 `git diff --check` 通过，未做手工操作或全游戏回归。

#### 序列化类型加载记录
- 序列化类型加载：`SequenceFormats.CreateContext` 不再忽略 `ReflectionTypeLoadException` 后缓存残缺的类型列表，改为直接暴露加载失败。未改动扩展扫描、窗口更新隔离、公共接口和资源释放。本轮产品代码净减 3 行，`try` 69 → 68、`catch` 44 → 43、`finally` 保持 25。
- Unity EditMode `MechStorm.ActionSequence.Tests` 34/34 通过，含文档索引和序列往返，报告 `.codex/runs/20261212T184011Z-2e79a5fd/report.md`。限路径 `git diff --check` 通过。未人为破坏程序集依赖或运行全游戏回归。

#### 设置与文档名称精简记录
- 设置文件写入成功后才更新轨道列表宽度；默认文档目录直接给出本地化名称错误，弹窗不再改写异常。产品代码 `try` 71 → 69、`catch` 46 → 44、`finally` 25 不变。本轮产品代码净减 6 行。
- Unity EditMode `MechStorm.ActionSequence.Tests` 34/34 通过，包含写入失败保留原宽度、重试保存后读回、名称去空格及空白名称提示。报告 `.codex/runs/20261212T183152Z-ffa7052c/report.md`。限路径 `git diff --check` 通过，未手工操作弹窗或运行全游戏回归。

#### 窗口和属性精简记录
- 继续精简：窗口初始化失败只清理一次；旧字段可输入性直接查现有字典，草稿提交在校验前解除输入所有权。窗口与时间轴使用现有作用域配对，资源仍按播放、采样、选择、会话顺序释放。产品代码 `try` 80 → 71、`catch` 49 → 46、`finally` 31 → 25，其中 5 处显式 `finally` 改由 `using` 执行清理。
- Unity EditMode `MechStorm.ActionSequence.Tests` 34/34 通过，包括换文档后旧字段不可输入、显式写入仍报错。报告 `.codex/runs/20261212T182516Z-3fa90bb2/report.md`。限路径 `git diff --check` 通过；未做手工界面验收或全游戏回归。

#### 上轮逐处精简结果
- 逐处核对后删除重复的窗口初始化捕获、退出异常转抛和 7 处冗余 `finally`，收窄文档操作、弹窗和类型发现的异常处理。排除不支持枚举的动态程序集，真实类型加载失败报告程序集和原因。未改动事务回滚、原子写入、预览资源释放和 GUI 配对。
- 当前产品代码 `try` 88 → 80、`catch` 54 → 49、`finally` 38 → 31。相对 `71e26d6` 净减 53 行。Unity 编译和 EditMode `MechStorm.ActionSequence.Tests` 33/33 通过，含窗口程序异常原样传播、文件错误显示和清除；报告 `.codex/runs/20261212T181421Z-8296fa83/report.md`。限路径 `git diff --check` 通过，未做手工界面验收或全游戏回归。

#### 上次纠偏结果
- 最终纠偏：恢复剪贴板、属性编辑、设置校验、新建窗口、绘制、扩展发现和原有文档入口。保留编辑事务和预览采样的重复处理精简，通知、重绘等回调错误直接传播。保留数据回滚、保存提交状态与资源释放。相对 `71e26d6`，产品代码 15 个文件增加 71 行、删除 117 行。
- Unity EditMode `MechStorm.ActionSequence.Tests` 33/33 通过，无失败、不确定或跳过。保留原有 28 项和 5 项异常回归，撤回剪贴板和属性编辑新增的 3 项及新建按钮状态断言。报告 `.codex/runs/20261212T174435Z-469409b7/report.md`。限路径 `git diff --check` 通过；未做手工界面验收或全游戏回归。

#### 纠偏前的过程记录（以下实现和统计不代表最终状态）
- 第三轮：副本插入成功后才发布共享剪贴板，设置与新建名称在界面直接校验，重绘异常直接传播。窗口逐帧回调仍逐窗隔离，设置写入失败仍保留草稿可重试。通用产品代码 `catch` 26 处、`finally` 14 处。
- Unity EditMode `MechStorm.ActionSequence.Tests` 36/36 通过，含剪贴板失败与成功、原始重绘异常、设置写入失败重试及真实 Toolkit 新建窗口无效名称校验。报告 `.codex/runs/20261212T172509Z-11c0e9c8/report.md`。未目视确认 IMGUI 样式，未跑全游戏回归。
- 第二轮：属性可编辑性与多选缺项改为直接查询，手动保存、创建和导出不再将失败结果重新抛出，移除重复采样清理和 IMGUI 状态恢复。按关键字出现次数，产品代码剩余 `catch` 29 处、`finally` 15 处。
- Unity EditMode `MechStorm.ActionSequence.Tests` 33/33 通过，新增多选缺项与空值区分、换文档后拒绝旧控件写入两项。报告 `.codex/runs/20261212T170549Z-80e33a58/report.md`。未单独目视验收界面。
- 在 AGENTS.md 明确默认暴露错误，只有原始错误未揭示风险且当前层有明确处理收益才捕获。精简双窗口、时钟、会话通知与编辑事务的重复处理，保留写入和导入失败的区分、未提交事务回滚及必要的资源释放。
- Unity EditMode `MechStorm.ActionSequence.Tests` 31/31 通过，新增命令回滚后重试、通知异常传播、采样故障停止播放三项。报告 `.codex/runs/20261212T164906Z-4326e23b/report.md`。未做全游戏回归或手工界面验收。

## 当前阶段

- 当前里程碑：P1.5 / Sprint T1已按当前交付范围验收通过（2026-11-16用户确认）；下一阶段V1尚未开始
- 当前任务：TEV Pipeline 1.0/CLI 1.0.1升级已完成迁入与本项目专项验证；用户于2026-11-17追加要求本地提交并合并main，不推送。T1/T1.11仍已按用户决定通过；待明确V1素材与接入任务，后续顺序“V1→Sprint5地形寻路→V2路径移动/交战（含必做伤害飘字）→L1简单地图编辑→F1首正式技能”不变，不自动开工。
- 当前状态：本轮从main931149a创建`upgrade/tev-pipeline-1.0`，交付目标为本地main，保留升级分支；前轮框架/UI工具与T1验收文档已本地合入main，未推送。本轮Pipeline升级离线55项、专项35项及完整.NET构建通过。正式ProcedureBattle仍以Luban Scenario 1创建独立对局，14表73行、78份生成C#、14份bytes，SO正式链已退役；同步按表懒加载的已接受差异不变。历史392项EditMode与18项Play结果未在本轮重跑，T1未覆盖项仍为非阻塞回归，不补记实测通过。
- 最后更新：2026-12-05

### 范围网格注释（2026-12-05）

- 范围绘制、单格形状、战斗高亮与样式配置的 37 个字段使用简短中文 XML 注释，区分格宽单位与 Inspector 百分比。

- 类型与文件名统一为 `GridOverlayCellShape`，沿用 Board 目录。已核对旧路径无残留、脚本 GUID 不变及 Unity 编译状态。

- 补充类型、方法与片段注释的分工，并整理范围映射、样式与覆盖层绘制说明。五个 C# 文件去除注释与空行后，修改前后逐行一致；未重跑 Unity。

### 地格样式资产与 Inspector 预览（2026-12-03）

- 已核对 `Assets/AssetRaw/PresentationConfig/DefaultBattleGridOverlayStyle.asset` 与 `Battle.unity` 的引用。迁移前的正式出战和菜单重开均读取这份资产：23 个红格及蓝色移动外沿、35 个技能格及 140 条短线、53 对邻格间距通过检查。重开生成新范围 Mesh，上一场的 Mesh 已释放。
- 迁移后核对新路径的 GUID、场景序列化引用和资产 SHA-256 均与迁移前一致；原目录未残留资产或 `.meta`。本次未重跑出战。
- 在正式资产的内存副本上验证 Inspector 的行动/指令预览：技能短线从 50% 改为 36%，撤销后回到 50%，预览 Mesh 已释放。没有保存对正式样式的调参，也没有把 36% 写入正式出战场景。

### GridOverlay 提取（2026-12-03，离线和正式出战验证）

- 红色攻击格与黄色技能格试用同一主体尺寸、圆角和描边，红格保留原透明度且无外短线。正式行动界面核对 23 个红格和蓝色轮廓；指令界面 35 个黄格、140 条短线、53 对间距检查通过。行动截图 `.codex/runs/red-shared-body-action.png`。配置资产和编辑器预览尚未实现。

- `BattleRangeHighlighter` 选择战斗样式，`GridOverlayRenderer` 接收普通格坐标，批量绘制 `DrawCell` / `DrawRegionOutline`。无需对局或配置表即可使用。焦点保持独立，未改动材质、渐变、动画和阴影。
- 缓存逐格圆角采样方向；按顶点数选择 16/32 位索引。Unity 2022.3 引用离线编译通过，7 组新旧几何数据一致。
- Editor 已导入两个新脚本。从 main 出战及战斗菜单重开后，行动范围均为单一 UInt16 Mesh、2,375 顶点，包含蓝色轮廓；两次均验证技能 35 格、140 段短线和 53 对邻格间距。重开前后 Mesh ID 不同，所有已加载 Mesh 中只有一个对应范围 Mesh。截图 `.codex/runs/grid-overlay-1203-{movement,skill}.png`。未测帧耗时或独立 Player。

### 战斗地格高亮（2026-12-02）

- 最新技能格：主体宽为格宽的 89%，圆角半径 13.5%，四边短线长度 50%。主体与短线之间留 2.3% 格宽，相邻两条短线之间留 3.6% 格宽。正式指令界面实测 35 格、140 段及 53 对相邻边；截图 `.codex/runs/skill-rounded-gaps.png`。

- 正式行动界面使用整片可移动区域的蓝色外沿，攻击范围与其重叠时仍保留蓝线。指令选择界面使用半透明黄色圆角格，焦点四角向内缩。未改动寻路、射程和点选判断。
- Unity 编译通过，棋盘表现 EditMode 18 项通过。从 main 出战进入行动界面，再点击指令，核对两种样式并截图：`.codex/runs/overlay-move.png`、`.codex/runs/overlay-command.png`。已退出 Play；未构建 Player。

### TEV Pipeline 1.0与CLI 1.0.1迁移（2026-11-17）

- 用户明确批准“允许完整迁移并硬切新版”，在独立分支迁入TEV e1bd8715的Pipeline1.0.0、CLI1.0.1、调用方/测试、工作流及文档。初次迁包311项更新、24项退役删除（含配对meta与过期签名）；不留旧CLI入口。既有342份保留meta逐字节不变，包内无重复GUID；新meta使用源身份。CLI SHA256为C06C2E86941162E8D46957D39A6089162AD52A00023433881B5E9A18EA220D17。
- Unity仍2022.3.62f3，包最低2022.3是本地兼容移植，不是上游官方2022支持；revision/fingerprint仅记来源，不是本地有效签名。未升级其他依赖，manifest/lock未改。源码新增ScenePreview程序集由Editor正常生成工程，未手改csproj。
- 保留本项目Windows模态观察分支（源新版未包含，不能盲镜像），适配本地截图测试的CommandContext/ExitCode/结果写入，复用临时PanelSettings主题创建以免落盘资产。保留项目锁、工程/PID绑定、严格白名单及一次审批，不扩大构建/eval/任意菜单权限，不覆盖其他技能、AGENTS/CLAUDE或迁入源示例。
- 工作流支持1.0的NDJSON测试发现、单条/空列表、异步退出0空stdout启动确认和逐项终态校验；仅启动前允许读取旧失败终态。同步零匹配实测退出2，异步零匹配启动退出0但status终态退出2；空闲cancel在无保留文件时no_tests，有保留终态时可cancelled，不据此宣称取消活跃测试。

| 检查 | 本项目实测 | 证据与限制 |
|---|---|---|
| 离线工作流 | 最终55/55，0.255秒 | [最终报告](.codex/runs/20261117T145741Z-50d5776a/report.json)，隔离契约，不是浏览器/Unity资产验收 |
| Unity编译与专项 | 编译completed、failed=false/errors=[]/compilationFailed=false；35/35 Passed，失败/跳过/不确定均0 | [报告](.codex/runs/20261117T143601Z-f14e45bd/report.json)，源27+本地8；包括测试内部短暂Play、PNG尺寸/像素/方向/渲染目标及Windows模态观察 |
| 完整.NET | Client.sln，0错误54警告，53.55秒 | [构建日志](.codex/runs/pipeline-1-migration-20261117/dotnet-build.log)，--no-restore -m:1；保留引用版本等警告，不宣称零警告 |
| 在线协议 | 186条命令；性能、Console、场景、同步零匹配拒绝和空闲cancel通过 | [报告](.codex/runs/20261117T145346Z-846113ec/report.json)，[退出码记录](.codex/runs/pipeline-1-migration-20261117/exit-contracts.json)；最终ready/stopped、main isDirty=false |
| 改动保护 | 原6项用户文件hash及完整Git索引保持，原未跟踪集合无丢失，保留GUID不变 | [审计](.codex/runs/pipeline-1-migration-20261117/final-audit.json)，不将无关资源纳入提交 |

- 中途两次专项未启动：测试适配分别误用了无引用的Newtonsoft及已退役响应的CaptureMode，均已修正后真实重编和35项测试通过。临时在线脚本最初混淆异步接受与同步零匹配退出码、假定空闲cancel唯一返回值，按源码与实测修正后通过，未为验收更改产品行为。
- 一次只读包装查询外层60秒超时，实例发现耗时导致中断；已确认其进程不存在、无在途修改后移除本次遗留锁，后续提高超时完成。未重放未知写入或清除Console。最终Console历史缓存仍含4条已修复编译错误，groundTruth为compilationFailed=false/consoleErrors=0、7条警告，不能称历史零错误/零警告。
- 未运行完整游戏/浏览器回归、Unity6、Player/真机、真实构建、实时Profiler采集或活跃HTTP取消；命令注册和编译不代表这些功能验收。未保存场景/Prefab/业务资源/设置，未启动或关闭Editor。迁移验证阶段未提交、推送或合main；随后用户明确要求本地提交并合并main，仍不推送，执行证据写入`.codex/runs/pipeline-1-git-20261117/`。T1已通过状态不重开，V1仍未开始。

### T1阶段验收确认（2026-11-16，用户批准）

- 用户在审阅本轮自动化结果和未覆盖项后明确决定“那验收先通过吧”。按当前灰盒交付范围，将Sprint T1及T1.11记为验收通过，T1.8/T1.13一并按此范围收口，不再阻塞下一阶段。
- 验收依据为既有开发者运行确认及本轮50项离线、392项EditMode、18项真实Play检查；此次确认不意味着新增执行过实体输入、失焦/文本焦点、多分辨率/视觉、加载中断、坏资源注入或长时压力测试。这些保留为后续非阻塞回归，字体/配置警告仍未修复，Player/真机及热更发布仍需独立验证。
- 下一阶段为V1单模型与基础动画最小接入，尚未开始。此次仅同步验收状态，不自动实施代码、保存Unity资源、重新运行测试、提交或推送；下方历史记录中的“T1.11未完成”保留为当时事实。

### T1自动化验收与现行清单清理（2026-11-16）

| 检查 | 实测结果 | 证据与边界 |
|---|---|---|
| 离线工作流 | 50/50通过，0.355秒 | [报告](.codex/runs/20261116T125143Z-659e3cbb/report.json)，仅Python隔离契约，不代表真实浏览器或Unity资产链 |
| MechStorm EditMode | 392/392逐项Passed；Battle232、Config25、Presentation135，失败/跳过/不确定均0 | [报告](.codex/runs/20261116T125242Z-c803e8cc/report.json)，核对了发现身份、执行数量与终态；单例Duration合计0.7280045秒，不是总运行墙钟 |
| 编译状态 | up_to_date，无编译错误 | 同上报告；未触发新编译，不记为强制重编通过 |
| 真实Play流程 | 18项通过，11.135秒 | [结果](.codex/runs/t1-acceptance-20261116/play-result.json)、[脚本](.codex/runs/t1-acceptance-20261116/Smoke.cs)；真实Button入口，不直接修改HP/AP/胜负 |
| 退出后状态 | ready/stopped，compiling=false，主场景isDirty=false | [Editor](.codex/runs/t1-acceptance-20261116/editor-status.json)、[场景](.codex/runs/t1-acceptance-20261116/scene-list_open.json)；未保存Unity资源 |

- Play覆盖StartUI→MainUI→准备→Playing、连续三次菜单重战、准备页撤退/再入及战中撤退。每次重建四单位、第1回合、初始快照/空日志一致、唯一单位根且Runtime/Session身份不同；菜单内旧HUD整阵营结束回调不改状态。撤退关闭战斗窗口、释放单位根。脚本先dryrun编译通过，再等待窗口准备、按钮可用和业务订阅就绪后调用真实按钮。
- 本轮没有攻击/移动，不是扣血后重建、胜败/统计UI或物理键鼠的重新验收。相关逻辑由上述测试及既有验收分别证明；尚缺实体输入、焦点、多分辨率/视觉和专项资源边界，见T1.11，不把所有未覆盖项都当模型阶段硬前置。
- 脚本回调期间error/exception/assert为0、warning463；[最终Console全量快照](.codex/runs/t1-acceptance-20261116/console-get.json)共error0、warning469。逐条分类：TMP静态字体缺Underline字符463条；内置多语言CSV缺失1条；EditorSimulateMode提示1条；GameApp启动/入口/逻辑/释放标记4条。警告未修复，不宣称零警告；热更新文字标记不证明Player热更可用。
- 首次Pipeline不可达，用户打开项目后恢复连接并完成验收；Editor保持打开且已退出Play。未构建、导表、保存场景/Prefab/资源/设置，未修改玩法代码、提交或推送。原字体/图集/Procedure修改及IDE暂存保留。
- 本节更新当前状态、T1任务块和“下一步”，架构路线同步删除旧异常恢复、菜单禁镜头等冲突。下方按日期保留的实施日志是历史，不作为当前待办。运行证据在Git忽略的本地.codex/runs；旧Client/Temp本轮已不存在，历史路径不视为当前可复用产物。

### 文档提交与上传授权（2026-11-16，历史任务）

- 用户要求上传文档及相关代码变更。本轮提交范围为近期排期调整的四份正式文档，当前分支已有TEV框架/UI开发工具迁移提交；上传目标为`origin/upgrade/tev-framework-tools`，不合并或改动`main`。
- 本轮没有新增玩法代码。既有ProcedureBattle差异仅调用参数换行，与字体/图集、旧IDE暂存及无关未跟踪资源一起留在本地，不混入文档提交。保留已完成迁移验证；本次仅复核文档与提交差异，不重复Unity/构建，不将新阶段、T1.11或热更发布标为完成。
- 四份文档已本地提交cf1f414，推送因HTTPS缺少GitHub凭据失败，未成功上传，未修改main或远端配置。本轮自动化验收未重试推送；本节仅记录此前授权与执行结果。

### 近期排期调整：基础表现与地图制作优先（2026-11-15，用户批准，未实施）

**执行顺序：T1必要收尾与验收 → V1模型与基础动画 → Sprint 5地形数据/寻路 → V2路径移动与基础交战表现（含伤害飘字） → L1简单关卡/地形编辑器 → F1首个正式技能垂直切片。**

- 用户明确项目需要伤害飘字，属于V2必做交付，不是有余力才做的润色。目标是先形成“真实模型在可编辑地图上沿合法路径移动并完成可观察交战”的闭环，再扩展正式角色技能。
- 保留已完成的Sprint 1～4、T1及最小技能成果，普攻和星坠闪1004继续作为回归样例；推迟的是正式技能内容扩展与复杂机制，不删除旧功能，不等待所有长期基础系统完工才接技能。
- 新增V1/V2/L1/F1阶段编号，不重编号历史Sprint或占用T1后续任务号。Sprint 6～12保留未完成机制职责；F1按所选技能明确依赖，缺少必要部位、资源或状态规则时先从对应Sprint补最小真实前置，不假装现有直接伤害投影等同正式技能，也不预先建设完整GAS。

| 阶段 | 可观察交付 | 验收门槛 |
|---|---|---|
| T1收尾 | 当前交付范围已由用户于2026-11-16验收通过 | 未执行的实体输入、焦点、视觉及专项检查转后续非阻塞回归，不补写实测结果 |
| V1 模型与基础动画 | 选一套代表性机兵替换Cube，明确Prefab/动画素材映射、比例、朝向、选中Collider、血条与飘字挂点，验证待机和基础动作可播放 | 从正式入口加载真实模型；镜头/射线选择正确；反复重战/撤退无旧模型、监听或资源持有。完整路径动画留V2 |
| Sprint 5 地形与寻路 | 地形类型、通行性、整数移动Cost；Dijkstra范围、A*单目标路径、路径预览与校验 | 绕障、加权最低Cost、单位占格、无路径和预算边界正确；预览与执行共用规则，固定行动起点预算不被暂定走位重置 |
| V2 移动与交战表现 | 沿路径移动/转向、移动与待机切换、基础攻击、受击、血条变化、**伤害飘字**、死亡及最小表现时序 | 普攻和现有技能完整表现；播放中不重复提交行动；逻辑与最终显示一致；致死伤害仍可读；菜单/重战/撤退正确中止和释放 |
| L1 简单关卡/地形编辑器 | Unity Editor网格地形刷、障碍/装饰摆放、固定敌我出生点、保存加载、Undo/Redo、校验与正式入口试玩 | 不改代码制作一张可绕障和含不同Cost的测试关卡；关闭重开/重新加载一致；越界、重叠、出生在禁行格等错误可定位；试玩不采用影子规则 |
| F1 首个正式技能 | 选一个实际角色技能，贯通配置、必要规则、模型动作、目标选择、特效/音效及伤害飘字 | 在L1制作的地图中验证合法/非法目标、消耗、实际结算、表现、重战隔离；明确与策划机制的差异后才能验收 |

#### V2伤害飘字与交战验收

1. **数值来源**：读取成功的权威`BattleActionResult`，当前实际伤害为`DurabilityBefore - DurabilityAfter`，按结果中的目标显示；不显示技能配置面板值、不在UI重新结算，也不轮询当前HP推断上一击。例：星坠闪造成120实际伤害时显示120；目标只剩80耐久则显示80，与血条扣减及只读统计一致，不把过量伤害计入。
2. **播放顺序**：核心只提交一次行动并产生结果，表现使用该次结果编排攻击→命中反馈（受击、血条、飘字）→必要死亡表现→结束后刷新/开放后续操作。可调整视觉显示时点，但不靠AnimationEvent、Root Motion或模型碰撞二次扣血；致胜一击的表现不能被立即弹出的结果页截断。
3. **显示行为**：在受击目标挂点投影位置出现、短暂上浮并淡出；文字在项目已有镜头八档和缩放范围内可读，不参与UI或棋盘射线。具体字号、颜色、偏移和时长在V2实现时确认，不为本次排期虚构已定视觉参数。
4. **同场重复与连续命中**：同一结果不能被HUD刷新、重复订阅或重新显隐重复播放；不同结果的飘字不能相互覆盖/提前回收。按本场结果身份（如已有Sequence）核对，避免跨重战把序号相同的两次行动混淆；不因此先造通用全局事件框架。
5. **失败和边界**：非法目标、取消选择、未成功提交不飘伤害；实际扣减为0不得虚构正伤害。当前有成功0伤害结果时显示0，未来真实闪避/免疫/暴击/治疗由对应结果类型扩展，不借飘字任务提前添加这些玩法。
6. **生命周期**：目标死亡后，本次已生成飘字仍完成可读播放，不能因销毁目标挂点立即丢失；整场退出/重战则全部清理，旧场异步任务不在新场继续生成。死亡同时处理Collider、选择映射、血条与模型释放，是否使用对象池按真实框架契约决定，不预建池系统。
7. **验证范围**：纯结果映射测试覆盖120伤害、剩余80的致死扣减、0伤害、失败/取消不生成及相同结果不重复；真实Play覆盖移动后攻击、连续不同结果、最后一击、菜单/设置输入隔离、死亡/离场和重战。八档镜头、最远/最近缩放及目标分辨率分别验证可读性与无输入遮挡，自动化不替代人工视觉验收。

#### 数据、范围与执行边界

- Battle继续纯C#、整数格子与权威结果；路径动画、模型、挂点和飘字属于Presentation。原“无行走动画、瞬移同步”的实现不代表V2方案，路径提交、暂定走位/回退及镜头跟随时点需在V2开工时明确，不能改坏固定起点预算与现有行动规则。
- Sprint5先稳定地形类型、通行性、Cost与寻路输入的数据契约，沿现有Luban工程扩展必要定义；L1复用并补齐地图编辑契约，再做编辑面板。逐格布局、出生点及场景表现映射的具体存储形式在相应实现前确认，每类数据只有一个正式来源。GameLogic转换为Battle数据，不恢复旧SO战斗数据为第二套正式Schema，不直接改生成代码或手写Scene/Prefab YAML。
- L1只做二维战棋格子/简单关卡制作，不做Unity Terrain高度雕刻、多层导航、高低差规则、LOS、ZOC、程序化地形、任务脚本或运行时玩家布阵；高级空间规则仍归Sprint 8，角色库/上下阵/拖拽部署仍归Sprint 9。
- L1是近期地图制作工具，不是P4～P6的复杂技能/状态内容编辑器，不等待完整GAS，也不提前建设完整编辑器平台。正式全角色动作、复杂技能时间轴/弹道导演和大规模地图美术继续按需后置。
- 本轮仅更新文档，不实现上述功能、不安装工具、不保存Unity资源、不构建、不提交推送。既有T1.11及热更发布未验收项保持；模型/动作素材与具体技能未确定前，不沿用旧Sprint5的4～7日作为全部新增阶段工期，实施前按素材与机制重新拆估。

文档同步记录：已同步本文件、架构路线、主计划及编辑器策略，明确最新顺序覆盖旧基础表现/所有编辑器后置表述；文档一致性、相对链接与限定差异空白检查通过。本次未运行Unity、构建或玩法测试，新增功能验收状态仍为未开始。

### TEV迁移提交确认（2026-11-15）

- 开发者在客户端运行确认后反馈“可以，没问题了”，同意提交本次两轮迁移。反馈仅作为本次运行确认，不据此补记未说明的逐项人工测试，也不扩大为完整T1.11或热更发布验收。
- 按项目Git规范在本地`upgrade/tev-framework-tools`分支提交框架/默认Editor工具、固定依赖、相关测试、HTML/Edge工具和本记录。使用隔离索引排除原3份IDE暂存、字体/图集、Procedure既有修改、大量无关未跟踪资源及运行产物。不推送。
- 复用本轮已完成的Unity/.NET、聚焦Edit/Play、真实启动和Edge/离线契约证据，不因提交重复构建、运行或保存业务资源。HybridCLR主包/热更名单、AOT裁剪、Player/真机发布和完整T1.11继续保留为未完成。

### TEV第二轮：HTML离线工具链与热更配置审计（2026-11-15）

#### 最新验收：按用户选择使用Edge，浏览器阻塞已解除

- 用户明确允许安装Playwright、以现有Edge代替Chromium。仅安装Playwright1.65.2与必要依赖greenlet3.5.6，未执行浏览器下载、安装/更新Edge或升级pip。安装后台进程未提供可靠退出码，但安装日志显示成功，随后独立Python进程实际import/version及Edge启动均退出0，确认安装有效。
- Python烘焙脚本与工作流默认`--browser-channel msedge`，启动既有Edge157.0.4341.46；仍可显式选择chromium但不自动安装/回退。因此脚本不再与TEV逐字相同，差异是已授权浏览器选择适配。Edge与Chromium同内核不保证版本完全一致，以实测为准。
- 最新离线契约50/50通过（0.271秒，`.codex/runs/20261115T074829Z-a2cb38ea/report.md`）。真实`ui bake .codex/tests/fixtures/ui-smoke.html --width 1920 --height 1080`默认入口通过，实际生成ui.json/browser.png，报告`.codex/runs/20261115T074856Z-3a93598d/report.md`。
- 新增显式浏览器回归入口`python .codex/scripts/verify_html_browser.py`，不加入docs离线测试。真实Edge在1920×1080、1080×1920、2048×1536及8192×1、1×8192尺寸边界均通过，五组重复烘焙JSON一致；本地中文路径、SourceHanSansSC字体、图片、中文文字、0值Slider、未选Toggle和未命名布局组层级均校验通过。缺图、缺字体、远程图片三种失败正确拒绝，未下载远程素材。实测16.22秒，报告`.codex/runs/20261115T074902Z-a37e53a8/report.md`，截图与JSON均在对应run目录，已查看PC截图。
- 浏览器部分已验收，以下“缺Playwright、无截图”只保留为早期失败历史。**Unity自动烘焙CLI缺失、Prefab生成/保存、实际宿主Canvas与设备视觉、热更发布配置决策和构建仍未执行**，不以浏览器通过宣称Unity全链/发布完成。未改Assets/meta或项目设置，未提交推送。

#### 移植范围与早期记录

- 迁入TEV d3f89dd0实际存在的HTML→JSON Python脚本、UI-DSL及JSON规范，新增目标`workflow.py ui bake <html> --width 1920 --height 1080`入口。JSON、截图与报告限定在本次`.codex/runs`，不向Assets写入，不覆盖目标现有Unity审批白名单、项目/PID绑定、一次审批或docs/unity验证profile；未整份复制耦合Luban的源domains.py。
- 目标技能与控件说明按真实源码修正：源文档宣称的HtmlToUGUIBakeService、tengine_bake_ugui及tengine_validate_assets在当前源C#中无实现，不导入失效ui preview/apply入口，不通过任意script绕过审批。现有Unity能力仍是当前场景Canvas下的交互窗口，不是隔离PreviewScene/自动保存Prefab服务，缺图警告不等于严格预检。
- 新增12项离线契约测试，含无Unity调用、输出目录、路径含空格、尺寸1/8192及非法值、缺依赖/源/输出/截图、子进程失败、根尺寸、活动HTML拒绝及不支持资产写入口。连同原36项，实际48/48通过（0.301秒，`.codex/runs/20261115T074056Z-936ace14/report.md`）。这些Mock/解析契约不证明浏览器渲染；新增ui-smoke.html供后续真实浏览器验证，不作为Unity资源。
- 实际默认横屏入口运行`.codex/tests/fixtures/ui-smoke.html`，返回blocked，原因是当前Python环境未安装Playwright，报告`.codex/runs/20261115T074214Z-2a7d4913/report.md`。没有下载/安装浏览器或依赖，没有JSON/截图成功证据。浏览器、字体/图片、多分辨率及Unity生成/视觉验收均未完成，不能称HTML全链完成；requirements仅声明可选依赖，不自动安装。
- 热更只读审计：UpdateSetting列GameProto.dll/GameLogic.dll；HybridCLRSettings磁盘enable=1但hotUpdateAssemblyDefinitions/hotUpdateAssemblies/patchAOTAssemblies为空，ProjectSettings未找到ENABLE_HYBRIDCLR。UpdateSetting.Enable实际由该宏控制，不能用enable字段或Editor测试推定Player热更启用。Battle与Presentation保持独立asmdef，Presentation依Battle，GameLogic引用两者，目录名不能替代发布名单。
- DLL Collector已配置Assets/AssetRaw/DLL、AddressByFileName，与加载器按DLL名地址的设计相符，但当前该目录没有DLL数据文件；Assets下无AOTGenericReferences.cs或link.xml，缺少生成/裁剪后的实物证据。UpdateSettingEditor有同步保存函数不表示已调用；本轮未调用以免擅自保存设置。真正AOT列表需结合目标平台裁剪结果和泛型使用确定，不能只凭源码依赖猜配，也不能沿用旧主包承诺纯DLL升级。
- 后续需用户明确热更发布范围：若Battle/Presentation也热更，候选依赖顺序为Battle、Presentation、GameProto、GameLogic；若作为主包则其改动需要新主包。这个候选不是已执行配置。同步列表、AOT生成/裁剪、DLL及资源构建、IL2CPP/Player和真机验证均需另授权，不新增程序集或改变纯Battle边界。
- 本轮只修改Python/HTML测试夹具和说明，未改游戏C#、Assets/meta、Packages、Collector或项目设置，未运行Unity/.NET/Player构建、保存业务资源、暂存提交或推送。首批验证结果与T1.11人工验收边界保持。

### TEV首批框架与默认Editor工具移植（2026-11-15）

- 按已确认范围从TEV d3f89dd0迁入核心28项更新、Bezier/LitMotion辅助器、Extensions框架及相关测试、HTML窗口、AtlasRefWindow、ReferenceFinder差异、UI生成器core/adapter；共同工具保持原版目录与默认Editor程序集，不新增UI/HTML程序集。共41项已有文件更新、166份新增文件及7项AssetDatabase保GUID更名。UniTask仅同步3项差异至2.5.11；YooAsset和Pipeline不整包替换。
- 用户安装的LitMotion虽同标2.0.2但提交不同，经明确选择后对齐422eb124051c81a9bc3f422ebf190703c5053514，新增PlayableGraphMonitor固定97526c745a448291d0f235a40422e45609b20519。UPM解析新增Burst1.8.21、Collections1.5.1、Mathematics1.2.6，原锁文件已有依赖未变。未安装Animancer/Input System。
- 新资产unitypackage导入请求未实际落盘，导致中间32项缺类型编译错误；原生导出检查一度超时，用户确认空闲后恢复，未重启Editor。随后用户明确授权只对白名单新增文件及缺少父目录成对复制源meta，166份文件与226份身份已导入，未覆盖已有meta。全部新增meta与源一致、整个目标Assets重复GUID为0，旧冲突空目录未迁入。
- 目标设置类型实际加载为默认Editor的UIScriptGeneratorSetting，23条规则、GameLogic命名空间、UI/Gen和UI路径、CodeStyle/Nullable与m_item Widget保持；只由Unity更名更新asset的m_Name，未替换示例配置。23个业务绑定Prefab实载无Missing Script或空绑定。现有GameEntry Prefab不改写，实际RootModule已初始化LitMotionHelper，真实Tween延时完成。
- 目标UI Edit22/22（`.codex/runs/20261115T030712Z-294d81af/report.md`）、扩展Edit359/359（44动画+315 Tween Editor，`.codex/runs/20261115T031945Z-ae875d27/report.md`）、绑定Play1/1、扩展非样例Play35/35逐项Passed，0失败/跳过/不确定。未迁入示例工程，明确不运行ShowcaseSavedPrefabRunsButtonsLayoutAndRepeatedEnable，不声称36例全套通过。四类Window/Widget同步/异步生成输出已逐一内存编译通过。
- 实际Play通过开始按钮→Main出战→准备按钮→HUD、菜单重战→新准备→HUD、撤退→Main，验证脚本执行5.99秒；不改业务逻辑或规则，不等同完整T1.11设备/视觉验收。临时脚本先因误用内部IsLoadDone属性无法编译，仅修改验证脚本为公开IsPrepare后通过。已退出Play，最终ready/stopped、codeLoadCount25、无编译/域重载，held=false。
- 最终Unity编译completed、failed=false/errors=[]/compilationFailed=false；完整Client.sln构建0错误52警告40.91秒（`Temp/tev-migration-build-final.log`）。首次默认MSBuild进程栈溢出，限定单worker后成功；中途测试过滤参数误用fullname未启动测试，改testName后22例通过。最终diff --check通过，保留既有引用冲突/字体等警告，不宣称零警告或清除历史Console。
- 1484份既有文件保护审计除授权更新/更名外无意外变化，Git索引hash保持；GameApp、Battle/Presentation程序集引用、Luban契约/表/生成代码、Collector、横屏UIRoot、业务资源、用户图集/字体/Procedure修改与原IDE暂存均保留。未保存业务Prefab/场景或项目设置，未暂存提交推送。
- 证据：`Temp/tev-migration/{plan,final-audit}.json`、`Temp/tev-target-audit.json`、`Temp/tev-play-regressions-results.json`、`Temp/tev-business-smoke-result.json`。后续仍需单独核定热更程序集/AOT/裁剪与资源发布边界，HTML完整Python/browser/CLI链未接入；未执行AB/IL2CPP/Player构建、真机热更新或完整游戏回归，不自动进入Sprint5。

### Unity2022迁移分支与提交范围确认（2026-11-14）

- 开发者实际测试后确认“确实没有问题”，批准从feature/t1-luban-config创建upgrade/unity-2022.3，按工程升级和Pipeline/AI工作流/血条适配拆成两次提交，并推送新分支设置上游。
- 工程升级包含2022.3.62f3版本、相关Packages/ProjectSettings及两处TEngine API适配；第二批包含Pipeline、本项目Unity工作流/技能、专项测试、血条字体修复及本记录。排除原IDE暂存、动态字体、图集、Procedure纯排版、第三方未跟踪资源及未确认归属的HybridCLRSettings，保留工作区内容。
- 提交复用本轮已有编译、专项测试和真实战斗验证证据，不重复运行Unity、导表或构建。开发者反馈不扩大为完整T1.11验收，不自动开始新游戏功能。

### Unity 2022 战斗血条字体异常修复（2026-11-14）

- 用户反馈运行时仍报错。实时Console定位为进入Battle时UnitHealthBarView.CreateText加载Arial.ttf抛ArgumentException，Unity2022内置字体已改为LegacyRuntime.ttf；当时compilationFailed=false，不是新的C#编译失败。上轮Pipeline专项测试未覆盖真实战斗初始化，不能据其通过宣称游戏启动路径无异常。
- 用户明确允许停止当前Play、修复并验证。生产仅替换这一处内置字体名，不增加异常兜底或修改战斗流程；新增UnitHealthBarViewTests验证真实构造、字体引用及75/100文本，1/1 Passed（0.032秒）。本次编译实际completed、failed=false/errors=[]/compilationFailed=false，证据`.codex/runs/20261114T073624Z-95d6cdc3/report.md`；Assets中Arial.ttf残留为0。
- 真实Play从StartUI开始按钮、MainUI出战按钮进入Preparation，确认四条血条均使用LegacyRuntime.ttf，文本分别300/300、200/200、150/150、200/200；随后真实准备页按钮进入Playing，3.23秒验证通过。临时验证首次错误地用短类名查询UI，停在未点击的开始页超时；核对框架WindowName为完整类名后仅修正临时脚本，从同一开始页续验，未修改生产UI或重放已提交操作。
- 复验Console原生计数consoleErrors=0、compilationFailed=false，读取到的后续日志无Error/Exception；既有TMP字体缺Underline字符警告仍在，未擅自改字体资源，也不把警告说成已修复。已退出Play，最终2022.3.62f3、ready/stopped、codeLoadCount5、无编译/域重载，证据`.codex/runs/20261114T074359Z-ef9a00eb/report.md`。未保存场景/Prefab/设置，新增测试meta由Editor生成；未跑全游戏回归或构建，未暂存、提交或推送，T1.11人工验收状态不变。

### Unity 2022 Pipeline与AI工作流迁移（2026-11-14）

- 工程已由开发者升级至2022.3.62f3。按用户要求从TEngine-Variant/UnityProject迁移Pipeline适配差异及26项专项测试，保留本项目原8项回归。修复ConsoleWindowUtility三处CS0103和Material.rawRenderQueue一处CS1061的错误版本分支，同步测试取消/生命周期、异步取消令牌、AutoTick所有权、窗口/Panel截图及不支持的Build Profile拒绝行为。最低版本明确2022.3，旧2021说明仅归档。
- Unity专用Python工作流同步分页发现、状态轮询、编译与测试身份/数量校验；新增显式docs/unity验证入口，更新unity-cli技能和操作规程。保留MechStorm严格写入白名单、工程/PID绑定、一次审批及常规校验授权，不覆盖AGENTS/CLAUDE，不迁移无关Luban/HTML领域、其他技能或code/full profile。两端CLI二进制一致，未安装或升级工具。
- 本项目Editor正常导入后恢复连接；编译状态up_to_date、failed=false/errors=[]/compilationFailed=false，表示本次显式请求未触发新的编译。实际发现并执行Unity.Pipeline.Tests.Editor 34/34逐项Passed，0失败/跳过/不确定，各用例耗时合计9.44秒；含原有测试内部的短暂Play及测试专用模态对话框，不是独立PlayMode全套。证据：`.codex/runs/20261114T071523Z-47189b12/report.md`。
- 最终Python隔离契约36/36通过，含保留审批与新增禁止接管用户Play验证。中途新增Play门控后旧Mock缺stopped状态导致1项失败，已修正测试夹具并增加门控专项断言，最终docs入口通过；一次并行离线验证曾被有效Editor锁阻塞，未删锁或重复启动Unity测试。证据：`.codex/runs/20261114T071915Z-cefc5449/report.md`。最终doctor为2022.3.62f3、ready/stopped、无编译或域重载，codeLoadCount2。
- 静态审计：源Pipeline非meta源码/配置/文档差异全部同步，差异空白检查通过；原14项升级/资源等既有变化内容、355份既有meta及Git索引哈希保持。新AssemblyInfo及专项测试meta由Editor生成，未覆盖GUID、manifest/lock、项目设置、游戏代码或源工程。未运行.NET解决方案构建、全游戏回归、独立Player或真实构建，未提交推送；T1.11人工验收状态不变。

### 本批提交确认（2026-11-14）

- 开发者反馈“可以了”，并明确授权本地提交及推送，排除IDE和无关改动。按目录迁移/导表路径与角色指令/HUD/配置文案/Interaction整理两批提交；保留字体、项目设置和第三方资源等差异。
- 编译检查由开发者负责，本轮不重新运行编译、测试、Play或导表；开发者反馈不等于提供了逐项自动化测试结果，T1.11完整人工验收状态不变。

### 交互目录命名与参数校验整理（2026-11-14，待开发者编译）

- 用户批准Presentation/Controllers改为Interaction，同步生产/镜像测试命名空间、Runtime/HUD/Config测试引用及架构文档；四个主类名保留，BattleActionSelectionKind.ActiveAbility改Ability，枚举顺序及技能分类不变，不拆目标选择文件。
- 原参数空值/射程来源校验集中为方法调用，保留异常类型、参数名与检查顺序；依赖校验集中到ValidateDependencies，SelectAbility复用选择工厂校验，不重复检查。正常AP、范围、状态锁定及玩法拒绝逻辑不变；只补关键职责和路径约束注释，工程协作文档记录校验写法。
- 生产与测试目录和原meta成对移动，未改写meta/GUID、场景或Prefab；此前纯Client迁移索引与原3份IDE暂存不变，本批未暂存/提交/推送。新增参数异常名测试源码，尚未执行；按用户要求编译检查由开发者进行，本轮不触发Editor刷新、编译、测试或Play，不能用历史通过结果代表本版。
- 静态检查：Assets旧命名空间与旧枚举成员引用为0，枚举顺序保留；目录meta和6份脚本meta内容哈希不变、现有Git索引哈希不变，差异空白与花括号检查通过。上述仅为静态结果，不代表编译或测试已通过。

### Client目录迁移与业务隔离（2026-11-14）

- 按用户确认的两批计划修复根.gitignore的Client缓存/本地产物规则，4168份原受跟踪文件以HEAD原blob和mode映射至Client，仅暂存纯迁移，Git识别均为R100。原3份IDE暂存保持旧路径与原内容，业务、字体及设置差异继续留在工作区；未提交或推送。
- 索引逐文件精确校验、4176份工作文件内容哈希、15个忽略正例与6个不误忽略反例、暂存及手写增量空白检查通过。未改游戏源码/资源/meta、未重跑Unity编译/测试/Play或导表，不改变既有验证边界；T1.11仍待人工验收。
- 业务清单及迁移配套导表脚本、纯排版、第三方资源和无关差异的分组见本地忽略工作台。后续提交必须明确范围并排除原3份IDE暂存，不直接提交整个索引。

### 配置及游戏文案清理（2026-11-09）

- 按用户要求，游戏文案不再附加开发验证标记。扫描全部14份工作簿，清理Pilot/MechLoadout/Weapon/Skill共18处文本：机师恢复艾达/洛莎/索妮亚/曜，装配与刀剑去掉前缀，9001改名“强击”，说明只保留玩法信息。ID、数值、分类、引用、站位及技能规则均不变；历史记录中的旧名称仅描述当时状态，不再代表当前显示。
- 标准导表退出0，仅4份对应bytes更新，生成C#与Schema不变；全工作簿复查无旧标记。Assets生产文本无额外硬编码来源，不修改Prefab/场景/设置。
- 编译completed、failed=false/errors=[]/compilationFailed=false；Config25/25逐项Passed，0失败/跳过/不确定，3.52秒，包含新增文案检查及既有数值/指令/完整对局规则测试。实际Play确认准备页与HUD无多余标记、机师和装配名已清理、“强击”与星坠闪均显示，撤退返回Main成功，已退出Play。未重跑无关镜头/全规则套件，未提交推送。

### 删除准备页新增摘要区（2026-11-09，覆盖下方T1.4摘要方案）

- 用户指出敌我站位显示多余，并明确选择删除整个新增摘要区，授权通过Editor仅保存BattlePreparationUI.prefab。已删除DeploymentSummary及两列文本，清除手写绑定、格式化方法、DisplayAsync敌方参数及唯一调用、已取消功能的专项测试；保留原我方卡片、参战人数、战斗目标、只读行动序列。HUD原本未新增坐标，本次不改HUD/指令/配置/Gen/meta/场景/设置。
- 编译completed、failed=false/errors=[]/compilationFailed=false；Assets中摘要节点/绑定/格式化标识搜索零残留。Config24/24逐项Passed，0失败/跳过/不确定，3.54秒；比上一版少1项是删除已取消摘要功能的测试，不代表其余规则覆盖减少。
- 实际Play经开始/出战进入Preparation，确认摘要节点不存在、原参战人数2/我方姓名/目标保留、第1回合空日志；开始后星坠闪仍显示，菜单撤退回Main成功。已退出Play；未重跑无关完整战斗/镜头矩阵、未提交推送。

### T1.9 真实角色指令与T1.11限定回归（2026-11-09）

- 用户确认接真实星坠闪1004，保持3AP、菱形1～4格、单敌方、唯一可用刀剑1.2倍；艾达技能池/部署追加1004顺序2，保留9001验收强击顺序1。两者原表均为Command，不重新分类。Skill.xlsx及数值未改；标准导表成功，仅2份关联bytes更新；脚本两处输出路径从旧MechStorm_Unity修正为Client，不处理Git目录改名。
- 纯Battle新增轻量AbilityCategory保留分类，不引用Luban/Unity。武器依赖和分类分离，Command禁止借用基础武器射程，目标优先列表排除Command；Builder仅对Command开放自身独立范围，Active仍要求与唯一武器范围一致。HUD指令先选行动再选目标，复用既有状态机、高亮、确认/取消及菜单门控，成功依原规则结束行动。未加入GAS、第二套状态机、双武器或飞行系统。
- 用户单独授权仅通过Editor保存CommandItem.prefab，新增名称/选中标记，保留原绑定和GUID；空图标运行时隐藏，不伪造图标。不保存HUD、场景或项目设置，不手改Gen或meta。
- 编译最终completed、failed=false/errors=[]/compilationFailed=false。初次新增集成测试缺Presentation引用，补齐测试asmdef；首轮Config24/25通过，日志断言错误，核对Session原契约为UseAbility后EndUnitAction后修正测试，不修改生产规则。最终Config25/25（3.62秒）、Presentation133/133（3.83秒）、Battle232/232（4.2秒），共390逐项Passed，0失败/跳过/不确定；Pipeline8未运行。
- 实际Play经开始/出战/准备：双指令名称可读无溢出，范围外拒绝、锁定、取消免费、菜单旧回调拒绝；正常移动/待机后第4格目标先选目标拒绝、先选星坠闪接受，确认扣3AP/120伤害、结束艾达，重复确认拒绝；下个角色不泄漏星坠闪。菜单重战新Session全满/空日志，撤退返回通过。
- 8方位×6/10/18距离共24组实际镜头组合通过：键盘平移入口与正常拖拽取景、真实按下/松开射线命中、全部225格在选目标前后颜色、可确认/取消、实际血条Canvas朝向、AP/耐久/站位/日志无副作用。近距不保证全部单位可见，按既有焦点边界规则先平移交战双方中点入画，不改FOV或缩放限制；这不是物理键鼠或视觉逐格验收。
- 真实普攻及Command按钮完成TeamA第4回合胜利（统计实际伤害500）、统计返回、胜利返回Main/再出战；新对局完成TeamB胜利（我方失败，统计350），结果再战得到独立全满空日志对局。菜单立即取消旧指针、禁止旧指令而允许镜头旋转，设置加载即阻止镜头/战斗，关闭设置恢复菜单镜头、关闭菜单恢复战斗；实际指令卡UI射线和遮罩/面板区域检查通过。最终撤退返回Main，单位/高亮运行根无残留，已退出Play。
- 临时脚本先后因未计入另一敌方高亮、误查血条父锚点、近距目标出画、沿用旧站位/未等待尚存敌方，以及窗口阶段早于按钮/业务监听就绪而中断。均读取实际状态修正临时脚本并续验，无生产规则兜底改动、无重放已提交攻击；Console保留编译/测试/脚本错误，未做增量审计，不宣称零错误。正常实体操作是否遇到菜单监听就绪窗口未独立复现，不凭过早程序化回调判断已修复或生产缺陷。
- 未执行实体WASD/方向键长按/滚轮、应用失焦与文本焦点实操、多分辨率/截图视觉手感、长期循环或Player。T1.11完整验收继续保留；未构建、暂存、提交、推送或处理目录改名。

### T1.7 HUD整阵营结束接线（2026-11-09）

- 在现有手写HUD的绑定/事件/销毁钩子中接线既有m_btnEndFactionTurn，Presenter转发现有Controller.EndCurrentFactionTurn；不改Battle规则、Gen、HUD Prefab、meta或设置。按钮按当前阵营显示“结束我方/敌方回合”，行动或目标锁定时禁用，取消恢复。
- 复用Session权威回退暂定移动、跳过剩余单位和回合推进；Controller同步角色表现位置，统一后处理刷新血条并交给Procedure播放阵营提示。菜单/设置、非Playing、陈旧行动者和同帧第二次回调继续使用已有门控，不新增模态状态或复制回合规则。
- PID17044实际编译compiling→completed，failed=false/errors=[]/compilationFailed=false。既有EndCurrentFactionTurn专项4/4逐项Passed，0失败/跳过/不确定，3.45秒，覆盖跳过剩余单位、回退、结果记录及敌方结束进入下一回合；未冒称这些纯逻辑用例覆盖新增HUD接线。
- 实际Play从真实开始/出战按钮进入，HUD按钮可用；正常Controller点击入口产生暂定移动。菜单内旧结束回调拒绝；技能锁定时回调拒绝且按钮禁用，取消后恢复。真实按钮结束后权威位置与Visual均回到行动起点，下一阵营推进，只有1条新增结束日志，同帧第二次请求拒绝；提示后按钮显示敌方，结束敌方后进入我方第2回合，无额外伤害，菜单撤退回Main成功。
- 首次脚本误以为各UI具有不同Transform.root，菜单等待超时；核对为共用UIRoot后，仅修正临时脚本并从当前菜单继续，未重放前面的移动/开菜单，生产代码未因该测试错误修改。脚本只有CS1701兼容警告，Console保留验证超时，未核对增量，不宣称零错误。
- 已退出Play，最终ready/stopped、count5、无编译/域重载；main.unity isDirty=false/rootCount3。未运行完整胜负/设置组合/物理点击或T1.11全回归，未保存场景、构建、提交或推送。下一项角色指令仍需明确真实指令与当前最小规则的投影边界，不将隐藏空态视为完成。

### T1.4 双方队伍与初始站位摘要（2026-11-09）

- 用户要求逐项执行T1补漏，选择新增常驻摘要区并授权通过Editor保存准备页相关UI资源。仅修改BattlePreparationUI.prefab，新建目标下方左右两列；保留原有我方卡片、只读行动序列、目标和原绑定顺序，不改Gen、meta、场景或项目设置。
- Procedure将本场Session的TeamA/TeamB列表交给准备页；摘要显示实际单位ID、角色名、机兵名和原始逻辑格坐标，不做坐标偏移，不提供选人、排序或布阵，不修改战斗状态。当前固定2v2的数据中，我方(2,3)/(2,4)，敌方(7,7)/(7,8)，姓名和机兵保留“流程验收”标记。
- Client Editor PID17044编译compiling→completed，failed=false/errors=[]/compilationFailed=false；发现392项EditMode，实际仅执行MechStorm.Config.Tests，24/24逐项Passed，0失败/跳过/不确定，2.59秒，含新增双方摘要/位置/只读无副作用用例。
- 真实Play经StartUI开始和MainUI出战进入Preparation，两个摘要均匹配本场双方名称和位置，文本高度不溢出、边界在2560×1440视口内、不接收UI射线，第1回合/空日志不变。实际点击开始进入Playing，准备摘要随窗口关闭；HUD菜单重开得到独立Runtime，摘要恢复初始信息；准备菜单撤退返回ProcedureMain且无摘要残留。没有直接修改耐久/AP或胜负。
- 已正常退出Play，最终Editor ready/stopped、count3，无编译/域重载，main.unity isDirty=false/rootCount3。临时脚本只有CS1701兼容警告；未核对Console增量，不声称全局零错误。未做实体鼠标、其他分辨率、截图视觉手感或加载取消注入，不据此标完整T1.11。未构建、提交、推送或处理现有目录改名。

### HUD与键盘镜头提交范围（2026-11-08）

- 用户确认“没问题了，可以提交了”。本地提交HUD真实回合/阵营/统一目标、菜单业务接线、方向键旋转与WASD镜头相对平移/边界滑动、HUD旋转区域隐藏、菜单内镜头放行及设置阻断、滚轮遮罩例外，以及相关测试和架构/进度记录，共13文件。不推送，不自动开始下一任务。
- 已核对外部Flow修改：保留Input和Time的简写（既有using UnityEngine），保留Procedure准备完成日志删除。未改资源或设置，排除字体、图集、生成器、Packages、ProjectSettings及所有IDE文件；原3份.idea暂存保留，临时验证脚本与本地工作台不入库。
- 提交前Editor ready/stopped、count57，无编译或域重载；源码及文档空白检查通过。复用实际完成的128项表现层基线与最新限定Play13项证据，不冒称本次重新运行或完整T1.11通过；用户本次反馈确认操作无问题，不额外推定其人工测试覆盖面。

### 菜单内镜头输入放行（2026-11-08）

- 用户修正原游戏交互并明确选择：菜单内允许WASD平移、左右方向键旋转和滚轮缩放，设置窗口打开后禁止镜头新输入；未选择放行鼠标拖拽，棋盘/HUD行动仍禁止。本决定覆盖此前菜单禁止全部镜头新输入的范围。
- Flow拆分镜头和棋盘门控：共用合法Playing/Session及应用/文本焦点，镜头不再依赖CanAcceptBattleInput或被菜单遮挡的HUD.Visible，设置仍禁止；棋盘保留菜单/设置/HUD及焦点限制，继续通过Runtime.Tick(false)取消指针手势。不改Battle或框架。
- 用户要求继续后采用最小滚轮例外：BattleMenuUI暴露已有关闭遮罩对象，Procedure保存本场菜单引用，在新请求加载前清空旧引用，加载完成后赋值，释放时清空；仅菜单在栈且引用就绪时传给Runtime.ZoomCamera。UI射线检测只忽略指定遮罩的命中，实际菜单面板/按钮和其他UI仍阻挡；棋盘检测不传例外。不修改遮罩raycastTarget、按钮监听、Gen或Prefab，保留外部Procedure中的日志删除等修改。
- Editor曾持续compiling=true/count52，期间未重发编译或启动Play；后恢复ready/stopped、count53。随后显式编译compiling→completed，failed=false/errors=[]/compilationFailed=false，确认ready/stopped、count54后才运行。限定Play脚本13项全部通过，3.141秒：菜单加载即允许镜头但拒绝战斗/指针；实际菜单旋转和平移成功；实际指针位置滚轮缩放成功；画面存在仅命中遮罩的可缩放区域，面板/按钮位置仍有有效UI命中；设置入栈即阻止镜头并拒绝旋转/缩放回调，关闭设置恢复菜单镜头；旧待机回调不改状态；遮罩点击关闭仍有效，关闭菜单后战斗/指针恢复。
- 最终PID11936 ready/stopped、count55、无编译/域重载，Play已退出。脚本预编译和执行仅CS1701兼容警告，无脚本错误；未核对Console增量，不声称全局零错误。静态空白检查通过（仅Git行尾提示），无场景/Prefab差异，原3份.idea暂存保留。未重跑EditMode，上一任务128项仅为历史基线；未模拟实体WASD/方向键/滚轮、失焦和文本输入，本轮以真实UI交互、现有入口及门控验证，不标完整T1.11。未提交、推送或保存资源/设置。

### 镜头键盘操作调整（2026-11-07）

- 按用户要求以左右方向键替代Q/E旋转，用户确认每次按下转一档45°、长按不重复。HUD的CameraControls整体运行时隐藏（含按钮和提示），删除手写旋转按钮绑定/监听/事件及Procedure订阅；不改Gen，不保存Prefab或场景。
- WASD按住连续平移焦点，以当前画面的水平角而非世界轴或目标档位决定方向，旋转过程中同样生效。移动速度纳入既有BattleCameraSettings，默认6世界单位/非缩放秒，组合键限幅不加速、不随缩放改变。鼠标拖拽与键盘共用手动焦点应用，独立Clamp世界XZ到原棋盘矩形；斜向越过一条边时保留沿边分量，到角落才停止，无惯性，不被旧居中过渡拉回。旋转/缩放过渡保持，换人/角色移动仍居中，不改Battle权威状态。
- 复用Playing/HUD显示/菜单设置/应用焦点/文本输入门控。移动读取GetKey，旋转读取GetKeyDown，相反按键相抵；鼠标拖拽和滚轮逻辑保留。
- 本项目PID11936显式编译compiling→completed，failed=false/errors=[]/compilationFailed=false。EditMode发现391项，仅运行MechStorm.Presentation.Tests，128/128逐项Passed、0失败/跳过/不确定，1.57秒，比上一基线增加11项。覆盖八档×三档距离×四轴及组合输入、四斜角触边滑动到角落、当前缓动朝向、平移不重置旋转缩放计时、无回拉、换人居中、帧率独立和速度配置校验。
- 限定Play脚本在撤退等待前通过15条断言：实际HUD控件隐藏、原场景MoveSpeed默认6、八档Runtime相对移动、战斗状态不变、无焦点回拉、菜单门控及旧旋转请求拒绝。首次撤退点击后等待主流程超时，具体时序原因未进一步定位，不认定生产镜头缺陷或全流程通过；按当前停留状态第二次触发现有菜单撤退后成功返回ProcedureMain且本场窗口关闭，未重放前段镜头操作。临时脚本编译只有CS1701兼容警告；Console含该验证超时，不宣称零错误。
- 最终Editor ready/stopped、count51、无编译/域重载，Play已退出；源码空白检查通过，Git核对无场景/Prefab差异，原3份.idea暂存保留。未注入或实际操作实体键盘，WASD长按/方向键长按、失焦和手感留待人工体验，不标完整T1.11验收。未提交、推送或保存资源/设置。

### T1补漏：HUD战况与菜单输入隔离（2026-11-07）

- 用户选择只做战况与菜单输入隔离，不接整阵营结束。HUD复用现有节点，显示Session真实回合和阵营；准备页、开战提示与HUD共用Procedure中的固定目标说明“全灭敌方单位”，不伪造目标配置系统或回合上限。Presenter差异刷新包含回合/阵营变化；不改Battle权威规则。
- HUD菜单在手写绑定/注册/销毁钩子中接线，运行时启用既有按钮并隐藏“待接入”。Procedure复用现有BattleMenuUI，限制合法阶段和重复请求，打开前取消旧指针手势；CanAcceptBattleInput统一检查菜单/设置入栈状态，含加载期间，棋盘、HUD行动和镜头新输入共用该门控。已接受镜头缓动继续，关闭后恢复，不新增模态bool或linked CTS。不保存Prefab、改Gen或meta。
- 本项目PID11936显式编译compiling→completed、failed=false/errors=[]/compilationFailed=false，codeLoadCount46→47；实际Play后最终ready/stopped、count48，无编译/域重载。限定运行通过准备页菜单、Starting拒绝菜单、HUD真实目标/首回合、菜单立即取消旧按下、重复请求门控、旧HUD行动与旋转缩放回调拒绝且战斗状态不变、缓动继续、设置叠加与关闭后菜单仍阻塞、关闭菜单恢复及旧松开不点击。真实待机推进到敌方01/我方02显示正确，菜单重战重置第1回合与空日志、新HUD显示正确，撤退关闭本场窗口。
- 临时运行脚本3次因同名关闭按钮定位范围或延迟Destroy产生匹配不唯一而中断，均按实际停留状态限定到所属Canvas后续验，未重放已提交操作；生产代码未因这些脚本问题改动。脚本预编译仅有Roslyn程序集版本警告，无编译错误。本轮未新增持久化测试、未重跑EditMode全套或完整胜负/物理鼠标/UI射线回归，Console含验证脚本异常，不宣称零错误。提交前117项结果属于本轮业务修改前的镜头基线。
- 未执行资源/场景/设置保存、构建、安装更新或再次提交推送；原3份.idea暂存保留。既有字体/设置等用户差异不回退。剩余整阵营结束、角色指令、准备页敌方/站位摘要及完整人工交互按T1后续范围确认，不将本批标为T1全验收。

### 镜头与流程精简提交基线（2026-11-07）

- 已完成本地提交454aaf8，共24文件，未推送；提交后原3份.idea仍暂存，无关资源与设置差异保留。随后已开始T1补漏源码核对：准备页已有我方固定队伍和只读行动序列；HUD回合/阵营/目标仍占位，菜单与整阵营结束未接线；现有目标优先技能路径已接，角色指令仍隐藏。下一批建议先真实战况与菜单输入隔离，是否同时接整阵营结束及暂定移动回退行为待用户确认；尚未修改下一任务业务源码或资源，不标记相关任务验收完成。
- 用户要求提交本批变动并继续下一任务。范围为八档镜头、缓动缩放、左键拖拽及配置分离、HUD旋转控件、窗口加载去重与常规校验授权文档；排除IDE、美术/字体/图集、生成器、Packages和ProjectSettings。本地提交，不推送，保留原3份.idea暂存。
- 本项目PID11936 ready/stopped、codeLoadCount46；编译查询up_to_date、failed=false/errors=[]/compilationFailed=false。提交前实际执行MechStorm.Presentation.Tests，117/117逐项Passed、0失败/跳过/不确定、1.89秒，覆盖最终配置拆分与防御精简版本。未重跑Battle/Config或Play，不把历史Play证据视为本轮重跑，也不标记T1.11完成。
- 暂存手写C#/Markdown空白检查通过；完整检查报告33处Unity生成的Prefab/meta空字段尾空格，按资源维护约束保留，不手改序列化文件或GUID。完整暂存路径与差异已审查，提交时显式排除原3份.idea。
- 下一任务按既定顺序先核对T1.4准备页、T1.7棋盘操作和T1.9行动面板的实际缺口，再按边界补齐与验证；不提前开发地形寻路或虚构尚未接入的角色指令。

### 删除窗口资源重复预检查（2026-11-07）

- 按用户反馈删除ProcedureBattle.ShowWindowAsync中的CheckLocationValid及WindowAttribute反射/地址解析，窗口资源交由TE解析、加载和诊断。8处调用继续只传取消令牌；保留外部取消及IsLoadDone检查，因为TE等待超时可能返回未完成窗口。错误信息使用typeof(T).Name，不重新推导地址；场景资源地址检查不变，不修改框架或窗口声明。本决定覆盖下方helper自行解析和预检查窗口地址的做法。
- 本项目PID11936由codeLoadCount45自动导入至46；显式recompile返回up_to_date，最终recompile_status为up_to_date、failed=false/errors=[]/compilationFailed=false，Editor ready/stopped、无编译/域重载。不冒称显式命令触发新编译。本轮仅删除重复检查，未运行测试或Play，不代表窗口失败/超时运行注入验收；静态核对及空白检查通过，未保存资源或提交推送。

### 窗口调用简化与常规校验授权（2026-11-07）

- 用户批准移除ProcedureBattle.ShowWindowAsync的资源地址参数，8处窗口调用只传取消令牌；helper按TE现有规则优先取WindowAttribute.Location，未指定则取typeof(T).Name。地址检查与实际UI加载遵循同一规则，保留取消及IsLoadDone检查，不改框架、窗口声明或资源。
- 用户明确长期开放任务相关静态检查、刷新/编译、EditMode/PlayMode测试及短暂运行验证（含进出Play Mode），无需逐次确认；AGENTS、项目CLI技能及操作规程同步。不自动全量回归、不接管用户已开始的运行/测试；构建、安装更新、破坏性操作、场景/Prefab/资源/设置持久化保存仍需单独授权，不自动启动/关闭Editor、不预埋延迟任务。覆盖此前必须逐次申请测试/Play的执行边界，不改写历史未运行事实。
- 本项目PID11936显式编译compiling→completed、failed=false/errors=[]/compilationFailed=false，codeLoadCount44→45；最终ready/stopped，无编译/域重载。8处调用与框架地址规则静态核对、diff-check通过（CLI文档仅Git行尾转换提示）。本次为参数去重及授权文档修改，未新增测试、未运行测试/Play，不以开放权限冒称已验收窗口运行流程；未保存场景/资源/设置或提交推送。

### 镜头恢复统一Update驱动（2026-11-07，覆盖下方LateUpdate方案）

- 用户重新评估后批准采用更简单的Update顺序：ProcedureBattle.OnUpdate先执行UpdateBattleFlow（输入、战斗操作、焦点目标同步），随后统一TickCamera；镜头更新在阶段函数外，Preparation/Starting/TurnTransition/Result或Playing内提前返回都不会阻断已接受缓动。加载期间Runtime为空则不推进，导航切换仍先返回；Runtime保持先更新镜头再刷新血条朝向。
- 删除镜头专用Action字段、注册方法、每帧身份判断、自移除及Dispose解绑，不新增组件或全局单例。保留不可取消的场景加载进度IsCurrent判断，拖拽即时ApplyPose和输入门控不变。当前不逐帧追踪角色Transform、没有行走动画，不为未来更新顺序需求保留额外生命周期机制。
- 本项目PID11936预检ready/stopped；显式编译compiling→completed、failed=false/errors=[]/compilationFailed=false，codeLoadCount42→43，最终ready/stopped且无编译/域重载。源码空白检查、镜头单一推进入口及加载身份隔离保留核对通过。本轮未运行测试/Play，不宣称阶段或重战运行验收；未保存场景/Prefab/设置、提交推送。

### 镜头缓动接入TE LateUpdate（2026-11-07，历史实现，已由上方Update方案替代）

- 用户批准复用TE回调，不新增MonoBehaviour、全局单例或ModuleSystem生命周期。Procedure每次进入注册本场独立委托，Update保留输入/战斗操作/目标同步，LateUpdate调用Runtime.TickCamera，先推进镜头、再刷新血条朝向；菜单/提示等门控仍只拒绝新输入，已接受过渡继续完成。拖拽即时ApplyPose及原有输入后血条刷新保持，不宣称所有相机写入均已迁入LateUpdate。
- 正常离场、撤退及重战统一在Dispose先使整场身份失效并解绑，再取消和释放Runtime。TE工具入口及驱动内部均延迟注册、解绑立即生效；每场委托捕获整场身份，旧注册晚到时首次回调自移除且不访问新Runtime，避免累积推进。初始化期间Runtime为空是合法状态，不新增内部存活标记或异常恢复。
- CLI首次实例发现超时，后续只读发现成功；绑定本项目PID11936，预检ready/stopped。显式recompile返回compiling，最终completed、failed=false/errors=[]/compilationFailed=false，codeLoadCount41→42；最终ready/stopped，无编译/域重载。源码空白检查及唯一推进入口核对通过，未运行测试或Play，晚到注册/重战等时序仅静态核对，不冒称运行验收；未保存场景/Prefab/设置或提交推送。

### 镜头配置与逻辑分离（2026-11-07）

- 用户批准轻量方案：Presentation新增普通可序列化BattleCameraSettings，收拢8项调参数据；Bindings仅保存一个CameraSettings分组。控制器构造改为相机/坐标转换/配置/边界4项，不再保存5个重复配置字段，焦点、角度、距离与插值进度仍为本场状态。配置仅提供读属性，镜头操作不回写配置。
- Runtime装配时统一调用CameraSettings.Validate一次；控制器和输入读取器不重复验证，后者只接收所需拖拽阈值。焦点边界继续按实际棋盘派生，不放进可编辑配置。不引入SO资产、配置管理器、热加载、Luban或Cinemachine。
- Assets旧8项镜头字段序列化搜索无结果，场景当前使用源码默认值，默认0°/45°/10/0.25秒/6～18/步长1/阈值8原样保留；未保存/手改场景或Prefab，不添加旧字段兼容链。新增源码及测试meta均由Unity生成。
- 原22项配置校验测试迁到BattleCameraSettingsTests，不减少正常功能覆盖；新增默认配置序列化往返和镜头操作不回写配置2项，表现层源码预期117项。本轮未获新的测试/Play授权，未执行，不以旧122项证据代表重构版。
- 本项目PID11936由codeLoadCount32自动导入至33；显式recompile与recompile_status均up_to_date，failed=false/errors=[]/compilationFailed=false，Editor ready/stopped、无编译/域重载。不冒称该显式请求触发了新编译。旧属性/构造引用搜索、源码空白检查通过，原3份.idea暂存保持，未提交推送。

### 镜头代码review：内部防御精简（2026-11-07）

- 开发者反馈镜头功能目前没有问题，并要求先去掉过度防御，再讨论配置与逻辑分离。此反馈计功能认可，不补写未提供的物理设备、UI/失焦逐项验收或T1.11结果；本轮不提交。
- BattleCameraController与BattleBoardInputReader信任Runtime装配的必需依赖，不重复判空；行动者、±1旋转和Unity滚轮值沿内部调用契约使用，不再逐次验证。棋盘焦点矩形由已验证的坐标/网格尺寸生成，移除下游重复合法性校验。Runtime.Tick移除已释放静默返回、InteractionController就绪判空及Presenter空条件调用，违约访问直接暴露。
- 保留Inspector调参边界校验、限幅、UI/阶段/视口/失焦与手势取消、射线不相交处理、释放时Unity对象存活检查和必要部分初始化清理。不是删除所有if/异常，也不为本轮顺手重构Runtime其他职责。
- 删除7个不再成立的防御专项用例（滚轮非有限值2、非法旋转1、派生边界4），正常功能测试保持，表现测试源码预期115项。本项目PID11936显式编译compiling→completed、failed=false/errors=[]/compilationFailed=false；源码空白检查通过，场景无Git差异、原3份.idea暂存保持。本轮无测试/Play新授权，未运行，精简前122项通过不当作本轮重跑证据。
- 配置拆分仅评估：区分调参数据、场景依赖/派生边界、运行状态，优先轻量参数对象；SO用于真实多场景共享预设需求，暂不引入Cinemachine或Luban相机配置。尚未执行配置重构或场景迁移，待开发者决定。

### T1.13.1 左键拖拽与有限平移（2026-11-07，实现与限定自动化通过，物理手感待验收）

- 用户确认左键按住移动超过8像素即进入拖拽，无额外长按时间；焦点限制在棋盘世界矩形内，不要求整个画面不露出棋盘。阈值为BattleSceneBindings.CameraDragThreshold可调参数，边界由棋盘原点、格子尺寸和宽高自动构建。允许本轮编译、相关测试及限定Play验证。
- BattleBoardInputReader在按下时只记录候选点击，未超过阈值的松开才射线提交；一旦拖拽，即使回到起点也不补发点击，松开当帧首次越阈值同样不点击。UI起手/进入UI、离开相机视口、失焦/文本输入/菜单/设置门控及阶段退出取消手势，恢复输入必须重新按下。普通棋盘点击由按下改为松开，这是避免先移动后撤销的必要交互变更。
- 镜头按前后屏幕点射线与棋盘平面交点差直接跟手平移，无惯性；焦点限幅不改变俯角、缩放及已接受旋转目标。平移接管当前焦点，旋转/缩放缓动继续；同一行动者未移动不拉回，换人/移动后按原规则缓动居中。职责仍为Presentation输入/镜头、Runtime装配、Procedure门控，纯Battle、Luban及UI资源未改。
- 实际编译compiling→completed、failed=false/errors=[]/compilationFailed=false；域重载时一次短暂连接不可达，仅查询恢复、未重发编译。首轮122项中2项极远边界测试射线起点越过平面导致失败，改用俯视投影构造测试后重新编译，生产代码未因测试失败变更。最终MechStorm.Presentation.Tests 122/122逐项Passed、0失败/跳过/不确定，4.74秒；镜头55项、输入12项，本轮新增24项。未重跑Battle/Config全套。
- 真实Play经开始/出战/准备按钮进入Playing，调用手势入口验证按下不提交、拖拽即时改变焦点、松开不点击、同一角色不拉回；8方位×6/10/18距离保持轨道及拖拽互斥，四向反复平移均不越界，不改站位/耐久/AP/日志/选择。UI blocked参数起手/移入取消、Runtime禁用输入取消、真实菜单门控通过；这不是物理UI悬停验证。真实换人后居中，松开射线命中正确角色；合法移动后居中保留18距离。菜单重战默认10/方向0，旧按下不残留，新首行动者居中；撤退回ProcedureMain且单位根0。换人/移动依正常规则产生日志，不将末尾日志当作拖拽副作用。
- 正常退出Play后Editor ready/stopped、无编译/域重载、codeLoadCount30；main.unity isDirty=false/rootCount3。同Console session cursor2500→2753无新增Error/Exception、无丢弃/重置，既有字体/I2警告未处理。未保存场景/Prefab/设置、直接修改战斗数值、构建、安装更新、提交推送；新增测试meta由Unity生成。
- 尚未覆盖物理鼠标/滚轮/失焦/UI悬停、设置/结果独立实操、多分辨率及视觉手感；8方位射线/高亮/目标确认完整流程和长期循环仍归T1.11。当前脚本通过不能替代开发者手感验收，T1.13.1/.2保持完整验收未完成。

### T1.13.2 平滑滚轮缩放（2026-11-07，实现与限定自动化通过，物理输入待验收）

- 用户确认本轮先缩放、后拖拽，并授权编译、相关测试及限定Play验证。向上拉近/向下拉远，距离6～18、初始10、每格1，默认0.25秒SmoothStep，围绕当前焦点而非鼠标位置；初始距离、上下限、步长、时长均在BattleSceneBindings配置。固定俯角，旋转/角色居中保留缩放目标，连续输入从当前插值状态接续，已到目标边界或零输入不重启过渡。
- Presentation仅维护距离插值与限幅；Runtime复用即时GraphicRaycaster检测阻止UI下滚轮穿透，Procedure读取mouseScrollDelta并沿用Playing/HUD、菜单/设置、应用焦点和文本输入门控。已接受过渡继续完成，重战新建初始距离。未改Battle规则、配置数据、Prefab、场景、meta或设置，未实现拖拽。
- 本项目PID11936显式编译compiling→completed，failed=false、errors=[]、compilationFailed=false。实际执行MechStorm.Presentation.Tests：98/98逐项Passed，0失败/跳过/不确定，5.09秒；其中43项镜头（此前26项缓动/旋转/居中及17项缩放），覆盖中间帧、连续输入、限幅、不变焦点/俯角、组合旋转/换人、非法参数及Dispose恢复。未重跑Battle/Config或全项目测试。
- 真实Play经开始/出战/准备按钮进入：Preparation/Starting拒绝缩放，Playing输入入口9/10、6/18边界、焦点居中、不改战斗站位/耐久/AP/日志，缩放与真实旋转按钮组合、换人保留距离和菜单拒绝均通过。续验真实重战回Preparation，默认距离10/方向0；确认出战后真实待机形成阵营交接，待提示同帧及TurnTransition拒绝缩放；撤退回ProcedureMain，BattleCombatUnits根0。
- 临时脚本首次未等待菜单按钮可交互即查找失败，随后观察到Play已停止，未推断原因；用户再次明确选择继续剩余验证后重新进入。续验重战和撤退已执行，末尾脚本误读已卸载战斗场景的旧Camera而报MissingReference，随后只读确认返回主界面/根0，不重放动作。运行时原位姿恢复由EditMode覆盖，不把卸载后读取失败冒称Play恢复断言通过。
- 最终Editor ready、Play stopped、无编译/域重载、codeLoadCount26；main.unity isDirty=false/rootCount3。同Console session cursor1994→2373无新增Error/Exception，无丢弃/重置；保留历史错误及既有字体/I2警告。未保存场景/设置，未构建、安装更新、提交推送，原3份.idea暂存保持。
- 物理滚轮、鼠标悬停UI、应用焦点/文本框实际切换、设置窗口独立门控、Result缩放、多分辨率视觉手感，以及8方位/多级缩放/未来平移后的完整点击与高亮回归未执行；UI与部分门控目前仅有代码核对，不将脚本直接调用输入入口视为物理设备验收，T1.13.2完整验收及T1.11仍未完成。

### T1.8 镜头缓动反馈修正（2026-11-07，当时编译通过；后续运行证据见上方T1.13.2）

- 用户明确要求镜头不能硬切，必须缓动。旋转与首次/换人/移动居中改为SmoothStep缓入缓出，默认0.25秒，由BattleSceneBindings.CameraTransitionDuration配置。旋转插值观察方位和焦点，沿圆弧保持距离，不用世界坐标直线插值切穿轨道；目标角保留累计方向，连续操作从当前插值状态接续，无即时跳转或0°跨界反转。
- 镜头使用Procedure帧更新的unscaledDeltaTime推进，无协程、异步任务或额外取消源；阶段继续拒绝新的旋转输入，已接受的过渡可完成，血条随每帧相机朝向刷新；离场仍按所有者释放立即恢复原相机位姿。不改战斗规则、Luban数据、Prefab、场景、meta或设置。
- 原镜头用例调整为推进过渡后检查终点，补充中间帧缓入、轨道距离、换人平移、连续输入无跳变及过渡时长非法值，共26项镜头测试源码。未获本轮测试/Play授权，因此未执行，之前73项和Play通过不作为缓动版证据。
- 本项目PID11936预检ready、Play stopped；本轮显式recompile返回compiling，最终completed、failed=false、errors=[]、compilationFailed=false。静态调用点和源码空白检查通过；未提交推送，物理键鼠、缓动视觉手感和完整回归仍待验收。

### T1.8 八档镜头与行动者居中（2026-11-07，硬切版本自动化范围通过，后由缓动版本替换）

- 开发者确认HUD按钮+Q/E旋转、每次角色移动后重新居中，允许本轮编译、专项测试和Play验证；另明确允许CLI仅向BattleHUDUI.prefab新增左右旋转按钮并保存该Prefab，临时脚本读取状态、触发真实按钮及既有棋盘点击入口。不保存场景/设置，不直接改耐久/AP/胜负，不构建、安装更新、提交推送。
- Presentation新增BattleCameraController，8档、每档45°、正反循环；BattleSceneBindings提供初始方位0°、俯角45°、距离10的可调表现参数。Runtime装配镜头，在行动者身份或格子位置变化时居中，保持方向和距离；无变化不每帧强制回中，选敌不改焦点，释放恢复原场景相机位姿。Battle核心及Luban数据未改。
- HUD顶部新增左右旋转按钮，手写BindMemberProperty补充绑定、RegisterEvent注册、销毁解绑，不手改Gen。Procedure统一处理HUD意图和Q/E，沿用Playing及回合提示门控，菜单/设置、结算与离场拒绝旋转；键盘另检查应用焦点及InputField/TMP_InputField占用。未加入拖拽、缩放、俯角输入或演出。
- 初次自动导入时Camera命名空间遮蔽UnityEngine.Camera造成5条CS0118，改为Cameras命名空间解决。显式编译最终completed、failed=false、errors=[]、compilationFailed=false；新增meta均由Unity正常生成，未手改GUID。首次16项镜头专项Passed，补充移动/回退及配置俯角距离后执行全部MechStorm.Presentation.Tests，73/73逐项Passed（含18项镜头），0失败/跳过/不确定，5.58秒；未重跑Battle/Config全套。
- 本项目PID11936真实Play：准备/Starting拒绝旋转；真实HUD按钮完成双向8档循环且不改位置/耐久/AP/日志；8方位模型投影射线和旋转按钮GraphicRaycaster命中通过。移动后、同阵营手动换人、待机自动换人、阵营交接后居中均通过，保留方向；同帧待提示、TurnTransition和菜单拒绝旋转。
- 后续真实合法移动/普攻击破我方形成失败Result，验证选敌焦点不变、旋转保留目标、世界血条与相机同向、结算拒绝旋转。菜单重战及结果再战均创建初始方向的新镜头，结果再战第1回合空日志、首行动者居中；撤退后单位根0、相机恢复原位姿。
- 临时验证脚本先后因UniTask脚本await语法、错误使用Overlay坐标、把落地中心射线当模型中心射线、回合提示后未等待默认选中而中断；均检查状态后仅修正脚本续验，不直接修改战斗值，不重放已提交行动。Console保留初次命名空间编译错误；同session cursor1319→1725无新增Error/Exception、无丢弃/重置，不宣称历史日志零错误。
- 最终Editor ready、Play stopped、无编译/域重载、codeLoadCount20；main.unity isDirty=false/rootCount3，场景Git无差异。源码空白检查通过，Prefab差异仅新增控件及根子节点引用；原3份.idea暂存保持。未截图，未模拟物理Q/E或物理鼠标点击，未覆盖输入焦点实际切换、多分辨率视觉手感、高亮视觉逐档验收或Player；这些与T1.11完整回归不标完成。

### Luban变更本地提交整理（2026-11-07）

- 用户要求提交当前Luban相关代码及对应文档，仅本地提交、不推送。范围包含Schema兼容修正、流程验收工作簿、自定义懒加载模板、生成C#/bytes及meta、ConfigSystem、战斗装配、旧SO清理、专项测试和场景旧引用清理，连同配置README、架构、配置规范及本进度文档。
- 排除IDE、美术/字体/图集、生成器设置、Packages/ProjectSettings和临时验证缓存，原3份.idea暂存保持。提交前XML/工作簿包内XML/asmdef结构及78份生成C#/14份bytes配对检查通过。
- 沿用最近合并ConfigSystem后的Unity编译结果；310项测试及短暂Play属于合并前清理阶段的已记录证据，本次提交整理不重跑测试/Play、不改变玩法或配置数据。
- 本批原始差异247个路径（含生成产物和meta）；暂存范围已核对，手写代码/文档无空白错误。全量diff-check报告的524处空白提示均来自Luban生成代码及Unity meta，按生成产物维护约束保留，不手工重写生成文件。

### ConfigSystem加载逻辑合并（2026-11-07）

- 按用户要求将ConfigTableLoader.Create合并为ConfigSystem.CreateTables，删除独立ConfigTableLoader脚本及配对meta；ConfigSystem统一负责Tables创建、字节校验及TE资源读取/释放。同步按表懒加载、失败语义与finally配对UnloadAsset保持不变，不增加释放状态防御。
- 专项测试调用迁至ConfigSystem.CreateTables，并通过Unity AssetDatabase将测试文件配对重命名为ConfigSystemTests.cs，原GUID保持。Assets中ConfigTableLoader引用已无残留；不改数据、生成模板、场景或玩法。
- Unity已自动刷新编译，codeLoadCount由16增至17；显式recompile及最终status为up_to_date、failed=false、errors=[]、compilationFailed=false，Editor ready、Play Mode stopped、无编译/域重载。本轮未运行测试或Play Mode，上一轮310项通过不是本轮重跑结果。未提交推送，其他用户改动保持。

### 旧SO战斗配置清理（2026-11-07，通过）

- 用户确认移除旧SO链路并授权编译、相关EditMode及短暂进出战斗验证。通过Unity AssetDatabase删除BattleScenarioConfig.asset、4份SO生产源码（Config/Builder/Validator/ValidationResult）和4份旧测试源码，资源及meta配对删除，未手改meta/GUID。Runtime移除SO重载和BuildLegacyScenario，Bindings移除旧字段与属性；BattleScenarioBuildResult继续服务Luban与Runtime，纯Battle未改。
- 通过Editor仅保存Battle/Test场景清除旧序列化字段；Battle仅该字段删除，Test额外有Editor字段顺序整理及4行空白规范化，无其他值变化。Assets全量旧类型、字段及SO GUID搜索无残留。覆盖此前“保留SO供历史/测试”的决定，不保留兼容或回退链路；历史验收事实不改写。
- 将完整对局结束后重新构建的回归迁至Luban测试，真实规则执行移动、普攻、技能并在第3回合TeamA获胜，再从同一Tables构建全满、初始站位、第1回合、空日志的新Session；加强全单位Data/Runtime/技能对象隔离断言。移除14个SO专项用例、增加1个Luban闭环用例，总数由323变310，不削减纯Battle用例。
- Unity自动刷新完成新源码编译，新测试实际可发现；随后显式recompile与status均up_to_date、failed=false、errors=[]、compilationFailed=false，不冒称该请求强制重编。实际MechStorm EditMode completed，310/310逐项Passed，0失败/跳过/不确定，3.21秒（Battle232、Presentation55、Config23）；8项Pipeline不属本轮。
- 本项目PID11936实际Play：启动ConfigSystem._tables为空；真实开始/出战按钮进入Preparation后Tables创建、4单位/4部署、配置资源SpawnCount非零项0；准备菜单撤退回ProcedureMain，BattleCombatUnits根0。正常退出后ready、Play Mode stopped、无编译/域重载、codeLoadCount15，main.unity isDirty=false/rootCount3。Console同session cursor1126→1182无Error/Exception、无丢弃/重置，保留33条既有字体/I2等Warn。不将EditMode完整对局视为真实UI胜负闭环重跑，不覆盖Player/物理鼠标/镜头/T1.11全回归。
- 配置README和架构职责表同步当前唯一Luban链路及懒加载决策；未改配置数据/生成产物、玩法、用户其他资源/设置、外部已修改的ConfigSystem，未提交推送，原3份.idea暂存保持。

### ConfigSystem防御精简（2026-11-07）

- 按用户要求删除`_released`、`ThrowIfReleased`及重复释放状态检查，`Tables`恢复简单懒加载属性。信任GameApp先停止业务、Singleton基类释放并清除静态实例的生命周期契约，不为违约持有旧引用增加守卫。
- 保留资源加载失败检查及`finally`配对`UnloadAsset`；同步按表加载、缓存和生成Tables的失败语义不变，不改数据、玩法或场景。
- 本轮实际Unity编译completed、failed=false、errors=[]、compilationFailed=false；Editor最终ready、Play Mode stopped、无编译/域重载，codeLoadCount=12。本轮未运行测试或Play Mode，不沿用上一任务授权；无提交推送，原暂存保持。
- 补记上一轮懒加载已完成的验证：323/323 MechStorm EditMode Passed，0失败/跳过/不确定；真实Play验证启动时`_tables`为空、进入战斗后创建Tables并装配4单位、配置资源SpawnCount为0，正常退出且main.unity未脏，Console cursor853→1121无新增Error/Exception。单表加载粒度由专项测试覆盖，未在懒加载版本重跑胜负全闭环；此为上一轮证据，不代表本轮重新执行。

### T1.12 Luban战斗运行接入（2026-11-07，流程验收通过）

- 用户要求继续把Luban加载到战斗并跑完验收，明确允许本任务全部资源读写，并允许数据缺失/不正确时自主处理以优先跑通。此授权覆盖此前“不补占位数据、保留SO正式入口”的本轮限制；不代表授权安装更新、提交推送或扩展完整新机制。
- 在既有工作簿追加45条流程验收数据，当前14表71行：4部署、4机师、16部件、4装配、4武器挂载、4武器、4技能池关联、4携带关联和1技能；验收实体ID9001～9004，部件90010段，技能9001“验收强击”。原10条复杂/普攻技能保留，复杂技能不配入本场。名称/说明标注流程验收，不伪装为正式角色数值。标准gen_code_bin_to_project.bat导出退出0，通过Luban范围/枚举/外键校验，仅9份bytes数据变化，生成C#和Schema结构未改。
- GameLogic新增LubanBattleScenarioBuilder，按Scenario和spawnOrder转换为纯Battle的独立Session、单位和AbilityDefinition。校验2v2、单位ID/顺序/站位、部件位置/机型、驾驶资格、挂载与武器许可、技能池和栏位等；不支持的技能组合、次数/持续修正、PP、非满AP恢复、环形范围、有限弹药、连击、命中/暴击/重量、非零部件火力/闪避等显式拒绝。缺失必需引用直接失败，不发布半成品，不回退SO或伪装成功。
- BattleRuntime新增已构建对局入口，保留SO构造供原测试；ProcedureBattle正式使用ConfigSystem已预加载的Tables构建Scenario 1。Battle仍不引用Luban/GameProto/Unity。BattleSceneBindings仅校验表现引用，不再要求SO；旧SO字段/资源/场景引用保留用于历史对照，未手改场景YAML或meta/GUID。
- 本轮不是旧SO数值等价迁移：保留15×15、4台站位、耐久200/150/200/300、AP9/10/8/9；移动按已有机型为4/3/3/4（旧5/4/5/5），普攻100/100/500/500但统一菱形1～3、消耗1AP；每台仅“验收强击”3AP、1.5倍唯一武器伤害。当前以躯干耐久投影整机，其他部位只校验装配而不独立结算；机师六属性、驾驶等级倍率、品质/大类等未接入公式。分类Tag仅校验可映射形态，不表示已经实现Duel反击/触发链或飞行系统。技能/武器射程必须相同，避免现有TargetFirst武器射程语义造成误投影。正式策划数据和完整组合执行仍由后续Sprint承担。
- 实际Unity编译通过；首轮新增测试因Vector2Int歧义和IReadOnlyList写API误用失败，修正别名/测试集合转换后completed、failed=false、errors=[]、compilationFailed=false。首次317项MechStorm EditMode全部Passed（Battle232/Presentation69/Config16），0失败/跳过/不确定，4.04秒。随后补齐站位/缺引用/真实规则扣耐久AP隔离测试，最终结果见本节后续验证记录；Pipeline8不属本轮，不将发现数当作执行数。
- 本项目PID11936真实Play Mode：StartUI开始→MainUI出战→Preparation正确显示“流程验收”四机师，读到Luban移动力/攻击/资源值；准备确认后经目标与阵营提示进入Playing。移动/选敌走现有Controller点击入口，普攻、验收强击、待机与导航均走真实按钮事件，不直接改耐久/AP/胜负；敌方由脚本操作，不代表AI或物理鼠标/遮挡/焦点验收。
- 最终补充4项坏站位（边界/重叠）、缺机师引用、经真实规则扣耐久/AP后重建隔离测试，实际321/321通过，逐项Passed、0失败/跳过/不确定、4.19秒（Battle232、Presentation69、Config20）。本地结果Temp/pipeline_test_status.json；补测前编译completed/failed=false/errors=[]/compilationFailed=false。生产代码未因补测试再变化，无需重复Play Mode闭环。
- 收尾再次核对Editor ready、Play Mode stopped、无编译/域重载、codeLoadCount=8；main.unity仍isDirty=false/rootCount=3，追加Console至cursor853无Error/Exception、无丢弃/重置。限定差异git diff --check退出0；纯Battle中无GameConfig/Luban/UnityEngine引用，新增meta均由Editor生成；原暂存仍仅3份.idea。正式进度及配置README已同步，当前任务工作台重置。
- 随后按用户选择切换为TE模板式同步按表懒加载：新增GameConfig自定义`tables.sbn`并让标准导表脚本传入`--customTemplateDir`；删除启动阶段`InitializeAsync`门控，`ConfigSystem.Tables`首次访问时创建懒加载Tables，单表访问通过`GameModule.Resource.LoadAsset<TextAsset>`同步读取并立即`UnloadAsset`。生成Tables在单表解析/ResolveRef失败后整体失效，防止半成品继续使用。此处覆盖此前本节和T1.12.2中“启动异步预加载全部表”的加载策略描述，旧Play Mode数据仍是切换前的历史验收；懒加载专项已完成，结果见上方补记。
- 胜利局第3回合TeamA胜，HP200/150/0/0、AP6/7/8/9，18条行动日志。统计真实显示艾达300伤害/0杀、洛莎200伤害/2杀，敌方承伤200+300；普攻对剩余50耐久的过量部分未计入，合计实际伤害500。统计返回结果，再点胜利背景回Main，再次出战为全满、第1回合、空日志的新Runtime。
- 失败局第1回合敌方两次合法普攻击破我方，显示“作战失败”，敌方AP7/8；失败页再战创建独立Runtime/Session，满耐久/AP、第1回合、空日志且单位根仅1个。准备页菜单撤退回Main后单位根0。配置Tables重复初始化对象相同，最终配置缓存项已自然回收为0，无在用引用；旧检查脚本错误要求必须始终保留14缓存项，调整为只读核对后确认不是资源泄漏。临时统计脚本一次ReferenceEquals未限定编译失败后修正，均未重放已执行动作。
- Play Mode已正常退出；Editor ready、compiling=false、domainReloadInProgress=false、codeLoadCount=7、compilationFailed=false；main.unity恢复isDirty=false/rootCount=3。相同Console session cursor522→851无丢弃/重置，49条Log、280条既有字体/I2等Warn，0新增Error/Exception。不宣称历史Console零错误，未覆盖Player/真机、完整新机制、物理鼠标射线/镜头或长循环异常注入；HUD原有占位和禁用指令保持，T1.11不标完成。未保存用户场景/设置、安装更新、提交推送，三份.idea暂存和无关用户改动保持。

### T1.12.2 异步配置加载（2026-11-07，通过；保留SO战斗）

- 用户进一步确认采用启动阶段显式预加载：异步读取全部配置并完成解析后才进入业务，业务同步查询内存中的Tables，不在属性访问时加载。当前不以微信小游戏5秒首屏为目标，不采用先进入场景、实际需要时才加载配置的按需方案；未来出现该目标时另行评估分组预加载/按需加载，不将同步属性懒加载等同于非阻塞首屏优化。现有实现符合此决定，无需改代码或重复运行验证。
- 用户选择先实现异步配置加载、保留SO，并批准本轮专项测试及短暂Play Mode验证。本轮不填缺失数据、不导表、不改变玩法或替换SO、不构建、安装更新、保存场景/设置、提交推送；不沿用此前单次运行授权扩大范围。
- 新增GameLogic/Config/ConfigTableLoader和ConfigSystem。先通过GameModule.Resource.LoadAssetAsync<TextAsset>逐份异步读取14份bytes，复制字节后finally配对UnloadAsset，再由生成Tables从内存反序列化/ResolveRef；检查缺失、空数据与尾部未消费字节，完成前不发布Tables。GameProto生成代码与Battle边界保持，不引入同步IO/同步懒加载或反射发现表。
- GameApp入口等待初始化成功后才RestartProcedure进入业务流程；失败原样传播至Forget，不回退、重试或自动返回。配置由既有SingletonSystem管理，释放时取消在途加载并清除Tables；缓存分支可能忽略取消，读取完成后检查取消且释放成功取得的资源，阻止迟到结果发布。重复初始化复用现有Tables，并发初始化显式拒绝。原SO战斗路径保持。
- 新增MechStorm.Config.Tests程序集及8项EditMode测试，实际全部通过（0失败/跳过/不确定，1.18秒）：14表读取与引用解析、等待异步读取、缺失/截断/尾部损坏数据、预取消、取消后迟到读取以及重复加载对象独立。初次编译因全局SourceGenerator需TEngine.Runtime引用失败，补齐后测试代码SetResult误用改为TrySetResult；最终实际编译completed、failed=false、errors=[]、compilationFailed=false。所有meta均由Editor正常生成。
- 本项目PID11936实际Play Mode验证：配置加载成功后处于ProcedureLogin；14表、10技能、15×15关卡、0出战关联，重复初始化对象相同。通过真实开始/出战按钮进入Preparation，SO仍构建4单位；实际验证释放后Tables不可访问、并发初始化拒绝、缓存加载中释放后取消且不发布、重新初始化成功。两次检查14份配置资源SpawnCount全部0（仅归还使用计数，不声称框架缓存立即物理卸载）。临时验证脚本一次内部类型引用编译失败、一次MainUI尚未就绪失败，调整只读反射与等待后通过，未改游戏状态或设置。
- 正常退出后Editor ready、compiling=false、domainReloadInProgress=false、Play Mode stopped、codeLoadCount=5；main.unity isDirty=false/rootCount=3。运行增量日志同session cursor470→513无丢弃/重置，无Error/Exception；I2 CSV、字体Underline缺失等既有警告保留。未重跑昨日301项全套，仅执行本轮8项专项；未覆盖独立Player/真机、真实缺失资源注入或启动中断全流程，缺失/损坏与迟到取消由专项测试覆盖，取消释放另有真实资源路径验证。
- T1.12.2加载范围通过不等于可装配战斗数据就绪。T1.12.1仍缺正式数据，T1.12.3/.4及T1.11完整回归保持未完成。配置README同步，规范同步模板冲突记录于.claude/memory/problem_2026-11-07.md。

### 现有SO战斗闭环实际运行（2026-11-06，自动化范围通过）

- 用户要求由AI运行整个流程，并明确批准本次直接CLI、临时界面读取/真实按钮事件脚本，以及现有Controller棋盘点击入口调用；不扩大通用白名单，不直接修改血量/AP/胜负，不保存场景或设置、不构建、安装更新、提交或推送。全程绑定本项目PID11936，不操作另一项目。
- 在真实Play Mode中通过StartUI开始按钮、MainUI出战按钮进入固定2人准备，显示艾达/洛莎与“全灭敌方单位”；确认后实际经过Starting、Playing和阵营TurnTransition，最终进入Result。棋盘移动/选敌调用既有点击处理入口，取消、技能选择、攻击确认与待机均触发真实Button事件。敌方同样由验证脚本操作，不代表自动AI验收；不等于物理鼠标射线、UI遮挡、焦点或动画视觉验收。
- 首场第3回合TeamA胜利，最终四台耐久200/150/0/0，AP5/6/8/9，17条行动日志（含验证时的规则拒绝记录）；镜心、虚无、苍穹斩、复仇均经原规则结算。统计四行显示艾达250伤害/0击杀、洛莎250伤害/2击杀、索妮亚承伤200、曜承伤300，实际伤害合计500，过量伤害未计入；统计返回结果页，再点击胜利背景回MainUI。
- 从MainUI再次进入，准备阶段断言第1回合、空日志、全员满耐久通过。第二场以合法移动及敌方普通攻击真实击败我方，第1回合显示“作战失败”；阵营提示实际读取到“敌方回合/01”。失败页“再战”重建独立Runtime，断言第1回合、空日志、全员满耐久且仅1个BattleCombatUnits根通过；准备页Esc打开菜单，菜单撤退回MainUI后该根数量为0。返回仍仅切ProcedureMain打开MainUI，不新增物理main场景回切。
- EditMode实际发现309项，按MechStorm名称筛选执行301项：Battle232项、Presentation69项，全部Passed，failed/skipped/inconclusive均0，耗时2.97秒；逐项终态核对，无零用例或全跳过。8项Pipeline测试不属本轮范围。覆盖Session、移动/攻击/技能/胜负、回合、统计、快照、SO构建与隔离、选择状态机及表现组件，不将纯逻辑测试替代真实界面验收。结果见本地忽略文件Temp/pipeline_test_status.json。
- 增量Console按同一session从cursor118读取至463，无丢弃/重置、无游戏业务Error或Exception。唯一新增Error来自AI误写未注册命令editor playmode stop，未执行退出；更正为editor.playmode stop后正常退出。临时脚本曾有编译、玩法路线和断言错误（攻击自动结束行动/额外日志、切阶段时序、私有结果随后被重置、Esc实际打开菜单），均先检查实际状态再续走，未重复已完成行动，也未改游戏代码。保留全部日志，不宣称Console零错误。
- 现存警告包括I2内置CSV缺失、EditorSimulateMode/热更入口标记，以及重复的SourceHanSansSC-Regular SDF-Static缺Underline字符；未在验证任务中擅自修复。HUD仍显示“战斗目标：待接入”“回合 — / 阵营 —”，部位耐久10000、等级70与交战预览仍为占位；菜单/结束阵营/回溯/威胁/倍速/自动等仍禁用。长时间循环、加载取消/异常注入、镜头及物理鼠标交互未验收，T1.11完整回归不标完成。
- 最终Editor ready、compiling=false、domainReloadInProgress=false、Play Mode stopped、compilationFailed=false；恢复Assets/Scenes/main.unity，isDirty=false、rootCount=3。仅新增Temp中的临时验证脚本和本条运行记录，不修改游戏逻辑/资源/设置或原3份.idea暂存。战斗仍读SO，本轮不代表Luban运行接入，T1.12.1完整数据与T1.12.2～.4状态保持。

### T1.12.1 首次导表与兼容性验证（2026-11-06，通过；完整出战数据待补）

- 用户授权继续主线，并明确选择导表、编译和配置读回校验；不补占位数据、不运行游戏或Play Mode、不构建或安装更新、不提交推送。使用开发者已构建的Luban提交029f714f935ba58d7e33530da87e6371ee3c519f与本机.NET8运行时，不更新工具。
- 首次导表因Schema的abstract属性不受支持退出1。核对工具源码确认有子类的父Bean自动视为抽象类型，移除Attack.WeaponUse及Skill.Condition/Effect/Activation的4处abstract属性，继承、多态和玩法内容保持；技能文档冲突记入.claude/memory/problem_2026-11-06.md。
- 随后导出成功，但离线编译发现模块与同名行Bean遮蔽导致CS0426。经用户明确批准，将4个行Bean改为SkillDefinition/MechDefinition/PilotDefinition/WeaponDefinition；模块、Tb表名、字段、ID、Excel和输出目录不变。仅修改Schema并由工具重生成，未手改生成代码或LubanLib。4个本轮生成的旧源码与Editor已生成的meta配对重命名，meta内容/GUID保持，不手写meta。
- 最终标准脚本完成Schema、14份工作簿读取、内置校验和cs-bin/bin输出，退出0；共78份C#、14份bytes。使用本机Roslyn、C#9和.NET10引用编译生成代码及项目原有4份LubanLib，退出0，无需更换运行库。
- 通过Temp/luban-validation/Readback.cs执行离线读回，121条断言通过，退出0：14表/26行、全缓冲消费、10个跨Sheet技能ID、枚举列表、空表/空列表、多态、关键费用/倍率/Tag、8方向各3格模板、固定Body，以及现有非空外键对象引用。此校验不等于战斗效果执行、YooAsset加载或空表未来数据的装配合法性验收。
- 初次doctor因服务不可达退出1；随后只读发现本项目PID11936已恢复可达，预检ready、Play Mode stopped。仅发送一次script recompile，返回compiling；最终recompile_status返回completed、failed=false、errors=[]、compilationFailed=false。Editor最终ready、compiling=false、domainReloadInProgress=false、Play Mode stopped，codeLoadCount由1增至2；未启动/关闭Editor。
- README与正式状态同步。完整出战关联仍为空，新模型与原型规则仍有差异，T1.12.1不能标为全部完成；下一步先确认正式出战数据及迁移验收边界，再推进异步加载和装配替换。原有资源/设置/IDE改动及3份.idea暂存保持。

### Pipeline弹窗感知与单元素截图（2026-11-05）

- 后续用户接受当前范围并授权将本版提交；本次仅本地提交Pipeline适配、相关测试与说明，不推送，不纳入原有资源、设置或IDE改动。沿用本节实际编译及8项测试结果，不重复运行Unity验证。
- 用户选择先补两项，不安装Input System、不启用Player服务、不移植Build Profiles/MPPM/Multiplayer Roles；授权本次相关测试、进入并退出Play Mode及截图保存工作区，不构建、不保存用户场景、不提交推送。游戏阶段及Luban状态保持。
- 开放capture editor_element/runtime_element，复用上游选择器、PNG路径与base64契约。2021通过Editor窗口或UIDocument面板像素裁剪，明确captureMode=panel_crop，不宣称独立元素渲染；保留背景、重叠内容和裁剪，不呈现滚动区外内容。6000.7+保留原生路径，旧版不引用PanelRenderer。临时渲染恢复RenderTexture/Camera/矩阵，不修改PanelSettings资产或移动节点。
- Windows旧版通过250ms后台轮询同Editor进程的模态窗口接入现有DialogStateTracker/busy gate，主线程阻塞时仍可感知。只限时读取标题、Static文本和Button标签，不读取输入框、不自动关闭用户弹窗。source=WindowsNative，level未知，状态使用最近空闲快照；短弹窗、文件选择器、自绘窗口、非Windows平台不保证覆盖，非新版引擎事件等价实现。
- 发现并修复复用窗口截图路径中的2021材质缺失：不再LoadRequired不存在的资源，缺失时按图形API执行Blit方向处理；明确复用已解析窗口实例，避免同类型窗口误选。新增PanelElementCapture及Assets/Tests/EditorMode/Pipeline测试程序集，meta全部由Unity正常刷新生成，不手写GUID。
- 精确绑定本项目PID26604，正常刷新触发实际编译并完成，failed=false、errors=[]、compilationFailed=false。首轮7项6过1失败（缺失材质日志），修复后7/7通过，补非对称图案及Play Mode后最终8/8通过，零失败/跳过；包括选择器、DPI/越界坐标、脱离面板、Editor与Runtime PNG尺寸/颜色/方向、状态恢复及真实阻塞弹窗后台观察/清除。仅自动关闭唯一标题的测试弹窗，截图保存在Temp/pipeline-screenshots。
- 最终Editor ready、compiling=false、domainReloadInProgress=false、Play Mode停止，main.unity仍isDirty=false、rootCount=3，测试对象/窗口已清理。独立Player、其他图形API、高DPI多屏及Unity6分支未实测；工具栏交互仍未专门验收，不扩大为全Pipeline或游戏回归通过。兼容说明、截图及连接文档同步限制。

### 按逻辑分批提交（2026-11-05）

- 用户授权分批提交并推送当前分支，范围包含Luban配置及相关架构文档，排除美术资源、项目设置、IDE文件、运行记录与构建缓存。
- 已提交924947f（Luban配置工程、工具脚本与装配边界）、bc31f8c（Unity CLI、Pipeline与依赖锁）、0ef809e（Unity工作流与单次审批）；本批补齐技能、操作规则及正式进度。原有三份.idea暂存保持，不纳入提交。
- 提交前6份Schema、14份工作簿包内XML和luban.conf静态解析通过；Pipeline JSON、CLI SHA-256及单文件大小检查通过。包内上游/Unity meta含既有空白提示，保留原内容，不做无关格式化；本次手写工作流/规则空白检查通过。未重新运行测试、游戏或构建，沿用此前16项隔离测试通过及CLI up_to_date结果；真实工具栏交互与首次Luban导表仍未验收。

### 解除默认编译与刷新限制（2026-11-05）

- 用户明确要求去掉“不自动编译或刷新”的默认约束。此后修改后可按需主动通过Unity CLI连接本项目已运行Editor执行正常刷新/导入、脚本编译与结果查询，无需逐次确认；本条覆盖此前仅限单次授权或禁止自动刷新/编译的历史规则，不改写历史执行事实。
- AGENTS、Unity CLI技能及操作规程同步；刷新/编译明确允许直接调用script recompile及recompile_status，无需先扩展Python包装白名单或预览审批。仍需项目/PID核对、空闲状态、串行执行及终态确认，不因超时重复发送。正常刷新可由Editor自动生成meta，仍禁止手写GUID。
- 测试、Play Mode、运行游戏、截图、构建、安装/更新、其他资源/设置写入及Editor启动/关闭的授权边界保持；不允许借此强制全量重新导入、清缓存或绕过其他审批。本轮仅修改规则文档，不再次请求Unity编译，不改包装脚本或游戏逻辑。
- 三份现行规则文档的权限与空白静态核对通过，AGENTS/正式进度git diff --check退出0；历史“未编译/未刷新”执行事实保留，由本节覆盖旧默认规则。

### Unity CLI脚本编译请求验证（2026-11-05）

- 用户明确选择“本次允许直接调用CLI”，授权一次script recompile及最终状态查询，包括命令自带资源数据库刷新/导入，不进入Play Mode、不构建、不运行测试；本次授权不改变默认操作/审批规则，也未扩展Python包装白名单。
- 绑定MechStorm项目与实时发现的PID26604，预检Editor ready、未编译/域重载、Play Mode停止，确认script recompile及recompile_status可用。只发送一次编译请求，退出0，返回up_to_date、No scripts needed recompilation。
- 随后script recompile_status退出0：status=up_to_date、failed=false、errors=[]、compilationFailed=false；editor status退出0：ready、compiling=false、domainReloadInProgress=false、playMode=stopped、codeLoadCount=3（本次前后未变）。本次刷新未触发新编译，不声称强制重编完成；当前Editor未报告脚本编译失败。未重放请求、强制清缓存或修改源码来触发编译。
- CLI可控制已运行Editor完成刷新/按需编译，无需开发者手动切回窗口；之前仅静态检查是遵守默认不自动编译边界，不是CLI不具备能力。工具栏按钮显示/点击和布局仍未实际验收，游戏阶段保持。

### Pipeline工具栏命名整理与审查（2026-11-05）

- 按用户要求将工具栏文件与类统一命名为PipelineToolbar，初始化/刷新引用和文档同步，删除类注释及刷新说明中多余的版本身份标签。后续命名按功能职责表达，不用兼容身份前后缀；真实版本条件与必要限制说明保留。本轮不修改无关上游历史迁移代码。
- 源码与Unity已生成的meta配对重命名，meta文本逐字保持，GUID不变，未重新生成或更改导入配置。改名前后源码对照确认差异仅名称/注释，服务启停、UI与生命周期逻辑不变。
- 修改后review完成：旧类名及路径无残留引用，新文件/类名/调用一致，工具栏源码无多余身份标签，条件编译与空白检查通过，git diff --check退出0。未发现本次重命名引入的逻辑问题；未主动刷新Unity、编译或运行测试，真实按钮/布局验收仍待开发者确认。游戏阶段保持，未提交或推送。

### Pipeline主工具栏2021.3适配（2026-11-05，源码完成，待Editor验收）

- 用户要求补齐旧版主工具栏，并明确兼容目标是尽量保留正常版本的大部分功能，优先旧版等价API或局部适配，不仅让包能编译；真正依赖新版引擎或缺失扩展包的能力仍明确限制，本轮不宣称全部命令验收。
- 新增包内Editor/PipelineToolbar.cs，在Unity6.3之前通过UnityEditor.Toolbar.m_Root挂入右侧UIElements区域。显示Pipeline Server、红绿状态及运行端口提示，点击共享原有菜单启停，现有启动/停止入口刷新状态。Unity6.3+保留原生MainToolbar注册；主进程才初始化，批处理跳过UI，不反向依赖Assets/Editor/ToolbarExtender，不改游戏逻辑、网络安全设置或包显示名。
- 旧版半秒检查布局及服务状态；工具栏重建时重新挂接，域重载/退出时移除控件和事件。内部接口缺失时给出一次警告，保留Window/Pipeline菜单与服务。未手写meta，等待Unity正常生成；具体布局、启停、菜单同步、重载无重复及现有工具栏共存待开发者验收。
- 核对本机2021.3 UIElements XML契约、源码预处理分支/空白、主进程判断、共享生命周期及事件解绑，静态检查通过，正式进度git diff --check退出0。未主动刷新Unity、编译、运行游戏/测试或构建，Unity6.3+分支也未实际编译验证；不能将静态检查视为Editor验收。
- 兼容说明同步本轮范围及此前已完成的真实CLI基础闭环，修正首次导入不可达的过时描述；检查预览导入、Runtime构建回调和Profiler保存的旧版等价路径保持。Build Profiles/MPPM的引擎或扩展前提保持，不伪造实现。无提交/推送，游戏阶段与Luban状态保持。

### Pipeline包显示名称精简（2026-11-05）

- 按用户要求，将Packages/com.unity.pipeline/package.json的displayName恢复为Unity Pipeline，不在编辑器显示兼容后缀；包ID、版本、依赖和兼容代码保持，兼容文档同步当前名称。JSON静态核对通过，未主动刷新Unity、编译或运行测试。本项覆盖初次安装时显示名标记兼容分支的历史状态。

### Unity工作流真实Editor闭环验证（2026-11-05）

- 用户要求继续验证。通过Python工作流运行doctor与scene list_open，真实Editor预检、项目/PID绑定、能力分页发现和场景查询均通过；Unity2021.3.45f2处于ready、未编译/域重载、Play Mode停止，main.unity无未保存修改。
- 生成仅打开/聚焦Console的静态预览，明确不会保存场景或修改资源；用户在展示预览后选择“确认，执行一次”。随后approve --high-risk成功，unity apply成功，执行结果为Executed menu item 'Window/General/Console'。核对报告只有一次mutating请求，退出0；存在与该预览哈希对应的审批消耗回执，未重复发送以测试重放。
- 执行后再次scene list_open，main.unity仍isDirty=false、rootCount=3；report命令重建报告退出0。doctor报告20261105T140800Z-02f7438e、首次查询20261105T140826Z-1dcd4ff1、预览20261105T140915Z-48fc4db8、审批20261105T141222Z-977525c2、执行20261105T141246Z-83b60a45、事后查询20261105T141351Z-2c84858c，均保存于已忽略的.codex/runs。
- 基础真实闭环已验收，无需修改工作流源码。资源删除/移动、构建设置和其他写入仍未真实执行验收；未进入Play Mode、刷新、编译、构建或运行游戏测试，未提交/推送。此前Python/端到端未验证的描述为历史状态，以本节及Python隔离测试结果为准。游戏阶段保持。

### Python3安装与工作流隔离测试（2026-11-05）

- 用户授权安装Python3至D:/ProgramFiles，使用Python官方3.14.10 x64完整安装包，安装到D:/ProgramFiles/Python3，当前用户安装。安装器33498520字节，SHA-256为92480239264744fe0386a1bd8275786fefa126e3129e56a68e22b52c73329965，与官方发布页一致，Authenticode签名Valid，发布者Python Software Foundation，安装退出0。
- 安装包含pip与开发所需标准组件，将Python和Scripts目录加入用户PATH；未改系统PATH，未安装Python Install Manager/launcher、Tcl/Tk、文档或标准库测试套件，未设置文件关联。新终端可用；原有进程需重启或刷新其环境。
- 绝对路径及刷新进程环境后的python --version均为3.14.10，64位；pip为26.2.2，ssl/venv导入通过。用户PATH首轮精确字符串比较因转义/末尾分隔符误报，第二次检查因PowerShell转义失败，改用字符码归一化后确认路径与命令解析通过，未追加重复PATH。
- 使用D:/ProgramFiles/Python3/python.exe -B执行.codex/tests的16项隔离测试，全部通过，退出0；workflow.py --help退出0。覆盖此前缺解释器的历史阻塞。未连接或操作Unity、未运行游戏测试；工作流的真实Editor预览/审批/写入端到端仍未验证，不凭隔离测试宣称通过。未提交或推送，游戏开发阶段保持。

### Unity CLI脚本包装与审批机制迁移（2026-11-05，源码落地；隔离测试见上节）

- 用户追加要求迁入workflow.py与脚本审批流程。本轮仅移植Unity专用入口及来源证据/审批核心，新增.codex/scripts/workflow.py、workflow_lib/core.py、unity.py、__init__.py和.codex/tests/test_workflow.py；未移植Luban/HTML领域动作或自动编译/测试门禁。
- 入口限定自身MechStorm项目，采用当前分组命令和Tools/UnityCLI/unity.exe，动态核对唯一实例/PID；查询与修改使用显式命令及参数白名单，不透传任意菜单/eval。修改支持asset delete、asset move、build set_settings及仅打开Console的菜单；均需预览、真实用户确认、单独高风险标记审批和一次执行。白名单来源为当前包实现契约，不表示真实写入已验收。
- 审批绑定磁盘工作区、参数、项目、PID和命令预览，一小时有效，发送写入前消耗且不自动重放；项目锁串行操作，JSON/Markdown脱敏报告与审批文件保存到.codex/runs，已新增本地忽略规则。技能与规程同步入口和未支持范围，原有不自动运行Unity验证约束不变。
- 定义16项隔离Python测试，覆盖审批篡改/过期/项目不匹配/工作区与输入变化/单次尝试/锁/超时/白名单/脱敏等。静态源码和空白检查、Git忽略规则检查通过；本机py不存在，python为Windows Store占位程序，测试启动返回9009（工具退出码49），测试未运行，不能标为通过。未安装Python、操作Unity或生成真实资源审批；脚本查询/审批/写入端到端均待可用Python3.11+后验证，任务保留阻塞状态。未提交/推送，游戏阶段不变。

### Unity CLI技能增量迁移（2026-11-05）

- 清点TEngine-Variant/UnityProject/.codex的四项技能、Python工作流、模板、13项行为评估场景与11份历史任务。开发者选择仅增量迁移Unity CLI技能和操作规程，不迁移完整工作流或覆盖其他技能。
- 新增.codex/skills/unity-cli/SKILL.md、references/operations.md及agents/openai.yaml，AGENTS增加显式读取导航；正文只维护一份，不复制到.factory或.claude，不改变现有TEngine规范来源。
- 适配本项目Tools/UnityCLI/unity.exe路径、已实测的分组命令、动态PID选择、Unity2021.3本地兼容边界；去除来源Python入口依赖和自动验证要求，保留本项目不自动刷新、编译、测试与更新的约束。没有引入脚本审批体系或迁移来源任务历史。
- 三份新增文件、两条相对链接、技能元数据、无未迁移脚本调用及空白静态检查通过；AGENTS/正式进度git diff --check通过。静态检查首次因执行环境不提供URL对象中断，改为路径段解析后通过，未修改Unity状态。未运行Unity、编译、游戏测试或安装工具，未提交/推送；原有技能和用户改动保持，游戏开发进度不变。

### Unity Pipeline 内嵌安装与2021.3适配（2026-11-05，基础Editor连接与操作通过）

- 用户授权先安装，不兼容时修改源码。官方CLI安装命令因Unity6最低版本门禁退出6，未通过伪造项目版本绕过；项目保持2021.3.45f2。
- 从Unity官方registry取得com.unity.pipeline 0.10.0-exp.1，原始包SHA-1为303cb578aa664fd6f4c220c3d85bb2ba6ca78d0b并核对通过。以Packages/com.unity.pipeline内嵌包落地，保留上游许可证与已有meta；显示名标注本地兼容分支，不修改Library/PackageCache或游戏业务逻辑。
- 兼容修改覆盖旧版对象查询、内存快照、材质与物理类型、构建API、Console计数、测试回调及分析接口；Unity6专属功能保留不可用状态。修正程序集引用，未安装Input System或改变输入模式。详情见Packages/com.unity.pipeline/Documentation~/MechStorm-2021-Compatibility.md。
- 最终落地源码使用Unity自带Roslyn、本机Unity程序集、项目.NET4.8引用及脚本宏做包级离线编译，Attributes、IlInterpreter、Runtime、Editor、CodeGen五项退出码均0。Cecil1.11.6已下载核对供离线检查；项目中的依赖解析仍由UPM首次导入完成，未手改manifest或锁文件。
- CLI pipeline editors退出0，识别MechStorm_Unity及包版本0.10.0-exp.1，但该项目Pipeline服务isReachable=false。另一项目的可达服务不计为本项目验收。尚未主动启动/刷新Unity、运行游戏、构建或执行游戏测试；首次Editor导入、实际程序集编译、IL后处理及CLI连接仍待验证，不能宣称全部功能已兼容。
- 保留上游回环绑定与认证机制；当前项目未设置ENABLE_RUNTIME_PIPELINE或ENABLE_RUNTIME_PIPELINE_DEV，本任务未开启Player服务。不暂存、提交或推送，保留用户原有改动；T1.12及游戏开发阶段不变。
- 首次实际导入出现ScriptInterpreter.cs的ILOpCode/MetadataReader等缺失。读取Editor.log与Bee实际响应文件，确认五个包内UnityPipeline DLL均未进入编译引用；上游DLL meta使用PluginImporter v3字典格式。经用户明确授权，将五份meta转换为2021支持的v2平台列表格式，保留全部GUID、宏约束和平台启用状态，未改DLL或解释器逻辑。使用实际Unity编译响应文件的临时副本补齐Metadata/Immutable/Unsafe三个依赖后，IlInterpreter编译退出0（首次只补两项因Unsafe缺失失败，补齐后通过）。此检查未执行Unity导入器，仍需开发者正常重新导入确认；此前宽引用离线编译未覆盖此类导入配置问题。UPM已解析Cecil1.11.6，实际Bee引用已出现其缓存路径。

- 后续开发者确认Console不再报错，并授权CLI操作验证。pipeline editors确认MechStorm PID26604服务可达；明确指定项目路径与PID，editor status返回ready、Unity2021.3.45f2、compiling=false、playMode=stopped；scene list_open返回Assets/Scenes/main.unity已加载且isDirty=false；editor invoke_menu --path Window/General/Console成功执行。上述CLI均退出0，基础连接、查询及菜单控制实测通过，覆盖前述服务不可达的历史状态；未进入Play Mode、刷新、保存场景、构建或运行测试，不代表所有命令及Player功能验收。

### 官方 Unity CLI 便携安装（2026-11-05）

- 按开发者指定的官方安装文档，先在系统临时目录下载 Windows x64 独立二进制，再迁移至 Unity 项目下 Tools/UnityCLI/unity.exe；未放入仓库上级 Tools，不影响现有 Luban 工具。
- 稳定版清单返回404，依官方脚本回退策略选择1.0.0-beta.16。文件44015536字节，SHA-256为a79f67dfe7e11d91b1b454f4b240b03210bc5e7689c78490c6fd03761eb86ab9，与官方清单一致；Authenticode签名Valid，签名者Unity Technologies SF。
- 临时目录及迁移后均执行--version/--help，退出码均为0；迁移后哈希一致，临时二进制已移出。只验证CLI自身，不代表Editor连接或项目运行通过。
- 采用便携单文件下载，未执行官方脚本的用户PATH、Hub安装记录或Agent技能安装步骤；验证进程关闭更新检查、崩溃上报、首次同意提示及身份后台服务，不写持久配置。不登录、不安装Editor/Pipeline包、不启动或刷新Unity、不编译或运行游戏测试，不暂存、提交或推送。
- 本项不推进游戏开发阶段：T1.12.1首次实际导表及最终验收、T1.12.2～.4和T1.11完整回归状态保持。

### Battle出战配置收敛（2026-11-02，静态完成，未导表）

- 用户确认只更新结构，保留Scenario 1的15×15棋盘，出战及装配关联留空，不生成测试角色、部件、武器或2v2占位数据。Deployment保留九字段，pilotId改引用Pilot.TbPilot，以mechLoadoutId引用Mech.TbMechLoadout，清空原四条部署。
- UnitSkill替代UnitAbility，字段deploymentId/skillId/slotOrder，list表以deploymentId+skillId联合索引；PilotSkill仍表达机师技能池，UnitSkill表达本场携带。Mech新增MechLoadoutWeapon及空工作簿，字段loadoutId/weaponMount/weaponId，以loadoutId+weaponMount联合索引。默认普攻继续由已装备武器按现有映射授予并绑定来源。
- 删除用户明确授权的Datas/Battle/Pilot.xlsx、Mech.xlsx、BasicAttack.xlsx、Ability.xlsx、UnitAbility.xlsx五份旧工作簿及对应定义，移除旧TargetRule。Battle当前仅Scenario/Deployment/UnitSkill三表；机兵域五表。全工程14张逻辑表、14份工作簿、26条数据。
- 新结构、三张空表的字段/顺序/类型/注释、联合索引、外键声明目标、包内XML、网格/冻结/缩放及Scenario数值静态通过。行数统计首次遗漏共享字符串表头解析而误计Pilot三行，修正只读统计后确认Pilot为0行、总数26；未改Pilot工作簿。README同步新结构与约束，原三份.idea索引内容保持。
- 新配置已脱离原七表等价基线，原型SO及战斗代码保持。当前没有完整出战数据，配置转换、四部位/武器/技能组合执行及差异验收待后续明确；不能据本批宣称T1.12.1最终验收或运行接入完成。未导表、生成、编译、测试、运行、刷新Unity、暂存、提交或推送。

### 艾达双刀技能补齐（2026-11-02，静态完成）

- 用户确认双刀合计倍率除以2，分别按每把武器计算。新增1006崩穹斩（4AP，左右各7500，Active+NonDuel）与1007辉断终焉（5AP，左右各12000，Active+Duel，固定Body）。1001闪霎明确2×0.85，保留左右各8500；Skill现共十条。
- 新增DirectionalAreaManualActivation及AreaPattern/GridOffset，崩穹斩使用相对施法者的八方向三格模板，覆盖四个正交横排与四个对角折角，SelectedAreaEnemies取得敌方目标；新增FixedPartAttackEffect表达辉断终焉固定躯干。字段注释保持简洁，瞄准、凝势及位移继续后置。
- Skill.xlsx增加方向范围攻击（73列）与固定部位攻击（27列），均数据第10行、冻结D10。原六个Sheet及样式包内容保持。十条技能字段树、多态、枚举、Tag、空列表、AP/倍率/固定部位及八方向模板静态通过；模板校验曾因PowerShell XML变量类型复用失败，修正后只读检查通过。
- README同步。仅配置层修改，首次Luban导表及战斗执行后续接入；未生成、编译、测试、刷新Unity或提交。本节覆盖下方倍率待确认状态。

### 艾达技能补充（2026-11-02，静态完成）

- 用户确认本批先配四个攻击技能和碎钢，随后选择崩穹斩/辉断终焉倍率待确认、先配置其余。保留1001闪霎，新增1004星坠闪与1005碎钢，Skill共八条。位移、额外资源效果与瞄准后置，基础发动费用保留；镜心、复辉、破势后续处理。
- 星坠闪：Command，3AP，固定菱形射程1～4的敌方单体，允许飞行；选用一把已装备刀剑，倍率12000，Active+NonDuel。新增FixedRangeManualActivation、EquippedWeaponUsable与Attack.SelectedWeapon表达技能射程和武器选择；本批略去落点校验、位移与瞄准。
- 碎钢：Passive/WhileGranted，AttackHasTag(Attack.Mode.Active)与TargetPartDurabilityAtLeast(5000)同时成立时Outgoing+1500，耐久检查受击前目标部位。新增三个Condition及一个Activation、一个WeaponUse子类型，沿用现有组合定义。
- Skill.xlsx增加“固定射程攻击”（23列、数据第10行、冻结D10）与“部位条件被动”（15列、数据第9行、冻结D9）；原四个Sheet及样式包内容保持。八条技能字段树、多态、枚举、Tag、空列表及新技能关键数值静态读回通过。README同步，Pilot与PilotSkill保持空表。
- 来源为开发者提供的艾达技能Wiki页；仅配置层修改，首次Luban导表及战斗执行仍待后续。未生成、编译、测试、刷新Unity或提交。

### 配表注释精简（2026-11-02）

- 精简六份XML Schema的类型/字段注释，以及八份Excel中的80个说明单元格，保留字段含义、倍率单位、阈值、填写方式和有效约束。字段、类型、索引、枚举值、数据、分组与样式保持。
- 射程注释同步开发者已确认的定义：Diamond采用曼哈顿距离，Ring采用切比雪夫距离，一圈含周围8格；README同步。各表结构与数据状态见下方对应章节，当前共17张逻辑表，Attack为内嵌Bean域。
- 本批仅注释和说明整理，静态对比结构、数据及样式；首次Luban导表仍待授权，战斗继续读取SO。

### 统一攻击定义与分类标识（2026-11-02，静态完成，未导表）

- 按开发者授权，只统一配置层基础结构。新增Defines/Attack.xml，内嵌Attack.Definition由classification、weapon、damageRate组成，不建立攻击分类Excel或独立攻击数据表；Skill.AttackEffect以非空有序attacks列表替换WeaponAttack、SourceWeaponAttack与旧AttackSegment。SourceWeapon使用提供能力的具体武器，MountedWeapon用weaponMount/weaponKind取得指定挂载武器；不改变现有单体Effect.target或activation.selection。
- 分类沿用GameplayTag，不新增攻击分类枚举。classification.initiativeTag限定Attack.Mode.Active/Attack.Mode.Reactive，interactionTag限定Attack.Mode.Duel/Attack.Mode.NonDuel，两个维度各选其一，XML声明set约束。分类属于每条攻击定义，不能由手动/事件发动、武器大类或射程远近推导；Tag本身不实现反击、隐身或元件机制。
- Skill.xlsx迁移1001闪霎的左右两条MountedWeapon攻击，各8500、整次2AP；2001～2003普攻为单条SourceWeapon攻击，10000、1AP；均显式Active+Duel。保留六条技能公共数据、条件、消耗、限制及其他效果，默认普攻映射不改。主动攻击与武器普攻均七级标题、数据第10行、冻结D10，26/19数据列；其余两个Sheet、样式及未修改包条目保持普通网格样式。
- 静态核对通过：包内XML、六条技能字段树、多态、列表/空列表、枚举、Tag合法值声明及实际值、费用/倍率/武器来源/挂载顺序和冻结。校验脚本先因将AA列误判为标记列、后因PowerShell XML类型变量复用失败，均只读，修正后对应结构与关键值检查通过。实际Luban的嵌套解析、set/size校验及生成兼容性仍待首次获授权导表，不能用静态检查代替。
- 未实现AttackContext、攻击执行、交战/触发边界、反击资格或顺序、隐身选取、范围技能、状态或元件；多条攻击定义不代表逐段必定新建交战或触发完整链路。旧Battle域、Pilot/Mech/Weapon数据与战斗代码不变，仍读SO；未导表/生成/编译/测试/刷新Unity/提交，T1.12.1仍未最终验收。本节覆盖下方旧攻击效果名称及攻击Sheet行号记录。

### 武器基础配置表（2026-11-01，静态建立，未导表）

- 按开发者授权新增Defines/Weapon.xml及Datas/Weapon/Weapon.xlsx空表，Weapon.TbWeapon为id索引map。17个业务字段：id/name/description/icon/quality/category/kind/mountType/gripType/allowedMechClassIds/attackPower/accuracy/critical/weight/range/ammoCapacity/hitCount；range普通Bean展开shape/minRange/maxRange，共19个数据列。品质仅SS，暂不填Wiki样本或未知数值，环形射程、攻击力等级及连击结算口径待确认。
- 武器细分类统一归入Weapon.WeaponKind，保留原Sword=0/MachineGun=1/SniperRifle=2，Skill三处类型及两份Excel中四处类型说明同步迁移；原六条技能、三条类别默认普攻映射及工作簿其他条目保持。武器不重复配置普攻ID/AP/倍率，角色天赋与形态后续按固有category/kind匹配，不增加角色专属武器分类。
- 工作簿保持普通网格、100%缩放、黑11号字、白底及20行高，字段标题浅灰，说明48行高换行；四行表头、range分组P:R、冻结四行与标记/ID/名称。静态读回Schema类型/外键声明、17字段/19列空表、分组/冻结/样式及包内XML通过。允许机型非空去重、类别匹配、握持与安装匹配、射程上下限及弹药为-1或正数等跨字段规则已写README，尚无运行时校验器。
- 不建立元件、武器附加技能及生效规则、成长、玩家武器实例或装配关系；背部武器只定义安装类别，不扩展Mech挂载点，负重暂不实现。旧Battle、Pilot、Mech数据与战斗代码保持，仍读取SO；未导表/生成/编译/测试/刷新Unity/提交，T1.12.1未据此最终验收。

### 技能配置试表（2026-11-01，静态建立，未导表）

- 测试普攻已静态建立：开发者确认刀剑/机枪/狙击枪，统一1AP、1倍武器伤害、射程由武器提供，仅配表。Skill.xlsx新增“武器普攻”Sheet及2001刀剑普攻、2002机枪普攻、2003狙击枪普攻；新增WeaponDefaultSkill.xlsx三条weaponKind/skillId映射，Skill共六条记录。最小扩展SourceWeaponUsable、SourceWeaponAttack和来源武器射程选择，绑定提供技能的已装备武器，不固定左右手，不依赖PilotSkill或角色技能携带。伤害/射程具体数值、完整武器及装备表、HUD与战斗接入后续处理，复杂技能旧三个Sheet和样式保持。
- 普攻静态读回通过：六条技能字段树、多态/列表/空列表、枚举与范围有效；三条普攻均1AP/倍率10000、来源类别与选择/效果匹配，无额外状态或次数限制；类别映射唯一且技能引用有效，原三个Sheet及其他未修改条目保持。未执行Luban、生成、编译、测试、刷新Unity或提交，战斗仍读SO，不将新普攻视为已可运行。
- 开发者确认暂时保留当前嵌套Bean及多行分组表头，用于熟悉复杂Luban配置；本轮不简化布局或修改Schema/数据，后续随实际技能继续评估编辑成本。
- 用户批准按简化GAS职责重组Skill.definition：统一组合activation/costs/limits/effects/ongoingModifiers，替代旧ActiveAttack/Triggered/Persistent三种互斥定义。发动规则分别为ManualActivation/EventActivation/WhileGranted，使用条件、触发条件及持续条件各归对应位置；WeaponAttack和RestoreResource明确效果target，使用次数限制独立于发动方式。WhileGranted只提供持续规则，消耗/次数/即时内容为空，Runtime组合校验后续接入。
- Skill.xlsx三个Sheet已迁移，保留公共内容、三条样例ID与数值、网格和原样式包。闪霎为手动双段攻击，明镜之心为事件触发回复自身AP及独立每回合限次，巅峰极诣在每次参与伤害计算时检查耐久条件，不成立、能力移除或禁用则停止提供修正。主动/持续Sheet数据从9行、事件Sheet从8行开始；Schema字段树、多态继承、列表与空列表、类型、中文说明、枚举、范围、关键数值及冻结静态读回通过。工作簿占用经用户保存关闭后解除；未执行Luban、编译、测试、Unity刷新或提交，实际解析与运行效果仍未验证。PilotSkill、角色、机兵、旧Battle域及战斗代码未改。
- 根据开发者确认移除PilotSkill独立id，当前仅pilotId/skillId/displayOrder三个字段，TbPilotSkill改为list表及pilotId+skillId联合索引；同机师同技能关联唯一，展示顺序仍用于排序。Excel同步删除编号列，保留普通网格样式并调整冻结位置，仍为空表。字段/类型/注释、联合索引声明、包内XML及其余包条目静态核对通过，实际Luban解析待首次导表；本项覆盖下方初建四字段记录，未修改技能数据或运行逻辑。
- 根据开发者反馈简化Skill.xlsx和PilotSkill.xlsx样式：恢复网格线与100%缩放，白底数据区、黑色11号字体、普通20行高，仅字段表头浅灰底；说明行保留48行高与换行。字段分组、冻结、列宽、所有单元格内容/类型/位置及其他包内容逐项静态核对保持，实际Excel显示待查看。未改Schema或运行逻辑，未导表、编译、测试或启动Unity。
- 用户批准按简化GAS方案试配：新增Defines/Skill.xml及Datas/Skill/Skill.xlsx，Skill主表保留id/name/description/icon/category/definition；category为展示分类，definition用ActiveAttack、Triggered、Persistent三类多态Bean组合条件、消耗和效果。采用一张逻辑表、三个Sheet、多级分组标题展开参数，替代早期SkillRule/SkillStep固定拆表提案。
- 填入独立ID1001闪霎（2AP、双刀剑两段各0.85）、1002明镜之心（原攻击目标有威压、自身AP≤4、1PP回复3AP、每回合1次）、1003巅峰极诣（耐久>50%、造成伤害+15%/遭受伤害-10%）。图标暂空；PP出击额度归角色资源，未复制进技能。耐久比例口径、Tag检查时点、回合次数重置及双武器细则待确认。
- Pilot.xml新增PilotSkill关联表及Datas/Pilot/PilotSkill.xlsx，字段id/pilotId/skillId/displayOrder，引用新Pilot与Skill；新Pilot无角色，关联先空。技能池、解锁、携带与本场生效分开，未推定出战栏位数量；Pilot.xlsx、机兵域、旧Battle域和运行逻辑保持。
- 静态读回通过：三条数据的多级字段树、多态继承、列表、枚举、范围和关键数值与Schema一致；关联四字段零行、外键声明目标存在，工作簿包内XML可解析。实际Luban解析及Excel显示仍待验证；未导表、生成、编译、测试、运行、刷新Unity或提交，T1.12.1仍未最终验收。

### 技能配置规则梳理（2026-11-01，建表前讨论）

- 技能解锁与携带边界确认：当前机师技能默认全解锁，后续由天赋养成逐步解锁；出战技能栏数量少于技能总数，玩家按战场选择携带。配置分别表达机师技能池与携带规则，玩家选择由出战方案保存，装配层读取本次选择。具体栏位数、分类限制及固定生效技能范围待确认，当前先设计扩展边界。
- 形态能力归属确认：当前仅曜通过机师天赋获得人形与飞行形态的切换能力。装配层根据生效天赋装配形态能力及相关技能，技能按本场当前形态选择效果；机兵基础机型身份保持。适用机兵、切换消耗和具体形态参数随后续规则确认。
- 开发者确认机师与机兵配置暂保持现状，当前转入技能配置。先以实际技能描述梳理效果、目标、范围、消耗和使用条件，再确定表结构。
- 现有Battle.Ability为单体敌方直接伤害原型，包含AP消耗、固定伤害、射程及基础武器要求；作为过渡基线保留。首批技能范围与数据待确认，当前处于规则讨论阶段。

### 架构员基础表建立（静态建立，未导表）

- 机师后续扩展决策：主表保留基础定义，天赋通过独立定义与机师关联表组织，成长配置随养成扩展；统一机师结构按配置组合资源与行为。装配层创建专属资源并挂接天赋行为，资源当前值由本场Runtime维护。结论已整理至架构路线图“机师配置与天赋扩展”，配置说明同步引用，当前完成范围为文档记录。
- 机师表排版完成：Pilot.xlsx采用蓝/绿/橙三块表头配色，冻结前三行及ID/名称列，调整列宽、说明换行、字号与对齐，添加列分组和有内容数据行的交替底色。保留用户现有中文说明与共享字符串，15字段、0数据行及48个单元格内容不变。包内XML、样式引用、冻结与分组静态核对通过；Excel实际显示待开发者查看，本批仅排版及文档更新。
- 属性装配职责确认：机师等级、科研、芯片等模块分别提供本领域数据与属性贡献，独立装配层统一汇总，战斗与展示复用计算口径并保留来源。当前六属性取70级自身基础值，后续按当前等级及成长配置取得自身基础值。结论已写入架构路线图和配置说明，本次仅更新文档。
- 属性数值口径确认：机师等级最高70级，会影响六项基础属性；当前不考虑养成，Pilot的格斗、突击、射击、战术、防御、工程直接配置70级满级基础值，不按1级值填写。不新增机师等级字段、成长表、经验或升级系统；驾驶等级仍为独立概念。当前仅明确数值口径，尚无角色数值可填。
- 最新等级补充：开发者确认大师III=135%、大师IV=140%。DrivingRank追加ID5大师III=13500，原ID1大师IV=14000保持，其余ID2至4保持；当前共五条等级数据，逐项静态读回正确。大师I至IV分别为123%/129%/135%/140%，不推算其他等级或升级关系，未导表、编译、测试或运行。
- 等级数据补充：开发者确认大师I=123%、大师II=129%，DrivingRank追加ID3大师I=12300、ID4大师II=12900，保留原ID1/2。四条数据逐项静态读回正确，无ID冲突；未推算大师III等未知等级，不改Schema或角色数据，未导表、编译、测试或运行。
- 最新拆表：开发者批准独立驾驶等级Excel，新增Datas/Pilot/DrivingRank.xlsx及Pilot.TbDrivingRank（id/name/performanceRate），填截图确认的1大师IV=14000、2超适体III=13700；ID不表示等级高低。Pilot用drivingRankId引用，替换原名称/倍率两列，当前为15字段空表；驾驶许可仍独立保留。不扩充未知等级/升级关系，不实现倍率结算或养成。本项覆盖下述16字段阶段记录。
- 拆表静态核对通过：两份工作簿表头、顺序、类型、注释与XML一致，等级两行逐项读回正确，Pilot仍无角色数据，外键声明及目标表存在；包内XML解析和文本空白检查通过。未执行Luban，实际导出与运行库兼容性仍未验证，未编译、测试、刷新Unity或提交。
- 最新补充：开发者要求按驾驶许可/驾驶等级截图补齐字段。驾驶许可已有allowedMechClassIds，保留；新增drivingRankName与drivingPerformanceRate，共16字段并同步Excel。等级显示名如大师IV，倍率采用整数10000=100%、14000=140%；不推定倍率影响哪些属性，不改变驾驶资格或基础机型，不实现等级养成，截图未指定角色仍不填实际数据。
- 开发者根据AP/PP截图确认基础结构并授权建立：新增Defines/Pilot.xml和Datas/Pilot/Pilot.xlsx，独立Pilot域，14字段为id、name、allowedMechClassIds、六项基础属性、initialActionPoint、maxActionPoint、actionPointRecoveryPerTurn、initialPotentialPoint、maxPotentialPoint。默认驾驶资格列表元素引用Mech.TbMechClass。
- AP初始值/上限/回复量分别配置，PP初始值/上限分别配置且不自然回复。不将AP每回合回复量解释为PP转换量，不添加PP转AP字段或技能、养成配置。截图未指定角色，新表数据行为0，不套用截图数值或迁移旧角色占位数据。
- 新工作簿已静态读回，14字段名称/顺序/类型/注释与XML一致，包内XML解析和跨域引用目标核对通过，新增文本空白及正式进度diff --check通过；实际Luban空表/列表引用解析仍待首次导表验证。
- 旧Battle域、Deployment引用、机兵四表与战斗代码保持；当前战斗仍按原型AP逻辑运行，不将新配置字段视为新规则已实现。初始值不超过上限、驾驶资格去重等规则写入README，运行时校验随后续装配接入；未导表、生成、编译、测试、运行、刷新Unity或提交。

### 架构员配置规则讨论（2026-10-31，以下为建表前记录）

- 最新范围：开发者明确驾驶员基础配置与技能配置分开，技能后续单独处理。本轮不配置技能关系、携带、消耗或执行规则，不再以单次动作连续消耗PP的细则阻塞架构员基础表；目前仅收敛角色身份、基础属性、默认驾驶资格和个人资源基础值，尚未建表。
- 机兵配置暂保持现状，转入架构员（Pilot）设计。开发者确认采用格斗、突击、射击、战术、防御、工程六项基础属性；先配置角色拥有的技能，携带规则后定，属性公式及数值尚未确定。
- 开发者确认分别考虑AP上限、初始AP和每回合回复；首回合只用初始AP，此后己方回合开始时回复。AP不足时自动消耗PP补充，同一架构员同回合可多次使用，每次消耗1点PP；单次行动能否连续使用多点PP仍待确认。主计划中PP为单场个人资源且不自然回复，每点恢复AP的具体数值待提供。
- 现有PilotData与Battle.TbPilot仅含id/name/maxActionPoint，当前Runtime仍按原型规则回合重置AP到上限，尚未实现上述新规则。本轮不新建架构员表、不改机兵表或战斗代码，不导表、编译、测试或运行；完整资源规则确认后再收敛字段与建表范围。

### 机兵型号数据填入（2026-10-31，静态完成，未导表）

- 按开发者提供顺序，在独立 Mech 域的 Datas/Mech/Mech.xlsx 填入型号：1疾啸（classId=1轻型）、2复仇女神（2中型）、3辉龙（3重型）、4星夜女神（1轻型）。型号ID与机型ID职责不同，也不与旧Battle域型号ID建立对应关系。
- 已读回四行并逐项核对名称、ID唯一性和机型外键；README同步实际数据。部件与装配预设仍为空，未修改Schema、旧Battle配置或战斗代码，未推定部件属性。
- 开发者确认机兵配置暂保持现状，后续有问题再调整；下一主题为架构员（Pilot）配置设计，具体属性、资源字段与技能配置范围待确认，不据此继续扩展机兵配置或提前实现天赋/养成。
- 首次写入命令因未加载System.IO.Compression程序集在打开文件前失败，补充加载后写入与读回通过。未导表、生成、编译、测试、运行、刷新Unity或提交。

### 独立机兵四表建立（2026-10-30，静态完成，未导表）

- 开发者批准四张核心表，并选择独立 Mech 配置域：新增 Defines/Mech.xml 与 Datas/Mech 下 MechClass、Mech、MechPart、MechLoadout 四份 Excel。XML 仍为唯一 Schema 来源，沿用 Sheet1 与 ##var/##type/## 三行格式；不新增重复 Schema 工作簿。
- MechClass 已填三条规则：ID 1/2/3 分别为轻/中/重，基础移动力4/3/3；轻与重默认左右手，中型另有左右肩挂载点。PartType 和 WeaponMount 分开，基础机型身份不等于战斗形态或天赋授予的权限。
- 型号、部件、装配方案仅建立字段与引用，当前数据行数为0；不推定现有四型号的机型归属，不拆分原整机耐久，不填临时火力或闪避。字段采用已讨论结构：型号归属机型，部件归属型号并保存独立属性，装配显式引用四部位及机型。
- 四份工作簿已用 .NET ZIP/XML 静态读回：包内XML可解析，表头/顺序/类型/注释与Schema一致，三条机型数值和挂载枚举正确，外键目标存在。部位匹配、同机型混搭、型号部位唯一等规则已写入说明，但没有数据行可供验证，也尚未实现运行时装配校验器。
- Battle.xml、原七份Excel、Deployment.mechId和战斗代码保持；Battle.TbMech为过渡原型基线，Mech.TbMech为目标型号定义，不混用，不据新机型规则改变当前SO玩法。背包、武器、模组、天赋、形态与养成表不在本批。
- README同步四表、空数据状态、后续校验与过渡关系；同时校正工具已存在的事实，source-revision为029f714f935ba58d7e33530da87e6371ee3c519f，不再将缺少生成器当作阻塞。首次导表仍需另行授权并验证空表、枚举列表和ByteBuf兼容性；未导表、生成C#/bytes、编译、运行测试、刷新Unity、修改meta或提交。

### 机兵配表规则确认（2026-10-29，架构讨论，尚未实施）

- 开发者明确：机兵由躯干、左臂、右臂、双足四部位组成，双足为一个部位；每个部件独立配置耐久、火力和闪避，负重暂不实现。轻/中/重基础移动力为4/3/3，中型可装备肩部武器。
- 开发者进一步确认：允许同机型跨型号混搭部件，不允许跨轻/中/重混搭；属性先独立配置，合成与结算公式后定，不默认火力/闪避求和，也不默认闪避数值直接表示概率。
- 本轮建议区分机型规则、机兵型号、部件定义、装配方案和武器定义；建议尚未作为实施授权。部位与武器挂载点分开，肩部武器不自动增加独立耐久部位；肩部武器与损毁部位的关联仍需后续明确。静态配置、未来玩家资产与单场Runtime保持分层，Battle不依赖Luban生成类型。
- 后续补充为长期需求参考：每机一个拓展背包，可提供属性加成或携带战中互换的备用武器；天赋可能改变驾驶资格、特殊武器装配权限和战斗形态。形态变化不改变原始机型，不能自动放宽背包限制。部件还可能贡献模组等级，并存在单件/整套与品阶相关额外模组，具体激活和升级条件未定。当前仅讨论身份、权限、形态及效果来源的边界，不视为实施背包、天赋、模组或变形的授权；这些能力包含战斗规则，不全部属于养成。
- 当前Mech配置与Runtime仍为单一耐久、一个基础攻击，四部位仅已有枚举；未改Schema、Excel或战斗代码，未导表、编译、测试或运行。现有原型移动值与4/3/3不全一致，实施新机型规则不能宣称完全等价迁移；下一步先收敛字段、装配约束和实际迁移范围，不将本次讨论视为提前实现养成与部位战斗的授权。

### UI Widget 创建入口收敛（2026-10-29，静态完成待运行验收）

- 开发者明确要求移除 HUD 条目初始化的显式 CancellationToken 和相关判断，不为当前未开放的初始化中断场景提前防御。InitializeActionsAsync 改为仅接收条目数量，武器与技能直接使用 CreateWidgetByTypeAsync(parent, false)，删除 LoadActionItemAsync、手动加载/判空/迟到清理及无用 using，同步 Procedure 调用；武器不再判空复用，按每个 HUD 实例只初始化一次直接创建。基类自身的销毁 token 机制保持，Procedure 的整场取消及初始化边界检查不改，不承诺初始化中外部强制离场的迟到实例隔离。
- 按开发者要求，统计页 BattleStatisticsUI 使用 CreateWidgetByTypeAsync<BattleUnitStatisticsItem> 替换手写异步实例加载与 Widget 注册两步，删除重复资源地址常量；保持统计字段、行顺序及全部条目就绪后开放导航的行为。
- 检查其余手写 UI 创建位置：准备页仍保留显式战斗 token 和缓存分支迟到实例清理，行动序列 Widget 接收已经加载的实例，继续使用 CreateWidget(go)。事件转发与生成代码保持，不改基类、Prefab 或 meta。
- 基类按类型异步入口内部使用类型名作为资源地址，转发按路径异步入口并传入 UI GameObject 销毁 token；不将其视为完整的取消与迟到实例处理保证。调用签名、资源名称与目标差异空白检查通过；未编译、测试、运行或刷新 Unity，待开发者验收 HUD 条目显示/点击以及统计行、返回/主页和重开统计页。开发者授权仅本地提交本轮 UI 源码及本节记录，Luban 工程和其他工作保留，T1.12 当前阶段不变。

### Luban 获取脚本迁入（2026-10-27，未执行获取）

- 开发者授权将 TEV 的 Luban 获取工具文件迁入本项目并适配路径。本轮新增仓库根 Tools/build-luban.bat、build-luban.sh 与 Luban/about.txt，源码检出固定在 Tools/luban-source，Release 输出为现有导表入口使用的 Tools/Luban。
- 两个平台按脚本位置定位并引用含空格路径；不整目录删除旧输出，更新使用 fast-forward-only 且失败停止，构建成功后记录源码提交号。沿用官方源码更新方式，尚未固定生成器版本；实际构建与运行库兼容性仍未验证。
- 已补充配置工程 README 和本地源码/构建产物忽略规则。本次仅迁入与静态核对，不克隆、更新、安装工具、构建、导表、刷新 Unity 或提交。T1.12.1 仍待首次真实导表，不扩大授权为执行获取。

### T1.12.1 最小配置工程（2026-10-27，静态完成待首次导表）

- 开发者确认上一轮已合并，并明确授权新建功能分支、直接建立最小数据工程，暂不下载工具或导表。已从 b858abf 创建 feature/t1-luban-config，在仓库根 Configs/GameConfig 新增14份文件：七份 Excel、唯一 XML Schema、luban.conf、四份 Windows/macOS/Linux 导出与菜单兼容脚本及 README。
- 七表为 Scenario、Deployment、Pilot、Mech、BasicAttack、Ability、UnitAbility；共33条数据、187个数据字段。保留15×15棋盘、四台单位顺序/阵营/站位、全部驾驶员和机兵数据、四份独立普攻，以及技能ID 1/2/3/4/5/6/8/9和每单位技能顺序；Deployment.spawnOrder与UnitAbility.slotOrder显式表达顺序，不依赖字典遍历。
- Excel已读回与源SO逐字段核对；父任务另核对七表XML与Excel列名/基础类型一致、32个外键值有效、站位边界/不重叠及攻击/技能射程合法。JSON/XML解析、新文本空白检查和进度文档diff --check通过；这些都是静态核对，不代表Luban或Unity实际运行通过。
- 导出目标为GameConfig命名空间、GameProto/GameConfig代码及AssetRaw/Configs/bytes数据，格式cs-bin/bin。现有Unity菜单的lazyload同名脚本仅委托标准导出，不复制同步懒加载模板；不创建重复的__tables__/beans/enums工作簿，不手写生成代码或meta。跨行/跨字段约束仍需后续装配前校验。
- 本机无可用Python，使用本地.NET ZIP/XML写标准XLSX，未安装依赖。生产Luban工具和版本尚未确定，实际XML/Excel解析及ByteBuf兼容性留待首次获授权导表；T1.12.1不据此标记最终验收通过，T1.12.2～.4未实施。
- 未改业务源码、SO、资源或meta，当前战斗来源保持；未下载、导表、生成代码/二进制、编译、运行测试、刷新Unity、暂存、提交或推送。原三份.idea暂存及外部角色图集、生成器和ProjectSettings修改保持不动。下一步先确认工具版本与首次导表授权，再进入配置加载及装配替换。

### 字体与本地战斗配置基线保存（2026-10-27）

- 开发者授权将现有动态 SDF 字体缓存、本地战斗配置与本轮验收记录提交到当前功能分支，不合并、不推送。战斗配置基线为 15×15 棋盘，四台单位耐久依次为 200/150/200/300，两台敌方普攻伤害为 500；仅保存当前内容，不再调整数值或规则。
- Atlas_Battle 图集已核对，Git 内容差异为空，不制造空改动；字体与图集没有新增文件。本次不纳入两份 ProjectSettings、UI 生成器设置、主计划历史章节、原有三份 .idea 暂存或其他未跟踪资源，不修改任何 meta。
- 运行验收沿用下节开发者确认，本次不编译、测试、运行、刷新 Unity 或生成；T1.12 尚未开始，T1.11 完整回归仍保留。

### 本轮运行与统计验收通过（2026-10-27）

- 开发者反馈“运行没有问题”，并明确确认覆盖“本轮运行反馈及 T1.10.3 伤害统计细项均通过”。本轮 UI、菜单与异常行为的运行待验收项据此收口，T1.10.3 标记完成；验收来源为开发者反馈，不代表 AI 执行过编译、测试或运行，也不补写未提供的逐项测试过程。
- T1.10 结果、重战/返回与统计形成当前闭环基线。当前返回仍为打开 MainUI，不新增 main 物理场景回切；程序错误直接暴露，不恢复异常自动返回策略。
- 下一项按既定顺序为 T1.12 最小 Luban 配置迁移，尚未启动。T1.4/T1.7/T1.9 的实际缺口和 T1.11 完整回归继续保留，不将本轮反馈扩大为整个 Sprint T1 验收通过。下方早期“待验收”表述为当时状态，本轮范围以本节最新确认和当前任务清单为准。
- 本次仅同步正式进度与本地任务记录，不修改代码或资源，不编译、测试、运行、刷新 Unity、生成、提交或推送。

### 本轮改动分批提交（2026-10-27）

- 用户授权按逻辑提交本轮代码、预制体与文档，必要引用资源及已有 meta 随同提交；不推送，不处理无关整包导入。保留原有三份 `.idea` 暂存与开发者其他工作，使用隔离索引拆分共享 ProcedureBattle，未为中间提交改写工作树源码。
- 前四批：`5393f0d` 准备页与战斗菜单；`2b34185` 目标/回合提示布局；`c495f24` HUD 布局、绑定、条目职责合并与退役脚本配对删除；`2d94825` 移除异常自动返回。第五批同步 AGENTS、工程原则、战斗架构与本进度文档。
- 16 份预制体共 906 个序列化对象，递归依赖闭包 47 项：28 项已跟踪、14 项来自现有 PackageCache、5 项新增资源。未发现缺失 GUID、重复对象 ID 或悬空本地引用；必要新增资源仅菜单、条件条目两份预制体和菜单三张图标，均携带现有 meta。菜单最新对象数为 100，HUD 为 175，不沿用历史计数。
- 配置数值调整、字体动态缓存、项目/导入设置与其他资源包不纳入。根目录主计划的历史数据生命周期章节不属本轮，保持未提交。未创建或重写资源 GUID。
- 源码与 Markdown 的差异空白检查通过；完整资源检查仍报告 Unity 序列化空字段的尾随空格，保留资源格式，不据此宣称完整 diff --check 通过。HUD 提交命令曾超时，已确认提交成功后单独同步正常索引，未重复提交。
- 文档收口以现有实现为准：Result 已接入结算与正常导航，非“后续才实现”；正常释放顺序为停流程、关窗口（含 HUD）、释放 Presenter/Runtime。早期准备页菜单记录中的 HasWindow 去重描述不代表当前实现，现有 ShowBattleMenuAsync 未设该守卫，本次只纠正文档口径，不扩展业务改动。
- 本轮仅进行 Git 与文本/资源静态核对，未编译、测试、运行、刷新 Unity 或生成；此前开发者已确认的显示结果保持，其他运行验收仍待开发者执行。

### 异常捕获原则抽象（2026-10-26，文档规范）

- 用户要求将本轮编写要求抽象到AGENTS。入口摘要明确：默认直接暴露程序错误；异步/独立入口、事件回调和资源所有权本身不是捕获理由；只有明确必要清理、已定义恢复或有效诊断职责才捕获，不擅自增加整场清理、返回入口、重试等策略。
- 工程协作文档4.5同步完整判断，保留必要资源安全、正常取消/离场和异常恢复的区别，不把“不滥用”变成全面禁止捕获。仅修改规范与任务记录，不改业务源码、UI框架或资源；上一轮源码运行待验收保持。
- 三份正式文档diff --check通过，入口摘要与完整判断已静态核对；未编译、测试、运行、刷新或提交，文档任务完成，不改变阶段与运行验收状态。

### 战斗程序错误直接暴露（2026-10-26，静态完成待运行验收）

- 用户明确确认：开发阶段程序错误直接报出来，由开发者修复，不需要自动回主界面。本决定覆盖2026-10-21“异常清理并返回主流程”和更早“异常只清理”的决定；历史异常自动返回验收项不再作为当前需求，不将其记为已通过。
- ProcedureBattle 两个 partial 删除初始化、阶段、菜单、统计和同步更新共五处失败退出 try/catch，以及 HandleBattleFailure；菜单/统计/阶段删除只为失败处理传入的 lifetime 参数。异步保留 Forget 默认异常上报，同步直接传播，不新增日志、全局异常处理、重试、finally 清理或失败状态。
- 保留正常撤退/重开、下一次 OnUpdate 导航、Dispose/OnLeave/OnDestroy 释放链、整场 CTS 和现有取消检查；初始化仍持有整场身份以隔离不可取消场景加载的迟到进度。异常可能留下部分初始化状态或在同步更新中重复报错，不承诺失败后可继续操作。
- 纠正 ShowWindowAsync 及架构文档对 IsLoadDone 的表述：它不能证明 Canvas 检查、绑定或 OnCreate 成功；保留未完成窗口报错，不修改 UI 框架或结果页清理。本轮不扩展重复取消检查精简或其他审查项，统计 DisplayAsync 无 token 的既定选择不变。
- 静态核对完成：ProcedureBattle 两个 partial 已无 try/catch，GameLogic 无 HandleBattleFailure 引用，三个精简签名与调用匹配，场景进度仍检查旧场身份；返回主流程的调用只来自正常导航订阅。五份源码/正式文档 diff --check 通过，仅两份源码有 Git 换行提示，已保留修改前存在的准备页、菜单及释放顺序等改动。
- 未编译、测试、运行、刷新Unity、生成、修改meta、暂存或提交。待开发者确认异常原样暴露且不自动回主界面、正常撤退/重开与异步离场不变；既有正常流程确认和其他专项待验收保持，不以本轮变更代替运行验收。

### HUD顶部区域生成绑定（2026-10-25，静态完成待运行验收）

- 用户批准将两个手写GameObject区域改为生成绑定。节点改名m_rectBattleStateRegion/m_rectBattleAuxiliaryRegion，HUD根UIBind在原六项之后追加对应RectTransform，原索引0至5及所有ID保持；按生成器深度优先遍历顺序匹配索引6/7，不新增Widget或绑定组件。
- 同步BattleHUDUI_Gen.g.cs的两个RectTransform字段和索引绑定，修改后恢复原只读属性；删除手写字段及仅用于两次FindChild的BindMemberProperty，显隐改为生成字段.gameObject.SetActive，初始化和交战切换语义不变。未运行生成器或刷新Unity。
- 本轮基于开发者最新Prefab共175对象，不沿用之前179对象计数。逐块比较仅两个节点名与根绑定数组三个序列化块改变，所有RectTransform块逐字保持、无重复ID/悬空本地引用，原六项顺序及新增两项类型核对通过。Assets旧字段/旧节点名无残留，源码diff --check通过。
- 未改meta、布局、按钮事件或其他审查项，未编译、测试、运行、刷新、生成、暂存或提交；本轮未重跑完整Prefab空白检查，既有Unity序列化尾随空格记录保留。待开发者验收默认态两区显示、交战时隐藏及取消后恢复。

### HUD条目管理合并（2026-10-25，静态完成待运行验收）

- 用户批准将BattleHUDItemList合并到窗口。BattleHUDUI直接持有一个WeaponItem与List<AbilityItem>，按原容量准备并复用条目、直接赋值和显隐，技能点击捕获独立index，保持原行动意图顺序。
- 用窗口私有LoadActionItemAsync<T>共用资源地址检查、UIModule.Resource异步加载、取消/窗口销毁后的迟到实例清理及CreateWidget注册；使用框架IsDestroyed取代辅助类的独立disposed标记，不新增取消源。OnDestroy只清引用与事件，不二次销毁TE已托管条目。
- 已读取最新源码/meta和Git状态，确认辅助类仅HUD使用、GUID仅见自身meta；合并后成对删除BattleHUDItemList.cs及其meta，不生成或修改其他GUID。Assets内类名、旧字段及GUID无残留引用，ProjectSettings/Packages无该GUID引用；两份配对删除已核对，源码diff --check通过。
- 未修改Prefab、Gen、布局、Presenter或其他审查项，未编译、测试、运行、刷新Unity、生成、暂存或提交。待开发者确认正常初始化、技能数量切换及点击、取消恢复、退出重进和加载取消，既有HUD专项验收仍保留。

### HUD列表布局职责去重（2026-10-25，静态完成待运行验收）

- 用户批准去掉重复职责。本轮仅修改BattleHUDItemList与BattleHUDUI两份手写源码：移除辅助类固定8间距、内容高度计算、手动居中方法、创建条目时的锚点/pivot/位置设置，以及HUD的LayoutCentered调用。
- 辅助类保留异步准备、缓存复用、Get/SetCount、技能初始化回调、取消与迟到实例清理，TE父窗口托管生命周期不变。列表位置、尺寸和间距统一由现有VerticalLayoutGroup及ContentSizeFitter控制；Prefab技能间距20、武器间距30、右侧中线锚点及垂直中间pivot均保持，不新增强制布局重建。
- 静态搜索Assets/GameScripts未发现LayoutCentered、GetContentHeight或ItemSpacing残留引用；两份修改源码diff --check通过（仅换行提示）。未修改Prefab、Gen、meta或其他审查项，未编译、测试、运行、刷新Unity、生成、暂存或提交。
- 待开发者运行确认单项/多项及数量切换的居中、间距和显隐。此前确认容器rect字段同步问题与其他历史待验收项仍保留，不因此标记全部HUD验收通过。

### HUD运行前静态复核（2026-10-25）

- 开发者将确认容器改为m_rectAbilityConfirm，并明确无特殊需求时优先使用RectTransform节点。已核对最新HUD、手写/Gen、叶条目及加载销毁链，不自动运行Unity。
- Prefab第879行已为m_rectAbilityConfirm，但BattleActionControlWidget_Gen.g.cs第22/36行仍定义/绑定GameObject m_goAbilityConfirm，手写第27行仍使用旧字段。当前按索引取得同一个RectTransform再取gameObject，单独改节点名不会直接断开现有运行绑定；后续重新生成将改字段名与类型，须同步手写使用，不能把当前状态称为代码已完成rect同步。
- 武器/技能容器现启用VerticalLayoutGroup和ContentSizeFitter，间距分别30/20；BattleHUDItemList仍主动设置锚点与坐标，并以8间距计算居中。Unity布局重建会覆盖这些子节点位置，当前布局实际由Prefab布局组件接管。作为重复控制/维护问题报告，不据此断言已出现错位或崩溃，不擅自恢复开发者已确认位置。
- HUD179个序列化对象、5组本地UIBind，未发现重复ID或悬空本地引用；根与行为区索引/组件类型可对应。叶Item、状态条、CombatInfo及隐藏CommandOperation未发现可确认的新增缺失绑定/方法。初始化先等条目再建Presenter、取消先于释放，以及父窗口托管条目链已静态核对。
- 本轮未修改源码、Gen、Prefab或meta，未编译、测试、运行、刷新、生成、暂存或提交。五份相关源码diff --check通过（仅换行提示）；本轮未重跑完整Prefab空白检查，不覆盖此前记录的Unity空字段尾随空格问题。运行效果与交互仍由开发者验收。

### HUD退役脚本清理（2026-10-25，静态完成）

- 用户明确要求删除此前暂留的旧脚本。成对删除BattleWeaponsWidget（三份源码，含根空partial）、BattleAbilitiesWidget（两份）、BattleCommandsWidget（两份）、AbilityConfirmItem（两份），共9份手写/Gen源码及9份配套meta。此项覆盖下方两轮“旧类暂留”的决定；未重新生成GUID或修改其他meta。
- 删除前已读取全部文件并核对工作树，类名仅见自身定义，九个GUID只在自身meta中出现，Assets/ProjectSettings/Packages无外部GUID使用。删除后Assets内四个类名和九个GUID搜索均无结果，Git删除清单为上述18文件。
- 不扩展删除拼写不同的BattleAbiltiesWidget或其他历史组件，不改现役代码/Prefab/布局与用户其他工作。未编译、执行测试、运行、刷新Unity、生成、暂存或提交；HUD既有运行/外观待验收项不变。

### HUD列表容器去Widget化（2026-10-25，静态完成待运行验收）

- 用户批准将m_itemWeapons/m_itemAbilities/m_itemCommands改为普通容器。现改名m_rectWeapons/m_rectAbilities/m_rectCommands，移除对应三个UIBindComponent；HUD根原六项引用与顺序不变，索引2/3/4改为RectTransform直接绑定，不再创建三个容器Widget。同步获准BattleHUDUI_Gen.g.cs，未运行生成器，已恢复原只读属性。
- BattleHUDUI直接持有武器/技能BattleHUDItemList，OnCreate建立辅助对象，InitializeActionsAsync沿原整场token顺序等待一张武器和实际最大技能数加普通攻击的预备；技能条目在创建点直接转发ActionRequested(index)，去掉列表Widget的Selected中转。SetWeapon/SetAbilityCount/SetAbility对条目赋值，居中仍由原辅助完成，不增加技能数量上限；三个容器显隐由窗口统一控制，指令仍隐藏。
- BattleHUDItemList分离UIBase owner与Transform parent：窗口负责CreateWidget注册与生命周期，实例仍加载到原布局容器，继续使用UIModule.Resource、取消/迟到实例清理及复用逻辑。武器无需额外点击转发，初始化回调允许为空。窗口OnDestroy仅Dispose辅助以清引用/置取消标记，不二次销毁已由TE回收的条目。
- 三个旧容器类/Gen保留但HUD不再创建，不删除资源或meta；旧武器/技能类两处构造调用同步新签名，避免保留源码编译不一致。不改Presenter、业务、卡片源或已确认位置；保留开发者最新资源和其他外部调整。
- 静态核对：HUD182→179对象、UIBind8→5，只有三个绑定组件移除及三个GameObject名称/组件数组改变，其余序列化块逐字保持，全部RectTransform/布局组件不变；根六项引用保持，Gen索引类型吻合，无重复ID/悬空内部引用。加载父节点保持，生命周期所有者改为窗口；子Item自身清理仍走框架，技能数量与居中算法未变。
- 五份源码diff --check通过，仅换行提示；完整Prefab检查仍报多处Unity空字段尾随空格，原序列化块保持未顺手清理，不沿用上一轮10处计数。未编译、测试、运行、刷新Unity、生成、改meta、暂存或提交。
- 待开发者验证：初始化后正常显示一张武器、选中目标后技能实际数量/居中与点击正确、取消恢复武器、回合隐藏/显示、退出重进及加载取消无残留。既有外观与专项验收保持，不视为T1.7/T1.9全部完成。

### HUD Widget职责简化（2026-10-25，列表容器保留决定已由上节更新，其余待运行验收）

- 用户批准按HUD审查结论简化，并明确授权同步修改受影响Gen，不运行Unity/生成工具。本轮四个新增区全部保留普通布局层级（BattleStateRegion、BattleAuxiliaryRegion、FactionTurnControlRegion、RewindRegion），移除四个UIBindComponent与m_item生成边界；顶部两区仍由HUD手写成员绑定控制显隐，其他占位控件不增加无消费方字段或事件，不生成四套Widget类。
- 将AbilityConfirmItem从HUD运行时实例链移除，原容器保留并改名m_goAbilityConfirm；攻击ActionButtonItem和取消Button直接由BattleActionControlWidget绑定。确认事件从ActionButtonItem直接到行为Widget，取消回调并入行为Widget，待机/攻击/取消显隐及确认可交互语义保持。仅同步BattleActionControlWidget_Gen.g.cs的五项绑定与取消回调声明，未运行生成器，修改后恢复该文件原只读属性。
- 保留BattleUnitStatusItem、CombatInfoWidget、BattleAbilitiesWidget、AbilityItem、WeaponItem、DurabilityBar、ActionPointBar及共享BattleHUDItemList；BattleWeaponsWidget仍作为当前单武器异步实例所有者保留，ActionButtonItem保留现有复用按钮/源边界。不为隐藏角色指令扩展架构，不修改Presenter、规则或布局；旧AbilityConfirmItem类及Gen暂留但HUD不再创建，不在本轮删除脚本与meta。
- 依据TE UI规范：布局分组不要求独立Widget；m_item为生成器停止向下扫描的Widget边界，普通区域移除此边界；成员绑定、事件、初始化仍按职责钩子分工。复合展示、重复条目和异步实例所有权保留封装，仅移除无独立职责的区域声明与中间事件转发。
- 静态核对：HUD187→182序列化对象、UIBindComponent13→8；只移除上述5个绑定组件，其余节点/fileID和所有RectTransform块保持，未新增外部GUID。HUD根原六项绑定保持，行为Widget五项数组与Gen索引/类型一致，本地引用闭合、无重复ID；新增六按钮仍禁用且无持久化点击，八种选择/确认显隐组合代数等价。确认/取消生成监听与partial签名一致，清理由原所有者及框架处理。
- 源码空白检查通过；完整Prefab diff --check报10处空字段尾随空格，本轮保留既有序列化空字段格式（此前8处，行为绑定块本轮变动使另外2个既有空字段进入Git新增行范围），未顺手清理。未编译、执行测试、运行、刷新Unity、生成、改meta、暂存或提交。
- 待开发者确认默认/目标态顶部切换和恢复、待机/攻击/取消位置、确认可用/不可用、取消与待机意图及退出重进。资源外观与既有专项待验收保持，不视为T1.7/T1.9全部完成。

### HUD缺失区域首批补齐（2026-10-25，区域Widget声明已由上节简化，其余外观待验收）

- 用户批准“先补齐，划分好widget或者区域”。本轮仅修改BattleHUDUI.prefab及BattleHUDUI手写显隐，沿用窗口内嵌区域模式，不新建独立源资源、不伪造GUID或meta，不生成Widget脚本。每个区域有独立UIBindComponent，作为后续Widget生成/接线边界，当前尚未创建对应运行时Widget类；原根六项生成绑定与九组既有绑定保持。各新区域内部布局归本区域，根节点只维护屏幕位置。
- 四区：`m_itemBattleState`（BattleStateWidget，回合/阵营/目标）；`m_itemBattleAuxiliary`（BattleAuxiliaryWidget，自动/倍速/菜单）；`m_itemFactionTurnControl`（BattleFactionTurnControlWidget，独立结束我方回合/威胁范围）；`m_itemRewind`（BattleRewindWidget，回溯）。未明开关和局势详情不臆造，不移动已确认角色、武器、技能、指令及右下行为区。
- 1920×1080基准，战况600×116居中顶24，右上500×96右24顶48，左下440×112左24底24，回溯112×96左24垂直居中；均实际尺寸/缩放1，复用现有TMP字体与白盒底板，无新外部GUID。默认态顶部两区与左上角色卡有间隔，目标态两区隐藏让位交战栏；预制体当前既有交战预览开启，因此顶部两区初始关闭，OnCreate进入默认态时再开启。该显隐属于必要布局代码，不包含业务接入。
- 回合/阵营均为“—”，目标为“待接入”，未填假回合上限、条件、回溯次数或倍率。六个新Button均interactable=0、导航关闭且无持久化点击回调；菜单/结束我方回合标记待接入，其余标记未开放。没有真正菜单入口、整阵营结束、威胁开关、自动、倍速或回溯机制，本轮不宣称业务完成；结束我方回合与现有单人待机分开。
- 手写成员绑定归BindMemberProperty，只有顶部两区在OnCreate及SetCombatInfo中切换显隐；无新监听、资源加载或业务状态。静态核对187个对象（原87+新增100）、13组绑定（原9+新增4）、6个禁用按钮；全部本地fileID可解析、无重复、父子归属与同级顺序一致，原根绑定数组保持，新TMP不阻挡射线。新区域基准几何不与已确认操作区重叠，但未运行Unity，不作为渲染或多分辨率验收。
- 完整diff --check仍报HUD此前已有且本轮未动的八处Unity空字段尾随空格，源码和本轮新增资源行未报空白错误，保留外部格式。未编译、执行测试、运行、刷新Unity、生成、创建/编辑meta、暂存或提交，其他用户工作保持。
- 待开发者验收四区位置/文字/禁用态、默认与目标切换时顶部不遮挡、取消后恢复，以及左下按钮与单人待机区分清楚。确认资源后再单独进入真实回合/阵营/目标、菜单模态输入隔离和整阵营结束业务批；不标记T1.7/T1.9全部完成，既有专项待验收项保留。

### HUD缺失部件调查与后续建议（2026-10-25，历史规划；首批资源已批准并实施，见上节）

- 当前默认态/目标态角色卡、武器、技能、行为控制作为布局基线，不主动返工。已核对截图、HUD资源/生成绑定及手写Presenter、Procedure、Controller与Session入口；本轮仅记录规划，不实施UI或逻辑，不把调查结论当成运行验证。
- 第一批建议仅资源补齐：顶部常驻回合/当前阵营及目标文案区；右上菜单与辅助操作区；左下独立结束我方回合及威胁显示开关；左侧回溯入口。自动/倍速/回溯/威胁及含义未定的开关只做明确禁用的占位、不填次数/倍率承诺，不新增局势详情窗口。使用已有素材/白盒、实际尺寸和单位缩放；通用样式放源，窗口维护位置。默认态与目标态分别安排顶部显隐，避让对战栏，保持已确认技能/行为区。
- 第二批建议最小业务闭环：常驻回合/阵营读取Session.CurrentRoundNumber/CurrentFaction；HUD菜单复用BattleMenuUI与Procedure.ShowBattleMenuAsync；独立整阵营结束意图经Presenter/Controller.EndCurrentFactionTurn进入Session。目标文案须与真实胜负规则同源，Outcome和菜单示例文案不是目标配置；当前规则可显示准确的全灭敌人/我方全灭，不假造限回合数或星级条件。
- 接线风险：CanAcceptBattleInput目前不检查菜单/设置，必须覆盖菜单加载、打开、叠加设置和关闭恢复的统一输入隔离；仅遮罩或鼠标命中UI不足。整阵营结束与EndCurrentUnitAction待机不同；Session.EndCurrentFactionTurn会回退当前行动者暂定移动，必须在确认说明、门控和回合提示衔接中明确，不能循环待机替代。
- 第三批数据补齐另排：真实整机耐久/已有驾驶员机兵身份；头像/职业/武器/技能图标先明确资源映射；交战预测另做规则查询。当前只有整机耐久，不伪造四部位数值；姓名/AP已接，其他身份字段并非都有模型。技能图和预测有槽位但未动态赋值，角色指令仍隐藏，双武器只有布局预留/单一BasicAttack，不当成已完成功能。
- 威胁范围须先定义敌方范围并集及显隐刷新规则；回溯缺恢复机制（CreateSnapshot为诊断导出）、自动缺执行机制、倍速缺战斗播放时钟；均后置，不以按钮可点击替代机制完成。“局势”内容及截图第三个开关含义尚未明确，不擅自等同菜单或统计页，不在首批补专属窗口。
- 验收按批次：资源批确认新增部件位置/文字/禁用态、默认与目标态不遮挡、源继承及单位缩放；业务批确认真实回合阵营更新、菜单/设置全程不穿透且关闭恢复、结束整阵营仅允许合法玩家阶段并明确暂定移动结果、推进与结果流程正常、重开无旧回调。编译/测试/运行/Unity刷新/生成仍需另行明确授权，本轮均未执行，无暂存或提交；不调整既有整体制作排期或宣称T1.7/T1.9全部完成。

### 角色卡实际尺寸归一化（2026-10-25，开发者确认当前显示无问题）

- 开发者最新反馈“目前没问题了”，确认本轮实际尺寸修正后的当前显示结果，转入缺失UI梳理与下一轮规划；不推定已完成全部数值、反复切换、重战或异常专项验证。

- 开发者指出固定UI应调整实际尺寸而非缩放，并批准修正。上轮把0.8缩放移至源的方案不再采用；UnitStatusItem根恢复(1,1,1)，实际尺寸650×300改为520×240。默认态和交战双方三个HUD实例保持屏幕位置及锚点，不恢复根尺寸/缩放覆盖。
- 按0.8折算角色源内部RectTransform固定尺寸/偏移、字号、布局间距/内边距，及镜像变体和HUD内的相关内部覆盖；锚点、pivot、方向、比例和数据数值不缩放。整数RectOffset按最接近像素取整（如镜像左内边距14→11），因此不声称逐像素渲染完全相同。
- 同步调整嵌套DurabilityBar与ActionPointBar源的实际尺寸、数值文本尺寸/字号和偏移，耐久条源根280×16，AP条源根280×20；角色卡内各实例的尺寸覆盖也相应折算。AP分段间隙10→8，数值范围/消耗预览/填充比例保持。两条源只在角色源中使用，无场景直接引用，不采用子节点缩放替代尺寸。
- 本轮共五份Prefab：UnitStatusItem、UnitStatusItem_Mirrored、DurabilityBar、ActionPointBar、BattleHUDUI；分别31/1/3/4/3个序列化块改变，其他内容逐字保持，技能列表、行为区与顶部容器未改。对象数71/1/14/9/87、全部fileID/GUID和绑定块保持，无重复ID/悬空引用；源非stripped矩形均为单位缩放，三个HUD角色根继承520×240/缩放1，原左24顶32及交战左右24位置保持。
- 完整diff --check仍报HUD既有8处本轮未改动的空字段尾随空格，四份组件源无空白错误；保留外部格式。未编译、测试、运行、刷新Unity、生成、暂存或提交。待开发者验收角色/镜像视觉、姓名/数值文字、嵌套条布局与AP间隙/消耗预览，不能以静态折算代替Unity布局与渲染验收。

### 近期HUD通用调整同步源（2026-10-25，历史缩放方案，已由上节改为实际尺寸）

- 用户授权检查前几轮修改并将必要通用调整同步到源。复核HUD及UnitStatusItem/镜像变体、WeaponItem、AbilityItem、CommandItem和ActionButtonItem；武器340×164、技能240×120、指令160×120和行为按钮239.25×239.25及内部布局均已在各自源中，无需重复迁移。不扩大到更早的菜单/准备页或开发者其他改动。
- 将默认态及交战双方三个角色卡共有0.8缩放移至UnitStatusItem.prefab根，保留650×300内部坐标系，实际显示仍520×240。镜像变体直接继承源缩放，移除其重复650×300根尺寸覆盖；HUD三个角色实例移除重复根尺寸及缩放覆盖，默认态左24顶32、交战左右24等位置和内部场景/镜像差异均保持。使用源缩放而非重写内部坐标，避免影响嵌套耐久/AP条及开发者内部调整。
- 清除HUD指令卡对源相同160×120尺寸的重复覆盖，保留选中指令卡的位置与锚点；取消按钮/控制容器和列表区域均属窗口布局，不迁至无关源。角色源仅HUD与镜像变体引用，未发现场景直接引用。
- 本轮仅UnitStatusItem源一个块、镜像变体一个块、HUD四个实例块变化，共移除18条冗余覆盖，其余内容逐字一致；三文件71/1/87个序列化对象、fileID/绑定和GUID保持，无悬空内部引用。三个角色实例有效显示尺寸和位置保持，已确认技能区及开发者最新资源调整未触碰。
- 完整文件diff --check仍报HUD原有8处本轮未修改的Unity空字段尾随空格，两角色源未报空白错误；不顺手清理。未编译、测试、运行、刷新Unity、生成、暂存或提交。待开发者确认源及镜像继承效果、角色卡大小/位置和右下按钮显示，其他专项验收保留。

### 行为按钮通用尺寸统一到源（2026-10-25，资源完成待验收）

- 用户明确批准将通用尺寸和内部布局统一到ActionButtonItem.prefab源。本轮修改该源与BattleHUDUI.prefab，移除待机/攻击/确认三个实例的根尺寸、缩放覆盖，以及待机/攻击重复的文字框覆盖；HUD继续维护位置、锚点、用途文字和取消按钮。不改代码/Gen/meta或已确认的技能区。
- 将原275×275配合0.87实例缩放折算为源根239.25×239.25、缩放1；菱形底板156.6×156.6、点击区域213.15×230.55同步折算。源文字框统一174×55.68、y=-52.2，字号41.76（原48×0.87），相当于先前高64/y=-60再整体缩放的显示效果。保持待机/攻击当前大小及位置，确认实例也继承统一文字修正；以后调整源尺寸/文字框不再被三个HUD实例的旧覆盖挡住。
- 静态核对：源17对象、HUD87对象及所有fileID/绑定保持，无重复ID或悬空内部引用；源仅五个块、HUD仅三个实例块变化，其余内容逐字一致。三个实例已无根尺寸/缩放或内部文字布局覆盖，原位置和用途差异保留；资源引用搜索只定位到HUD使用该源。
- 完整文件diff --check仍报HUD原有8处本轮未修改的空字段尾随空格，源未报空白错误；未顺手清理开发者格式。未编译、测试、运行、刷新Unity、生成、暂存或提交。待开发者确认三个按钮继承效果、文字及点击区域，其他专项待验收保留。

### HUD右下行为控制布局修正（2026-10-25，历史实例方案，通用尺寸已由上节移至源）

- 用户反馈右下布局仍有问题。本轮仅修改最新BattleHUDUI.prefab内五个序列化块，不改共享ActionButtonItem源、源码/Gen/meta或交互规则，保留开发者最新技能区及其他外部调整。
- 根因：攻击实例锚定父容器垂直中线后又上移120，实际中心比待机高约120。将攻击y改0，保持两主按钮0.87缩放和右24底24区域，攻击/待机中心距屏幕底约144，显示约239×239，切换状态不再明显上下跳动。
- 行为控制与攻击确认容器统一480×240；取消按钮放左侧，改200×112、容器底8（屏幕底32），与主按钮根矩形横向间隔约41。待机和攻击两实例的文字框由源高30覆盖为64，中心y由-70覆盖为-60，容纳原48号文字；不修改源资源或增加新按钮/快捷键提示。未启用的角色指令确认区保持原状。
- 静态核对：本轮前后87个序列化对象及全部ID保持，无重复ID、内部悬空引用或重复实例覆盖；仅五个目标块变化，其余块（含全部绑定、技能区域及顶部信息）逐块一致。既有显隐、可交互与事件链未改。
- Git完整文件diff --check未通过，8处均为本轮未改动的Unity空字段尾随空格（m_Name/m_EditorClassIdentifier），保留外部资源格式，不顺手清理；另有LF/CRLF提示。本轮新增行无尾随空白。未编译、测试、运行、刷新、生成、暂存或提交；待开发者确认待机/攻击切换位置、取消按钮比例间距、文字裁切及确认/取消点击。

### HUD目标态技能居中与对战栏（2026-10-25，技能列表位置已确认，其余待验收）

- 开发者确认技能列表位置没有问题，并澄清“三项”仅指UI显示区域的布局参考，不是技能数据或显示条目的代码上限。静态核对现有实现未写死三项、未截断列表：预备容量来自本场配置的实际最大技能数加普通攻击，显示数量取当前合法行动列表Count，居中按实际count计算。本次不改代码或Prefab，保留开发者最新资源调整，仅修正文档口径；其他外观及交互待验收项不据此一并通过。

- 按用户选中武器范围内目标的参考图调整；范围为BattleHUDUI/AbilityItem两份Prefab、BattleHUDUI/BattleAbilitiesWidget/BattleHUDItemList三份手写源码。不改Gen/meta、全局CanvasScaler、业务规则、资源加载或生命周期，不引入新素材。
- 本轮初始布局为右侧固定技能区240×376，右24、中心位于屏幕中线下40；1920×1080时顶392底768，与右下控制区间隔48。卡片240×120、间距8：一张总高120、两张248、三张376，均以固定区域中线整组垂直居中；数量变化时重新排布卡片，不移动容器。三项仅是区域尺寸的布局参考，代码不限制技能数据数量或显示条目数量，不截断合法行动。后续开发者已自行调整资源，以最新Prefab为准，不恢复上述初始尺寸。
- 技能卡顶部浅色标题226×32、右对齐名称206×32且14～26自动缩放/单行裁切；主体226×88，左侧46号黄色AP数值与20号标签，右侧112×76原图保留比例，右14宽黄色选中条。修正原内容区越界，保留根Button、RaycastGraphic及五项绑定。
- 顶部交战容器顶24、高260、暗色半透明底；双方角色栏仅调整HUD交战实例为0.8缩放（520×240）和左右24边距，保留共享UnitStatusItem及镜像源、默认态角色实例和已有子项覆盖。中央新增无射线静态“交战预览”和攻击/命中/暴击三行“—”占位，复用现有TMP字体，不照搬截图伤害/概率，不声称已接通预测。双方姓名/AP及行动者AP消耗预览仍走真实数据，其余既有字段仍为示意。
- 已核对选择协调器：目标优先路径选择首个合法行动，普通攻击合法时排第一，后续为兼容武器技能；Presenter沿同一顺序展示并标记当前选择，无需UI重复选择。技能切换、确认/取消、武器与技能互斥及取消恢复默认武器位置的契约不变。移除旧按数量移动列表的方法及本轮失去用途的技能高度转发。
- 静态核对：HUD由77增至85个序列化对象（两个中央静态TMP节点），技能卡36对象保持；全部原fileID、HUD九组/技能卡原绑定块和外部GUID集合不变，无重复ID或悬空内部引用。双方根缩放覆盖无重复，新增中央节点父子引用有效；0/1/2/3项及数量回切的居中公式、三项容量和1920×1080控制区避让核对通过。worker另核对技能卡子矩形、射线及绑定保留。本轮五份资源/源码diff --check通过，仅Git换行提示。
- 未编译、执行测试、运行、刷新Unity、生成、暂存或提交。待开发者验收：合法目标后默认首项选中、1/2/3技能及数量切换始终居中、长中文与图标显示、技能切换/攻击确认/取消、左右角色栏与中央占位可读且不遮挡，以及取消后默认态位置不变。本轮不标记T1.7/T1.9全部完成，先前待验收项仍保留。

### HUD默认操作态第一批布局（2026-10-25，资源/布局代码完成待验收）

- 用户批准先做默认选中角色、预选武器且未选目标的布局。本轮仅BattleHUDUI、WeaponItem、CommandItem三份Prefab和BattleHUDUI手写布局方法；不补顶部信息/局势操作、回溯、威胁线、全阵营结束或双武器机制，不改Gen/meta/全局CanvasScaler。
- HUD左上角色卡实例缩放0.8，原650×300显示为520×240，左24顶32；共享UnitStatusItem源和交战预览实例保持原布局。姓名/AP仍取真实数据，其他字段沿既有占位，不声称多部位耐久等已接线。
- 右中武器容器340×360、右24、顶部位于屏幕中线上方180（1920×1080时顶距360）；武器卡340×164，内容318宽、右22宽黄色选中条，40高标题、28号名称（20～28缩放）、左侧12边距统计和右侧178×108武器图。预留两卡空间，当前仍只加载真实的一张基础攻击卡。
- 右下控制容器240×240、右24底24；待机/攻击/确认实例缩放0.87（约239×239），保留原菱形源与点击组件；攻击确认容器460×240、取消180×64居左下，攻击实例中线y=120，与取消避让。未启用的指令操作中选中卡调整160×120并靠近确认按钮，不扩展该路径。
- 底部指令容器720×120、右288底48，向右对齐四张160×120卡时含20间距共700宽，避让待机；CommandItem左AP黄字44号、右96×96图、暗底。角色指令仍为空且运行时隐藏，不为还原截图填造卡片。
- 默认武器位置改由Prefab维护，BattleHUDUI.LayoutActionLists只对目标后技能列表按数量定位，右边距24、与行为区间距16；不再按当前技能数量移动默认武器。武器/技能容器原VerticalLayoutGroup停用，避免覆盖BattleHUDItemList已有8像素纵向排布；底部HorizontalLayoutGroup保留。武器/技能互斥、默认预选不锁定行动、待机/确认/取消、交战信息替换等契约未改。
- 静态核对：HUD77对象、9组绑定、13个外部GUID均保留，全部原ID及内部引用有效；两卡分别52/22对象，原ID/外部引用/组件绑定和射线配置不变、子矩形边界通过worker静态核对。三Prefab和手写源码差异空白检查通过，仅Git换行提示。
- 未编译、测试、运行游戏、刷新Unity、生成、暂存或提交。待开发者验收默认态卡片比例/文字/选中条、移动及换角、合法目标后的技能与攻击取消不遮挡、取消后武器位置稳定、待机推进及重新进入；本轮不标记T1.7/T1.9全部完成。目标预制体外部调整及其他用户工作保持不动。

### 目标提示参考截图布局（2026-10-25，资源完成待外观验收）

- 按用户参考图，仅调整BattleObjectiveUI.prefab；白盒矩形复用既有RawImage组件与TMP字体，无新增外部图片、脚本或meta。新增中央ObjectiveBanner容器（宽度随窗口伸缩、高230），现有底板改暗色半透明，全屏背景改轻微黑色遮罩。
- 1920×1080基准：左侧目标文本距左176、中心y=-48，720×100、40号（30～40自动缩放）、左对齐；独立双竖条标记不会被运行时目标赋值覆盖。保留真实“击败在场所有敌人”示意与现有动态赋值，不照搬截图测试木桩条件。
- 右侧标题中心位于横幅宽度68%、y=70，560×155、120号；下方14号宽字距“战斗胜利条件”。以18个无射线白盒装饰节点拼出顶部/底部绿色边条、细分隔线、目标下划线、双层倒三角轮廓、标题下划线与4条斜纹，装饰放在文字后方。参考图右侧渐变/网点暂用半透明白盒近似，不声称正式美术还原。
- 静态核对：26个节点、101个序列化对象，无重复ID或悬空内部引用，父子归属和同级顺序一致；全部原fileID保留，唯一动态目标绑定及外部GUID集合未变。源码/Gen/meta/CanvasScaler、0.3秒淡入和0.5秒停留时序不变。
- 差异空白检查通过（仅Git换行提示）；未编译、执行测试、运行游戏、刷新Unity、生成、暂存或提交。待开发者确认横幅位置/透明度、标题与三角比例、目标文字可读性及淡入最终效果；回合布局及菜单历史待验收项继续保留。

### 回合信息参考截图布局（2026-10-25，资源完成待外观验收）

- 按用户截图仅调整 BattleRoundIntroUI.prefab：1920×1080基准，横条由845×200缩为660×140，锚点改右上、贴右边、中心距顶260（横条顶距190）；暗色底板同步缩小。
- 左侧 ROUND/no. 上下排列并横向压窄为原字宽65%，中间回合数字112号、字宽80%，右侧330×90浅色标题底板与72号深色阵营文字；文本不换行，数字启用72～112号自动缩放。复用现有字体，未引入截图同款字体或新美术资源。
- 保留35个序列化对象、全部fileID/引用、四项生成绑定及现有资源GUID；不改源码/Gen/meta/全局CanvasScaler。滑入仍由现有源码读取Prefab终点，回合数据、停留时长和敌方红字规则不变。
- 静态比较对象ID、引用与绑定一致，差异空白检查通过（仅Git换行提示）。未编译、执行测试、运行游戏、刷新Unity、生成、暂存或提交；待开发者确认右上位置、文字比例/裁切及我方/敌方滑入最终效果，不据此标记整个T1.6已验收。

### 准备页战斗菜单接线（2026-10-25，源码完成待运行验收）

- 用户确认菜单预制体无问题且已生成脚本，授权准备页ECS打开BattleMenuUI、菜单齿轮打开SettingsUI、菜单重开与撤退复用失败结算处理。本轮仅四份手写源码，不改Gen/Prefab/meta，不新增类或重新生成。
- BattlePreparationUI新增MenuRequested意图，队伍条目全部就绪后开放ECS，点击开始时禁用ECS；窗口销毁清空自有事件。Procedure在DisplayAsync前订阅菜单请求，复用整场token与既有ShowWindowAsync加载菜单，HasWindow阻止重复打开导致重复订阅。
- BattleMenuUI重开/撤退分别发送RestartRequested/ExitRequested，Procedure直接订阅既有RestartBattle/ReturnToMain，先Dispose取消旧场并释放Runtime及窗口，下次OnUpdate切回ProcedureBattle/ProcedureMain。菜单销毁清空自有事件，不建立第二条解绑链、不增加CTS或改战斗规则。撤退仍沿结算页只打开MainUI，不增加main场景加载。
- 菜单空白关闭只关闭BattleMenuUI返回准备页；齿轮通过GameModule.UI.ShowUIAsync打开设置并保留底层菜单，补SettingsUI关闭按钮返回菜单，其他设置功能仍是骨架。战斗ReleaseBattle新增关闭SettingsUI/BattleMenuUI，配合先取消后关闭，避免重开、撤退及异常离场残留覆盖页。
- 静态核对：菜单6、准备页4、设置页5个生成回调均有匹配partial实现；最新窗口根绑定为菜单11/准备页8/设置页9项，组件引用存在，未覆盖开发者最新条件嵌套实例及重生成后的TMP fileID。事件链、整场取消、销毁清理和既有重开/撤退路径已审阅，跟踪源码差异空白检查通过（仅Git换行提示）。
- 未编译、执行测试、启动游戏、刷新Unity、生成、暂存或提交。待开发者运行验收：ECS反复打开与空白关闭；齿轮打开及设置关闭返回菜单；菜单撤退回MainUI、再次进战斗无残留；菜单重开重走Loading/准备流程、队伍与开始按钮正常；原失败结算按钮不受影响。关卡标题/条件仍为预制体示意，不声称动态数据已接通。

### 战斗条件静态预制体提取（2026-10-25，静态完成待外观验收）

- 用户确认提取“标题条＋描述”为独立静态预制体，由BattleMenuUI直接摆放三份，不引入UIWidget类、异步动态加载或业务接线。
- 已将Conditions整理为StarCondition/VictoryCondition/DefeatCondition三组，每组包含Header（Accent/Title）和原描述文本。保留所有原fileID、11项组件绑定、绝对布局及开发者调整的胜利标题高度44.7；仅增加三个548×204无脚本容器。
- 新建 `Assets/AssetRaw/UI/UIWdiget/Battle/BattleConditionItem.prefab`，含BattleConditionItem/Header/Accent/Title/Description五节点，使用现有条件区样式及字体，无新脚本或UIBindComponent。
- 开发者已确认完成正常导入；读取Unity生成的真实GUID `0a03f005fd6176f448d1f382d4fd8397` 后，将三组替换为同一资源的三个静态嵌套实例，按实例覆盖组名、标题、描述、描述节点绑定名和位置等差异。保留窗口原11项绑定数组，三项TMP描述组件fileID不变；保留胜利标题44.7等窗口布局差异，同时不覆盖开发者新调整的源预制体（标题高度45、y=2和居中根锚点）。
- 静态核对：窗口103个序列化对象，恰有3个PrefabInstance引用新源资源，条目18个；无重复ID、悬空内部引用，实例覆盖目标及stripped对象均能定位到源文件，原11项绑定保持。窗口中的条件原节点由源资源提供，不再是三份独立拷贝。
- AI未运行Unity、刷新、生成或编辑meta、编译、测试、暂存或提交。待开发者在Unity确认三个实例外观、原描述绑定及源预制体修改的继承效果；存在实例覆盖的字段仍遵循Unity覆盖规则。

### 战斗菜单预制体（2026-10-25，资源完成待外观验收）

- 用户要求按截图红框制作独立窗口，未来由准备页 ECS 打开，展示本次关卡名、胜利/失败条件，齿轮进入设置页，并包含下方按钮。本轮只拼预制体，不生成脚本或接入业务。
- 新增 `Assets/AssetRaw/UI/UIWindow/Battle/BattleMenuUI.prefab`，按1920×1080基准制作右侧600×900暗色面板（右24、顶72），全屏暗色遮罩及底部空白关闭提示；标题右侧设置齿轮、星级/胜利/失败三段条件、成就/委托/重开/撤退两行按钮。成就和委托暂置灰且不可交互，其余按钮无持久化点击回调。
- 标题“关卡名称”、无三星条件、全灭敌方单位、我方全灭均为静态示意，不代表已读取关卡配置。预留11项 UIBindComponent 引用和 UIWindow 生成配置，但尚无 BattleMenuUI 类，不可视为已能通过 ECS 打开或关闭、打开设置、重开或撤退。
- 复用既有思源黑体 TMP 字体以及已导入的齿轮、锁、重开、撤退图标。齿轮/重开/撤退3张图片及其现有meta当前未跟踪，未暂存；未来提交须另核对这些依赖，不能仅提交Prefab。锁与字体已存在于跟踪内容。
- 静态核对：33个节点、139个序列化对象、11项绑定，无重复fileID、内部悬空引用或父子归属错误；10个外部GUID均定位到本地资源或Unity包，字体材质子资源ID存在。文本未发现尾随空白，`git diff --no-index --check` 仅输出LF/CRLF提示（新文件差异返回1），未发现空白错误。
- 未修改已有准备页/结果页/设置页或源码，未创建/编辑meta；新Prefab的meta等待开发者正常Unity导入。未编译、测试、运行、刷新Unity、生成脚本、暂存或提交。待开发者确认外观、字号、条件区和按钮排列；运行交互留待另行授权。
- 后续用户确认改名为 BattleMenuUI：资源与已由Unity生成的meta配对改名，保留GUID `91dd83f0c69485c4a9200278ec752917` 和meta原始内容；Prefab仅根节点名、UIBindComponent.className两处变化，保留用户最新布局。未发现对应C#类或调用引用，未生成代码、刷新或提交。

### 战前准备页参考布局与固定队伍（2026-10-25，源码/资源完成待运行验收）

- 用户授权按参考截图依次调整现有布局、物体及文字大小，允许白盒或既有素材；明确行动序列默认收起，底部只展示固定参战队伍。此次不扩展角色库、换人、拖拽排序、自动战斗或 HUD。
- 布局目标：缩小顶部人数/目标、统一顶部按钮位置，修正 Esc 标签；序列下移到队伍条上方并可展开/收起；底部候选条目压成横向白盒卡，开始按钮单独避让，保留现有 UIBindComponent 身份和全局 CanvasScaler。
- 数据接线：Procedure 在关闭首次 Loading 前等待准备页数据加载，读取 Session 的 TeamA 固定队伍。底部显示真实驾驶员/机兵/UnitId，头像用姓名首字白盒；只读序列显示本队默认顺序，不改变 Battle 的行动者选择规则，不伪造等级/战力或头像身份。
- 生命周期：UIModule.Resource 异步加载既有 UnitCandidateItem/BattleUnitActionSequenceItem，复用整场 token，缓存分支晚到实例先销毁再传播取消；Widget 归所属准备页销毁。条目就绪后开放序列入口与开战按钮，点击开战禁用重复输入；未实现的说明/筛选/右上按钮不承诺业务。
- 实际布局基于现有1920×1080：人数34号、目标28号且上下分行，说明170×60、筛选210×60、Esc120×60；行动序列入口54×96置于底部275，内容1760×210、提示1760×50且初始隐藏，展开提示明确是我方默认顺序、战斗中可切换行动角色。固定队伍区1590×216、左24底34、卡间距12；开始按钮保留190×190菱形容器并与卡区避让。卡片350×175，姓名28号、首字白盒50号、机兵及编号22号；序列项300×200，顺位100号、姓名24号，示例头像隐藏但资源引用保留。
- 保留原序列入口已有 Button，手写 BindMemberProperty 直接获取，不重复 AddComponent；静态监听在 RegisterEvent，销毁时解绑。既有 Gen 和三份 UIBindComponent 的组件数组未变。手写补充绑定候选 PilotInitial/MechName/UnitNumber，序列 SequenceNumber/PliotSlot/PilotInitial/PilotName；未创建新脚本文件或新增资源依赖。
- 静态核对：3份Prefab原有fileID全部保留，无重复ID、内部悬空引用或新增外部GUID，绑定节点唯一且层级路径与源码一致，序列Content/提示初始隐藏；本轮3份Prefab/4份源码/本文差异空白检查通过，仅有Git换行提示。未改Gen、meta或全局CanvasScaler，原IDE暂存及无关用户修改保留。
- 未编译、测试、运行或刷新 Unity，未生成、暂存或提交；不将静态核对视为 T1.4 验收完成。待开发者验收：准备页人数/姓名/机兵/编号与配置一致；默认收起且入口可反复展开/收起；序列只读、不开启换人或排序；顶部文字和底卡不遮挡，开战按钮不与卡片重叠；重开后数据刷新且仍默认收起，加载失败/取消不残留旧条目；开始后原目标/回合/HUD流程不变。

### 失败结果页撤退与重开（2026-10-25，开发者运行验收通过）

- 用户运行反馈：失败页撤退/重开点击无反应，明确撤退回主界面、重开重新进入战斗流程；HUD 缺项本轮不处理。根因是生成代码已绑定两个按钮，但手写回调只有 Yield 占位。
- BattleResultUI 撤退发送既有 ExitRequested，重开发送 RestartRequested；ProcedureBattle 分别消费为 ReturnToMain/RestartBattle。新事件由窗口 OnDestroy 清空，不重复注册生成监听，不修改 Gen、Prefab 或 meta；委托/教程仍保持占位。
- 两条路径先复用 Dispose 取消旧生命周期、关闭战斗窗口并释放 Runtime/统计/Presenter，再记录下一流程类型，下一次 OnUpdate 执行 FSM 切换，避免按钮回调重入。原返回 bool 改为单个 Type，互斥表达主界面或重开；初始化/更新/阶段异常仍沿原边界清理并原样抛出。
- 已核对 TE FSM 同状态切换仍调用 OnLeave/OnEnter，TE 场景模块允许已加载完成后的 Single 重载，YooAsset 每次场景加载创建独立 Provider。重开重新进入 ProcedureBattle，创建新 token、重置回合提示记录、重载 Battle 并从配置新建 Runtime/Session，重新经过战前确认与目标/回合提示，不局部重填旧场属性。
- 撤退与统计首页/胜利背景保持一致，仅切 ProcedureMain 打开 MainUI，不增加 main 场景加载；物理场景回切不在本轮修复范围，不据此标记其完成。
- 开发者运行后明确确认“结果界面与撤退和重开游戏流程没有问题”，批准本轮提交。按该确认将 T1.10.1 与 T1.10.2 当前交付范围记为验收通过；不推定已逐项执行长时间反复重战、状态/日志断言、统计数值或异常注入验证，其余专项检查归 T1.11 后续回归。
- 静态核对：按钮生成监听、手写意图、Procedure 订阅、事件销毁清理、同状态重入及资源释放顺序已审阅，修改源码差异空白检查通过（仅 Git 换行提示）。AI 未另行编译、执行测试、运行游戏、刷新 Unity或生成；本次提交只含两份手写源码及本文，不包含其他资源/配置、工程规范或原有 IDE 暂存，不 push。

### 历史：T1 收尾与后续制作排期（2026-10-22）

> 本节保留当时估时与范围，不作为当前完成状态。2026-11-15近期顺序与V1/V2/L1/F1范围见顶部“近期排期调整”；下文E阶段瞬移和表现/编辑器后置安排已被该调整覆盖，A～D实际结果以最新进度为准。

执行顺序：**结果页 → 重战/返回 → 统计 → 最小 Luban 迁移 → 基础战斗镜头 → T1 其余缺口与完整回归 → 地形与寻路 → 后续战斗机制**。本节覆盖旧“先在 T1.4 前迁移 Luban”和四档镜头安排；保留既有任务编号，追加 T1.13，不重写主计划旧 Sprint 编号。角色库、上下阵与拖拽布阵仍归 Sprint 9，不提前。

| 阶段 | 顺序与任务 | 交付与验收节点 | 粗估有效工作日 |
|---|---|---|---|
| A1 | T1.10.1 胜利/失败结果页 | 从 Session.Outcome 映射玩家胜败，停止战斗输入且不再播放下一阵营提示；程序异常不伪装为战败；不加奖励、经验、掉落或评级 | 1～2 |
| A2 | T1.10.2 重战、返回与再次进入 | 释放旧场后按同一配置创建全新 Session，恢复站位、耐久/AP、回合、日志、选择与高亮；返回后再次进入无旧对象/回调 | 2～3 |
| A3 | T1.10.3 只读统计 | 按单位统计实际造成/承受伤害和击杀，过量伤害不计；统计关闭回到结果页，不修改战斗状态 | 1～2 |
| B | T1.12.1～T1.12.4 最小 Luban 迁移 | 数据工程/导出链 → 异步加载 → 装配来源替换 → 迁移等价与重战隔离；A 阶段流程不变，只替换配置来源 | 3～5 |
| C1 | T1.8 八档观察方位与行动者居中 | 相邻档位 45°、共 8 档，循环回初始方位；固定配置俯角，每个角色开始行动时居中；射线/高亮/血条朝向正确 | 1～2 |
| C2 | T1.13.1 镜头拖拽平移 | 棋盘平面平移、观察焦点边界、点击/拖拽区分；拖动不提交选择、移动或攻击 | 1～2 |
| C3 | T1.13.2 限幅滚轮缩放与输入整合 | 最近/最远限制、俯角不变；UI 与流程阶段输入隔离，重战/离场正确恢复和释放镜头状态 | 1～2 |
| D | T1.4/T1.7/T1.9 补漏与 T1.11 回归 | 固定队伍信息、现有武器/技能路径、角色指令实际状态、各窗口输入隔离、配置错误、八档镜头及反复进出；按验收证据结束 T1 | 2～4，新增功能缺口另估 |
| E | Sprint 5 地形与寻路 | 通行性/地形 Cost → Dijkstra 可达范围 → A* 路径 → 调试可视化 → 按需扩充 Luban 地形数据；单位仍瞬移 | 4～7 |

- 阶段 A 先形成胜利/失败、统计、重战、返回/再次进入的基线，再迁移配置，便于检查等价性。当前异常返回只打开 MainUI，不加载主场景；A2 开工前确认正常返回是否实际切回 main 场景，不将两者混同。
- B 放在寻路和新技能内容前，避免新增数据继续堆入 SO 后再次迁移。本会话项目范围搜索只定位到 Skill 示例数据工程，未定位到正式战斗 luban.conf、ConfigSystem/Tables；需先核实/建立工具链，额外排障时间另计。只迁移当前关卡、初始阵营/站位、驾驶员、机兵、普攻及现有技能，不同时改数值和玩法。
- B 中生成代码归 GameProto，数据归 YooAsset；GameLogic 将配置转换为既有 Battle Data，Battle 不引用 Luban/Unity/GameProto。采用异步加载并明确资源持有与释放，不直接照搬同步懒加载模板；场景引用、材质和镜头调试参数留在表现配置。生成、导表和 Unity 导入仍需开发者确认，不自动执行。
- C 的最终范围为八档（每档 45°），不是讨论过程中的四档 90°。初始方位可配置，默认 45°俯角仅配置可改；手动旋转只改变观察方位，不改变角色逻辑朝向。居中保留当前角度与缩放，手动平移后不每帧拉回，下一个角色开始行动时再居中；同阵营内换角色也要触发，不仅阵营交接。
- C 优先保证棋盘边缘行动者居中，平移限制观察焦点范围，不强求整个画面永不露出棋盘外。拖拽键位、角色移动后的跟随方式和具体缩放/边界参数在镜头开工时确认。当前棋盘在左键按下时提交点击；若使用左键拖拽，必须先区分点击/拖拽再提交，不能拖完才撤销已发生的战斗操作。UI 上的手势不穿透，提示/结算/离场的镜头启停规则一并明确。
- D 不把隐藏角色指令区域当成完成；若补指令需要新技能机制，独立拆任务与估时，不为清空任务表提前搭建完整技能系统。旧 UI Toolkit HUD 已静态退役，不恢复或重复删除。既有异常退出及完整回归待验收项仍保留。
- E 不加入逐格移动动画、表现导演、高低差、ZOC 或 LOS。后续同类单体技能优先复用现有契约和 Luban 增加内容；新效果按具体玩法拆分，多部位/资源/命中/状态等沿后续 Sprint 渐进实施，不重做已完成的最小技能核心。
- 粗估条件：单人有效开发日，含逻辑、必要 UI 接线和基本自验，不含正式美术、等待资源、长时间联调；T1 收尾约 12～22 日，Sprint 5 另约 4～7 日，八档完整覆盖与工具链/回归新增缺口另计，不是交付承诺或测试执行授权。
- 制作可并行：A1/A2 期间准备结果 Prefab、胜败表现和按钮；A3 准备统计页/条目；B 整理现有数据与稳定 ID；C 准备旋转按钮和操作说明并确认手感；D 按固定清单记录问题，不同时扩展新玩法。代码依赖仍按上表顺序推进。
- 本轮只确认排期与规范，未开始以上实现，未运行编译/测试/游戏/Unity 刷新，未导表、暂存或提交。

### 设置页与行动序列资源补交（2026-10-24，资源/源码骨架，运行待验收）

- 用户追加批准：SettingsUI、SettingsChoiceItem 两个 Prefab，SettingsUI/SettingsChoiceItem 手写脚本及四份配套脚本，BattleUnitActionSequenceItem.prefab，以及全部现有文件/相关目录 meta，原清单共27文件。本节补充上轮提交时排除 Settings/行动序列条目的范围决定，不改变战斗结果/统计实现。
- 静态依赖核对发现行动序列条目还引用四张未提交图片；用户另行批准两张 ItemFrame 底图/边框、Character_Sample_04 示例头像、Icon_Arrow_Fast 箭头及现有 meta 共8文件。仅补这些必要图片，不整包加入第三方内容；本批共35份资源/源码/meta，另同步本文。
- 六份 C# 按现有路径与内容纳入，保留现有生成绑定与手写 partial，不重生成、不迁移文件、不手改 meta。设置页当前仍为 UI 骨架，关闭、分页和前后选项按钮仅有原占位方法；不声称已实现设置值保存、运行时应用或正式入口接线。
- 3个 Prefab 的17个外部 GUID 已定位到原有跟踪内容、Unity 包、本批资源及获准图片，序列化内部 fileID 引用闭合，源码/Markdown 空白检查通过。完整索引空白检查未通过，167处均为 Prefab/meta 的序列化空字段尾随空格，保留原文件。未编译、执行测试、运行、刷新或生成；资源外观、节点绑定的运行效果和按钮业务验收仍由开发者处理，不用提交代替功能验收。
- 使用独立索引进行本地提交，不 push；原三份 .idea 暂存及其他素材、字体、项目设置和工程文档改动保持不动。

### UI 业务规范全面复审与提交收口（2026-10-24，静态完成，运行待验收）

- 已复审 UI 目录全部 37 份非 Gen 脚本（11 份窗口、26 份 Widget/Item/Presenter/辅助）。UI GameObject 加载统一走基类采用的 `UIModule.Resource` / `IUIResourceLoader`；修正 BattleHUDItemList 的直接资源模块加载，统计页保持既有正确入口。地址有效性查询保留，不扩展加载器接口，不把全局可替换入口误写成窗口私有加载器。
- 将 LoadingUI、DurabilityBar、ActionPointBar、BattleObjectiveUI、BattleRoundIntroUI 的补充组件/成员查找归入 BindMemberProperty；将 WeaponItem、AbilityItem、BattleActionControlWidget、AbilityConfirmItem、BattleHUDUI 的静态监听归入 RegisterEvent，初始化仍放 OnCreate。动态条目继续在实际创建点订阅；BattlePreparationUI 删除空 OnCreate，并在 OnDestroy 清空自有事件。未实现的按钮/组件不新增占位业务。
- ProcedureBattle 的回合提示地址同步为 `BattleRoundIntroUI`，与现有 Prefab、Window 特性及生成类改名一致，避免仍查找旧地址。权威 UI 生命周期文档和 AGENTS 入口同步加载规则、职责钩子及 AddUIEvent 的实际自动清理范围。
- 保留最新决定：统计 DisplayAsync 不接 token、不新增 CTS，只在全部行加载完成后开放返回/首页；统计是阻挡射线的普通覆盖页，关闭返回结果页。胜利背景与统计首页沿既有 ProcedureMain 回 MainUI，不加载主场景；重战及失败页其他按钮未接线，T1.10.2 仍未完成。当前统计 Prefab 的首页节点未激活，事件接线不等于已展示该按钮。
- 用户批准本地提交结果/统计接线、统计纯 C# 源码与六个测试源码、必要战斗 UI 迁移和本轮规范修正；页头依赖的 back/home 两张第三方图标及现有 meta 单独获准。Settings、未使用行动序列条目、其他第三方/字体/项目设置及 IDE 改动不纳入；原有三份 .idea 暂存保留，不 push。AGENTS 仅暂存两条 UI 规则，其他工程规范改动留在工作树。
- 已静态核对加载入口、生命周期顺序、生成绑定与 Prefab、迁移 GUID/地址及提交范围；17 个 Prefab 的 27 个外部 GUID 均能在所选索引或现有 Unity 包找到。所选源码/Markdown 的 `diff --check` 通过；完整索引检查未通过，178 处均为 Unity Prefab/meta 序列化空字段尾随空格，保留原资源格式，不手改 meta。未编译、运行测试、启动游戏、刷新 Unity 或生成；测试源码存在不代表测试执行通过。
- 待开发者验收：胜败结果、统计数值/顺序与反复往返、加载时导航禁用及完成后恢复、覆盖页输入阻挡、回合提示地址和既有动画、返回/再次进入无旧对象或回调。未以本次提交替代运行验收。

### 无 token 统计加载仅恢复交互门禁（2026-10-24，源码完成待运行验收）

- 用户已自行移除统计 DisplayAsync 的 token 和取消处理，并明确只恢复交互门禁；本节覆盖下方“统计条目加载复用整场 token”的旧决定。保留当前无 token 的资源加载与 Widget 创建循环，不加回取消源或额外状态，不修改 Procedure/框架。
- BattleStatisticsUI.OnCreate 禁用页头返回/首页，全部条目加载赋值后启用（零条目也启用）；PageHeaderWidget 恢复 SetNavigationInteractable，只设置两个 Button.interactable。异常时不会执行末尾启用，不增加 finally 放行；本轮不实现动画，后续动画完成时序按实际需求调整。
- 备份 4 份目标至 `.factory/task-state/statistics-gate-only-before-20261024-01/`；源码差异确认仅恢复交互开关及两处调用，4 份目标差异空白检查通过，Procedure/Gen 两份保护哈希不变，仅有 Git 换行提示。未编译、测试、运行、刷新、生成、暂存或提交。待开发者验收首次/再次打开时加载中不可返回、完成后恢复，正常返回/首页行为不变。

### 统计加载完成后开放导航（2026-10-24，历史；统计 token 策略由上节覆盖）

- 用户明确选择：统计条目加载完成前不允许点击返回/首页，删除统计页独立 CTS，但加载继续复用整场战斗 token。本节覆盖历史“统计加载中返回”及 linked CTS 决定，不修改基类 Widget 加载方法。
- BattleStatisticsUI 在 OnCreate 禁用页头导航，DisplayAsync 完成全部条目创建/赋值后才启用，加载失败不会启用。页头通过手写 SetNavigationInteractable 设置两个 Button 的 interactable；订阅归 RegisterEvent，未修改 Gen/Prefab/meta。加载仍走 UIModule.Resource，保留整场离场取消、迟到实例销毁及非取消空结果异常。
- ProcedureBattle 删除 `_statisticsLifetime`、linked CTS、单页取消释放及对应异常分支；统计加载直接使用 `_lifetime.Token`。防重复打开使用框架 HasWindow（首次加载前已同步入栈）；返回直接关闭统计页，整场离场仍先使生命周期失效并取消，再关闭页面，失败入口继续按整场身份清理并原样抛出。
- 已备份 5 份目标至 `.factory/task-state/statistics-navigation-before-20261024-01/`；三份源码差异、页头先绑定后使用、导航仅在全部行完成后启用、同步入栈防重及整场身份隔离已静态核对，独立 CTS 引用无残留，5 份目标差异空白检查通过，3 份保护哈希不变，仅有 Git 换行提示。未编译、测试、运行、刷新、生成、暂存或提交。
- 待开发者验收：首次/再次打开时，条目加载期间返回和首页均不可点击；全部加载完成后恢复交互（含零条目）；重复点统计不启动重复加载；正常返回只关统计页，首页回 MainUI；整场离场与加载失败不继续使用已关闭页面。不再将“加载中返回”作为受支持交互或验收项。

### 统计条目使用 UI 资源加载入口（2026-10-24，源码完成待运行验收）

- 按用户要求，BattleStatisticsUI.DisplayAsync 改用与 UIBase/UIWindow 一致的 `UIModule.Resource.LoadGameObjectAsync`（IUIResourceLoader），不直接调用 GameModule.Resource。UI 默认加载器透传本页 token，实例仍在 Destroy 时自动归还资源引用；保留现有取消检查、迟到实例销毁、非取消空结果异常及 CreateWidget 注册。
- 不改用现有 CreateWidgetByPathAsync：该包装不接受调用方 token，加载后直接创建 Widget，不承接当前“统计加载中返回”的取消/迟到结果处理；本轮不扩展框架、不改 Procedure 或其他 UI。
- 修改前 3 份文件已备份至 `.factory/task-state/statistics-ui-loader-before-20261024-01/`。静态核对确认源码仅替换一处加载入口，方法签名、token 透传与销毁归还契约一致，原直接资源模块调用无残留，3 份目标差异空白检查通过，仅有 Git 换行提示。未编译、测试、运行、刷新、生成、暂存或提交，既有 Unity 待验收项继续保留。

### 关闭结果/统计页时的重复解绑精简（2026-10-24，源码完成待运行验收）

- 删除 ProcedureBattle 在关闭结果页/统计页前的四处 C# 事件解绑及仅供解绑使用的 `_result` / `_statistics` 字段和赋值。两页自身 `OnDestroy` 已清空对应事件，CloseUI 同步调用该清理；不重复建立释放责任方。此项覆盖下方事件化初版中“Procedure 先解绑再关闭”的描述。
- 框架 RemoveAllUIEvent 仅清理 AddUIEvent 记录的监听，不自动注销任意 C# 事件或 Button 监听。本轮依赖 UI 自身的销毁清理；保留背景 Button 的解绑、统计页先取消/释放 CTS 再关闭的顺序、HUD Presenter 的独立清理以及现有异常传播。
- 已备份 3 份目标文件至 `.factory/task-state/ui-close-cleanup-before-20261024-01/`；仅修改 Procedure 与任务记录，不改 UI/框架、Prefab、Gen 或 meta。源码差异与字段引用静态核对完成，3 份目标的差异空白检查通过，3 份 UI/框架保护哈希不变，仅有 Git LF/CRLF 提示。未编译、测试、运行、刷新、生成、暂存或提交；既有 Unity 待验收项继续保留。

### UI 生命周期职责规范与结果页调整（2026-10-24，源码/规范完成，运行验收仍待开发者）

- `BattleResultUI` 的背景 Button 查找移至 `BindMemberProperty`，监听注册移至 `RegisterEvent`，删除不再需要的 `OnCreate` override；原有 `OnDestroy` 解绑、胜败交互和事件意图不变。本轮不改 ProcedureBattle 或其他 UI。
- `AGENTS.md` 增加 UI 业务优先使用基类职责钩子的入口要求；权威 `.claude/skills/tengine-dev/references/ui-lifecycle.md` 明确生成绑定、补充成员绑定、事件注册、一次性初始化、每次显示刷新与销毁清理的分工，修正“BindMemberProperty 通常跳过”和注册事件一概自动清理的旧表述；不手改 Gen，不添加空钩子，不机械迁移无关 UI，动态对象监听遵守实际创建时序和所有权。
- 修改前 5 份文件已备份至 `.factory/task-state/ui-hooks-before-20261024-01/`。本轮源码与规范相对备份差异已审阅，差异空白检查通过，ProcedureBattle、结果页 Gen 与 Prefab 的 3 份保护哈希不变；未编译、测试、运行、Unity 刷新、生成、暂存或提交。上轮结果/统计接线的 Unity 待验收项继续保留。

### 结果与统计页按钮事件化（2026-10-24，源码完成待运行验收）

- 用户确认：统计页覆盖结果页并阻挡射线即可，不要求隐藏/销毁底层结果页；统计返回只关闭本页，首页结束战斗回主界面。胜利结果点击背景退出战斗；失败背景不退出，留给对应按钮。失败页重开/撤退/委托/教程本轮暂不扩展，不视为完成 T1.10.2。
- 删除结果页 `WaitStatisticRequestedAsync`、两页点击等待 CompletionSource 和 `ShowResultAsync` 的 `while (true)`。结果页发送 StatisticsRequested/ExitRequested，统计页转发页头 BackRequested/HomeRequested；Procedure 打开页面、传入同一份统计数据并统一处理返回。进入结果阶段的异步任务显示完结果页即可返回，阶段仍保持 Result。
- `PageHeaderWidget` 新增 HomeRequested；结果背景复用现有独立 Button，失败时禁用其交互；统计页现有全屏背景 RaycastTarget=1，继续普通 UI 层覆盖，无 Prefab/Gen/meta 修改。统计快照和聚合算法不变，不增加不可变集合复制。
- Procedure 为每次统计打开保存 linked CTS，允许加载行期间返回/首页；先取消加载、解绑事件再关闭窗口，整场退出同时释放引用和统计数据。资源缓存分支不保证取消，因此加载返回后清理迟到实例；非取消的空资源直接抛出明确异常，不重试、不跳行、不兜底。统计加载入口清理失败场并原样重抛，正常返回取消不触发战斗异常退出，旧场异常仍按整场身份隔离。
- 首页与胜利背景统一释放本场 Runtime/窗口，下一次流程更新切 ProcedureMain 打开 MainUI。沿用既有主流程，不加载 main 场景；不声称完成物理场景回切或重战。
- 备份 6 份文件至 `.factory/task-state/battle-result-events-before-20261024-01/`。四份源码相对本轮备份差异已审阅，事件订阅/解绑、正常取消、旧任务隔离、失败原样抛出、无点击等待循环已静态核对；16 份保护文件哈希不变，差异空白检查无问题，仅有 Git 换行提示。未编译、测试、运行、Unity 刷新、生成、暂存或提交。
- 待开发者验收：数据统计按钮反复打开、返回只关统计页；行加载中返回不残留条目且可重新打开；统计首页/胜利背景退出后回 MainUI；失败背景不退出、其他按钮不误触背景；统计背景不穿透；再次进入无旧回调或窗口。既有待运行验收项仍保留。

### 战斗结果页与只读统计接线（2026-10-24，初版；点击等待循环由上方事件化覆盖）

- T1.10.1：`ProcedureBattle` Result 阶段显示 `BattleResultUI`，固定 TeamA 为玩家阵营，`Session.Outcome.WinningFaction` 映射作战成功/作战失败；失败时显示失败专属按钮区（委托/教程/撤退/重开），胜利时隐藏。程序异常仍走既有失败回收直接返回主流程，不经过结果页，不伪装为战败。重开/撤退/委托/教程按钮保持未接线，归 T1.10.2；结果页当前仅“数据统计”可反复打开。
- T1.10.3：新增纯 C# `MechStorm.Battle.Statistics`（`BattleStatisticsBuilder`/`BattleStatisticsReport`/`BattleUnitStatistics`），从 `Session.ActionLogs` 聚合成功普攻与技能的实际造成/承受伤害（DurabilityBefore−DurabilityAfter，运行时已在 0 截断，过量伤害不计）与击破数（DurabilityAfter==0），按注册表顺序覆盖双方全部单位（含阵亡）。EditMode 测试覆盖普攻、技能、致死/过量伤害、双方互击、失败操作与零战斗。
- `BattleStatisticsUI.DisplayAsync` 动态加载 `BattleUnitStatisticsItem` 行填充 Content（VerticalLayout 自动排列），页头返回即关闭并回到结果页；`PageHeaderWidget` 新增 `BackRequested` 事件；统计只读，不修改战斗状态。`BattleUnitStatisticsItem` 按Prefab UIBindComponent 六项绑定补 Gen 与实现类；维修耐久暂无数据源，保持 Prefab 占位“—”。`ReleaseBattle` 补关闭两个新窗口。
- 已备份 7 份文件至 `.factory/task-state/battle-result-statistics-before-20261024-01`。未编译、测试、运行、刷新、生成 meta、暂存或提交；结果/统计 UI 实现类与 Prefab 本属未跟踪的用户改动，仅按修改前原文件备份。
- 静态核对通过：新文件与四份修改文件的引用一致性、Gen 绑定顺序与 Prefab 一致、`LoadGameObjectAsync(location, parent, token)` 与 `CreateWidget(GameObject)` 调用形状、Result 循环取消语义与 ReleaseBattle 关闭顺序已审阅；未执行运行验证。
- 待开发者验收：胜利/失败两态文案与失败按钮区显隐；统计行数值与顺序（双方四台，含阵亡）；统计与结果页可往返；结算期离场/重入无旧窗口残留；既有异常退出路径仍直接回主流程。

### 战斗异常退出并返回主流程（2026-10-21，源码/规范完成待运行验收）

- 用户明确决定：异常时退出战斗流程、回到主流程，以便重新请求战斗会话。此决定覆盖下方“不自动返回主界面”的历史策略；不新增失败弹窗、自动重试、登录跳转、服务器会话协议或结算功能。
- InitializeBattleAsync、RunBattlePhaseAsync 与 OnUpdate 的同步战斗更新统一调用 HandleBattleFailure：只有生命周期归属仍匹配才 Dispose 本场并记录 `_returnToMain`；下一次流程更新先切换到 ProcedureMain，不再继续战斗更新，避免异步续接直接重入 FSM 切换。
- 原异常在各捕获入口使用 `throw;` 继续上报，不吞异常、不重复日志。正常离场取消已先使归属失效，不产生恢复请求；旧场迟到异常仍可诊断，但不能释放或跳转新场；每次 OnEnter 重置退出请求并创建新生命周期。
- ProcedureMain 沿用现有行为：重新打开 MainUI、清空进入战斗请求并重新监听 RequestBattle，玩家可再次点击进入战斗，创建新的客户端 BattleSession。当前没有服务器会话服务，不声称已经实现重新请求服务器战斗会话；不新增主场景加载，主界面沿用当前场景。
- 工程规范 4.4/4.5 与 AGENTS 摘要明确区分“猜测性兜底”和已授权的失败退出：后者可在所属异步入口或最外层同步更新入口执行，仍需保留归属隔离、正常取消语义与原异常上报。框架独立 UI 任务不保证回传异常，本轮不修改 TE 或监听全局异常。
- 已备份 7 份文件至 `.factory/task-state/battle-return-main-before-20261021-01`，另记录 82 份保护文件 SHA256；保留上轮 UI 精简，不改 Main/UI/TE/Prefab/Gen/场景/meta，不编译、测试、运行、刷新、生成、暂存或提交，三份原 .idea 暂存保持。
- 静态核对通过：两个 partial 相对备份的差异、三个异常入口的清理/原样抛出、先确认归属再失效/取消的时序、下一次更新切主流程与重入重置已审阅；大括号计数配对，7 份目标文件编码/换行与差异空白检查通过，82 份保护文件 SHA256 不变，本地工作台仍被 Git 忽略。未执行运行验证。
- 待开发者验收：场景地址/场景绑定错误、目标/回合/HUD 初始化错误以及同步战斗更新异常后返回 MainUI；再次进入创建新场；正常取消和旧场迟到错误不干扰新场；正常五阶段、动画与输入门控不变。

### 最新 Agent 原则复审落实（2026-10-21，源码/规范完成待运行验收）

- 用户批准落实五项审查结论：目标/回合动画和 HUD 初始化直接使用整场 token，删除窗口销毁取消源、linked CTS 及对应清理；不增加外部关闭或抢占语义。
- 删除 ActionItemsReady、Presenter 的初始化/销毁状态检查、HUD.Closed 备用释放链，以及 Presenter 普通刷新/输入中的 `_view == null` 静默守卫。Procedure 仍等待初始化完成才构造 Presenter，离场先取消、解绑 Presenter 再关 HUD；Dispose 的幂等判断保留。
- 删除 BattleObjectiveUI 和 LoadingUI 的绑定预检查，错误由生成代码诊断和直接使用暴露；删除 Procedure 中 HUD 初始化后及回合提示关闭后的重复隐藏。保留 HUD 显示许可及 OnSetVisible 对 TE 显隐重算的拦截。
- 删除两个动画循环在带 token 的 Yield 后紧接着执行的重复取消检查；仍保留播放入口检查、整场取消、不可取消场景加载后的检查、旧场身份隔离、窗口加载未完成检查、两个异步入口的失败清理和实际输入门控。五阶段及 0.3 秒动画、0.5 秒停留不变。
- 工程规范 4.4 与 AGENTS 摘要同步强调：初始化顺序就是内部契约；释放由所有者统一编排；同一生命周期不叠加取消源；状态切换和框架已覆盖的取消检查不重复；明确且易改的内部错误直接暴露。
- 保留开发者已删除的准备按钮禁用逻辑和回合绑定预检查，不恢复外部改动。备份 11 份文件至 `.factory/task-state/review-fix-before-20261021-01`，另记录 17 份保护文件的 SHA256。未编译、测试、运行、刷新、生成、暂存或提交。
- 静态核对通过：六份源码相对本轮备份的差异和调用顺序已审阅，删除项无残留引用，括号计数配对，11 份文件换行风格与 UTF-8 BOM 保持不变，差异空白检查通过，17 份保护文件 SHA256 不变；本地工作台仍被 Git 忽略。
- 待开发者验收：五阶段及动画时长不变，首次和阵营提示期间 HUD 不提前显示；准备/动画/HUD 初始化中离场后无残留，重入不受旧场影响，资源加载未完成仍显式报错。

### 窗口请求记录精简与加载失败显式化（2026-10-21，历史；UI 生命周期保护由上方精简覆盖）

- 删除 ProcedureBattle 中 `_loadingRequested`、`_preparationRequested`、`_objectiveRequested`、`_roundRequested`、`_hudRequested` 五个窗口请求标记及对应 if 包装。TE 窗口在加载完成前已入栈，`CloseUI` 对不在栈中的窗口为空操作，离场直接调用关闭即可。
- 删除等待中的 `IsDestroyed` 条件与对应 throw，并移除 HUD 显示、阶段退出和首回合提示中不可达的销毁判断。窗口由流程独占关闭，离场先取消整场 token，不为外部关闭增加分支。
- 新增 `ShowWindowAsync<T>` 统一获取窗口。TE `ShowUIAsyncAwait` 60 秒超时后会返回未加载完成的窗口，原实现会在 `IsReady` 上无限等待；现在抛出 `GameFrameworkException`，清理仍由 `ReleaseBattle` 关闭已入栈窗口。已知取舍：加载超过 60 秒会显式失败，而不是继续等待。
- 再次收敛：UI 脚本的 `IsReady` 全部删除。`BattleHUDPresenter` 已通过 `_view` 空值与 `Closed` 解绑处理销毁，窗口只由 Procedure 独占关闭，因此不再为“窗口已销毁仍被引用”维护存活标记。
- 准备确认标志收敛：删除 `BattlePreparationUI.BattleStartRequested`，点击“进入战斗”改为发出 `EnterBattleRequested` 事件，`ProcedureBattle` 用 `UniTaskCompletionSource` 等待；点击后按钮即禁用。按钮防连点尚未实现，本轮不为边界极限情况增加标志。
- 复核后的收敛：资源地址校验合并进 `ShowWindowAsync<T>`（五处重复校验合为一处，LoadingUI 同样校验）；删除五处 `WaitUntil(IsReady)`，因为框架在 `IsLoadDone` 后同步执行 `OnCreate`，五个窗口的 `IsReady` 都在 `OnCreate` 中同步设置；删除只被调用一次的 `OpenLoadingAsync`、`OpenHUDAsync` 包装；场景判断去掉 `isLoaded`（框架返回前已等待 YooAssets 句柄完成），保留 `IsValid`（同名场景加载中框架返回无效 Scene 并只记录日志）。try/catch 仅保留 `InitializeBattleAsync` 与 `RunBattlePhaseAsync` 两处释放入口。备份 5 份文件至 `.factory/task-state/review-before-20261021-02`；未编译、未运行、未提交。
- 工程协作文档 4.4 补充“幂等清理直接调用”和“等待外部结果必须有明确出口”；AGENTS.md 新增“通用工程原则（摘要）”，供 Agent 直接遵循。
- 删除 InitializeBattleAsync 与 RunBattlePhaseAsync 中的 OperationCanceledException 分支。取消由 Dispose 先置空归属后触发，外层 catch 的 IsCurrent 守卫本就不执行；Forget 默认不上报取消。工程协作文档新增 4.5“异常捕获时机”及交付检查项，AGENTS 摘要同步。备份 6 份文件至 `.factory/task-state/try-catch-before-20261021-01`；未编译、未运行、未提交。
- 备份 6 份文件至 `.factory/task-state/window-request-before-20261021-01`；未编译、未运行、未提交。

### 准备窗口所有权与框架契约优先（2026-10-21，源码/规范完成待运行验收）

- 用户要求删除准备窗口意外提前关闭的防御，并明确框架已处理异常/null或已覆盖大部分预期外情况时，业务层不要重复兜底。准备窗口目前由Procedure独占关闭，没有正常的外部关闭入口；不为假设中的所有权违规增加分支。
- 删除 WaitForBattleStartAsync 中准备就绪与确认等待的 IsDestroyed 条件及两处对应throw；保留实际需要的 IsReady 等待与 BattleStartRequested 确认，二者均使用整场token，离场仍先取消再关闭。正常确认后才关闭准备并进入Starting，无额外等待或恢复。
- 工程协作文档4.4新增“框架契约优先，业务不重复兜底”及“按所有权判断生命周期风险”，AGENTS索引同步突出该要求；框架覆盖多数情况不等于保证所有失败，只有明确、实际可达且未被底层覆盖的业务风险才补充处理。长期架构记录准备窗口所有权；未来新增返回/关闭入口时再设计取消语义。
- 本轮仅修改准备等待和对应规范记录，不扩展为全项目删检查，不改框架、UI手写类、Prefab、Gen、场景或meta。已备份33份文件至 `.factory/task-state/preparation-owner-before-20261021-01`；未编译、测试、运行、刷新、生成、暂存或提交。
- 静态核对通过：准备窗口两处等待仅保留就绪/确认与整场token，确认及离场关闭顺序不变；源码/规范差异已审阅，空白检查通过，27份保护文件哈希不变，原三份.idea暂存保持。
- 待开发者验收：准备UI完成绑定后关闭Loading，单次确认正常进入Starting；准备期离场取消等待并回收，重入不受旧场干扰。不把直接从外部CloseUI准备窗当作受支持业务或为其增加测试兜底。

### 战斗异常暴露与契约精简（2026-10-21，历史；准备销毁检查由上方覆盖）

- 用户进一步指出：防御是否必要取决于场景，开发错误应直接暴露，而不是统一兜底。已授权按“开发错误传播、正常取消安静结束、明确可恢复失败才恢复”的原则实施；覆盖下方历史资源错误自动返回主界面与_failed标记方案。
- 删除 `_failed`、OnUpdate自动转ProcedureMain分支和 HandleBattleFailure；两个异步任务入口只安静处理本场token取消，其他异常仅在整场身份匹配时 Dispose 本场，然后 `throw;` 继续传播，由现有UniTask/Forget通道报告原异常，不再重复Log.Error或自动恢复。不新增异常分类框架、错误UI或重试。
- 基于当前TE泛型创建契约删除五个窗口结果null判断；HUD进入不重复验证初始化已保证的非空/IsReady/ActionItemsReady，仅保留等待期间可能被关闭的IsDestroyed检查。资源赋值前已有token检查且无异步间隔，移除重复身份判断及无用lifetime参数；场景进度回调保留整场身份隔离后直接使用已创建Loading。
- 保留真实边界：资源地址/场景有效性、唯一且有效的SceneBindings、窗口完成OnCreate的等待及销毁检测、不可取消场景加载后的token检查、部分初始化与重复离场的安全释放、即时输入门控和五阶段合法转换。五阶段及准备/目标/首回合/HUD顺序不变，Result仍无结算界面。
- 工程协作文档4.4补充“清理不等于恢复”，明确检查后抛出具体契约错误并非兜底；问题在于将异常吞掉或擅自恢复。长期架构同步异常传播边界，AGENTS既有索引继续生效，不重复正文。
- 已核对TE内部UI加载为独立异步任务，其绑定/加载异常可能直接走框架异常通道，不能假定传回Procedure；本轮不改TE、不增加超时/轮询恢复，也不声称所有框架异常都能自动完成Procedure清理。
- 备份33份文件至 `.factory/task-state/battle-error-boundary-before-20261021-01`。静态核对通过：两源码相对备份差异、辅助方法签名/调用、取消/清理/重抛路径与五阶段输入门控已审阅，原自动恢复路径无残留，源码/文档空白检查通过；27份保护文件哈希不变，原三份.idea暂存保持。不修改TE/Prefab/Gen/场景/meta，未编译、测试、运行、刷新、生成、暂存、提交或push。
- 待开发者验收：正常五阶段流程/阵营交接/致胜Result不变；Procedure可观察的资源/场景绑定或阶段错误不再返回主界面，原异常在Console暴露、当前流程停止且释放；正常离场取消无误报，重入后的场不会被旧任务清理。框架内部加载异常沿原框架路径暴露，其传播能力不在本轮修改范围。

### 五阶段防御精简与 Agent 规范（2026-10-21，历史；通用恢复策略由上方覆盖）

- 用户指出五阶段实现存在过度防御，授权精简并将通用要求写入 Agent 对应文档。五阶段、合法转换、准备前加载场景/单位、目标→首回合→HUD初始化、Playing同步开放，以及结束优先于阵营交接均保持。
- 当前阶段没有独立抢占需求，移除阶段级 CTS 与阶段身份，异步步骤完成后才推进，离场使用整场 token 取消；加载后及推进前的取消检查、进度回调/迟到异常的整场身份隔离仍保留。
- 删除 OnUpdate 与 ChangeBattlePhase 的重复异常兜底，保留初始化/阶段异步任务入口的统一日志与失败回收；异常记录保留完整异常信息，不静默丢失堆栈。Playing 更新直接使用进入条件保证的 HUD/Presenter，不重复判空或检查就绪；失败事实用 `_failed` bool 表达，不保存无消费方的 Exception。
- 正常准备/提示窗口由对应顺序步骤关闭，失败/离场由 ReleaseBattle 统一回收，退出阶段不再重复关已完成的提示窗口。窗口请求记录、部分初始化释放、销毁边界检查与 Session 变化后的即时输入门控仍保留，不机械删除所有防御。
- `ENGINEERING_COLLABORATION_GUIDELINES.md` 新增“4.4 避免过度防御”和交付检查项，覆盖边界校验/内部契约、禁止静默掩盖错误、异常捕获责任、按并发需求设计取消、状态的语义表达及必要释放保护；`AGENTS.md` 只补入口索引，长期架构同步当前串行取消边界。上次文档补丁中断未写入，继续后已补完。
- 静态核对通过：两源码相对本轮最新备份差异已审阅，合法转换/同帧门控/取消后停止推进及失败回收调用已检查；源码与文档差异空白检查通过，26份保护文件哈希不变，原三份 .idea 暂存保持不动。未修改 Prefab、Gen、场景或 meta，未编译、测试、运行、刷新、生成、暂存、提交或 push。
- 待开发者验收：首次 Preparation→Starting→Playing；同阵营换单位不提示，阵营全部行动后仅一次 TurnTransition 并恢复同一 HUD；致胜一击进入 Result、不播放下一阵营；准备/提示/HUD加载中离场重入无旧窗口/单位/续接，资源错误仍回主界面。Result 仍无结果界面，不标记 T1.10 完成。

### 战斗内部五阶段状态机（2026-10-21，初版；阶段级保护与Exception标记已由上方精简覆盖）

- 用户确认按允许的行为与转移条件划分五阶段：`Preparation → Starting → Playing ↔ TurnTransition`，`Playing → Result`。资源加载是 Procedure 初始化，不增加 Gameplay Loading/Failed/Exit 阶段；结果界面不属于本轮实施。
- `ProcedureBattle.cs` 保留本场初始化、窗口加载辅助和释放；新增 partial `ProcedureBattle.Flow.cs`，集中当前阶段、合法转换、进入/退出与输入许可。不另建 RuntimeController、通用状态框架或五个空状态类；`CurrentPhase` 在资源初始化与回收后为 null。
- 保留最新时序：场景/单位就绪且未选中 → 准备窗口就绪并关闭首次 Loading → 确认 → Starting 内目标提示、首回合提示、HUD 初始化依次执行 → Playing 进入中同步选中/刷新/显示。确认后无第二次 Loading，不在提示中预加载 HUD，不额外分帧选中/显示/解锁。
- 移除 `_active`、`_ready`、`_loadFailed`：活动由 lifetime 身份表达，输入由 Playing 和 Session 即时状态控制，失败保留 Exception 并走既有主界面恢复。五个窗口请求标记仍是加载中离场所需的资源释放记录，不替换成阶段猜测。
- Playing 在棋盘 Tick 前后检查 Session：结束优先进入 Result，否则回合/阵营变化进入 TurnTransition；同阵营切单位不切阶段。HUD 回调继续共用即时门控，结束或阵营变化当次就拒绝后续输入，不等下一帧。交接隐藏并复用 HUD，提示后重新进入 Playing；Result 隐藏 HUD、清除选择、禁止操作并保留 Session.Outcome，不接结算/统计/重战/返回功能。
- 每阶段独立 linked CTS，退出先清除身份并取消旧等待，异步续接同时校验本场与阶段身份；阶段异常仍走统一失败回收。Playing 退出仅隐藏 HUD，选择清理在交接/结果进入执行，避免离场时对可能已卸载的棋盘重绘。Procedure 退出取消整场，关闭所有已请求窗口并释放 Runtime，不改变 TE 加载轮询或新增超时。
- 实施前备份26份实现/Gen/Prefab/场景及已有 meta。静态核对通过：合法转换、初始化/提示/HUD顺序、输入门控及取消/旧任务身份隔离已审阅；源码/文档空白检查通过，旧三个流程bool与旧异步入口在战斗Procedure无残留，25份保护文件哈希不变。新增 partial 的 meta 已出现在磁盘，未手工创建/修改，未主动刷新。未改 UI Gen/Prefab/场景、核心规则、已暂存 .idea；未编译、测试、运行、生成、暂存、提交或 push。
- 待开发者手动验收：首次日志依次 Preparation→Starting→Playing；准备/提示/HUD初始化期无范围或输入，提示后一次性开放；同阵营换单位无提示，全部行动后 Playing→TurnTransition→Playing，TeamA第1回合→TeamB第1回合→TeamA第2回合；致胜一击只进入 Result、不弹新阵营；准备/动画/HUD加载中离场重入无旧窗口、单位或旧任务续接，资源异常仍回主界面。Result 尚无结果窗口，不能据此标记 T1.10 完成。

### 提示结束后加载 HUD（2026-10-20，时序保留，流程控制已由五阶段替代）

- 开发者进一步明确不需要在目标/回合提示期间提前初始化并隐藏 HUD；保留准备界面出现前加载场景和单位、不选中、不显示行动范围、确认后无 Loading。
- 最新顺序：场景/单位就绪 → 准备确认 → 目标提示 → 首回合提示 → 加载 HUD 与条目 → 在 ShowBattleHUD 同一个无 await 的同步步骤中完成选中单位、刷新显示、显示范围/HUD及开放输入。异步资源加载仍需等待，但不额外分帧选中/显示/解锁。
- 删除 WhenAll 并行预备及专用 CTS、两个无用包装方法，移除回合提示结束后的额外 Yield。后续阵营切换继续复用 HUD，提示结束同步刷新/显示/解锁；HUD 显示许可仍用于防止未完成绑定/条目初始化时闪现，不再用于提示期间预加载。
- 本轮业务仅修改 ProcedureBattle.cs；实际调用顺序及唯一 `_ready = true` 入口已静态核对，源码/文档空白检查通过。未改资源/Gen/meta，未编译、测试、运行、刷新或提交。等待开发者验证完整顺序及提示期间输入锁定。

### 准备期单位加载与隐藏预备 HUD（2026-10-20，历史：并行预备已被上方覆盖）

- 用户明确准备界面出现时场景与单位就应全部加载完成，确认后不再显示 Loading。此决定覆盖下方历史“确认后创建 Runtime”及“首回合提示后才加载 HUD”的实现顺序。
- 新时序：首次 Loading → 加载 Battle 场景并创建本场 Runtime、单位和交互依赖（不选中）→ 准备窗口就绪并关闭 Loading → 确认 → 目标/首回合提示，同时并行初始化隐藏的 HUD 与条目 → 两条路径都完成 → 默认选中当前单位、首次刷新 HUD、显示范围与 HUD 并开放操作。
- `BattleRuntime.InitializePresentation` 不再自动选中单位。准备期及提示期保留已加载的单位，不产生当前行动单位选中/移动攻击范围/焦点，也不轮询角色操作；初始网格保持默认底色，不改格子布局。统一在 Procedure.ShowBattleHUD 中选中和刷新，HUD 预备阶段只构造 Presenter，不触发会自动选中的首刷。
- `BattleHUDUI.SetDisplayEnabled` 保存流程的显示许可，OnCreate 默认隐藏，OnSetVisible 拦截 TE 窗口重算导致的提前显示；不调用带自动销毁定时器的 HideUI。目标/回合窗口切换不会闪现预备 HUD，后续阵营提示继续复用同一 HUD。
- 提示与 HUD 预备使用 UniTask.WhenAll 并行，目标与回合各自仍按既定动画+0.5秒停留关闭；HUD 较慢时只继续等待其完成，不重新显示 Loading、不提前显示范围或接受输入。任一路径失败立即取消另一条路径，现有失败/退出路径统一回收准备期已创建的 Runtime、全部已请求窗口与条目。
- 本轮只修改 ProcedureBattle、BattleRuntime、BattleHUDUI 三份实现。相对本轮备份三份 meta 字节不变，源码差异/空白及唯一装配调用点静态核对通过；两提示 Gen/Prefab、Battle 场景及配对 meta 仍与上轮备份相同。未修改核心规则、资源、Gen 或 meta，未编译、测试、运行、刷新、生成、暂存或提交。
- 待开发者验收：准备界面背后已有四台单位但无选中/移动攻击范围；确认后无第二次 Loading；目标与回合期间 HUD 不闪现、不响应操作；提示和 HUD 均就绪后出现正常范围与 HUD；准备期/提示期退出重入无旧单位、条目或异步回调残留。

### 目标与阵营回合提示流程（2026-10-20，源码完成待运行验收）

- 开发者明确首次流程为“准备确认 → 目标提示淡入 → 动画后停留0.5秒并关闭 → 回合提示从右向左滑入 → 动画后停留0.5秒并关闭 → HUD 与操作”；替代上轮准备确认后直接进入 HUD 的时序。选人换装仍不实现。
- 每个阵营全部可行动单位结束后，隐藏 HUD、锁定棋盘和 HUD 回调，显示新的阵营/回合提示后再恢复；同阵营切单位不提示，战斗结束不再提示下一阵营。回合数/阵营读取 Session，不由 UI 推进。当前固定 TeamA 为我方、保留 Prefab 字色，TeamB 为敌方、字体红色。
- 目标淡入与 rectRoundInfo 滑入均为0.3秒，动画完成后单独停留0.5秒；UniTask 动画与等待均使用非缩放时间。Objective 根运行时获取/补 CanvasGroup 仅用于此次淡入，不恢复武器/技能条目的透明度反馈；Round 从父矩形右边界外滑入到 Prefab 原位置，背景不改，我方保留各文本原色、敌方文本红色。
- 开发者已自行重新绑定并保存 Round；最新四项为 Rect、Image 背景、TMP 回合数、TMP 阵营文本，类型/顺序匹配 Gen。最初三项绑定缺的是 Image，早前口头诊断误称缺回合数，已通过组件 GUID 核对更正。开发者明确“居中”是口误，终点保持 Prefab 原位置，不执行居中调整。
- 本轮初版 `ProcedureBattle` 在准备确认后创建 Runtime，首回合提示后才请求 HUD；该创建时序已由上方“准备期单位加载与隐藏预备 HUD”覆盖。后续按 Session 的回合数+阵营与已提示状态比较，仅在阵营回合变化且未结束时显示 Round；HUD 实例/条目保留，提示期间隐藏，结束后刷新并恢复。
- HUD Presenter 与棋盘轮询共用 Procedure 的即时输入门控。Session 阵营推进的当次调用后门控即失效，拒绝后续 HUD 回调，也不提前选中新阵营单位；Procedure 在棋盘 Tick 前后检查提示需要，防止跨入未提示阵营。提示完成后才默认选中当前可行动单位。只消费现有 TurnCoordinator 的 TeamA→TeamB→下一回合 TeamA，不改核心规则或新增 AI。
- 两个提示使用顶层全屏窗口语义，防止 TE 窗口显隐重算把底层 HUD 重新显示；关闭 Round 后先继续隐藏旧 HUD，完成新阵营刷新后再恢复。流程退出取消等待、窗口销毁取消自身动画，失败关闭全部已请求窗口并释放 Runtime，迟到窗口由既有 TE 机制回收。无新超时或全局事件系统。
- 本轮仅改 ProcedureBattle、BattleHUDPresenter、BattleObjectiveUI、BattleRoundUI 四份实现。四份源码差异/空白及实际 API/调用点静态核对通过；两份 Gen、两个 Prefab、Battle 场景及九份 meta 相对本轮备份哈希不变。未执行编译、测试、运行、刷新、生成、暂存或提交，静态通过不等于运行通过。
- 待开发者验收：首次准备→目标0.3秒淡入+0.5秒停留→第1回合我方0.3秒滑入+0.5秒停留→HUD；同阵营第一台结束不提示、全部结束后显示敌方红字且仍为第1回合；敌方全部结束后第2回合我方恢复原字色；动画期点击棋盘/连续待机不推进；致胜一击不再弹新回合；动画/加载中离场与重入无旧窗口、旧单位或回调残留。

### BattlePreparationUI 战前确认接入（2026-10-20，源码完成待运行验收）

- 本轮初始实现为进入场景后显示准备界面、确认后创建 Runtime；2026-10-20最新指令已改为准备界面出现前创建场景与单位，确认后在目标/回合提示期间隐藏预备 HUD。以下保留初版实施记录，不作为最新创建时序。
- 2026-10-19 曾因准备窗口手写类缺失、Gen 仍为旧 HUD 六项绑定而暂停；2026-10-20 开发者已同步手写类与新 Gen，八项根绑定及行动序列 Widget 三项绑定与当前 Prefab 一致，阻塞解除。
- `BattlePreparationUI` 提供 OnCreate 就绪标记与一次性开始意图；按钮回调同步禁用按钮并锁定确认，不直接创建 Runtime 或切换窗口。其他按钮、队伍摘要、候选单位和行动排序仍未接线，不将 T1.4 整体标为完成。
- `ProcedureBattle` 现在按“加载场景 → 准备窗口就绪 → 关闭 Loading 等待确认 → 关闭准备窗口 → Loading 中创建全新 Runtime、预备 HUD 条目并首次刷新 Presenter → 下一帧开放操作”执行。准备期间没有 Session、灰盒单位或选中范围，也不调用棋盘输入；HUD 不提前请求。
- 准备窗口意外关闭走现有初始化失败回收与主界面恢复；离场先取消等待，关闭已请求的准备窗口、HUD、Loading 并释放 Runtime。沿用本场取消与身份隔离，没有新增超时、全局事件、View 接口或兼容入口。
- 本轮业务仅修改 ProcedureBattle.cs 与 BattlePreparationUI.cs。相对本轮备份，两份 Gen、准备 Prefab、Battle 场景和六份配对 meta 哈希不变；两份实现差异及空白静态检查通过。检查命令最初误将 no-index 的“存在差异”退出码1当成失败，修正判断后通过，无实际空白错误。
- 未执行编译、测试、运行、Unity 刷新、生成、暂存或提交。待开发者从主界面验证：准备期点击棋盘无操作；连续点击开始只初始化一场；HUD 就绪后原选择/移动/攻击/待机正常；准备期或加载中离场无残留，重入仍先显示准备窗口。

### 战斗主链路命名规范化（2026-10-19）

- 用户明确保留 `BattleRuntime` 与 `BattleSession`，并确认实施三个类改名及命名空间对齐：`BattlePresentationController` → `BattleInteractionController`，`BattleBoardInputter` → `BattleBoardInputReader`，`BattleUnitPresenter` → `BattleUnitStatusPresenter`。
- `BattleRuntime` / `BattleSceneBindings` 归入 `MechStorm.Runtime`；单位状态 Presenter 归入 `MechStorm.Presentation.Units`，目录与程序集归属不改。Runtime 暴露属性同步为 `InteractionController` / `UnitStatusPresenter`；Procedure、HUD Presenter 与输入相关成员/参数同步改名，不留旧名兼容包装。
- `BattleSession` 继续作为纯 C# 对局权威状态与规则入口，`BattleRuntime` 是允许依赖 Unity 的客户端对局装配与生命周期容器；完整职责表记录于 `BATTLE_ARCHITECTURE_ROADMAP.md`。不把后缀当纯逻辑保证，也不为改名新增抽象或拆类。
- 三个脚本与原 meta 成对移动，GUID 不变；场景、Prefab、UI Gen、核心规则、配置字段和测试用例不改。全量源码调用搜索未发现测试直接引用这三个旧类型，不臆造测试文件。
- 静态核对通过：7个实现相对备份去掉 XML 注释/空行后与预期名称、using 和 namespace 变换一致；7份 meta、Battle/Test 两场景及其 meta 字节不变；旧类型与旧公开属性在 Assets 源码无残留，源码/文档空白检查通过。首次比对脚本误将注释前空行一并删除导致差异，修正比较方式后通过，非源码行为问题。
- 本轮只做源码/资源静态核对，不自动编译、运行测试、运行游戏、刷新、生成、提交或 push。命名调整的 Unity 导入和运行验收仍由开发者进行，不扩大为 T1 整体验收。

### 旧 HUD 清理与场景配置正式化（2026-10-19）

- 按用户授权删除 `MechStorm/Temporary` 下五个旧 HUD 脚本、`TempBattleActionPanelStateTests`、两份主题 SO、runtime tss 及其配对 meta；移除两个确实空的专属目录。正式 Controller、行动状态机、BattleUnitPresenter 与战斗核心测试保留。
- 配置代码保留在 `GameLogic/MechStorm/Config`，命名空间改为 `MechStorm.Config`：`BattleScenarioConfig`、`BattleScenarioBuilder`、`BattleScenarioValidator`、`BattleScenarioBuildResult`、`BattleScenarioValidationResult`，嵌套配置 DTO 同步去掉 Temp 前缀；Runtime/SceneBindings 和四个配置测试文件同步更新，不留旧名兼容包装。
- 原 SO 成对移动为 `Assets/AssetRaw/Configs/BattleScenarioConfig.asset`，配置脚本 GUID `d2a0ee04b44e4bd5a84eeb704ef4f8ef`、资源 GUID `9835cf0430e09f9429cc6dc6f6e5b5ba` 不变。全部序列化字段、10×10/四单位/八技能数据、每次构建全新对象且不回写 SO 的语义保留；Validator 仍要求双方各两台、无 Neutral，不扩大为通用关卡规则。
- 静态核对通过：旧类型与11个删除 GUID 在 Assets 无残留；9个改名 C# 文件与2个 Runtime 调用文件相对备份仅有预期名称、命名空间、using、菜单、注释/错误文案变化；10份移动 meta 字节不变；SO 仅改 m_Name，Battle/Test 两场景字节不变；14个配置校验/构建/对局测试用例源码全部保留。
- 未执行编译、测试、运行、Unity 刷新、生成或提交。开发者需确认配置 Inspector 数据与场景引用正常，再验收正式 HUD 的目标优先武器路径、确认/取消/待机及离场重入。此次删除按用户授权提前执行，不代表 T1.11 全流程对齐已验收，也不代表 T1.12 Luban 迁移完成。
- 2026-10-19 开发者反馈“没问题了”，确认以“正式战斗与 HUD 整批”进行本地提交：包括正式流程、Runtime/HUD、生成绑定、相关场景/Prefab、配置正式化与旧入口/HUD 退役，以及必要资源。排除无关主计划/规范改动、工程设置、IDE、缓存、构建产物和未使用素材；不 push。AI 未执行编译或运行测试，该反馈不扩大为 T1 全流程逐项验收。
- 提交前静态资源核对发现：旧示例 `Assets/AssetRaw/UI/BattleMainUI.prefab` 仍有一处缺失 Sprite GUID `b475dce438fe0f54aa0dbd4c905621ec`，在 HEAD 原位置已存在，不是本轮迁移引入；正式入口已不再加载该示例。保留并记录，不在提交任务中擅自替换用户素材。
- 本批必要依赖通过静态 GUID 与 Shader include/Shader.Find 路径核对纳入，未整包加入第三方素材；保留原资源、meta 和第三方 Shader 的空字段尾空格等格式，完整 staged `diff --check` 因这些空白诊断未通过，不进行无关格式化或手改 meta。仍不将静态资源扫描等同于 Unity 编译/测试或构建验证。

### UI Prefab 阶段性备份（2026-10-11）

- 提交 `3c57d5a`：14 个新 Prefab（StartUI、MainUI、LoadingUI、4 个 Battle 窗口、7 个 Battle Widget）及配对/目录元数据，共 31 个文件。
- 用户取消素材复制，已删除本次创建的复制工具及配对元数据；素材、业务脚本与其他暂存改动未纳入提交。
- 仅做序列化结构、元数据配对和提交范围静态检查；未运行 Unity、编译或测试。`git diff --check` 提示 Unity 空字段尾空格，保留原序列化内容。
- 依赖素材与自定义组件后续提交，本次不代表 UI 引用完整或 Sprint 验收完成。
- 2026-10-11 用户要求将 `Assets/AssetRaw/UI` 下其余 Prefab 也提交；新增提交 `a46fe00`，包含 BattleMainUI 的目录移动、LoginUI 更新及 ErrorNetworkUI/PopupUpdateUI 新增。与 `3c57d5a` 合计覆盖当前目录 19 个 Prefab。仅静态核对 Prefab/.meta 配对与 GUID；未运行 Unity、编译或测试，素材依赖仍未提交。

## 状态约定

- `[ ]` 未开始
- `[~]` 进行中
- `[x]` 已完成
- `[!]` 阻塞
- `[?]` 待决策

## P0 / Sprint 1：最小可玩原型

- [x] Task 1.0 建立 `MechStorm.Battle` / `MechStorm.Presentation` asmdef 边界
  - 状态：已完成
  - 完成标准：`MechStorm.Battle` 不引用 `UnityEngine`，`MechStorm.Presentation` 可引用 Battle
  - 验证方式：已检查 `MechStorm.Battle.asmdef` 的 `noEngineReferences: true` 与 `MechStorm.Presentation.asmdef` 引用 Battle；`dotnet msbuild MechStorm.Battle.Tests.csproj /t:Build /p:Configuration=Debug /verbosity:minimal` 通过
  - 备注：对应历史提交 `d612f9a Establish MechStorm battle assembly boundary`

- [x] Task 1.1 基础数据结构：`Vector2Int`、`MechPart`
  - 状态：已完成
  - 完成标准：纯 C# 结构体与枚举位于 `MechStorm.Battle`，不依赖 Unity
  - 验证方式：`dotnet build MechStorm.Battle.csproj --no-restore` 通过；确认 Battle 目录无 `UnityEngine` 引用
  - 备注：项目决策使用 `MechStorm.Battle.Foundation.Vector2Int`；表现层如需 Unity 类型，显式使用 `UnityEngine.Vector2Int`

- [x] Task 1.2 简单方格拓扑：`SquareGrid`
  - 状态：已完成
  - 完成标准：提供邻居查询与曼哈顿距离
  - 验证方式：`dotnet msbuild MechStorm.Battle.Tests.csproj /t:Build /p:Configuration=Debug /verbosity:minimal` 通过；EditMode 测试用例已覆盖边界、邻居数量、曼哈顿距离
  - 备注：已添加 `Vector2IntTests` 与 `SquareGridTests`；已修复非法尺寸校验、邻居集合容量、曼哈顿距离绝对值；后续可在 Unity Test Runner 实跑确认

- [x] Task 1.3 基础 BFS 移动范围
  - 状态：已完成
  - 完成标准：给定移动力返回可到达格子集合
  - 验证方式：`dotnet msbuild MechStorm.Battle.Tests.csproj /t:Build /p:Configuration=Debug /verbosity:minimal` 通过；Unity Test Runner EditMode 测试已通过
  - 备注：已补 `GetReachablePositions` 与测试，当前仅支持等代价四方向移动，不含障碍、地形 Cost、ZOC、A*；BFS 依赖 Queue 先进先出保证近距离格子先处理，首次访问即为最短步数

- [x] Task 1.4 实体壳结构：`PilotData` / `MechData` / `CombatUnit`
  - 状态：已完成
  - 完成标准：字段归属正确，AP 挂 Pilot，HP/攻击/移动挂 Mech
  - 验证方式：`dotnet msbuild MechStorm.Battle.Tests.csproj /t:Build /p:Configuration=Debug /verbosity:minimal` 通过；Unity Test Runner EditMode 测试已通过
  - 备注：已实现 `PilotData`、`MechData`、`CombatUnit`；`Position` 通过 `MoveTo` 显式变更，后续接入移动校验与 Command

- [x] Task 1.5 `TurnStateMachine`
  - 状态：已完成
  - 完成标准：玩家回合 → 敌方回合 → 循环
  - 验证方式：`dotnet msbuild MechStorm.Battle.Tests.csproj /t:Build /p:Configuration=Debug /verbosity:minimal` 通过；Unity Test Runner EditMode 测试已通过
  - 备注：已由开发者实现初版，AI 做 Review 与小修；P0 暂不接入行动配额、事件系统、AI 决策与 TEngine Procedure；当前默认玩家先手仅服务单人 P0 原型，后续如需敌人先手可给构造函数增加初始阶段参数

- [x] Task 1.6 基础攻击结算
  - 状态：已完成
  - 完成标准：相邻格可攻击，固定伤害，HP 归零死亡
  - 验证方式：`dotnet msbuild MechStorm.Battle.Tests.csproj /t:Build /p:Configuration=Debug /verbosity:minimal` 通过；Unity Test Runner EditMode 测试已通过
  - 备注：已拆分 `PilotData` / `PilotRuntime`、`MechData` / `MechRuntime`；`MechRuntime` 已支持扣耐久、耐久归零与销毁状态；`AttackResolver` 已支持相邻格固定伤害与非相邻异常；相邻距离使用命名常量表达业务含义

- [x] Task 1.7 最简 Unity 表现层
  - 状态：已完成
  - 完成标准：完成 1.7.1~1.7.7 子任务后，能在 Unity 中看到格子、单位、点击移动与血条变化
  - 验证方式：Unity Play Mode 手动验证；纯 C# 辅助逻辑优先补 EditMode 测试
  - 备注：进入表现层前已补 `CombatUnitFactory`，用于由 `PilotData` / `MechData` / 初始位置创建逻辑战斗单位，并自动初始化独立的 `PilotRuntime` / `MechRuntime`；相关 EditMode 测试已通过；表现层保持在 `MechStorm.Presentation`，不要让 Battle 引用 Unity

- [x] Task 1.7.1 坐标转换器：`GridCoordinateConverter`
  - 状态：已完成
  - 完成标准：支持 `Battle.Foundation.Vector2Int` 与 `UnityEngine.Vector3` 双向转换，包含 `cellSize`、`origin`
  - 验证方式：`dotnet msbuild MechStorm.Presentation.csproj /t:Build /p:Configuration=Debug /verbosity:minimal` 通过；Unity Test Runner Presentation EditMode 测试已通过
  - 备注：这是 Presentation 适配层，不能放进 Battle；`origin` 使用 `UnityEngine.Vector3` 表示整个网格左下角世界坐标，`cellSize` 表示单格 Unity 世界尺寸，后续需抽到外部作为转换器与棋盘渲染器共享的公共参数；`GridToWorld` 返回格子中心点，`WorldToGrid` 返回世界点所在格子；注意避免与 `UnityEngine.Vector2Int` 命名冲突

- [x] Task 1.7.2 棋盘显示：`BattleBoardRenderer` / `CellView`
  - 状态：已完成
  - 完成标准：根据 `SquareGrid` 生成可见格子地面，P0 可使用薄 Cube 占位
  - 验证方式：Unity Play Mode 手动验证格子数量、位置、尺寸正确；已确认棋盘坐标与 `GridCoordinateConverter` 对齐
  - 备注：先不做复杂材质、地图资源、地形 Cost 与障碍；P0 可先用一个缩放后的 Plane 或薄 Cube 表示棋盘，`CellView` 可选；TODO：将 `cellSize` / `origin` 抽到外部公共配置或启动参数，供 `GridCoordinateConverter` 与 `BattleBoardRenderer` 共同使用

- [x] Task 1.7.3 单位显示：`CombatUnitVisual`
  - 状态：已完成
  - 完成标准：用 Cube 显示 `CombatUnit`，能根据 `CombatUnit.Position` 同步世界坐标
  - 验证方式：Unity Play Mode 手动验证单位出现在对应格子；已确认运行时测试通过
  - 备注：一个 `CombatUnitVisual` 只管理一个 `CombatUnit` 的表现，可持有单位引用和自身 `Transform`；Visual 只同步位置、颜色、选中态与后续血条挂点，不判断移动是否合法，也不写战斗规则

- [x] Task 1.7.4 输入与射线检测：`BattleBoardInputter`
  - 状态：已完成
  - 完成标准：鼠标点击通过 `Physics.Raycast` 得到格子世界坐标，并转换为 Battle 网格坐标
  - 验证方式：Unity Play Mode 手动验证点击不同格子能得到正确坐标；已确认点击有日志输出
  - 备注：射线检测属于 Presentation；逻辑层只接收转换后的网格坐标；该控制器只负责输入采集与坐标转换，不选择单位、不执行移动；当前命名为 `BattleBoardInputter`

- [x] Task 1.7.5 移动规则控制器：`MovementResolver`
  - 状态：已完成
  - 完成标准：输入 `CombatUnit`、目标格与 `SquareGrid` 后，能判断目标格是否在移动范围内；合法时调用 `CombatUnit.MoveTo(target)`，非法时保持原位置
  - 验证方式：EditMode 测试覆盖可达移动、不可达不移动、越界不移动、原地移动、空单位与空网格；已确认测试用例全绿
  - 备注：这是移动规则入口，放在 Battle 逻辑层或纯 C# 可测试层；P0 复用现有 BFS 移动范围，不做路径动画、A*、障碍、地形 Cost 和单位占用表；命名采用 `MovementResolver`，与 `AttackResolver` 保持一致

- [x] Task 1.7.6 表现层编排器：`BattlePresentationController`
  - 状态：已完成
  - 完成标准：串联单位选择、格子点击、移动规则控制器与 `CombatUnitVisual` 刷新，形成“选单位 → 点格子 → 合法移动 → 表现同步”的闭环
  - 验证方式：Unity Play Mode 手动验证单位能移动到可达格子，不可达格子不移动；已确认验收通过
  - 备注：P0 先用单个玩家单位；该类只做流程编排，不直接实现移动规则，也不直接处理射线细节；移动插值、朝向变化和可移动范围高亮暂不纳入本任务

- [x] Task 1.7.7 最简血条：`UnitHealthBarView`
  - 状态：已完成
  - 完成标准：显示 `CurrentDurability / MaxDurability`，攻击或扣血后可刷新
  - 验证方式：Unity Play Mode 手动验证血条能正常创建并显示
  - 备注：当前采用程序化创建的 World Space Canvas，挂在单位 `HealthBarAnchor` 下；显示血条背景、填充条与 `current/max` 文本；暂不接 TEngine UIWindow、Prefab 动态加载和对象池

## 坐标系统约定

- Battle 逻辑层使用 `MechStorm.Battle.Foundation.Vector2Int` 表示平面格子坐标。
- `Vector2Int.X` 映射到 Unity 世界坐标 `x`。
- `Vector2Int.Y` 映射到 Unity 世界坐标 `z`。
- Unity 世界坐标 `y` 只表示表现高度，不进入当前 P0 战斗逻辑坐标。
- `origin` 表示整张棋盘左下角边界点，不是 `Grid(0,0)` 的中心。
- `GridCoordinateConverter.GridToWorld` 返回格子中心点。
- 当 `origin = (0,0,0)` 且 `cellSize = 1` 时，`Grid(0,0)` 的中心是 `(0.5,0,0.5)`，`Grid(1,1)` 的中心是 `(1.5,0,1.5)`。
- `WorldToGrid` 会把世界点转换为其所在格子；落在边界上的点按 `Mathf.FloorToInt` 规则归入右侧或上侧格子。
- `CombatUnit.Position` 暂时保持二维格子坐标；`CombatUnitVisual` 通过额外高度偏移处理 Cube 或后续模型的离地高度。

## P1 / Sprint 2~8：核心机制深化

- [x] Sprint 2：实体与战斗深化
  - 状态：已完成
  - 总目标：从单单位移动演示升级为最小战斗流程，支持多个单位、当前行动单位、移动 / 普通攻击、扣血、死亡、回合推进与表现同步
  - 完成标准：场上至少有 TeamA 与 TeamB 各一个单位；当前单位可移动、攻击相邻敌对单位；目标扣血后血条刷新；HP 为 0 后不再行动；回合可从 TeamA 切到 TeamB 再切回 TeamA
  - 备注：继续使用 `TempGameEntry` 作为测试入口，不立即接 TEngine 正式流程；先把 Battle 纯 C# 核心机制跑通

- [x] Task 2.1 战斗流程控制器：`BattleController` / `BattleSession`
  - 状态：已完成
  - 完成标准：集中管理棋盘、单位列表、当前回合、当前行动方与当前行动单位；提供移动、攻击、结束行动等入口
  - 验证方式：`MechStorm.Battle.Tests` 与 `GameLogic` 编译通过；EditMode 测试覆盖初始化、当前行动单位、移动、攻击、结束行动与基础异常输入，已由开发者在 Unity Test Runner 手动验证通过
  - 备注：`BattleSession` 已作为棋盘、单位注册表、回合状态机和规则服务的统一入口；`TempGameEntry` 只创建测试战斗，`BattlePresentationController` 通过会话执行移动；结构化 `BattleActionResult` 仍按 Task 2.6 引入

- [x] Task 2.2 多单位与阵营管理
  - 状态：已完成
  - 完成标准：支持 `TeamA / TeamB` 至少两个稳定阵营；能查询存活单位、死亡单位、当前阵营单位；死亡单位不能再行动
  - 验证方式：`MechStorm.Battle.Tests` 与 `GameLogic` 编译通过；EditMode 测试覆盖阵营与成员查询、Neutral、死亡跳过、死亡单位禁止行动及阵营全灭判断，已由开发者在 Unity Test Runner 手动验证通过
  - 备注：实际范围比原计划略有扩展：新增可选 `Neutral` 阵营；拆出无 Grid 依赖的 `CombatUnitRegistry`，统一负责成员、阵营、存活、死亡、空集合、重复注册和跨阵营重复校验；单位初始位置合法性仍由拥有棋盘的 `BattleSession` 校验。当前 `BattleSession` 已具备“阵营内查找下一存活单位并切换阵营”的临时逻辑，属于 Task 2.3 的提前雏形，但尚未拆出 `TurnCoordinator`、建立行动状态与新回合重置，因此不视为 Task 2.3 完成

- [x] Task 2.3 行动流程与回合推进：`TurnCoordinator`
  - 状态：已完成
  - 完成标准：单位行动后能进入下一个可行动单位；阵营内所有可行动单位完成后切换阵营；新回合重置行动状态
  - 验证方式：`MechStorm.Battle.Tests`、`MechStorm.Presentation`、`GameLogic` 与 `Assembly-CSharp-Editor` 编译通过；Unity Test Runner 全部测试由开发者手动验证通过；Play Mode 已验证 TeamA / TeamB 切换、当前单位变化、回合数递增和对应单位表现移动
  - 备注：已用 `TurnCoordinator` 替代仅切换 Player / Enemy 的 `TurnStateMachine` / `TurnPhase`，集中管理当前回合、当前阵营、当前单位索引、死亡跳过和阵营推进；`BattleSession` 只保留委托入口，Neutral 不进入自动行动顺序。实际范围略有扩展：补齐 EnemyA 表现与血条、按 `CombatUnit` 映射 Visual、Inspector 战斗状态面板、行动结束调试按钮和切换前后日志。这些内容分别为 Task 2.4 的敌方表现、Task 2.5 的结束行动入口和 Task 2.6 的调试观察能力提供了前置验证，但尚不等同于正式攻击交互、游戏 UI 或结构化结果通知

- [x] Task 2.4 普通攻击接入战斗流程
  - 状态：已完成
  - 完成标准：通过 `BattleController` 调用 `AttackResolver`；攻击后目标扣耐久，目标血条刷新；HP 归零后进入死亡状态
  - 验证方式：Battle、Battle.Tests、Presentation、GameLogic 与 Editor 编译通过；EditMode 测试覆盖相邻攻击、非相邻失败、致死、空目标、未注册目标、同阵营目标、死亡目标和 TeamB 反向攻击；Unity Play Mode 血条刷新、失败日志和死亡日志已由开发者手动验证通过
  - 备注：`BattleSession` 负责成员、阵营和死亡目标校验，`AttackResolver` 保持距离与伤害结算职责；临时 Inspector 增加当前单位攻击对方的验证入口，攻击成功后按目标单位刷新血条。正式点击敌方单位选择目标仍属于 Task 2.5，结构化攻击结果仍属于 Task 2.6

- [x] Task 2.5 最小战斗输入
  - 状态：已完成
  - 完成标准：支持点击当前单位、点击格子移动、点击敌方单位普通攻击，以及最小结束回合入口
  - 验证方式：Presentation、GameLogic、Editor 与 Battle.Tests 编译通过；开发者已在 Unity Play Mode 手动验证未选择拒绝、当前单位选择、格子移动、相邻攻击、非法攻击、血条刷新、行动结束和阵营切换后的重新选择，结果均正常
  - 备注：已将输入检测改为 Camera 生成射线并通过单次 `Physics.Raycast` 区分单位 Collider 与棋盘 Collider；表现控制器维护当前选择，未选择时拒绝移动和攻击，移动成功后刷新单位位置，攻击成功后刷新目标血条，行动结束后清空选择。Collider 到 `CombatUnit`、`CombatUnit` 到 `CombatUnitVisual` 的映射只存在于表现层；`BattleInputAction` 仅描述本地输入处理结果，不替代 Task 2.6 的结构化战斗结果。先不做技能栏、部署拖拽、移动范围高亮和正式 TEngine `BattleMainUI`

- [x] Task 2.6 战斗结果通知
  - 状态：已完成
  - 完成标准：移动、攻击、扣血、死亡、回合开始 / 结束等行为能以结果对象或本地事件形式返回给表现层
  - 验证方式：Battle、Battle.Tests、Presentation、GameLogic 与 Editor 编译通过；EditMode 单元测试全部通过；Unity Play Mode 已由开发者手动验证移动、攻击、扣血、死亡和回合推进结果均正常
  - 备注：已引入纯 C# `BattleActionResult`、`BattleActionType`、`BattleActionFailureReason` 与 `BattleActionChangeType`；移动、攻击和结束行动统一返回结构化结果，表现层按结果刷新位置、血条和日志。正常玩法拒绝使用失败结果，非法调用仍使用异常；暂不接 TEngine `GameEvent`

- [x] Task 2.7 轻量战斗快照与调试导出
  - 状态：已完成
  - 完成标准：可从纯 Battle 逻辑层导出 `BattleSnapshot` 与关键 `BattleActionLog`；失败测试或手动调试时能输出 JSON 诊断数据，用于离线分析战斗状态
  - 验证方式：Battle、Battle.Tests、Presentation、Presentation.Tests、GameLogic 与 Editor 编译通过；开发者已确认 Play Mode、EditMode 单元测试和 JSON 文件导出均正常
  - 备注：已完成稳定且大于零的显式 `UnitId`、Registry 唯一性和按 ID 查询、Session 快照与行动日志、版本化 JSON 序列化、Inspector 导出入口及防御性复制测试；Snapshot 记录创建时的完整战场数据，ActionLog 记录每次已提交操作的结果和相关变化。Sprint 2 不实现动态召唤、完整录像、悔棋、正式回放 UI 或权威回放系统

- [x] Sprint 3：占格、攻击范围与目标规则
  - 状态：已完成
  - 总目标：建立统一的动态占格、可移动范围、普通攻击范围和候选目标查询，让 Battle 成为移动与攻击合法性的唯一事实来源，并提供最小范围高亮供 Play Mode 验收
  - 完成标准：存活单位不能初始重叠、不能移动到或穿过其他存活单位；死亡单位释放占格；普通攻击使用显式最小 / 最大范围；Battle 可无副作用查询移动格、攻击格与合法目标；Presentation 只消费查询结果显示高亮
  - 备注：继续使用等代价 BFS 和瞬移表现，不实现地形 Cost、Dijkstra、A*、路径动画、技能、Buff、Modifier、Trigger 或完整目标选择框架；只有出现第二个真实 Selector / Filter 使用方时才提取接口

- [x] Task 3.1 战场占格与位置查询
  - 状态：已完成
  - 完成标准：可查询指定格子的存活单位并判断是否被占用；战斗初始化拒绝存活单位位置重叠；死亡单位不再占格
  - 验证方式：新增 `BattleOccupancyTests`，覆盖空格、三种阵营占格、初始存活单位重叠、死亡释放占格、死亡单位与存活单位共格及越界查询契约；纯 C# NUnit 隔离运行 8 / 8 通过；Battle、Battle.Tests、Presentation、Presentation.Tests、GameLogic 与 Editor 项目编译通过；Unity Test Runner 单元测试已由开发者手动验证通过
  - 备注：`BattleSession` 新增 `TryGetAliveCombatUnitAt` 与 `IsPositionOccupied`；`SquareGrid` 继续只管理边界和拓扑，不保存单位；占格由存活单位当前位置动态计算，暂不提前引入三层 `SpatialManager`

- [x] Task 3.2 占格感知的移动范围
  - 状态：已完成
  - 完成标准：当前单位自己的起点不算障碍；其他存活单位所在格不可停留且不能穿越；移动查询与最终移动校验使用同一套规则
  - 验证方式：`SquareGridTests`、`MovementResolverTests` 与 `BattleOccupancyTests` 覆盖己方 / 敌方 / Neutral 阻挡、狭窄通道、可绕行路径、目标格占用、死亡单位放行、当前单位起点和失败后状态不变；纯 C# NUnit 隔离运行 102 / 102 通过；Battle、Battle.Tests、Presentation、Presentation.Tests、GameLogic 与 Editor 项目编译通过；开发者已确认 Task 3.2 验收无问题
  - 备注：`SquareGrid` 的 BFS 新增动态阻挡谓词，`MovementResolver` 的查询和最终移动共同使用该谓词，`BattleSession` 注入存活单位占格事实；继续使用瞬移，不提前实现 A* 或路径动画

- [x] Task 3.3 基础攻击配置与攻击范围
  - 状态：已完成
  - 完成标准：普通攻击由显式伤害、最小射程和最大射程描述；近战、远程和最小射程规则均可验证；失败原因从固定“非相邻”升级为通用“目标超出范围”
  - 验证方式：`CombatUnitTests` 与 `BattleSessionTests` 覆盖攻击配置不变量、最小 / 最大射程边界、过近、过远、曼哈顿距离、成功伤害和失败状态不变，并保留同阵营、死亡、未注册目标与致死伤害测试；纯 C# NUnit 隔离运行 112 / 112 通过；Battle、Battle.Tests、Presentation、Presentation.Tests、GameLogic 与 Editor 项目编译通过；开发者已手动验证无问题
  - 备注：新增不可变 `BasicAttackData`，`AttackResolver.TryAttack` 使用配置伤害和闭区间射程，范围失败统一为 `TargetOutOfRange`；调试 JSON 因失败原因契约变化升级到 Schema 2；不提前实现多挂载点、切换武器、弹药、冷却、命中率或完整 Luban 武器表

- [x] Task 3.4 范围与候选目标查询
  - 状态：已完成
  - 完成标准：Battle 可查询当前单位可移动格、普通攻击覆盖格和合法目标；查询不修改战斗状态；候选结果与最终行动校验一致
  - 验证方式：`BattleSessionTests`、`MovementResolverTests` 与 `CombatUnitTests` 覆盖边界、阵营、死亡、占格、范围过滤和无效输入契约，并通过 JSON 化 Snapshot 与 ActionLog 验证查询无副作用；纯 C# NUnit 隔离运行 118 / 118 通过；Battle、Battle.Tests、Presentation、Presentation.Tests、GameLogic 与 Editor 项目编译通过；开发者已在 Unity Test Runner 手动验证通过，本任务未修改表现层，不要求额外 Play Mode 验证
  - 备注：`BattleSession` 作为统一查询入口，组合当前行动单位、单位注册表与规则服务；移动范围由 `MovementResolver` 计算，攻击覆盖格由 `AttackResolver` 计算，合法目标与最终攻击共享同阵营、死亡和射程校验；暂不建立完整 `ITargetSelector` / `ITargetFilter`

- [x] Task 3.5 移动与普通攻击范围高亮
  - 状态：已完成
  - 完成标准：选择当前单位后可显示移动范围和普通攻击范围；合法目标有独立标识；移动、攻击、取消选择、结束行动和切换单位后清除旧高亮
  - 验证方式：`BattleRangeHighlightMapperTests` 覆盖移动、攻击、范围重叠、合法目标优先级、重复位置、空输入、非法输入和查询集合不变；纯 C# NUnit 隔离运行 123 / 123 通过；Battle、Battle.Tests、Presentation、Presentation.Tests、GameLogic 与 Editor 项目编译通过；开发者已在 Unity Play Mode 验证范围、颜色、坐标、持续选中和手动结束行动流程
  - 备注：Presentation 通过 `BattleSession` 权威查询生成高亮映射，`BattleRangeHighlighter` 缓存场景模板实例并使用 `MaterialPropertyBlock` 刷新颜色；移动或攻击后保持当前单位选中并刷新范围，结束行动或单位切换后恢复默认网格颜色；Test 场景与材质已随提交 `e8a8de6` 保存，不接正式 TEngine `BattleMainUI`

- [x] Sprint 4：最小主动技能闭环
  - 状态：已完成
  - 总目标：在 Sprint 3 的范围和目标规则上增加第一个可操作、可测试、可记录的单体主动技能，并建立由临时聚合场景 SO 驱动、可供后续技能、状态和 Buff 持续回归的固定 2v2 最小对局；补齐行动内位置调整、可扩展行动选择状态、双路径操作面板、取消回退和地格焦点反馈
  - 完成标准：技能具备定义、目标规则、固定 AP 消耗和直接伤害；AP 不足或目标非法时不消耗资源；成功结果能驱动表现并进入 ActionLog / Snapshot / JSON 调试导出；Battle 权威层能够判定阵营全灭、胜方和对局结束，结束后拒绝继续操作；`Test.unity` 通过 Inspector 引用的聚合场景 SO 创建对局，能够调节 AP、耐久、移动力、基础攻击和技能参数，并完成固定 2v2 手动对局、显示结果和重新开始；每次机兵行动以行动开始位置为移动范围锚点，在未锁定行动或目标前可在该固定范围内反复调整站位，成功武器攻击或主动技能会自动结束当前机兵行动；支持行动优先与目标优先两种选择顺序，当前接入基础武器和主动技能两类行动来源，进入行动锁定后只能确认或取消；当前焦点地格具备不覆盖范围语义的独立选中框
  - 任务进度：
    1. [x] Task 4.1 最小 `AbilityDefinition` 与 `TargetRule`
    2. [x] Task 4.2 `AbilityResolver` 与单体直接伤害技能
    3. [x] Task 4.3 仅服务首个主动技能的固定 AP 消耗与行动开始恢复
    4. [x] Task 4.4 技能 Result、ActionLog、Snapshot 与 JSON 诊断
    5. [x] Task 4.5 临时技能按钮、目标选择和技能范围高亮
    6. [x] Task 4.6 最小对局生命周期与胜负判定
    7. [x] Task 4.7 临时聚合场景 SO 与配置校验
    8. [x] Task 4.8 行动内位置调整与行动结束规则
    9. [x] Task 4.9 可扩展行动选择状态机、输入锁定与取消回退
    10. [x] Task 4.10 行动优先/目标优先双路径面板与默认基础武器入口
    11. [x] Task 4.11 独立四角地格选中框与焦点反馈
    12. [x] Task 4.12 固定 2v2 战斗实验场景与重新开始
  - 阶段后续：Task 4.11 与 Task 4.12 完成并验收后，优先接入 TEngine 正式战斗流程与项目自有 UGUI 战斗界面，不直接进入 Sprint 5；具体迁移任务在 Sprint 4 收尾时拆分
  - 当前验证：Unity EditMode 293 / 293 通过；Battle.Tests、Presentation.Tests、GameLogic 与 Editor 编译及源码与配置 `git diff --check` 通过；开发者已完成固定 2v2 全灭胜负、结果卡、重新开始，以及四台机兵、位置、耐久、AP、回合、阵营、选择、高亮和后续操作恢复的 Play Mode 验收
  - Task 4.5 当前内容：Battle 提供无副作用的技能范围与合法目标查询，并增加区分单位行动结束与阵营回合结束的权威入口；Presentation 使用“选择技能 → 点击合法目标 → 确认释放”的两阶段技能交互，已选目标使用独立高亮；全部临时操作迁移到运行时 UI Toolkit 战斗 HUD，按“左上单位状态、顶部回合、右下行动、右上折叠诊断”组织；显式指定运行时字体，避免动态 `PanelSettings` 无主题时文字不可见；`TempGameEntry` 拆分启动编排、调试动作和单位状态表现；Inspector 改为 UI Toolkit 配置视图，不再承担运行时按钮；单位血条下方显示分段 AP 条（与血条等宽，按上限分格，有 AP 为黄、空缺为灰，技能扣除和行动/回合推进恢复时同步）；调试 JSON Schema 因新增 `EndFactionTurn` 升级为 4
  - Task 4.6 当前内容：新增不可变 `BattleOutcome` 与 `BattleEndReason`，由 `BattleSession` 在 TeamA / TeamB 最后一名机兵受到普通攻击或主动技能致死伤害后立即记录胜方、全灭方和结束原因，Neutral 不参与胜负；最后一击 Result 按伤害、死亡、阵营全灭、对局结束顺序记录变化，ActionLog、Snapshot 与 JSON 同步携带 Outcome，调试 JSON Schema 升级为 5；对局结束后移动、攻击、技能、结束单位行动和结束阵营回合统一返回 `BattleAlreadyEnded` 且不改变位置、耐久、AP 或回合，行动范围与候选目标查询返回空集合；Presentation 清理选择和高亮、拒绝后续棋盘输入，临时 HUD 禁用战斗交互按钮并保留日志与导出；已覆盖 TeamA / TeamB 获胜、非最后单位死亡、Neutral 死亡、结束后无副作用、变化顺序、Outcome 不变量和序列化测试，Play Mode 已验证最后一击、结束后输入拒绝与调试导出
  - Task 4.7 完成内容：新增 `TempBattleScenarioConfig` 聚合 SO 与 Unit、Pilot、Mech、基础攻击、主动技能配置 DTO，`Test.unity` 通过 Inspector 直接引用，不使用 `Resources.Load`；`TempBattleScenarioValidator` 一次性校验棋盘、固定 2v2 阵营数量、ID、枚举、越界、重复占格、空配置、数值与射程，`TempBattleScenarioBuilder` 仅在校验通过后创建全新的 Battle 静态数据、Runtime、四个 `CombatUnit`、单位技能映射和 `BattleSession`，运行中不回写 SO；`TempGameEntry` 移除棋盘、1v1 单位和调试技能硬编码，按构建结果创建 10x10 棋盘、四单位表现、碰撞输入、血条与当前单位首个技能 HUD，缺少或非法配置时明确报错并停止；配置资源固定双方各两台单位，初始位置为 `(2,3)`、`(2,4)`、`(7,7)`、`(7,8)`；新增 13 项 Validator / Builder 测试覆盖合法映射、全量错误、无部分结果、重复构建对象隔离、Runtime 修改不污染后续构建与 SO 不回写；本任务未拆分多套独立 SO，也未替代 Sprint 11 的 Luban 正式配置
  - Task 4.8 计划范围：在 Battle 权威层记录阵营内已行动单位、当前行动机兵及其行动开始位置，并以该位置生成本次行动固定的可达范围；阵营回合内可从当前阵营存活且尚未行动的机兵中自由选择行动者，切换时上一机兵立即回到行动开始位置；在尚未锁定武器、技能或攻击目标时，允许机兵在固定范围内反复调整最终站位，不能从每次新位置重新获得完整移动力；移动不消耗 AP，也不妨碍之后使用当前仍合法的行动；锁定行动或目标后禁止继续移动和切换行动者，取消时保留当前站位并重新开放原固定范围内的位置调整；成功武器攻击、主动技能或待机后提交当前站位、标记当前机兵已行动并推进到下一台未行动机兵；失败攻击或技能不提交、不推进；结束阵营回合时先回退当前未提交移动，再跳过本阵营剩余单位；暂定移动与位置回退通过结构化 Result / ActionLog 保持可观察，不静默留下与最终位置冲突的日志；当前不实现击杀再动、无条件再动、通用行动配额或 Task 4.9 的通用交互状态机；补齐自由选择、切换回退、固定范围内多次调整、越界拒绝、锁定与取消、移动后行动、成功推进及失败不推进测试
  - Task 4.8 完成内容：`TurnCoordinator` 使用已行动单位集合替代固定行动索引，支持当前阵营存活且未行动机兵的自由选择；`BattleSession` 记录行动开始位置，移动查询与执行均固定使用该锚点，切换行动者和结束阵营回合会权威回退未提交走位并记录位置变化；成功基础攻击或主动技能会自动结束当前机兵行动，手动结束行动作为待机入口，失败行动不推进；Snapshot 与 JSON Schema 6 增加行动开始位置和单位已行动状态；Presentation 在未锁定时将己方点击解释为切换行动者，并同步回退 Visual、HUD 与范围，技能或基础攻击目标锁定后拒绝继续移动或切换；自动测试已覆盖固定范围内多次调整、自由选择、已行动拒绝、切换与结束阵营回合回退、成功行动自动推进、失败不推进及诊断数据，Play Mode 手工验收已通过
  - Task 4.8 验收后重构：`BattleActionLog` 改为只接收 `BattleActionResult` 并直接复制 Actor、Target 与 NextUnit 的稳定 ID，基础攻击失败 Result 保留目标身份，`BattleSession.RecordAction` 不再接收旁路 ID；临时 HUD 删除与构造函数非空契约冲突的就绪判断、Presentation 空值后备路径和无生产者的 `TargetAbilityUsed`；自动验证与 Play Mode 冒烟均通过，没有引入新抽象或提前实现 Task 4.9
  - Task 4.9 计划范围：建立与具体 UI 布局和行动来源解耦的显式交互状态，只区分机兵行动列表、行动已选待目标、目标已选待行动，以及行动与目标均已选择待确认，不建立武器专用或技能专用状态；当前行动选项接入基础武器攻击与主动技能，并预留未来增加左右手武器、道具、支援、交互、警戒或防御时无需重写状态流；行动目标模型预留单位目标、地格目标和自身/无目标类别，但 Sprint 4 只实际接入现有单位目标技能；支持行动优先和目标优先两种选择顺序；锁定状态下禁止点击空地移动，只允许确认或取消；取消返回机兵行动列表，成功行动交由 Task 4.8 自动结束当前机兵行动；补齐状态转换和失败无副作用测试
  - Task 4.9 完成内容：新增与具体 HUD 解耦的 `BattleActionSelection`、`BattleActionTargetSelection`、四状态 `BattleActionSelectionStateMachine` 和 Battle 权威查询驱动的 `BattleActionSelectionCoordinator`；基础攻击与主动技能共用行动选择、单位目标、确认和取消契约，目标模型预留地格、自身与无目标类别；`BattlePresentationController` 支持行动优先与目标优先，待选择或待确认期间锁定移动、行动者切换、待机和结束阵营回合，取消后保留当前位置并恢复固定锚点移动范围，成功确认继续复用 Task 4.8 自动推进；行动优先只按对局、行动者、行动归属和资源判断行动能否选取，点击技能后始终先显示技能范围，不依赖范围内已有目标，无目标时确认保持禁用且只能取消；目标优先仍由 Battle 权威查询过滤兼容行动；临时 HUD 增加最小通用取消入口但未提前实现 Task 4.10 正式双路径布局；新增 18 项状态转换、行动查询、无目标选择、失败无副作用、执行重置和高亮测试
  - Task 4.10 计划范围：基于 Task 4.9 状态驱动临时 UI Toolkit HUD，并验证行动优先与目标优先两条 UI 路径；选中机兵后，右侧偏上显示一个默认选中的基础武器栏，右下水平显示技能列表与大号“待机”；点击基础武器栏按场景 SO 转换得到的 `BasicAttackData` 射程进入目标选择，点击技能按配置技能射程进入目标选择；先选目标时，右侧纵向显示基础武器攻击及该目标可用技能；目标与行动均有效时同时显示取消和确认/攻击；锁定后隐藏移动范围，取消时恢复行动开始位置锚定的固定移动范围；“待机”结束当前机兵行动，左下全局面板只保留结束当前阵营回合；本任务不提前实现左右手、装备槽或通用武器系统
  - Task 4.10 当前内容：新增纯 C# `TempBattleActionPanelState`，将 Task 4.9 状态、显式 `ActionFirst` / `TargetFirst` 路径和技能武器依赖映射为 HUD 区域显隐，不保存 HUD 平行选择状态；临时 UI Toolkit HUD 参考《钢岚》布局改为无外层说明面板的独立基础武器栏、右下横向技能图标与大号菱形待机，技能槽按“图标在上、AP 在下”排列并在悬停时显示说明；常态默认武器栏只表示当前装备选择，Sprint 4 无第二把武器时点击仅保留动效，不进入攻击范围或行动状态；目标优先选择武器范围内目标后隐藏常态武器栏，右上以统一技能项样式纵向列出独立的基础武器技能及依赖当前武器的技能，并默认选中基础武器技能，右下立即显示攻击/取消且允许继续切换技能；技能优先路径锁定已选技能，仅显示确认/取消，并只在 `RequiresBasicWeapon` 为真时显示右上依赖武器栏；任一路径进入待确认后，当前行动释放前仍可在其合法目标间切换，非法目标不修改原选择；`RequiresBasicWeapon` 只表达依赖条件和目标优先候选资格，`BattleActionSelection.RangeSource` 显式保证目标优先使用基础武器范围、技能优先使用技能自身配置范围，查询、高亮、确认与结算共用同一来源；当前场景八个技能均依赖基础武器；`BasicAttackData` 的配置 AP 消耗已统一接入查询、实际扣费、Result/ActionLog 与失败无副作用；左下全局控制只保留结束阵营回合
  - Task 4.10 验收后重构：`BattleActionSelection` 统一校验技能范围来源与基础武器依赖组合，并提供唯一行动身份比较；Coordinator 合并行动已选/待确认的目标校验分支并复用默认行动查询，StateMachine 在清除部分选择时同步规范化路径；Controller 将行动优先、目标优先和待确认目标点击合并到单一入口；临时 HUD 适配仅改为消费统一纯 C# 契约，没有调整 UI Toolkit 结构、布局或样式，为后续 UGUI 替换保留稳定逻辑边界
  - Task 4.11 计划范围：在 Presentation 增加独立于范围底色的地格焦点表现，使用四角开放式选中框而非完整闭环；选中机兵时定位到机兵格，普通地格点击时定位到所点地格，锁定攻击或技能目标时固定到目标格，取消时回到当前机兵格，结束行动或清除选择时隐藏；选中框不得覆盖移动、攻击、技能范围和合法目标颜色，不参与射线检测；首版使用高对比静态颜色，不加入脉冲动画、贴图资源或正式美术特效
  - Task 4.11 完成内容：新增 `BattleGridFocusIndicator`，以独立程序化 MeshRenderer 绘制四个开放角（共 8 个矩形段），复用现有高亮材质但通过属性块使用独立高对比颜色，不修改范围底色；焦点对象无 Collider 且位于 Ignore Raycast 层；Presentation 在选中/切换机兵、普通地格点击、行动与目标锁定、取消、行动结束、清除选择和对局结束路径统一刷新或隐藏焦点；新增 3 项 EditMode 测试覆盖位置、显隐、网格结构、射线隔离与参数校验
  - Task 4.12 计划范围：使用 Task 4.7 的聚合场景 SO 将 `Test.unity` 从硬编码 1v1 调整为固定 2v2 战斗实验场景，双方机兵均可手动选择和操作，能够完整经历多机兵行动顺序、多轮阵营切换、移动、基础武器攻击、现有主动技能、死亡和一方全灭；HUD 显示胜负结果并提供重新开始，重新开始后机兵、耐久、AP、位置、回合、选择、高亮、日志和对局状态全部从同一 SO 恢复初始值；建立可供纯 C# 对局级回归测试使用的等价固定构建方式，但不把临时场景 SO 升级为正式关卡 Schema；本任务不接敌方 AI、TEngine Procedure、Luban、部署、关卡选择、剧情、掉落或正式结算 UI
  - Task 4.12 完成内容：`TempGameEntry` 拆出可重复的场景构建、运行时创建与释放流程，重新开始时销毁旧单位与血条、清空输入映射和选择反馈，再从同一聚合场景 SO 创建全新的 BattleSession、四台机兵、能力映射、单位表现、输入、控制器和 HUD 适配；临时 HUD 根据 Battle 权威 Outcome 显示“我方胜利/敌方胜利”结果卡及重新开始按钮；新增固定 2v2 对局级测试，覆盖多轮移动、待机、基础攻击、主动技能、双方行动、死亡与阵营全灭，并断言重建后第 1 回合、TeamA、首台机兵、四台单位初始位置、满耐久/AP、空 ActionLog 和未结束 Outcome 全部恢复
  - Task 4.4 完成内容：扩展 UseAbility / InsufficientActionPoint / ActionPointSpent / ActionPointRestored；BattleActionResult 增加 AbilitySucceeded / AbilityFailed 与 AP 字段；BattleActionLog 与 BattleUnitSnapshot 同步技能身份与 AP；BattleSession.TryUseAbility 接入 AbilityResolver 并在结束行动时记录 AP 恢复；调试 JSON Schema 升级为 3；补齐 Result、Session、Snapshot 测试
  - Task 4.3 完成规则：
    - AP 归属 `Pilot`；移动继续不消耗 AP，本任务也不改变普通攻击规则
    - `Pilot.MaxActionPoint`、局内当前 AP 与技能消耗均为非负整数；每个技能只配置一个 `ActionPointCost`，首个实际技能使用正消耗，数据模型允许后续出现 0 AP 技能
    - Task 4.3 阶段的技能结算入口允许在 AP 足够时重复调用，AP 恰好等于消耗时允许释放并降为 0；Task 4.8 接入最小行动结束规则后，一次成功武器攻击或主动技能会结束当前机兵行动，AP 只作为行动费用，不再代表同一次行动内可连续释放，后续再行动需重新获得机兵行动机会
    - 空参数和未注册单位仍属于调用错误；死亡、同阵营、棋盘外、射程非法和 AP 不足属于正常玩法失败
    - 所有目标与 AP 校验必须先无副作用完成；成功时先原子支付 AP，再结算伤害，任一失败都不能扣 AP 或修改目标耐久
    - 当下一个存活单位成为 `CurrentCombatUnit`、开始自己的行动时，将其 AP 恢复到 `Pilot.MaxActionPoint`；首个行动单位由 `CombatUnitFactory` 以满 AP 初始化
  - Task 4.4 已确认玩法规则：
    - BattleSession 提供技能释放入口，返回结构化 BattleActionResult 并写入 ActionLogs
    - 成功技能结果记录技能 ID、目标、Actor AP 前后值、目标耐久前后值，以及 ActionPointSpent / DamageApplied（致死时再加 UnitDied）
    - 失败技能结果保留技能 ID 与目标身份，失败原因可区分 AP 不足、同阵营、死亡、越距等；失败不修改 AP 与耐久
    - 单位快照与 JSON 导出补充当前 AP / 最大 AP；结束行动时若下一单位 AP 被恢复，结果记录该恢复前后值
    - 调试 JSON 因契约扩展升级 Schema 版本；空技能、空目标、未注册目标仍属调用契约异常
  - Task 4.4 开发范围：扩展 BattleActionType / FailureReason / ChangeType；扩展 BattleActionResult / BattleActionLog / BattleUnitSnapshot；BattleSession 接入 AbilityResolver 并返回技能 Result；扩展 JSON 序列化与对应测试
  - Task 4.3 完成内容：扩展 `AbilityDefinition` 固定 AP 消耗；为 `PilotData` / `PilotRuntime` 建立 AP 非负不变量，并为 Runtime 增加查询、原子支付和恢复方法；由 `AbilityResolver` 编排“校验目标与余额 → 提交消耗 → 伤害”；由 `TurnCoordinator` 在单位行动开始边界恢复 AP；补齐 Data、Runtime、Resolver 和 Turn 测试
  - 备注：首个技能不附带 Buff，不实现 Effect 列表、Modifier、Trigger、完整 GAS 或正式技能栏；Task 4.3 不建立通用 `BattleResource` / `SkillCost[]`，Sprint 7 再将固定 AP 规则迁移为通用资源管线；仅当首个真实技能明确需要召唤时，才在本 Sprint 验收后追加动态召唤垂直切片

- [x] Sprint T1（P1.5）：TEngine + UGUI 正式战斗表现迁移
  - 状态：2026-11-16用户批准当前交付范围验收通过，T1.11收口。正式入口、准备、战斗、结果/统计、重战/撤退与Luban已接通；392项EditMode和18项Play通过。未执行的人工/专项检查留作非阻塞回归，不宣称全设备/发布验证完成。
  - 目标：固定2v2灰盒闭环“MainUI → 准备 → 目标/回合提示 → HUD/棋盘与镜头 → 结果/统计 → 重战或返回”，正常重复进出统一释放。当前15×15棋盘、四台单位，采用已授权的流程验收数值，不要求与退役SO等价。
  - 原则：Battle持有权威规则，Presentation协调交互，UGUI显示状态和提交意图。ProcedureBattle独占整场创建/取消/释放；正常导航不重入FSM，程序错误直接暴露，不自动清理整场、回主界面或伪装成战败。资源/窗口通过TEngine正式入口管理，不新增重复状态机或空壳Widget。
  - UI使用项目自有灰盒Prefab，不把TEngine示例BattleMainUI当最终资源，也不以运行时代码临时拼装替代正式窗口Prefab；没有美术时使用现有灰盒控件，动态条目仍按框架实例化。
  - 现行任务与验收（保留历史编号，取消的迁移步骤不再列为待办）：
    1. **Task T1.1 主界面与战斗入口：已实现，自动化范围通过**
       - 启动显示StartUI/MainUI，按钮请求ProcedureBattle，初始化隔离重复请求；最新Play从真实按钮进入准备/Playing，并验证撤退后再次进入。
    2. **Task T1.2 入口与生命周期：已实现，重复流程自动化通过**
       - Procedure统一管理Scene、窗口和Runtime；正常撤退/重战先取消、关闭窗口并释放，再于后续更新切换Procedure。
       - 三次重战均新建Runtime/Session、唯一单位根；准备/战中撤退回MainUI并释放单位根。加载中断/真实坏资源尚未专项注入，不承诺异常自动恢复。
    3. **Task T1.3 Runtime装配：已实现，旧入口退役**
       - **T1.3.1 场景与相机**：BattleSceneBindings只保存依赖，布局/镜头配置由Runtime消费，不自行启动对局。
       - **T1.3.2 正式Runtime**：统一持有Session、单位、Collider映射、血条、交互和镜头，不复制Battle规则。
       - **T1.3.3 固定2v2**：LubanBattleScenarioBuilder创建独立BattleScenarioBuildResult，Runtime装配四台灰盒单位；重战恢复初值，不局部重填旧Session。
       - **T1.3.4 Procedure接管**：场景/单位完成后进入Preparation，确认后依次提示并初始化HUD；TempGameEntry、旧Host命名和SO战斗链已退役，不保留临时兼容入口或业务15秒超时。
    4. **Task T1.4 固定队伍准备：已实现**
       - BattlePreparationUI显示我方卡片、人数、目标和只读行动序列；敌方/站位摘要已按用户要求删除。准备前单位已创建但无选择/行动输入，确认后关闭窗口；不做角色库、上下阵或拖拽部署。
    5. **Task T1.5 HUD与只读状态：已实现**
       - BattleHUDUI/BattleHUDPresenter显示真实姓名、AP、回合/阵营/目标和行动状态。HUD直接管理现有列表，独立条目Widget消费数据并提交意图，不将旧的整套Widget拆分草案作为要求。
       - 顶部单位状态与CombatInfo互斥；没有来源的等级、头像、职业、多部位/预测数据不伪造。HUD随本场统一关闭、解绑，不建立第二条释放链。
    6. **Task T1.6 目标/回合提示与默认选角：已实现**
       - BattleObjectiveUI全灭目标0.3秒淡入、停留0.5秒；BattleRoundIntroUI每阵营回合一次，0.3秒滑入、停留0.5秒。期间禁止棋盘/HUD行动，结束后默认当前可行动者，不在UI复制回合规则。
    7. **Task T1.7 棋盘/HUD操作：当前范围验收通过**
       - 选择、移动、待机、确认/取消、范围/目标高亮、整阵营结束和菜单均已接线；整阵营结束回退未提交走位。菜单阻棋盘/HUD行动，最新Play确认菜单内旧HUD结束阵营回调不改快照/日志。
       - UI不穿透棋盘；阶段、应用/文本焦点及设置门控生效，具体实体输入组合待人工验收。
    8. **Task T1.8 八档镜头与行动者居中：当前范围验收通过**
       - 左右方向键GetKeyDown每次45°、长按不重复；WASD按住连续平移，HUD旋转区与旧Q/E接线已取消。八档循环、默认固定45°俯角，旋转/居中默认0.25秒缓动。
       - 首次/每次换行动者及移动后缓动居中，保留角度/缩放；选敌不转焦点，手动平移不每帧回拉。菜单允许键盘平移/旋转和滚轮、禁止拖拽；设置阻镜头新输入，已接受缓动可完成。
    9. **Task T1.9 双路径行动：已实现**
       - 武器路径先选合法目标，再提供兼容普攻/武器行动；指令先选行动再目标，Command不进入目标优先列表。星坠闪1004为真实指令，3AP、曼哈顿1～4格、单敌120伤害，不再记为指令暂空/隐藏。
       - 共用BattleActionSelectionPath、行动身份和同一选择状态机，UI不重算合法性/AP/伤害。取消保留暂定位置，成功普攻/技能自动结束行动；确认、切目标、AP/血条按权威结果刷新。不可用项禁点，旧CanvasGroup补组件/变淡方案已取消。
    10. **Task T1.10 结果、重战/返回与统计：已完成既定验收**
        - [x] **T1.10.1** Outcome按玩家阵营映射胜败并停止操作，开发者2026-10-25确认。
        - [x] **T1.10.2** 正常撤退/重开释放后重入，开发者2026-10-25确认；返回ProcedureMain只打开MainUI，不实际回切main物理场景。本轮补充三次重战、准备/战中撤退及再入验证。
        - [x] **T1.10.3** 权威日志只读聚合每单位实际造成/承受伤害和击杀，耐久差排除过量伤害；统计关闭回结果，开发者2026-10-27确认。本轮未重跑UI胜败/统计，不用重战冒烟代替该证据。
    11. **Task T1.11 功能对齐验收：用户确认通过；临时HUD已退役**
        - 已有逻辑/表现测试、历史Play胜败/统计及24镜头组合证据；本轮392项EditMode与18项生命周期Play通过。旧UI Toolkit HUD及专属资源已移除，不再列“验收后清理”。
        - 后续人工回归（非阻塞，未补记执行）：实体WASD/方向键长按/滚轮/拖拽与松开点击、UI穿透、失焦/文本焦点、菜单/设置组合，以及多分辨率构图、可读性和镜头手感。
        - 后续专项（非阻塞）：加载中断、真实坏资源注入及长时间重复进出/资源持有观察。三次重战不是压力测试；程序错误仍应显式暴露，不验收自动回退。
        - Player/真机/热更发布单独验证，不把它们或所有长期专项笼统列为进入V1的硬前置；T1已按用户确认范围验收通过，未覆盖项如实保留。
    12. **Task T1.12 最小Luban迁移：已完成当前原型范围**
        - [x] **T1.12.1 数据工程**：14张逻辑表/工作簿、73行、78份生成C#和14份bytes；流程验收数值不是正式平衡值。
        - [x] **T1.12.2 加载**：同步按表懒加载，允许首次阻塞和访问点报错；Tables构造无IO，失败使整组缓存失效，TextAsset读取配对finally卸载，不恢复异步预加载。
        - [x] **T1.12.3 装配**：GameProto生成数据由GameLogic单向转为纯Battle数据；Procedure正式使用LubanBuilder，SO数据/Builder/测试入口已退役，无回退双轨。
        - [x] **T1.12.4 差异/隔离**：按用户授权保留移动/射程/AP/技能数值差异；坏值拒绝、运行状态不污染配置及重建隔离有对应测试，本轮Config25项通过。完整部位/属性/双武器/AP/PP及长期配表仍后置。
    13. **Task T1.13 拖拽、缩放与输入整合：当前范围验收通过**
        - **T1.13.1 拖拽**：左键超过8像素开始、无惯性，已拖拽松开不点击，普通点击松开提交。棋盘平面交点驱动平移和焦点限幅；UI起手/移入、视口退出、失焦、菜单/设置及阶段停用取消手势，须重新按下。
        - **T1.13.2 缩放**：向上拉近，距离6～18/初始10/每格1/默认0.25秒，围绕当前焦点、固定俯角，连续输入从当前插值接续。菜单滚轮只忽略明确关闭遮罩，面板/按钮及其他UI仍阻挡。
        - 本轮Presentation135项通过，历史24组合覆盖射线/高亮/血条等；不替代实体键鼠、多分辨率/视觉验收。不含自由轨道、角色部署、镜头碰撞或演出导演。
  - 扩展规则：保留T1.1～T1.13及子任务历史映射，新任务从T1.14追加；编号不代表执行顺序。
  - 执行边界：相关静态检查、刷新编译、EditMode/PlayMode与短Play已获授权；构建、安装更新、破坏操作、Unity资源/设置持久化保存须另授权。未执行验收不标通过，不自动开工后续源码。
  - 非目标：完整部位/属性/资源/复杂技能、角色库和部署、地形Cost、路径动画、正式模型美术及演出导演，分别归后续Sprint及V1/V2/L1/F1。

- [ ] Sprint 5：地形 Cost 与路径查询
  - 状态：未开始
  - 总目标：在占格与范围规则稳定后引入最小地形数据、加权移动范围和单目标最优路径
  - 完成标准：格子具备地形类型、移动 Cost 和通行性；Dijkstra 计算全部可达格；A* 返回到指定目标的最低 Cost 路径；算法结果可通过纯 C# 测试和最小调试表现观察
  - 计划任务：
    1. Task 5.1 `GridCell`、`TerrainType`、`MovementCost` 与 `IsWalkable`
    2. Task 5.2 Dijkstra 加权可达范围
    3. Task 5.3 A* 单目标路径查询
    4. Task 5.4 地形 Cost 与路径调试可视化
  - 前置与配置：按2026-11-15顺序，在T1收尾与V1模型动画最小接入后开始；复用T1.12的Luban工程，先确定地形数据契约，再补充实际需要的定义与布局输入。
  - 备注：BFS用于等代价场景，Dijkstra负责带权范围，A*负责单目标路径；此算法阶段可暂用瞬移调试，但下一阶段V2必须交付路径移动及基础交战/伤害飘字，不能以“仍保持瞬移”作为整个近期闭环完成标准。Elevation、Locomotion、ZOC和LOS仍不纳入本Sprint。

- [ ] V1 / V2 / L1 / F1：近期新增制作阶段
  - 状态：均未开始；执行顺序、任务范围与验收统一见顶部“近期排期调整：基础表现与地图制作优先”。
  - V1在Sprint5前完成单模型/基础动画接入；V2在Sprint5后交付路径移动、攻击/受击/死亡及必做伤害飘字；L1随后交付简单关卡/地形编辑；F1最后接首个正式技能。
  - 保留现有最小技能核心；正式技能缺少的真实规则从Sprint6～12按需补前置，不直接把复杂技能强行投影为单体伤害。

- [ ] Sprint 6：机甲战斗深度
  - 状态：未开始
  - 总目标：补回原主计划中因实际 Sprint 2 改为战斗流程闭环而尚未实施的机甲核心机制
  - 计划任务：
    1. Task 6.1 角色与机兵的战斗属性合成边界
    2. Task 6.2 躯干 / 左臂 / 右臂 / 腿多部位耐久与溢出转移
    3. Task 6.3 最小可追踪来源的 GameplayTag 容器
    4. Task 6.4 部位破坏状态及武器 / 移动力联动
    5. Task 6.5 最小机型、武器数据与部位挂载关系
  - 备注：不照搬原“简单 HashSet Tag”；Tag 的授予与移除必须能按来源撤销。完整 GameplayAttribute、Modifier、背包、元件和养成继续后置

- [ ] Sprint 7：资源、命中与确定性结算
  - 状态：未开始
  - 总目标：完善 AP / PP 资源、技能成本、命中率、确定性 RNG 和最小伤害 / 部位命中管线
  - 计划任务：
    1. Task 7.1 将 Sprint 4 的固定 AP 规则迁移为通用 `BattleResource` 与 `SkillCost[]`
    2. Task 7.2 通用 AP 回合回复、PP 固定额度与 PP 转 AP
    3. Task 7.3 确定性 `BattleRNG`、种子 / 游标与命中率
    4. Task 7.4 部位命中权重与最小伤害公式
    5. Task 7.5 仅在流程参数和中间状态确实膨胀时引入最小 `AttackContext` / `DamageContext`
  - 备注：所有概率、倍率和取整继续使用整数规则；不为未来 Hook 机械建立完整五步 Pipeline

- [ ] Sprint 8：高级空间规则与最小 PVE AI
  - 状态：未开始
  - 总目标：在地形、命中和部位规则稳定后补齐移动能力、高低差、ZOC、LOS、掩体与最小敌方决策
  - 计划任务：
    1. Task 8.1 Elevation 与 Locomotion 通行规则
    2. Task 8.2 ZOC 移动 Cost 增量
    3. Task 8.3 LOS 阻挡、掩体命中惩罚与高地射程
    4. Task 8.4 贪心 AI：靠近合法目标并执行可用攻击
    5. Task 8.5 仅在第二种真实拓扑确定后评估 `IMapTopology`
  - 备注：`IMapTopology` / Hex 不是承诺任务；若始终只有 Square，则继续保留具体实现

## P2 / Sprint 9~12：工程化、状态与回溯

- [x] TEngine 框架接入
  - 状态：已完成
  - 完成标准：项目已接入 TEngine 框架及依赖库
  - 验证方式：历史提交记录确认
  - 备注：对应历史提交 `dbd147e 接入 TEngine 框架以及依赖库`；Sprint T1 只接正式战斗流程、UI 和资源边界，不重复执行框架接入

- [ ] Sprint 9：战前部署与表现导演
  - 计划内容：在T1与V1/V2/L1基线上继续角色库、上下阵、玩家部署、更多可配置入口和复杂表现导演；单模型、基础路径动画、交战/伤害飘字与简单地图制作已前移，不在此重复排期。
  - 前置条件：Sprint T1 已完成 TEngine 正式战斗流程迁移并退役临时 UI Toolkit HUD，不在本 Sprint 重复接入框架或重做基础 HUD
  - 备注：随机先手、速度先手和剧情指定先手由独立 `InitiativeResolver` 生成行动顺序，不塞入 `TurnCoordinator`

- [ ] Sprint 10：属性、状态、Modifier 与 Trigger
  - 计划内容：`BattleAttributeSet`、来源可追踪的 `BattleStateRuntime`、回合时序调度、Attribute Modifier、必要 Trigger、眩晕 / 断腿 / DOT / 护盾 / 警戒验证样例
  - 备注：Buff 以有生命周期的 State 表达，Modifier 只修改值，Trigger 只做扩展点，不替代移动、攻击和回合主流程

- [ ] Sprint 11：Luban 数据驱动与实体装配
  - 计划内容：Pilot / Mech / Weapon / Ability / State / Modifier 配表、职业系统、角色专属资源、`MechFactory` 多对多装配、完整挂载点和配置校验
  - 备注：先稳定 Runtime 和 Schema，再替换硬编码；编辑器只能生成数据，不能拥有另一套战斗规则

- [ ] Sprint 12：Command、恢复与回放基础
  - 计划内容：`BattleCommand` / `BattleCommandLog`、Command 与 ActionLog / Snapshot 的 Sequence 关联、局部恢复检查点、悔棋、续战存档、本地 Command Replay 与确定性校验
  - 备注：本地点击、选择和未提交到 Session 的拒绝只属于开发期 `InputTrace`；Result Replay、分享回放、PVP 服务端、断线重连和观战继续保留为长期任务

## P3 / Sprint 13+：扩展与商业化

- [ ] 背包词条、元件系统、天赋树、Utility AI、追加攻击、行动配额、HybridCLR 热更新配置、YooAsset 正式资源流、状态透视仪、养成、分享录像与 PVP
  - 备注：天赋触发召唤不直接操作单位注册表，而是通过 Trigger / Ability 复用统一召唤入口；若此前没有主动召唤玩法，则到首个真实需求出现时补齐动态单位生命周期

## 长期 Backlog 与条件式任务

- 动态召唤：首个真实召唤技能出现时，作为独立垂直切片插入，不固定占用某个 Sprint。
- 完整 `IMapTopology` / Hex：只有第二种真实拓扑确定后才实施。
- 大规模正式地形美术、全角色动作和复杂弹道/镜头导演继续后置；基础路径动画、移动插值、朝向与攻击/受击/死亡/伤害飘字已前移V2，不再作为无日期Backlog。
- 死亡单位表现注销与资源回收纳入V2，统一清理Collider、Visual、血条、选择映射及飘字生命周期；不倒改历史Task3.2状态，不为此提前建设通用对象池。
- 完整 Buff 叠层 / 刷新 / 驱散 / 免疫 / 光环、复杂 Modifier / Trigger 条件链：Sprint 10 状态主干验收后按真实玩法逐项进入。
- 完整五步 `BattleResolver`、防御 / 暴击 / 条件增伤等伤害公式：Sprint 7 的最小确定性结算出现真实 Hook 和组合需求后再提取。
- 三层 `SpatialManager`：地貌层、附着物层和占据层均出现真实独立数据后再从现有空间规则中提取，不为占格查询提前建立。
- 追加攻击、反击、协力、行动配额、背包、元件、天赋、养成和 Utility AI：依赖 Attribute / State / Modifier / Trigger 与数据装配稳定。
- Result Replay、分享回放、PVP 服务端、断线重连、观战和防作弊：Sprint 12 的 Command / Snapshot / 确定性基础完成后再排期。
- 复杂技能/状态的Schema / Validator / Breakdown、沙盒预览、战斗内容编辑器与内容生产工业化继续遵循`BATTLE_EDITOR_TOOLING_STRATEGY.md`的P4～P6路线；简单地图数据校验与关卡/地形编辑属于近期L1，不被该后置范围阻塞。

## 旧规划审计与归属

| 旧规划来源 | 尚未完成或已调整内容 | 当前归属 |
|---|---|---|
| 主计划旧 Sprint 2 | 属性合成、多部位、GameplayTag、部位破坏、机型与武器 | Sprint 6 |
| 主计划旧 Sprint 2 | AP / PP、技能成本、命中率、确定性 RNG、部位命中与伤害管线 | Sprint 4 先做最小 AP；完整能力放 Sprint 7 |
| 主计划旧 Sprint 3 | Cost Matrix、A*、TerrainType、Elevation、Locomotion、ZOC、LOS、掩体 | Terrain Cost / Dijkstra / A* 放 Sprint 5；Elevation / Locomotion / ZOC / LOS / 掩体放 Sprint 8 |
| 主计划 P1 AI | 贪心 AI 与长期 Utility AI | 最小贪心 AI 放 Sprint 8；Utility AI 保留 Sprint 13+ |
| 主计划旧 Sprint 4～5 | 正式 TEngine 战斗流程、Presenter、State / Attribute / Modifier / Trigger、Luban、装配、Command、悔棋、续战和回放 | 正式流程/UGUI/Presenter提前进入T1；基础模型/路径/交战/飘字前移V1/V2；玩家部署与复杂导演留Sprint9，其余拆入Sprint10～12 |
| 主计划旧 Sprint 6+ | 背包、元件、天赋、追加攻击、行动配额、养成、热更新资源流、分享录像和 PVP | Sprint 13+ 或满足前置条件后再单独排期 |
| 编辑器与参考分析 | TargetValidationReport、Breakdown、Schema、Validator、沙盒和内容编辑器 | 复杂技能/状态工具保留P4～P6；二维简单关卡/地形制作与必要校验前移L1 |

主计划保留为历史蓝图，不回写其旧 Sprint 编号；ReferenceAnalyses 继续作为职责和风险参考，不作为任务状态来源。上述映射与后续调整统一以本文件为准。

## 决策记录

| 日期 | 决策 | 原因 | 影响 |
|------|------|------|------|
| 2026-11-15 | 正式技能扩展后置，先模型动画、地形寻路、基础交战与简单地图编辑；伤害飘字必做 | 需要先形成真实模型在可编辑地图中沿合法路径移动和交战的可观察闭环，避免空间/表现未稳定就大量生产技能 | T1收尾→V1→Sprint5→V2（含伤害飘字）→L1→F1；保留最小技能/星坠闪回归，复杂机制按真实技能补前置；不重编号旧Sprint，不自动标T1.11完成或开始代码实现 |
| 2026-10-22 | 批准“结果 → 重战/返回 → 统计 → 最小 Luban → 基础镜头 → T1 补漏/回归 → 地形寻路 → 后续机制”；镜头为8档、每档45°，固定配置俯角、平移、限幅缩放及行动者居中 | 先建立可重复战斗基线，再更换配置来源和完成观察/输入工具，降低后续地形与技能数据返工 | T1.10 拆 .1～.3；T1.12 移至其后；T1.8 改八档并追加 T1.13 镜头交互；旧四档与90°讨论方案不再适用，部署仍在 Sprint 9；既有待验收项不变，尚未开始新实现 |
| 2026-10-10 | 历史：在入口流程已通后，按“灰盒地面与固定俯瞰镜头 → 正式 Runtime Host 与固定 2v2 → 最小 Luban 配置迁移”逐步执行；剩余顺序由2026-10-22重排覆盖 | 当时 Battle 只有占位节点和默认平视相机；不能将场景加载成功等同于战斗初始化完成，也不应一次性迁入全部临时表现 | 保留 T1.3.1～T1.3.4 与 T1.12 编号；当前 Luban 排在 T1.10 闭环后，镜头执行八档45°及 T1.13；入口已通不代表整个 T1 验收，AI 默认不自动运行验证或刷新 |
| 2026-06-13 | 使用独立进度文件，不直接修改主计划 | 主计划保持蓝图稳定，进度文件记录执行状态 | 新会话需读取 `AGENTS.md`、主计划、进度文件 |
| 2026-06-15 | Battle 核心坐标类型命名为 `Vector2Int`，不改为 `SVector2Int` | 保持简洁；若表现层需要 Unity 类型，则显式写 `UnityEngine.Vector2Int` | Battle 内默认使用 `MechStorm.Battle.Foundation.Vector2Int`，跨层代码需避免省略命名空间导致歧义 |
| 2026-06-17 | AI 新建 Unity 文件或目录时不手写 `.meta` 文件 | `.meta` 应由 Unity Editor 自动生成，避免 GUID / 导入配置不一致 | AI 可创建源码文件，但 `.meta` 等用户打开 Unity 后自动生成，再由 AI 检查是否一并提交 |
| 2026-06-18 | 采用 `Data + Runtime` 命名区分静态数据与运行时数据 | `Data` 表示静态基础数据，`Runtime` 表示某场战斗中会变化的实例状态 | `PilotData` / `MechData` 不承载当前值，当前 AP / 当前耐久放入 `PilotRuntime` / `MechRuntime` |
| 2026-06-18 | 业务含义数字使用命名常量，坐标方向字面值集中管理 | `1` 在攻击距离中表示“相邻格”，属于业务规则；方向向量中的 `1/-1` 表示坐标单位，可集中在方向数组中 | `AttackResolver` 使用局部常量表达相邻距离；后续若引入武器/技能范围，再迁移到 `Data` 配置 |
| 2026-06-26 | 战斗系统长期架构以轻量 GAS 变种为主干，借鉴 `GameObject + State + Attribute + Modifier + Trigger` 思路作为补充，按阶段渐进引入 | 该思路适合支撑后续机甲状态、装备、地形、触发器与复杂技能扩展；当前 P0 不应提前完整照搬，且该规划属于前期方案，后续可随玩法验证调整 | 新增 `BATTLE_ARCHITECTURE_ROADMAP.md` 作为长期拓展规划；P0 继续优先完成可玩闭环，后续按复杂度逐步引入 GameplayTag、GameplayAttribute、轻量 State、流程上下文、Modifier 与 Trigger |
| 2026-06-26 | 战斗逻辑层优先采用整数化数值规则，浮点只用于表现层 | PVP 服务端权威结算、悔棋、续战、录像和回放都需要确定性；整数化概率、倍率、减免和取整策略更容易复现与校验 | 百分比、倍率、固伤率等用万分比或整数缩放表达；所有非整数结果必须声明取整时机和方式；定点数库暂不作为 P0 必需项，后续如出现实时 Lockstep 或连续物理逻辑再评估 |
| 2026-06-27 | AI 默认只提供设计思路、职责划分、接口建议与验证方式，不直接修改代码 | 当前阶段开发者希望先自行实现代码，AI 作为方案讨论与校验辅助，避免未确认方案被提前写入项目 | 除非开发者明确要求“帮我实现 / 帮我改 / 提交”，AI 不主动编辑代码；若涉及文档记录、进度同步或提交，也应先确认意图 |
| 2026-06-28 | 阶段完成后打版本标签，后续功能通过临时分支开发 | P0 / Sprint 1 已形成可运行小版本，需要稳定主线并方便回溯；后续直接在 `main` 开发风险较高 | 当前版本建议标记为 `v0.1.0-p0-sprint1`；后续从 `main` 新建 `feature/<阶段或功能名>` 分支开发，验证通过后再合并回 `main` |
| 2026-06-28 | P1 / Sprint 2 继续使用临时入口，不立即接 TEngine 正式流程 | Sprint 2 的重点是 Battle 纯 C# 核心机制，过早接 Procedure、BattleModule、正式 UI 和资源加载会增加干扰 | `TempGameEntry` 继续作为测试入口；TEngine 正式流程、BattleMainUI、Prefab 动态加载与对象池放到 P2 或机制稳定后处理 |
| 2026-06-28 | Buff / Modifier / Trigger 后置，技能雏形可在普通攻击稳定后引入 | Buff 会牵扯持续时间、叠层、触发时机、属性修正、驱散和免疫，过早引入会让基础战斗流程复杂化 | Sprint 2 不做 Buff / 技能；Sprint 4 做最小主动技能；Sprint 10 再引入 State、Modifier、Trigger 与轻量 GAS 变种 |
| 2026-06-28 | 输入 UI 分阶段接入，先做最小战斗输入 | 技能栏、目标选择、部署拖拽和正式 UI 都依赖稳定的战斗流程和单位管理 | Sprint 2 只做点击单位、点击格子移动、点击敌方普通攻击与结束回合；Sprint 4 做临时技能按钮和目标选择；部署拖拽放入 Sprint 9 的 BattlePreparation / Deployment |
| 2026-06-28 | 轻量战斗快照与调试导出排入 Sprint 2 后段 | 离线调试需要依赖 BattleController、多单位、回合推进和结果通知，太早做会缺少稳定数据源；但等到 P2 再做会降低后续逻辑调试效率 | Sprint 2 在 Task 2.6 之后追加 Task 2.7，只做 `BattleSnapshot`、关键 `BattleActionLog` 和 JSON 诊断导出；正式 Command、恢复、悔棋和本地回放放到 Sprint 12 |
| 2026-07-12 | 分离持久阵营、流程阶段、行动角色与本地敌我视角 | `Player / Enemy` 是客户端相对关系，不能作为 PVP 服务端状态和回放日志中的稳定身份；`Attacker / Defender` 也只描述单次行动 | Task 2.2 使用 `TeamA / TeamB / Neutral` 表达稳定阵营，Task 2.3 的流程阶段不再充当阵营参数；Task 2.7 与后续 PVP 回放记录统一的客观权威日志，客户端按观察者阵营映射 `Ally / Enemy / Neutral` |
| 2026-07-15 | `CombatUnit` 使用本场战斗内稳定的显式 `UnitId`，动态召唤按真实玩法需求分阶段接入 | Snapshot、日志和回放不能依赖运行时对象引用；召唤同时影响注册、占格、回合队列、结果、表现和恢复，不应在 Task 2.7 提前实现，也不应等到天赋开发时临时拼接 | Task 2.7 只完成初始单位 ID、唯一性和查询；若 Sprint 4 的首个真实主动技能需要召唤，则在最小技能闭环验收后追加独立垂直切片，否则继续后置。天赋触发召唤在 P3 通过 Trigger / Ability 复用统一召唤入口 |
| 2026-07-15 | 正式 Command、回放与 PVP 使用 `BattleCommandLog + BattleActionLog + BattleSnapshot` 分层记录 | 输入意图、权威结算事实和世界状态解决的问题不同；把本地点击拒绝混入权威日志会污染回放，把请求参数只放在 Result 中又无法解释失败操作原本想做什么 | Task 2.7 继续只做 ActionLog 与 Snapshot；Sprint 12 增加 BattleCommandLog 并关联三层数据。未进入 Session 的 UI 输入拒绝保留为非权威 InputTrace，调用契约异常进入错误日志 |
| 2026-07-16 | Battle 与 Presentation 按职责目录和命名空间归类，保持现有 asmdef 边界 | 原 `MechStorm.Battle.Combat` 已同时容纳单位、回合、规则、行动结果和调试数据，无法继续表达职责；Sprint 3 会增加空间和范围脚本，后续 Sprint 还会增加技能脚本 | Battle 使用 `Actions / Diagnostics / Foundation / Numeric / Rules / Snapshots / Spatial / Turns / Units`，`BattleSession` 保留在根命名空间；Presentation 使用 `Board / Controllers / Input / Units`，测试目录同步镜像，不拆分程序集 |
| 2026-07-18 | P1 执行顺序调整为“范围 → 技能 → 地形”，并补回旧规划遗漏 | 实际 Sprint 2 已完成战斗流程、Result、Snapshot 与日志，与主计划旧 Sprint 2 的属性、部位、资源和武器任务不同；把范围、技能、地形和复杂机甲机制塞入同一 Sprint 会扩大返工风险 | Sprint 3 做占格与范围，Sprint 4 做最小技能，Sprint 5 做 Terrain Cost / Dijkstra / A*，Sprint 6～8 补机甲深度、资源命中和高级空间规则；原 P2 工程化顺延到 Sprint 9～12，主计划保持历史蓝图，当前执行以本文件为准 |
| 2026-07-18 | Sprint 3 继续瞬移，A* 放到地形阶段 | 当前没有路径预览、逐格移动动画或 AI 路径消费方，等代价格子的范围查询由 BFS 即可正确完成；A* 需要先有稳定通行和 Cost 规则 | Sprint 3 不实现 A*；Sprint 5 使用 Dijkstra 计算带权可达范围，A* 只负责单目标最低 Cost 路径 |
| 2026-07-22 | 玩法任务先以可观察需求卡描述，再映射为开发任务 | 仅列类名、模块名和架构目标无法让开发者还原具体玩法、成功失败规则与状态时序，容易在编码阶段猜测策划意图 | 后续玩法任务默认说明玩法目的、数值示例、成功失败边界、状态流程、开发职责、验收测试与非目标；通用模板记录在 `ENGINEERING_COLLABORATION_GUIDELINES.md` |
| 2026-07-30 | Sprint 4 完成后优先接入 TEngine 正式战斗流程与 UGUI，不继续扩展临时 UI Toolkit HUD | 当前双路径战斗交互和纯 C# 契约已稳定，继续扩展临时 HUD 会增加未来迁移成本；缺少美术素材不阻塞灰盒 UGUI 验证 | Task 4.11 / 4.12 仍按当前临时场景完成；阶段验收后先拆分 `BattleMainUI`、`UIWindow / UIWidget`、Procedure 与 Presenter / View 迁移任务，功能对齐后停止维护 UI Toolkit 版本，再继续 Sprint 5 |
| 2026-07-30 | 新增独立 P1.5 / Sprint T1 承载 TEngine + UGUI 正式战斗表现迁移 | 迁移工作横跨正式入口、场景、Runtime 生命周期、UGUI、双路径操作与退役临时 HUD，不应作为 Sprint 4 尾项，也不应混入 Sprint 5 地形机制；独立阶段也便于继续追加用户扩展任务 | Sprint T1 排在 Sprint 4 与 Sprint 5 之间，使用 Task T1.x 独立编号；原 Sprint 9 缩减为战前部署、可配置战斗入口和表现导演 |
| 2026-07-30 | Sprint T1 先搭建伪主场景和战斗入口按钮，再进入正式战斗场景 | 需要验证真实的游戏入口与场景切换链路，避免应用启动后直接打开战斗 UI，也为后续扩展主界面功能保留稳定入口 | 该入口固定为 Task T1.1；最终验收覆盖进入战斗、返回主场景和再次进入 |
| 2026-07-30 | Sprint T1 使用项目自有战斗 UI Prefab，并补齐固定队伍确认、胜利条件、阵营回合提示、默认选角、结果与按需伤害统计流程 | TEngine 示例 `BattleMainUI.prefab` 不代表最终项目结构；当前已有固定 2v2、Outcome、ActionLog 与重建能力，可以以中等可控成本建立正式灰盒流程，而无需提前实现角色库和真实布阵 | 新增 `BattlePreparationUI`、`BattleHUDUI`、`BattleObjectiveUI`、`BattleRoundUI`、`BattleResultUI`、`BattleStatisticsUI` 职责；回合提示每个阵营回合一次；统计按单位记录造成伤害、承受伤害和击杀；结果页按需打开统计 |
| 2026-07-30 | 历史：Sprint T1 增加围绕当前操控机兵的四档战斗镜头，已由2026-10-22决定覆盖 | 当时仅需基础观察方位，不需要自由相机和复杂镜头导演 | 原0°、45°、90°、135°及固定距离方案不再作为当前验收依据；当前执行 T1.8 八档45°与 T1.13 平移/限幅缩放 |
| 2026-09-08 | 战斗 HUD 的行动、指令和目标信息采用 Widget 组合，不为按钮输入单独建立 UIWindow | 右侧行动列表、上方行动预览、下方指令列表和确认控制都跟随同一场战斗持续存在，共享 `BattleHUDUI` 生命周期；输入监听不改变其只读显示职责 | `BattleHUDUI` 下新增 `BattleActionPreviewWidget`、`BattleActionPanelWidget`、`BattleCommandPanelWidget`、`BattleActionControlWidget`；预览内部复用 `BattleActionUnitStatusWidget`，目标侧使用 `UnitStatusWidget_Mirrored` Prefab 变体；Widget 只发出行动意图，Presenter / Battle 负责权威校验与执行 |
| 2026-09-08 | 武器主动攻击与指令行动统一抽象为“行动方案逐步补全”流程 | 两条路径最终都需要确定行动者、行动方式、发动武器（可选）和目标；差异仅在入口顺序、默认填充字段、技能是否自动补齐以及确认样式 | 统一维护行动方案与选择状态：武器路径从“默认武器行动已预选”进入目标选择，目标确定后自动选择默认技能并显示“攻击”；指令路径从指令选择开始，按需默认选择右手武器，随后选择目标，合法目标确定后才显示“确认”；取消均回到角色行动界面；UI 可复用同一行动控制 Widget，Battle / Presenter 保持权威校验与执行 |

## Git 版本管理约定

- `main` 保持可运行、可回退的稳定版本。
- 每完成一个阶段性小版本，在 `main` 当前提交上创建 annotated tag。
- P0 / Sprint 1 建议标签：`v0.1.0-p0-sprint1`。
- 后续功能开发从 `main` 新建临时分支，例如：`feature/p1-sprint2-battle-controller`。
- 分支内完成实现、编译验证、必要运行验证后，再合并回 `main`。
- 若需要同步远程，先推送功能分支或合并后的 `main`，不要在未验证状态直接污染主线。

## 阻塞与风险

| 日期 | 问题 | 影响 | 处理方案 | 状态 |
|------|------|------|----------|------|

## 下一步

1. T1/T1.11已由用户确认当前范围验收通过，不再作为待收尾阶段。实体输入、焦点、多分辨率/视觉及加载/长时专项保留为非阻塞回归，不补写未执行结果。
2. 下一项为V1：先确定一套代表性机兵模型/动画素材及接入范围，再实施比例、朝向、Collider、血条/飘字挂点、待机基础动作和重战/撤退资源释放；当前尚未开工。
3. V1之后进入Sprint5地形Cost、Dijkstra、A*和路径预览，保持固定行动起点预算、暂定移动/回退契约。
4. 随后V2完成路径移动、转向、攻击/受击、血条、必做伤害飘字及死亡清理，再推进L1简单地图编辑与正式入口试玩，最后以F1接首个正式技能。
5. 保留普攻/星坠闪回归；复杂机制按真实技能补必要前置。Player/真机与热更发布单独安排，字体/配置警告不因阶段通过而视为已修复。
