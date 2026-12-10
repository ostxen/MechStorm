# 功能体验样例：从新建到独立导出

新建窗口提供两个样例：默认的「基础样例（空白）」从空时间轴开始，可添加事件轨道和点标记；「综合样例（预置轨道）」包含分组、区间、循环和点标记。下面的练习使用综合样例。

## 准备

等 Unity 编译完成。在 Project 窗口中创建专用文件夹，例如 `Assets/ActionSequenceEditorPractice`，只存放本次练习的新文件。以下路径必须不存在，不要使用已有用户资源。当前只有一个共用文档、选择、Undo 历史和播放头；同时打开两个界面也不是两个副本。若当前有未保存内容，请先保存，或在切换提示中选择“取消”返回，不能为了练习随意放弃正式修改。

## 最短操作链

| 步骤 | 真实入口与初态 | 可观察的结果 |
|---|---|---|
| 1. 打开任一界面 | Unity 菜单 `ActionSequenceEditor > IMGUI` 使用 IMGUI，`ActionSequenceEditor > UI Toolkit` 使用原生 UI Toolkit。无资源时显示欢迎页。 | 欢迎页提供新建序列、打开序列和设置。已经打开序列时，用文档栏新建图标，或返回欢迎页后新建。 |
| 2. 新建预置样例 | 点击“新建序列”；资源类型选“综合样例（预置轨道） / Comprehensive sample (preset tracks)”，资源名称填 `Practice`。点击“创建并打开 / Create and open”，在保存框选择 `Assets/ActionSequenceEditorPractice/Practice.json`，核对确认框后再创建。 | 仍在发起界面编辑。能看到预置的分组、轨道、区间和点标记。 |
| 3. 查看并修改属性 | 单击第一组“区间与渐入渐出”轨道的“准备”片段。在 Unity Inspector 中查看 IN、长度、OUT 和业务字段。将“标题”改为 `Tutorial`，按 Enter 或移开焦点提交。 | 初始 IN 为 0.25 秒，长度 1.5 秒；片段信息与 Inspector 同步。修改标题不改变时间。不要混淆片段名称与业务“标题”字段。 |
| 4. 移动和拉伸 | 在片段中部按左键向右拖动，松开；再拖动右边缘缩短（避免碰到下一片段）。数值练习可在 Inspector 把 IN 调为 0.5 秒、长度调为 1.25 秒。 | 中部拖动改变位置，右边缘改变长度；不能拖动锁定片段。磁吸和时间步长可能影响落点，检查最终 IN/长度，不凭鼠标像素猜值。Shift 临时绕过邻居磁吸，但不取消时间步长。Esc 取消当前拖动。 |
| 5. Undo / Redo | 保持时间轴或 Inspector 焦点，Unity `Edit > Undo`，再 `Edit > Redo`（也可用平台标准撤销/重做快捷键）。文本输入中快捷键可能先作用于文字。 | 最近一次完整修改撤销，再重做恢复，不产生半次拖动；撤销后对象可能已重建，重新选择片段查看。 |
| 6. 播放与状态预览 | 顶部资源自定义按钮“样例状态预览 / Sample state preview”打开状态窗口。点击播放三角形，观察播放头；暂停后拖动标尺定位到约 0.75 秒，最后点击停止。 | 状态窗口显示色块、当前区间、循环相位和播放头之前的标记；停止后播放头归零。标记是当前时刻求得的状态，不是事件触发日志。无需进入 Unity PlayMode。 |
| 7. 保存 | 点击文档栏保存图标（悬停提示“保存 / Save”），或在时间轴焦点下 Ctrl+S。 | 内容保存到当前 `Practice.json`，未保存标记消失，最后保存时间更新。若文件被外部修改，拒绝覆盖并保留内存内容；不要反复保存试图绕过保护。 |
| 8. 关闭并重开 | 保存后关闭编辑窗口；从步骤 1 的同一菜单重开。若仍有当前资源也可用文档选择图标重新选取；欢迎页点“打开序列”。选择刚才的 `Practice.json`。 | 标题字段和调整后的时间保留，不重新补回构造器预置内容。两界面共用当前资源，所以关闭一个界面不等于清空文档；最后一个编辑窗口关闭时停止共享播放。 |
| 9. 独立导出 | 右键文档栏保存图标，选“导出 / Export”；“文件格式 / File format”当前只有真实实现的 `JSON (.json)`。点击“导出”，选择不存在的 `Assets/ActionSequenceEditorPractice/Practice-Export.json`。 | 新文件是当前内容的独立副本。当前来源仍为 `Practice.json`，导出不清除未保存修改、不重置 Undo/选择/播放状态，也不覆盖源文件或已有文件。取消文件框不会写文件。 |

## 保存、另存为、导出的区别

- **保存**更新当前来源；无来源时请求新路径。采用完整快照、读回校验和可靠字节提交，失败不把未提交内容标成已保存。
- **另存为 / Save as…**在保存图标右键菜单中选择。只接受新路径，成功后当前来源改为新文件，之后“保存”写入新来源。
- **导出**只生成独立副本，包含尚未保存但已提交的编辑；不改变当前来源或保存基线。活动拖动/未结束编辑必须先完成或取消。
- 切换脏文档提示“保存 / 取消 / 放弃”。取消保留当前内容与来源；放弃明确舍弃未保存内容。不要把取消当成放弃，也不要把导出当成保存。
- 齿轮“偏好设置”中的自动保存间隔按秒计，0 表示关闭；已有来源的脏文档在间隔到达且无活动编辑时尝试保存，无来源不弹出后台保存框。自动保存成功会更新保存基线，不保留无限历史。练习 Undo 时先查看间隔，设置会写入项目的 `ProjectSettings/WhootActionSequencer.txt`，自动化重放不修改它。
- 脚本重载通过 SessionState 恢复快照和来源/基线，但不是磁盘备份。当前采用唯一 `actioneditor.json` version 2 格式；根列表字段名为 `rootContainers`，不接受旧键 `rootItems`；完整类型身份和全部字段必须匹配，不自动转换或覆盖其他格式的文件。

