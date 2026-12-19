# 命名规范与禁止模式

> **适用场景**：C# 类型/成员命名约定、UI 节点前缀规范、禁止的代码模式（Resources.Load/Coroutine/SetSpriteAsync 等）| **关联文档**：[ui-lifecycle.md](ui-lifecycle.md)（节点前缀）、[resource-api.md](resource-api.md)（禁止模式）

## 核心 API

### C# 类型命名

| 类型 | 规范 | 示例 |
|------|------|------|
| 模块接口 | `IXxxModule` | `IResourceModule` |
| 模块实现 | `XxxModule` | `ResourceModule` |
| 事件接口 | `IXxxEvent` / `IXxxUI` + `[EventInterface]` | `ILoginUI` |
| UIWindow 子类 | `XxxUI` | `BattleHUDUI` |
| UIWidget 子类 | 专用控件名 / `XxxItem` / `XxxWidget` | `SkillSlot`、`WeaponItem`、`CombatInfoWidget` |
| 流程状态 | `ProcedureXxx` | `ProcedureLogin` |
| 状态机状态 | `XxxState` | `IdleState` |
| 系统类 | `XxxSystem` | `LoginSystem` |
| 配置类（Luban） | `TbXxx` / `Xxx`（行数据） | `TbItem` / `Item` |
| 内存池对象 | 实现 `IMemory` | `DamageInfo : IMemory` |

#### 按主要职责选择类型后缀

先判断对象对调用方负责什么，再选择后缀。以下是项目内的命名约定，不要求为统一词尾而拆类、增加抽象层或改变程序集。

| 后缀 | 主要职责 | 项目示例 |
|---|---|---|
| `System` | 独立推进一套完整的功能流程，如接收播放请求、推进寿命、投影和动画、提交绘制。并不要求是全局单例或框架模块。 | `FloatingCombatTextSystem` |
| `Manager` | 协调多个对象或通道，分配和复用共享资源。 | `BattleUnitStatusPopupManager` |
| `Presenter` | MVP 中解释业务结果、协调交互并决定 View 显示什么、何时刷新。纯绘制或动画对象不使用此后缀。 | `BattleUnitOverheadPresenter` |
| `Renderer` | 负责底层绘制，如字形排版、网格构建和渲染提交。 | `FloatingCombatTextRenderer` |
| `Overlay` | 在场景或界面上叠加一组视觉信息，可负责其显隐、布局和动画，不限定 UGUI 或 Mesh 实现。 | `DamageSummaryOverlay` |
| `Feed` | 播放单个连续消息流，管理该流的显示条目及其布局。 | `UnitStatusPopupFeed` |
| `Scheduler` | 处理时间、容量、放行和溢出规则，不负责绘制。 | `NotificationScheduler` |
| `Summary` | 保存指定范围的汇总结果并负责累计，不处理界面显示。 | `AttackDamageSummary` |
| `Style` / `Styles` | 单种表现样式用 `Style`，一组相关样式用 `Styles`。 | `FloatingCombatTextStyle` / `FloatingCombatTextStyles` |

例如，同屏多条飘字独立播放，主职责是运行整套飘字流程，用 `System`；多个机兵各自播放一条消息流并共享控件池，协调这些流的对象用 `Manager`。单次攻击累计的伤害属于 `Summary`，画面右侧显示该结果的对象属于 `Overlay`。

#### UI 类型按主要职责命名

先确定框架角色，再判断**整个控件**对外提供什么。独立开关、由框架管理的 `UIWindow` 用 `XxxUI`。`UIWidget` 是生命周期基类，不是必选后缀。子控件按 **准确的专用名 → Item → Widget** 顺序选择，业务名在前，只保留一个角色后缀。

