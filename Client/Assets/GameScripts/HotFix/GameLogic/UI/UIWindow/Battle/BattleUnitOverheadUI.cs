using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using MechStorm.Battle.Units;
using MechStorm.Presentation.Cameras;
using MechStorm.Presentation.Config;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using MechStorm.TransientNotifications.Debugging;
#endif
using TEngine;
using UnityEngine;

namespace GameLogic
{
    /// <summary>准备和战斗阶段共用的机兵头顶窗口，管理常驻铭牌和状态变化飘条。</summary>
    [Window(UILayer.Bottom, nameof(BattleUnitOverheadUI))]
    public sealed class BattleUnitOverheadUI : UIWindow
    {
        /// <summary>固定挂点、动画骨骼与状态条的对应关系。</summary>
        private readonly Dictionary<int, (Transform anchor, Transform head, BattleUnitNameplate view)> _nameplates = new();
        /// <summary>投影世界挂点的战斗相机。</summary>
        private Camera _battleCamera;
        /// <summary>只读取镜头当前距离用于统一缩放。</summary>
        private BattleCameraController _cameraController;
        /// <summary>本关镜头缩放范围。</summary>
        private BattleCameraSettings _settings;

        /// <summary>窗口所有的表现资源。</summary>
        private BattleUnitStatusPopupStyle _statusPopupStyle;
        /// <summary>同场共享提示实例。</summary>
        private BattleUnitStatusPopupManager _statusPopupManager;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>开发版独立持有中文字体，不访问飘条模板层级。</summary>
        private TMPro.TMP_FontAsset _debugFont;
        /// <summary>窗口拥有调试文字的显示实例。</summary>
        internal DebugNotificationFeed DebugFeed { get; private set; }
        /// <summary>向日志适配器转发开发版开关。</summary>
        internal event System.Action DebugToggleRequested;
        /// <summary>调试回显沿用不受战斗倍速影响的时钟。</summary>
        internal event System.Action<float> DebugUpdated;
#endif