## 继续体验哪些内容

- 鼠标悬停时间区或顶部标尺并滚动，悬停的时间位置保持不动，刻度向两侧展开/收缩；靠近零点时可以显示负的视域，这不会产生负时间片段。
- 左键拖动组或轨道标题，移动超过3px后出现覆盖主体全宽的插入线。蓝线表示可提交，红线表示拒绝；松开提交，Esc取消。组携带全部子轨移动，根级组和独立轨道可以任意交错排序。轨道目标行的上下半行对应前后边界，分组标题对应组内首位；最左20px区域按整个根级组块定位，底部空白对应根级末尾。拖到视口上下24px边缘会自动滚动。锁定源/目标或不兼容类型不能移动，Undo/Redo恢复顺序与归属。空组保留对齐占位但没有可点击的折叠按钮。

- 第一组第二轨：两个同类片段的交叉混合与渐变。第三轨：零长度点事件，右键空白新增“体验点事件”。
- 第二组第一轨：内循环周期、倍速、偏移和匹配长度菜单。第二轨“属性练习”：文字、数值、bool、枚举、颜色、向量、曲线、条件字段和参数列表。
- 第三组：展开后体验锁定/解锁及激活/停用。滚轮缩放、中键平移、底部范围和秒/帧设置都不等同于修改片段内容。

## 两个界面同时使用

从两个菜单各开一个窗口，选择和修改任一片段，另一窗口会显示同一作者内容与播放头。各窗的视域、折叠、滚动和分栏独立，不会因只调整布局而标记文档未保存。拖动归发起窗口所有；Esc或该窗失焦会取消当前候选。切换窗口可能使发起窗失焦，所以先松开提交，或取消后再到另一窗继续。关闭一个窗口不清空文档，也不停止仍有窗口使用的共享播放。

集合字段可展开后显式添加/删除元素，null与空集合不同；取消或失败不保留半次集合修改。Undo后领域对象可能重建，重新选择目标再编辑，不依赖旧Inspector引用。

## 最小业务接入与边界

核心模型为`ActionSequence / ActionGroup / ActionTrack / ActionClip`，位于`Runtime/Model`，程序集为 `ActionSequenceEditor.Runtime`，命名空间为 `ActionSequenceEditor.Model`。当前改名不迁移旧JSON；包含旧类型身份的文件会被拒绝，请保留原文件并在隔离新文件中练习。

Runtime 的 `ActionSequence.RootContainers` 依次存放 `ActionGroup` 或 `ActionTrack`；组持有轨道，轨道持有 `ActionClip`。沿样例使用 `Name`、`MenuName`、`Attachable` 等业务声明。Editor 的 IMGUI 工具栏 继承 `IMGUIToolBar` 并声明 `IMGUIToolBarFor`，Toolkit 工具栏 继承 `UIToolKitBar` 并声明 `ToolKitBarFor`；属性控件扩展分别声明 `IMGUIInspectorFor` 和 `ToolkitPropertyDrawerFor`。IMGUI 属性基类为`PropertyInspector`，Toolkit 字段视图为`PropertyFieldsView`。字段描述与提交由共享 `PropertyPresenter` 负责，原生视图只构建控件。

| 要修改的内容 | 脚本入口 |
|---|---|
| 样例打开时的预置内容 | [SampleSequence.cs](../Runtime/Samples/SampleSequence.cs) |
| 分组、轨道及其挂载关系 | [SampleTracks.cs](../Runtime/Samples/SampleTracks.cs) |
| 区间、循环、点标记及其字段 | [SampleClips.cs](../Runtime/Samples/SampleClips.cs) |
| 当前播放头对应的显示状态 | [SamplePresenter.cs](../Editor/Samples/SamplePresenter.cs) |
| 样例预览窗口及其宿主绑定 | [SamplePreviewWindow.cs](../Editor/Samples/SamplePreviewWindow.cs) |

Header及样例状态窗口使用 `SequenceViewContext.Capture()` 的显示帧，不获取作者文档或全局Context。属性控件读取 `Presentation.Properties` 的输入快照，并用不透明字段身份提交；不要缓存作者对象、反射字段或编辑路径。设置窗口由所属窗口绑定显式创建Presenter，独立宿主不会写默认宿主的设置会话。节点与字段特性在 `Runtime/Attributes`，类型与字段描述在 `Runtime/Descriptors`，类型发现位于 `Editor/Infrastructure/Discovery`。

样例状态窗口仍以IMGUI绘制，两个Header都可打开它；主流程原生Toolkit弹窗不代表此样例已原生化。样例状态窗口只按播放头求值绘制，不生成场景对象、不播放动画/音频/特效、不执行 Combat 或真实游戏逻辑。资源路径字段只是字符串，不是音频播放能力。受控 Unity Object 引用支持当前工程持久主/子资产的 GUID/localFileId；临时/场景/无有效身份引用不能保存，路径字符串不能冒充持久引用。

两种绘制控件的字体、滑块皮肤和抗锯齿可能不同。不同宿主中的控件样式不要求逐像素一致。