| 角色 | 选择条件 | 示例 |
|------|----------|------|
| `Bar` | 展示比例、容量、进度或分段资源；也用于约定俗成的操作栏、导航栏。仅外形狭长不算 | `DurabilityBar`、`ActionPointBar`、`SkillBar` |
| `Button` | 主要用于触发一个操作，而不是展示可选数据 | `BattleActionButton`、`CancelCommandButton` |
| `Slot` | 表示可替换内容的位置，空着时位置仍在 | `SkillSlot`、`WeaponSlot` |
| `Nameplate` | 跟随单位的常驻头顶铭牌 | `BattleUnitNameplate` |
| `Popup` | 从指定位置短暂弹出、自动消失的非阻塞反馈，例如跟随单位头顶的状态变化飘条 | `BattleUnitStatusChangePopup` |
| `Banner` | 突出展示的事件播报、公告或宣传横幅，例如回合开始、胜利或活动宣传。不因提示外形狭长就使用此名 | `BattleRoundBanner`、`HomeEventBanner` |
| `Icon` / `Badge` / `Portrait` | 主体是图标、附加标识或头像 | `FactionIcon`、`ActionCompleteBadge`、`PilotPortrait` |
| `Item` | 主要展示同类集合中的一条数据，可附带选择、点击等操作 | `WeaponItem`、`BattleActionSequenceItem`、`BattleUnitStatisticsItem` |
| `Widget` | 承担完整局部功能、没有更准确专用名的复合组件 | `BattleUnitStatusWidget`、`BattleActionSequenceWidget`、`CombatInfoWidget` |

- 看主要职责，不看实例数量、是否动态创建、是否使用对象池或是否有可点击的子节点。武器选项是 `WeaponItem`，固定武器位置是 `WeaponSlot`；行动顺序组件管理多个行动顺序条目。铭牌含耐久条，但铭牌本身不是 `Bar`。
- 不叠加 `BarWidget`、`ButtonItem`、`NameplateBar` 等后缀。`m_item_` 是生成器识别子控件的节点前缀，不要求业务类型以 `Item` 结尾。
- 主脚本文件与类型同名。按类型名加载的独立预制体与类型同名；布局变体保留区分标识。改名时同步绑定来源（如 `UIBindComponent` 的类名）、生成的 partial 与引用、资源地址、节点查找路径、预览和测试。保留资源 GUID，不改变绑定顺序。
- MVP 的 Presenter 按功能模块放在 `GameLogic/Presenter/<模块>/`，例如 `Presenter/Battle/`。窗口和控件留在 `UI/UIWindow/`、`UI/UIWidget/`；只管理子控件、动画或对象池的显示对象随所属 UI 存放。

#### 战斗表现配置

- 镜头、棋盘覆盖、伤害飘字、单位状态飘条等表现配置脚本归 `GameLogic/MechStorm/Presentation/Config/`，命名空间为 `MechStorm.Presentation.Config`。不在 UIWidget 目录定义样式，也不与 `MechStorm/Config/` 的 Luban 战斗数据转换混放。
- `Style` 用于视觉外观、布局和动画参数；一组样式可用复数 `Styles`。`Settings` 用于系统行为参数，例如 `BattleCameraSettings`。表现配置不得反向依赖 `GameLogic` 的窗口、运行时或业务对象。
- 脚本归属与资源地址分别管理。移动脚本保留 GUID，不随脚本目录改动 `.asset` 加载地址或将场景内嵌参数改成独立资产。

#### 字段与方法

```csharp
// 私有字段：_小驼峰（组件引用见下方 UI 前缀）
private int _currentHp;
private const int MAX_LEVEL = 100;      // 常量全大写下划线
public int CurrentHp => _currentHp;     // 公开属性大驼峰
public event Action OnDead;             // 事件大驼峰

// 异步方法：Async 后缀
public async UniTask LoadDataAsync() { }
// 事件回调：On 前缀
private void OnHpChanged(int hp) { }
```

---

### UI 节点命名规范

Prefab 节点前缀决定 `UIScriptGenerator` 自动生成的绑定类型（基于 `ScriptGeneratorSetting.asset`）：

| 前缀 | 生成类型 | 示例节点名 |
|------|---------|----------|
| `m_go_` | `GameObject` | `m_go_Effect` |
| `m_item_` | `UIWidget`（子类）| `m_item_Slot` |
| `m_tf_` | `Transform` | `m_tf_Container` |
| `m_rect_` | `RectTransform` | `m_rect_Panel` |
| `m_text_` | `Text` | `m_text_Title` |
| `m_richText_` | `RichTextItem` | `m_richText_Desc` |
| `m_btn_` | `Button` | `m_btn_Start` |
| `m_img_` | `Image` | `m_img_Icon` |
| `m_rimg_` | `RawImage` | `m_rimg_Avatar` |
| `m_scroll_` | `ScrollRect` | `m_scroll_List` |
| `m_scrollBar_` | `Scrollbar` | `m_scrollBar_Vert` |
| `m_input_` | `InputField` | `m_input_Name` |
| `m_grid_` | `GridLayoutGroup` | `m_grid_Items` |
| `m_hlay_` | `HorizontalLayoutGroup` | `m_hlay_Tabs` |
| `m_vlay_` | `VerticalLayoutGroup` | `m_vlay_List` |
| `m_slider_` | `Slider` | `m_slider_Volume` |
| `m_toggle_` | `Toggle` | `m_toggle_Sound` |
| `m_group_` | `ToggleGroup` | `m_group_Tab` |
| `m_curve_` | `AnimationCurve` | `m_curve_Anim` |
| `m_canvasGroup_` | `CanvasGroup` | `m_canvasGroup_Fade` |
| `m_tmp_` | `TextMeshProUGUI` | `m_tmp_Name` |
| `m_tmpInput_` | `TMP_InputField` | `m_tmpInput_Search` |
| `m_tmpDropdown_` | `TMP_Dropdown` | `m_tmpDropdown_Lang` |
| `m_canvas_` | `Canvas` | `m_canvas_Overlay` |
| `m_dropdown_` | `Dropdown` | `m_dropdown_Select` |

