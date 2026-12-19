using MechStorm.Presentation.Config;
using System.Collections.Generic;
using GameLogic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MechStorm.EditorUI
{
    /// <summary>两份独立试验配置共享模拟序列，只有应用才写入正式样式。</summary>
    public sealed class BattleUnitStatusPopupPreviewWindow : EditorWindow
    {
        /// <summary>预览复用战斗中的两个模板。</summary>
        private const string Folder = "Assets/AssetRaw/UI/UIWdiget/Battle/";
        /// <summary>方案载入不改变正式写入目标。</summary>
        private const string StylePath = "Assets/AssetRaw/Configs/" + nameof(BattleUnitStatusPopupStyle) + ".asset";
        /// <summary>单条只使用一种表现。</summary>
        private enum Kind { 普通状态, 固定数值, 数值变化, PP, AP }
        /// <summary>演示序列不随样式保存。</summary>
        private enum Preset { 混合反馈, 单条扫光, 多条连播, 资源变化, 再行动消耗 }
        /// <summary>预览独有的输入快照。</summary>
        private sealed class Item
        {
            /// <summary>决定数值和图标的适用范围。</summary>
            public Kind Type;
            /// <summary>状态名称或资源变化来源。</summary>
            public string Title = "攻击提升";
            /// <summary>留空时由运行时显示首字。</summary>
            public Sprite Icon;
            /// <summary>次数前后值与有符号的资源增量。</summary>
            public int From = 1, To, Delta = 1;
            /// <summary>复制参数但共享只读图标。</summary>
            public Item Copy() => (Item)MemberwiseClone();
        }

        /// <summary>两个方案共用同一输入序列。</summary>
        private readonly List<Item> _items = new();
        /// <summary>样式与模拟输入分开编辑。</summary>
        private static readonly string[] Tabs = { "时序", "背景", "扫光", "图文", "数值", "模拟" };
        /// <summary>方案名称与画面标题共用，避免切换后误认编辑对象。</summary>
        private static readonly string[] Slots = { "A", "B" };
        /// <summary>与底板展开模式的序号一致。</summary>
        private static readonly string[] BackgroundModes = { "跟随扫光", "始终完整", "独立动画" };
        /// <summary>与图文起点的序号一致。</summary>
        private static readonly string[] TextOrigins = { "展开开始", "展开指定进度", "扫光铺满", "收束开始" };
        /// <summary>独立保留各页滚动位置。</summary>
        private readonly Vector2[] _scroll = new Vector2[Tabs.Length];
        /// <summary>仅在编辑模式下存在的试验副本。</summary>
        private readonly BattleUnitStatusPopupStyle[] _drafts = new BattleUnitStatusPopupStyle[2];
        /// <summary>当前正在编辑的方案。</summary>
        private BattleUnitStatusPopupStyle Style => _drafts[_slot];
        /// <summary>正式写入目标和队列只读的播放副本。</summary>
        private BattleUnitStatusPopupStyle _asset, _working;
        /// <summary>可载入当前槽位的备选资源。</summary>
        private BattleUnitStatusPopupStyle _variant;
        /// <summary>方案、页签及选中色段的索引。</summary>
        private int _slot, _tab, _band;
        /// <summary>重置序列时的输入来源。</summary>
        private Preset _preset;
        /// <summary>与当前编辑场景隔离的预览场景。</summary>
        private Scene _scene;
        /// <summary>按当前堆叠高度取景。</summary>
        private Camera _camera;
        /// <summary>固定分辨率避免拖动分隔条时重建。</summary>
        private RenderTexture _target;
        /// <summary>与战斗共用的播放逻辑。</summary>
        private BattleUnitStatusPopupManager _statusPopupManager;
        /// <summary>为所有模拟条目提供投影锚点。</summary>
        private RectTransform _bar;
        /// <summary>序列播放秒数、全长、栏宽和播放倍率。</summary>
        private float _elapsed, _width = 380, _speed = 1;
        /// <summary>重建后重置的编辑器时钟。</summary>
        private double _last;
        /// <summary>保留双精度终点，滑杆仅负责显示。</summary>
        private double _endTime, _sampleTime;
        /// <summary>IMGUI 浮点滑杆的终点。</summary>
        private float Length => (float)_endTime;
        /// <summary>切换方案时保留播放状态。</summary>
        private bool _loop = true, _paused;
        /// <summary>仅影响预览，切换图层不改变 A/B 样式。</summary>
        private bool _showBackground = true, _showSweep = true, _showContent = true;
        /// <summary>显示复制和写入结果。</summary>
        private string _message;

        /// <summary>从战斗浮动反馈菜单进入。</summary>
        [MenuItem("MechStorm/Battle/Floating Feedback/Battle Unit Status Popup Preview")]
        public static void Open()
        {
            var window = GetWindow<BattleUnitStatusPopupPreviewWindow>("状态飘条预览");
            window.minSize = new Vector2(800, 530);
            window.Show();
        }

        /// <summary>只有编辑参数时才重新采样序列。</summary>
        private void OnGUI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("请在编辑模式下预览。", MessageType.Info);
                return;
            }
            if (_statusPopupManager == null) CreatePreview();
            DrawToolbar();
            using (new EditorGUILayout.HorizontalScope())
            {
                _width = Mathf.Clamp(_width, 320, Mathf.Max(320, position.width - 445));
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(_width)))
                {
                    GUILayout.Space(3);
                    _tab = GUILayout.Toolbar(_tab, Tabs, GUILayout.Height(24));
                    float previous = EditorGUIUtility.labelWidth;
                    EditorGUIUtility.labelWidth = Mathf.Min(120, _width * .34f);
                    _scroll[_tab] = EditorGUILayout.BeginScrollView(_scroll[_tab]);
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        EditorGUI.BeginChangeCheck();
                        switch (_tab)
                        {
                            case 0: Timing(); break;
                            case 1: Background(); break;
                            case 2: Sweep(); break;
                            case 3: Content(); break;
                            case 4: Values(); break;
                            case 5: Simulation(); break;
                        }
                        if (EditorGUI.EndChangeCheck())
                        {
                            _message = null;
                            Rebuild(_elapsed);
                        }
                    }
                    EditorGUILayout.EndScrollView();
                    EditorGUIUtility.labelWidth = previous;
                }
                Divider();
                using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true))) DrawPlayer();
            }
            if (!string.IsNullOrEmpty(_message))
                GUILayout.Label(new GUIContent(_message, _message), EditorStyles.miniLabel, GUILayout.Height(18));
        }

        /// <summary>临时方案操作与正式写入分开，窄窗口优先收缩资源选择框。</summary>
        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("方案", GUILayout.Width(32));
                int selected = GUILayout.Toolbar(_slot, Slots, EditorStyles.toolbarButton, GUILayout.Width(86));
                if (selected != _slot) Switch(selected);
                if (GUILayout.Button(_slot == 0 ? "复制 A 到 B" : "复制 B 到 A", EditorStyles.toolbarButton)) CopyOther();
                GUILayout.Space(10);
                _variant = (BattleUnitStatusPopupStyle)EditorGUILayout.ObjectField(_variant, typeof(BattleUnitStatusPopupStyle), false,
                    GUILayout.MinWidth(92), GUILayout.MaxWidth(230), GUILayout.ExpandWidth(true));
                using (new EditorGUI.DisabledScope(!_variant))
                    if (GUILayout.Button("载入方案", EditorStyles.toolbarButton)) Load(_variant);
                if (GUILayout.Button("重读正式", EditorStyles.toolbarButton)) Load(_asset);
                if (GUILayout.Button("恢复默认", EditorStyles.toolbarButton)) Load(null);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("另存为", EditorStyles.toolbarButton)) SaveAs();
                GUILayout.Space(8);
                if (GUILayout.Button("应用到正式配置", EditorStyles.toolbarButton)) Apply();
            }
        }

        /// <summary>拖动只改变栏宽，不影响时间轴。</summary>
        private void Divider()
        {
            Rect r = GUILayoutUtility.GetRect(6, 6, GUILayout.ExpandHeight(true));
            EditorGUIUtility.AddCursorRect(r, MouseCursor.ResizeHorizontal);
            EditorGUI.DrawRect(new Rect(r.center.x, r.y, 1, r.height), new Color(0, 0, 0, .28f));
            int id = GUIUtility.GetControlID(FocusType.Passive);
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition)) GUIUtility.hotControl = id;
            if (GUIUtility.hotControl != id) return;
            if (e.type == EventType.MouseDrag) { _width += e.delta.x; Repaint(); }
            if (e.type == EventType.MouseUp) GUIUtility.hotControl = 0;
            if (e.isMouse) e.Use();
        }

        /// <summary>底板的图像与裁剪参数共同决定扫光下方的效果。</summary>
        private void Background()
        {
            var v = Style;
            EditorGUILayout.LabelField("底板外观", EditorStyles.boldLabel);
            v.BackgroundSprite = (Sprite)EditorGUILayout.ObjectField("背景贴图", v.BackgroundSprite, typeof(Sprite), false);
            v.Background = EditorGUILayout.ColorField(v.BackgroundSprite ? "底板乘色" : "底板颜色", v.Background);
            if (v.BackgroundSprite) EditorGUILayout.HelpBox("白色乘色保留贴图原色，带边框的贴图使用九宫格。", MessageType.None);
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("背景动画", EditorStyles.boldLabel);
            v.BackgroundMode = (PopupBackgroundMode)EditorGUILayout.Popup("展开方式", (int)v.BackgroundMode, BackgroundModes);
            if (v.BackgroundMode == PopupBackgroundMode.Independent)
            {
                WindowTimes(v.Expand, ref v.BackgroundStart, ref v.BackgroundLength);
                v.BackgroundGrowth = EditorGUILayout.CurveField("背景增长", v.BackgroundGrowth);
            }
            v.BackOpacity = EditorGUILayout.CurveField("底板不透明度", v.BackOpacity);
        }

        /// <summary>图标、标题与覆盖区共用一组渐入时序。</summary>
        private void Content()
        {
            var v = Style;
            EditorGUILayout.LabelField("标题与图标", EditorStyles.boldLabel);
            v.TextColor = EditorGUILayout.ColorField("标题", v.TextColor);
            v.FontSize = EditorGUILayout.Slider("标题字号", v.FontSize, 14, 32);
            v.IconSize = EditorGUILayout.Slider("图标尺寸", v.IconSize, 16, 48);
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("图文动画", EditorStyles.boldLabel);
            v.TextOrigin = (PopupTextOrigin)EditorGUILayout.Popup("渐入起点", (int)v.TextOrigin, TextOrigins);
            if (v.TextOrigin == PopupTextOrigin.Progress)
                v.TextProgress = EditorGUILayout.Slider("展开进度（%）", v.TextProgress * 100, 0, 100) / 100;
            float available = v.HoldStart - v.TextAnchor;
            v.TextDelay = EditorGUILayout.Slider("延迟（秒）", v.TextDelay, 0, available);
            v.TextLength = EditorGUILayout.Slider("渐入时长（秒）", v.TextLength, 0, available - v.TextDelay);
            EditorGUI.BeginChangeCheck();
            float covered = EditorGUILayout.Slider("覆盖区图文（%）", v.CoveredOpacity * 100, 0, 100);
            if (EditorGUI.EndChangeCheck()) v.CoveredOpacity = covered / 100;
            v.TextFade = EditorGUILayout.CurveField("图文渐入", v.TextFade);
            v.TextOpacity = EditorGUILayout.CurveField("扫过后渐显", v.TextOpacity);
            EditorGUILayout.HelpBox($"首条图文在 {v.TextAnchor + v.TextDelay:0.000} 秒开始渐入，最迟在收束结束时完成。100% 仍受上层扫光遮挡。", MessageType.None);
        }

        /// <summary>只展开选中色段的局部参数，避免色段增长时重复堆叠曲线。</summary>
        private void Sweep()
        {
            var v = Style;
            var bands = v.Bands;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("首条扫光  ·  从左向右", EditorStyles.boldLabel);
            float sum = 0;
            foreach (var b in bands) sum += b.Weight;
            var strip = GUILayoutUtility.GetRect(1, 16, GUILayout.ExpandWidth(true));
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("选", EditorStyles.miniLabel, GUILayout.Width(26));
                GUILayout.Label("名称", EditorStyles.miniLabel, GUILayout.ExpandWidth(true));
                GUILayout.Label("颜色", EditorStyles.miniLabel, GUILayout.Width(66));
                GUILayout.Label("权重", EditorStyles.miniLabel, GUILayout.Width(45));
                GUILayout.Label("占比", EditorStyles.miniLabel, GUILayout.Width(45));
            }
            float x = strip.x;
            for (int i = 0; i < bands.Count; i++)
            {
                var b = bands[i];
                float ratio = sum > 0 ? b.Weight / sum : 1f / bands.Count;
                EditorGUI.DrawRect(new Rect(x, strip.y, strip.width * ratio, strip.height), b.Tint);
                x += strip.width * ratio;
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Toggle(i == _band, (i + 1).ToString(), "Button", GUILayout.Width(26))) _band = i;
                    b.Name = EditorGUILayout.TextField(b.Name, GUILayout.MinWidth(48));
                    b.Tint = EditorGUILayout.ColorField(b.Tint, GUILayout.Width(66));
                    b.Weight = Mathf.Max(0, EditorGUILayout.FloatField(b.Weight, GUILayout.Width(45)));
                    GUILayout.Label($"{ratio:P0}", GUILayout.Width(45));
                }
            }
            EditorGUILayout.LabelField("权重自动换算为占比；全为 0 时均分。", EditorStyles.miniLabel);
            if (bands.Count == 2)
            {
                EditorGUI.BeginChangeCheck();
                float percent = EditorGUILayout.Slider("首段占比（%）", sum > 0 ? 100 * bands[0].Weight / sum : 50, 0, 100);
                if (EditorGUI.EndChangeCheck()) { bands[0].Weight = percent; bands[1].Weight = 100 - percent; }
            }
            _band = Mathf.Clamp(_band, 0, bands.Count - 1);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("新增")) { GUI.changed = true; bands.Add(new PopupBand()); _band = bands.Count - 1; }
                if (GUILayout.Button("复制"))
                {
                    var copy = JsonUtility.FromJson<PopupBand>(JsonUtility.ToJson(bands[_band]));
                    bands.Insert(++_band, copy);
                    GUI.changed = true;
                }
                using (new EditorGUI.DisabledScope(bands.Count == 1))
                    if (GUILayout.Button("删除")) { GUI.changed = true; bands.RemoveAt(_band); _band = Mathf.Min(_band, bands.Count - 1); }
                if (Move(bands, ref _band)) GUI.changed = true;
            }
            EditorGUILayout.Space(6);
            DrawBand(bands[_band]);
            EditorGUILayout.HelpBox("点编号编辑该段。每段从上一段当前的右边界开始增长。", MessageType.None);
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("扫光动画", EditorStyles.boldLabel);
            v.GoldAdvance = EditorGUILayout.CurveField("颜色推进", v.GoldAdvance);
            v.Sweep = EditorGUILayout.CurveField("左边界收束", v.Sweep);
        }

        /// <summary>交换相邻项并保持选中对象。</summary>
        private static bool Move<T>(List<T> items, ref int index)
        {
            int target = index;
            using (new EditorGUI.DisabledScope(index == 0)) if (GUILayout.Button("上移")) target--;
            using (new EditorGUI.DisabledScope(index == items.Count - 1)) if (GUILayout.Button("下移")) target++;
            if (index == target) return false;
            (items[index], items[target]) = (items[target], items[index]);
            index = target;
            return true;
        }

        /// <summary>以展开阶段为参照编辑增长窗口。</summary>
        private void DrawBand(PopupBand band)
        {
            EditorGUILayout.LabelField($"{band.Name}  ·  展开段内", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            float alpha = EditorGUILayout.Slider("不透明度（%）", band.Tint.a * 100, 0, 100);
            if (EditorGUI.EndChangeCheck()) band.Tint.a = alpha / 100;
            WindowTimes(Style.Expand, ref band.Start, ref band.Length);
            band.Growth = EditorGUILayout.CurveField("增长曲线", band.Growth);
        }

        /// <summary>面板用秒，配置用阶段内的比例。</summary>
        private static void WindowTimes(float duration, ref float start, ref float length)
        {
            if (duration <= 0) { EditorGUILayout.LabelField("阶段时长为零，直接切换。"); return; }
            EditorGUI.BeginChangeCheck();
            float begin = EditorGUILayout.Slider("开始（秒）", start * duration, 0, duration);
            float seconds = EditorGUILayout.Slider("持续（秒）", Mathf.Min(length * duration, duration - begin), 0, duration - begin);
            if (!EditorGUI.EndChangeCheck()) return;
            start = begin / duration;
            length = seconds / duration;
        }

        /// <summary>总时长缩放与单阶段编辑共用同一配置。</summary>
        private void Timing()
        {
            var v = Style;
            EditorGUILayout.LabelField("整体时序（秒）", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            float duration = EditorGUILayout.DelayedFloatField("单条总时长", v.Duration);
            if (EditorGUI.EndChangeCheck()) v.ScaleDuration(duration);
            v.Expand = Mathf.Max(.01f, EditorGUILayout.FloatField("展开", v.Expand));
            v.FullHold = Mathf.Max(0, EditorGUILayout.FloatField("铺满停留", v.FullHold));
            v.Reveal = Mathf.Max(.01f, EditorGUILayout.FloatField("收束", v.Reveal));
            v.Hold = Mathf.Max(0, EditorGUILayout.FloatField("停留", v.Hold));
            v.Fade = Mathf.Max(.01f, EditorGUILayout.FloatField("退场", v.Fade));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("上飘与队列", EditorStyles.boldLabel);
            v.Interval = Mathf.Max(.01f, EditorGUILayout.FloatField("连续间隔", v.Interval));
            v.MaxVisible = Mathf.Max(1, EditorGUILayout.IntField("同时显示上限", v.MaxVisible));
            v.StartOffset = EditorGUILayout.FloatField("初始高度", v.StartOffset);
            v.RiseDistance = EditorGUILayout.FloatField("上飘距离", v.RiseDistance);
            v.Spacing = EditorGUILayout.FloatField("飘条间距", v.Spacing);
            v.Rise = EditorGUILayout.CurveField("上飘曲线", v.Rise);
        }

        /// <summary>仅在停留阶段内切换数值。</summary>
        private void Values()
        {
            var v = Style;
            EditorGUILayout.LabelField("数值外观", EditorStyles.boldLabel);
            v.ValueColor = EditorGUILayout.ColorField("数值颜色", v.ValueColor);
            bool follow = EditorGUILayout.Toggle("跟随标题字号", v.ValueFontSize == 0);
            if (follow) v.ValueFontSize = 0;
            else v.ValueFontSize = EditorGUILayout.Slider("数值字号", v.ValueFontSize == 0 ? v.FontSize : v.ValueFontSize, 14, 32);
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("数值变化  ·  相对停留阶段", EditorStyles.boldLabel);
            WindowTimes(v.Hold, ref v.ValueDelay, ref v.ValueLength);
            v.ValueDistance = EditorGUILayout.FloatField("移动距离", v.ValueDistance);
            v.ValueMove = EditorGUILayout.CurveField("位移", v.ValueMove);
            v.ValueOpacity = EditorGUILayout.CurveField("交叉淡入", v.ValueOpacity);
            v.ValueScale = EditorGUILayout.CurveField("缩放", v.ValueScale);
            EditorGUILayout.HelpBox("在「模拟」页选择固定数值或数值变化。仅数值变化使用过渡动画。", MessageType.None);
        }

        /// <summary>切换预设从首条重新播放。</summary>
        private void SetPreset(Preset preset)
        {
            _preset = preset;
            _items.Clear();
            if (preset == Preset.混合反馈 || preset == Preset.再行动消耗)
                _items.Add(new Item { Type = Kind.数值变化, Title = "再行动" });
            if (preset == Preset.混合反馈 || preset == Preset.资源变化)
            {
                _items.Add(new Item { Type = Kind.PP, Title = "破限超适体", Delta = -1 });
                _items.Add(new Item { Type = Kind.AP, Title = "破限超适体", Delta = 3 });
            }
            if (preset == Preset.单条扫光) _items.Add(new Item { Title = "二次判定" });
            if (preset == Preset.多条连播 || preset == Preset.混合反馈)
                foreach (string name in new[] { "攻击提升", "防御提升", "移动力提升", "二次判定", "行动恢复" })
                {
                    _items.Add(new Item { Title = name });
                    if (preset == Preset.混合反馈 && _items.Count == 5) break;
                }
            _elapsed = 0;
            _paused = false;
        }

        /// <summary>模拟输入不写入样式资源。</summary>
        private void Simulation()
        {
            EditorGUI.BeginChangeCheck();
            var selection = (Preset)EditorGUILayout.EnumPopup("演示预设", _preset);
            bool changed = EditorGUI.EndChangeCheck();
            if (GUILayout.Button("重置当前序列") || changed) { SetPreset(selection); GUI.changed = true; }
            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    item.Type = (Kind)EditorGUILayout.EnumPopup($"第 {i + 1} 条", item.Type);
                    item.Title = EditorGUILayout.TextField("名称 / 来源", item.Title);
                    if (item.Type == Kind.PP || item.Type == Kind.AP) item.Delta = EditorGUILayout.IntField("增减（0 跳过）", item.Delta);
                    else
                    {
                        item.Icon = (Sprite)EditorGUILayout.ObjectField("图标", item.Icon, typeof(Sprite), false);
                        if (item.Type != Kind.普通状态) item.From = EditorGUILayout.IntField(item.Type == Kind.固定数值 ? "数值" : "初始值", item.From);
                        if (item.Type == Kind.数值变化) item.To = EditorGUILayout.IntField("目标值", item.To);
                    }
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        int at = i;
                        if (Move(_items, ref at)) { GUI.changed = true; break; }
                        if (GUILayout.Button("复制")) { _items.Insert(i + 1, item.Copy()); GUI.changed = true; break; }
                        if (GUILayout.Button("删除")) { _items.RemoveAt(i); GUI.changed = true; break; }
                    }
                }
            }
            if (GUILayout.Button("添加提示")) { _items.Add(new Item()); GUI.changed = true; }
        }

        /// <summary>定位点以首条为参照，时间轴覆盖整串。</summary>
        private void DrawPlayer()
        {
            var v = Style;
            GUILayout.Space(3);
            using (new EditorGUILayout.HorizontalScope(GUILayout.Height(24)))
            {
                GUILayout.Label($"方案 {Slots[_slot]}   /   {v.Bands.Count} 色", EditorStyles.boldLabel, GUILayout.Width(92));
                GUILayout.FlexibleSpace();
                GUILayout.Label("预览图层", EditorStyles.miniLabel, GUILayout.Width(56));
                EditorGUI.BeginChangeCheck();
                _showBackground = GUILayout.Toggle(_showBackground, "背景", EditorStyles.miniButtonLeft, GUILayout.Width(48));
                _showSweep = GUILayout.Toggle(_showSweep, "扫光", EditorStyles.miniButtonMid, GUILayout.Width(48));
                _showContent = GUILayout.Toggle(_showContent, "图文", EditorStyles.miniButtonRight, GUILayout.Width(48));
                if (EditorGUI.EndChangeCheck()) Rebuild(_elapsed);
            }
            var rect = GUILayoutUtility.GetRect(1, 1, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type == EventType.Repaint)
            {
                Canvas.ForceUpdateCanvases();
                _camera.Render();
                EditorGUI.DrawRect(rect, _camera.backgroundColor);
                GUI.DrawTexture(rect, _target, ScaleMode.ScaleToFit, false);
            }
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("重播", GUILayout.Width(50))) { Seek(0); _paused = false; }
                    if (GUILayout.Button(_paused ? "继续" : "暂停", GUILayout.Width(50))) _paused = !_paused;
                    if (GUILayout.Button("单步", GUILayout.Width(50))) Seek(_elapsed + 1f / 60);
                    _loop = GUILayout.Toggle(_loop, "循环", GUILayout.Width(54));
                    GUILayout.Space(6);
                    GUILayout.Label("倍速", GUILayout.Width(32));
                    _speed = EditorGUILayout.Slider(_speed, .1f, 2);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label($"全序列  {_elapsed:0.000} / {Length:0.000} 秒", EditorStyles.boldLabel, GUILayout.Width(174));
                    GUILayout.FlexibleSpace();
                    GUILayout.Label($"首条 {v.Duration:0.00} 秒  ·  {Phase(v)}", EditorStyles.miniLabel);
                }
                EditorGUI.BeginChangeCheck();
                float time = EditorGUILayout.Slider(_elapsed, 0, Length);
                if (EditorGUI.EndChangeCheck()) Seek(time);
                DrawMarkers(v);
            }
        }

        /// <summary>定位按钮只针对首条，越过首条后不再显示其阶段。</summary>
        private string Phase(BattleUnitStatusPopupStyle v)
        {
            if (Length <= 0) return "无条目";
            if (_elapsed >= Length) return "已结束";
            if (_elapsed < v.Expand) return "展开";
            if (_elapsed < v.RevealStart) return "铺满停留";
            if (_elapsed < v.HoldStart) return "收束";
            if (_elapsed < v.HoldStart + v.Hold) return "停留";
            return _elapsed < v.Duration ? "退场" : "后续条目";
        }

        /// <summary>同一组关键帧在窄栏中分两排，以保留完整按钮文字。</summary>
        private void DrawMarkers(BattleUnitStatusPopupStyle v)
        {
            bool wrap = position.width - _width < 540;
            using (new EditorGUI.DisabledScope(Length <= 0))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("开始")) Seek(0);
                if (GUILayout.Button("半展")) Seek(v.Expand * .5f);
                if (GUILayout.Button("铺满")) Seek(v.Expand);
                using (new EditorGUI.DisabledScope(v.FullHold == 0))
                    if (GUILayout.Button("铺满停留")) Seek(v.Expand + v.FullHold * .5f);
                if (wrap)
                {
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.BeginHorizontal();
                }
                if (GUILayout.Button("收束")) Seek(v.RevealStart + v.Reveal * .5f);
                if (GUILayout.Button("显露")) Seek(v.HoldStart);
                if (GUILayout.Button("数值")) Seek(v.HoldStart + v.Hold * (v.ValueDelay + .5f * v.ValueLength));
                if (GUILayout.Button("退场")) Seek(v.Duration - .5f * v.Fade);
                EditorGUILayout.EndHorizontal();
            }
        }

        /// <summary>按相同秒数对比两个方案。</summary>
        private void Switch(int slot)
        {
            _slot = slot;
            _message = null;
            Rebuild(_elapsed);
        }

        /// <summary>深复制可编辑曲线与色段。</summary>
        private void CopyOther()
        {
            EditorUtility.CopySerializedManagedFieldsOnly(Style, _drafts[1 - _slot]);
            _message = "已复制到另一临时方案。";
        }

        /// <summary>载入只替换当前槽位，空来源表示默认值。</summary>
        private void Load(BattleUnitStatusPopupStyle source)
        {
            var settings = source ? source : CreateInstance<BattleUnitStatusPopupStyle>();
            EditorUtility.CopySerializedManagedFieldsOnly(settings, Style);
            if (!source) DestroyImmediate(settings);
            _message = source ? "已载入临时方案：" + source.name : "已在临时方案中恢复默认值。";
            Rebuild(_elapsed);
        }

        /// <summary>仅写入正式样式，不覆盖未保存编辑。</summary>
        private void Apply()
        {
            if (EditorUtility.IsDirty(_asset)) { _message = "正式样式存在未保存的编辑，请先处理。"; return; }
            Undo.RecordObject(_asset, "应用状态飘条样式");
            EditorUtility.CopySerializedManagedFieldsOnly(Style, _asset);
            EditorUtility.SetDirty(_asset);
            AssetDatabase.SaveAssetIfDirty(_asset);
            _message = "已应用到 " + StylePath;
        }

        /// <summary>另存仅允许新路径。</summary>
        private void SaveAs()
        {
            string path = EditorUtility.SaveFilePanelInProject("另存飘条方案", "PopupVariant", "asset", "选择新的配置路径");
            if (string.IsNullOrEmpty(path)) return;
            if (System.IO.File.Exists(path)) { _message = "请选择未占用的文件名。"; return; }
            var copy = CreateVariant();
            AssetDatabase.CreateAsset(copy, path);
            _variant = copy;
            _message = "已另存为 " + path;
        }

        /// <summary>新资源不得继承临时副本的隐藏标记。</summary>
        private BattleUnitStatusPopupStyle CreateVariant()
        {
            var copy = Instantiate(Style);
            copy.hideFlags = HideFlags.None;
            return copy;
        }

        /// <summary>使用编辑器时钟，避免卡顿时跳过整段。</summary>
        private void Update()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Release(); return; }
            double now = EditorApplication.timeSinceStartup;
            float delta = (float)(now - _last);
            _last = now;
            if (_paused || _statusPopupManager == null || Length <= 0) return;
            AdvanceTo(Mathf.Min(_elapsed + Mathf.Min(delta, .05f) * _speed, Length));
            if (_statusPopupManager.IsIdle)
            {
                if (_loop) Rebuild(0);
                else _paused = true;
            }
            Repaint();
        }

        /// <summary>定位后停在指定帧。</summary>
        private void Seek(float seconds)
        {
            _paused = true;
            Rebuild(seconds);
        }

        /// <summary>按同一入队顺序重放，支持反向拖动。</summary>
        private void Rebuild(float seconds)
        {
            _statusPopupManager.Clear();
            EditorUtility.CopySerializedManagedFieldsOnly(Style, _working);
            if (!_showBackground) _working.Background.a = 0;
            if (!_showSweep)
                foreach (var band in _working.Bands) band.Tint.a = 0;
            int count = 0;
            foreach (var item in _items)
            {
                if (item.Type == Kind.PP || item.Type == Kind.AP)
                {
                    if (item.Delta == 0) continue;
                    _statusPopupManager.EnqueueResource(_bar, item.Title, item.Type == Kind.PP ? PopupResource.PP : PopupResource.AP, item.Delta);
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(item.Title)) continue;
                    if (item.Type == Kind.普通状态) _statusPopupManager.Enqueue(_bar, item.Title, item.Icon);
                    else _statusPopupManager.EnqueueValue(_bar, item.Title, item.From, item.Type == Kind.数值变化 ? item.To : (int?)null, item.Icon);
                }
                count++;
            }
            _camera.orthographicSize = Mathf.Max(140, (Style.StartOffset + Style.RiseDistance + 70 + (Mathf.Min(count, Style.MaxVisible) - 1) * Style.Spacing) * .5f);
            _camera.transform.position = Vector3.up * (_camera.orthographicSize - 140);
            _elapsed = 0;
            _endTime = BattleUnitStatusPopupManager.CalculateBatchDuration(Style, count);
            _sampleTime = 0;
            AdvanceTo(Mathf.Clamp(seconds, 0, Length));
            _last = EditorApplication.timeSinceStartup;
            Repaint();
        }

        /// <summary>采样后同步常驻条的位置。</summary>
        private void AdvanceTo(float time)
        {
            double target = time >= Length ? _endTime : time;
            _statusPopupManager.Tick(target - _sampleTime);
            _sampleTime = target;
            _elapsed = time;
            _statusPopupManager.Project();
            // 在测宽和动画采样之后隐藏图文，避免改变底板宽度或被下一帧覆盖。
            if (_showContent) return;
            foreach (Transform row in _bar.parent)
                if (row != _bar && row.gameObject.activeSelf)
                {
                    row.Find("MotionRoot/ContentMask").GetComponent<CanvasGroup>().alpha = 0;
                    var covered = row.Find("MotionRoot/CoveredContent");
                    if (covered) covered.GetComponent<CanvasGroup>().alpha = 0;
                }
        }

        /// <summary>独立相机渲染正式模板，不写入当前场景。</summary>
        private void CreatePreview()
        {
            _asset = AssetDatabase.LoadAssetAtPath<BattleUnitStatusPopupStyle>(StylePath);
            _variant = _asset;
            for (int i = 0; i < 2; i++)
            {
                _drafts[i] = Instantiate(_asset);
                _drafts[i].hideFlags = HideFlags.HideAndDontSave;
            }
            _working = Instantiate(_asset);
            _working.hideFlags = HideFlags.HideAndDontSave;
            _scene = EditorSceneManager.NewPreviewScene();
            _target = new RenderTexture(800, 560, 24) { hideFlags = HideFlags.HideAndDontSave };
            _camera = new GameObject("PopupCamera", typeof(Camera)).GetComponent<Camera>();
            SceneManager.MoveGameObjectToScene(_camera.gameObject, _scene);
            _camera.scene = _scene;
            _camera.enabled = false;
            _camera.orthographic = true;
            _camera.orthographicSize = 140;
            _camera.backgroundColor = new Color32(51, 64, 79, 255);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.targetTexture = _target;
            var canvas = new GameObject("PopupPreview", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            SceneManager.MoveGameObjectToScene(canvas.gameObject, _scene);
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.transform.position = Vector3.forward * 10;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(400, 280);
            var owner = new UIBase();
            var bar = owner.CreateWidgetByPrefab<BattleUnitNameplate>(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "BattleUnitNameplate.prefab"), canvas.transform);
            _bar = bar.rectTransform;
            _bar.anchoredPosition = new Vector2(0, -120);
            var template = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + nameof(BattleUnitStatusPopup) + ".prefab"), canvas.transform, false);
            template.SetActive(false);
            _statusPopupManager = new BattleUnitStatusPopupManager(owner, template, _working);
            SetPreset(_preset);
            Rebuild(0);
        }

        /// <summary>关闭窗口或重载脚本时清理。</summary>
        private void OnDisable() => Release();

        /// <summary>释放预览场景和独立渲染目标。</summary>
        private void Release()
        {
            if (_statusPopupManager == null) return;
            _statusPopupManager = null;
            foreach (var draft in _drafts) DestroyImmediate(draft);
            DestroyImmediate(_working);
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            if (_target) DestroyImmediate(_target);
        }
    }
}