        /// <summary>根据投影所需的挂点与阵营创建隐藏铭牌，不读取对局状态。</summary>
        internal async UniTask InitializeAsync(IReadOnlyList<(int unitId, CombatFaction faction, Transform anchor)> bindings,
            Camera battleCamera, BattleCameraController cameraController, BattleCameraSettings settings, CancellationToken cancellationToken)
        {
            _battleCamera = battleCamera;
            _cameraController = cameraController;
            _settings = settings;
            var style = await GameModule.Resource.LoadAssetAsync<BattleUnitStatusPopupStyle>(nameof(BattleUnitStatusPopupStyle), cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                if (style) GameModule.Resource.UnloadAsset(style);
                cancellationToken.ThrowIfCancellationRequested();
            }
            if (!style) throw new GameFrameworkException("状态飘条样式加载失败。");
            _statusPopupStyle = style;
            _statusPopupManager = new BattleUnitStatusPopupManager(this, FindChild($"PopupLayer/{nameof(BattleUnitStatusPopup)}").gameObject, style);
            var bars = FindChild("StatusBarLayer");
            // 单个条目先隐藏，全部绑定完成后由首次投影决定显隐。
            foreach (var (unitId, faction, anchor) in bindings)
            {
                var go = await UIModule.Resource.LoadGameObjectAsync(nameof(BattleUnitNameplate), bars, cancellationToken);
                if (cancellationToken.IsCancellationRequested)
                {
                    // 缓存命中可能在窗口关闭后返回，此时实例尚未注册为子 Widget。
                    if (go) Object.Destroy(go);
                    cancellationToken.ThrowIfCancellationRequested();
                }
                if (!go) throw new GameFrameworkException("BattleUnitNameplate 加载失败。");
                var view = CreateWidget<BattleUnitNameplate>(go, false);
                var head = anchor.parent.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
                view.Bind(unitId, faction);
                _nameplates.Add(unitId, (anchor, head, view));
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var font = await GameModule.Resource.LoadAssetAsync<TMPro.TMP_FontAsset>("SourceHanSansSC-Regular SDF-Static", cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                if (font) GameModule.Resource.UnloadAsset(font);
                cancellationToken.ThrowIfCancellationRequested();
            }
            if (font)
            {
                _debugFont = font;
                DebugFeed = new DebugNotificationFeed(transform, font);
            }
#endif
        }

        /// <summary>全部铭牌已填入首帧数据，避免闪出预制体样例。</summary>
        internal void BeginProjection()
        {
            ProjectAll();
            // 动画求值晚于流程 Update，在画布提交前读取最终骨骼和镜头位姿。
            UnityEngine.Canvas.preWillRenderCanvases += ProjectAll;
        }

        /// <summary>正式战斗目前只展示躯干耐久。</summary>
        internal void ShowDurability(int unitId, int current, int maximum)
        {
            _nameplates[unitId].view.RefreshValue(current, maximum, 0, 0);
        }

        /// <summary>同步行动点与本回合行动标记。</summary>
        internal void ShowActionPoints(int unitId, int current, int maximum, bool ended)
        {
            _nameplates[unitId].view.RefreshActionPoint(current, maximum, ended);
        }

        /// <summary>仅由确认的状态结果触发，不在普通状态刷新时重播。</summary>
        public void ShowStatusPopup(int unitId, string title, Sprite icon = null)
        {
            _statusPopupManager.Enqueue(_nameplates[unitId].view.rectTransform, title, icon);
        }

        /// <summary>独立展示一次资源变化。</summary>
        public void ShowResourcePopup(int unitId, string source, PopupResource resource, int delta)
        {
            _statusPopupManager.EnqueueResource(_nameplates[unitId].view.rectTransform, source, resource, delta);
        }

        /// <summary>只播放数值快照，不推断天赋是否可用。</summary>
        public void ShowValuePopup(int unitId, string title, int before, int? after = null, Sprite icon = null)
        {
            _statusPopupManager.EnqueueValue(_nameplates[unitId].view.rectTransform, title, before, after, icon);
        }

        /// <summary>在窗口更新中推进动画，避免同帧多次画布提交造成加速。</summary>
        protected override void OnUpdate()
        {
            _statusPopupManager?.Tick(Time.deltaTime);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Input.GetKeyDown(KeyCode.F8)) DebugToggleRequested?.Invoke();
            DebugUpdated?.Invoke(Time.unscaledDeltaTime);
#endif
        }

        /// <summary>统一缩放，避免远排单位随透视缩小。</summary>
        private void ProjectAll()
        {
            float distance = _cameraController.CurrentDistance;
            float scale = distance < _settings.InitialDistance
                ? Mathf.Lerp(1f, 1.2f, Mathf.InverseLerp(_settings.InitialDistance, _settings.MinDistance, distance))
                : Mathf.Lerp(1f, .85f, Mathf.InverseLerp(_settings.InitialDistance, _settings.MaxDistance, distance));
            var root = Canvas.rootCanvas;
            var uiCamera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            foreach (var bar in _nameplates.Values)
            {
                // 混合稳定挂点与头部位移，避免待机和后仰带动整个面板剧烈摆动。
                var top = bar.head.position + Vector3.up * bar.anchor.lossyScale.y;
                bar.view.Project(Vector3.Lerp(bar.anchor.position, top, .5f), _battleCamera, uiCamera, scale);
            }
            _statusPopupManager.Project();
        }

        /// <summary>框架回收子条目与画布，窗口释放投影订阅与加载的资源。</summary>
        protected override void OnDestroy()
        {
            UnityEngine.Canvas.preWillRenderCanvases -= ProjectAll;
            _statusPopupManager = null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DebugFeed = null;
            if (_debugFont) GameModule.Resource.UnloadAsset(_debugFont);
#endif
            if (_statusPopupStyle) GameModule.Resource.UnloadAsset(_statusPopupStyle);
            _battleCamera = null;
            _cameraController = null;
            _nameplates.Clear();
        }
    }
}