**注意**：
- 前缀匹配规则来自 `ScriptGeneratorSetting.asset` 中的 `uiElementRegex` 字段，匹配时不带尾部下划线（如 regex 是 `m_tmpInput`，节点名 `m_tmpInput_XXX` 可匹配）
- `m_scrollBar_` 必须写在 `m_scroll_` 之前，否则 `m_scrollBar_X` 会被 `m_scroll` 先匹配（setting 中确实 scrollBar 在 scroll 之前）
- `m_tmpInput_` 和 `m_tmpDropdown_` 必须写在 `m_tmp_` 之前，同理（setting 中 tmpInput/tmpDropdown 在 tmp 之前）
- `m_richText_` 必须写在 `m_text_` 之前（setting 中 richText 在 text 之前）
- 不需要绑定的节点无需加前缀，生成器会忽略

---

## 使用模式

### 异步编程规范

```csharp
// ✅ UniTask 替代 Task，UniTaskVoid 替代 void async
public async UniTask<int> GetDataAsync() { }
public async UniTaskVoid StartBattleAsync() { }  // 调用方加 .Forget()

// ✅ CancellationToken 防止销毁后回调
private CancellationTokenSource _cts = new();
protected override void OnDestroy() { _cts.Cancel(); _cts.Dispose(); }

// ✅ 并发加载
var (a, b, c) = await UniTask.WhenAll(LoadA(), LoadB(), LoadC());
```

---

## 常见错误

| 错误 | 原因 | 修复 |
|------|------|------|
| 节点 `m_tInput_Search` 不生成 TMP_InputField | 旧文档前缀 `m_tInput_` 已过时 | 正确前缀为 `m_tmpInput_` |
| `m_tmp_Search` 被识别为 TMP_InputField | `m_tmpInput` regex 先于 `m_tmp` 匹配 | 节点名不含 `Input` 时不会被误匹配 |
| 前缀匹配顺序错误 | regex 按序匹配，长前缀需先声明 | scrollBar 在 scroll 前、tmpInput/tmpDropdown 在 tmp 前 |
| 缺少 TMP_Dropdown 绑定 | 旧文档未记录此前缀 | 使用 `m_tmpDropdown_` 前缀 |
| 缺少 Canvas/Dropdown 绑定 | 旧文档未记录此前缀 | 使用 `m_canvas_` / `m_dropdown_` 前缀 |

### 禁止的异步模式

```csharp
// ❌ Task → 用 UniTask
// ❌ Coroutine → 用 async/await
// ❌ Update 中 await → 用 Timer
// ❌ 忽略 UniTask 返回值 → 加 .Forget() 或 await
```

### 禁止的代码模式

```csharp
// ❌ Resources.Load → GameModule.Resource
// ❌ Instantiate(prefab) → LoadGameObjectAsync
// ❌ FindObjectOfType → GameModule 或事件
// ❌ Update 中 new 对象 → MemoryPool
// ❌ 跨模块强引用 → GameEvent
// ❌ 外部访问 UI 私有组件 → 事件或公共方法
// ❌ 静态持有 Asset 引用 → 内存泄漏
// ❌ 忽略 async 返回值 → await 或 .Forget()
```

---

## 交叉引用

- 架构总览见 [architecture.md](architecture.md)
- UI 生命周期见 [ui-lifecycle.md](ui-lifecycle.md)
- UI 进阶模式见 [ui-patterns.md](ui-patterns.md)
