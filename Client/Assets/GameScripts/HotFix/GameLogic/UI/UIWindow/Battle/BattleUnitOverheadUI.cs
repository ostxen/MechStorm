using MechStorm.Presentation.Config;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using MechStorm.Battle.Actions;
using MechStorm.Battle.Units;
using MechStorm.Presentation.Cameras;
using MechStorm.Runtime;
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
        private readonly Dictionary<CombatUnit, (Transform anchor, Transform head, BattleUnitNameplate view)> _nameplates = new();
        /// <summary>本场镜头与单位状态来源。</summary>
        private BattleRuntime _runtime;
        /// <summary>本关镜头缩放范围。</summary>
        private BattleCameraSettings _settings;

        /// <summary>窗口所有的表现资源。</summary>
        private BattleUnitStatusChangeStyle _statusChangeStyle;
        /// <summary>同场共享提示实例。</summary>
        private BattleUnitStatusChangeFeed _statusChangeFeed;
        /// <summary>本场尚未检查的第一条结算记录，与调试回显独立。</summary>
        private int _nextRecoveryLog;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>开发版独立持有中文字体，不访问飘条模板层级。</summary>
        private TMPro.TMP_FontAsset _debugFont;
        /// <summary>只读操作日志的调试适配器。</summary>
        private BattleActionLogPresenter _actionLogPresenter;
#endif

        /// <summary>全部绑定后统一显示，避免闪出预制体样例。</summary>
        internal async UniTask InitializeAsync(BattleRuntime runtime, BattleCameraSettings settings, CancellationToken cancellationToken)
        {
            _runtime = runtime;
            _nextRecoveryLog = runtime.Session.ActionLogs.Count;
            _settings = settings;
            var style = await GameModule.Resource.LoadAssetAsync<BattleUnitStatusChangeStyle>(nameof(BattleUnitStatusChangeStyle), cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                if (style) GameModule.Resource.UnloadAsset(style);
                cancellationToken.ThrowIfCancellationRequested();
            }
            if (!style) throw new GameFrameworkException("状态飘条样式加载失败。");
            _statusChangeStyle = style;
            _statusChangeFeed = new BattleUnitStatusChangeFeed(this, FindChild($"PopupLayer/{nameof(BattleUnitStatusChangePopup)}").gameObject, style);
            var bars = FindChild("StatusBarLayer");
            // 单个条目先隐藏，全部绑定完成后由首次投影决定显隐。
            foreach (var pair in runtime.HealthBarAnchors)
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
                var head = pair.Value.parent.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
                view.Bind(pair.Key.UnitId, runtime.Session.GetCombatUnitFaction(pair.Key));
                _nameplates.Add(pair.Key, (pair.Value, head, view));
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
                _actionLogPresenter = new BattleActionLogPresenter(runtime.Session.ActionLogs, new DebugTransientNotificationFeed(transform, font));
            }
#endif
            RefreshAll();
            ProjectAll();
            runtime.UnitHit += Refresh;
            runtime.UnitStatusChanged += RefreshAll;
            // 动画求值晚于流程 Update，在画布提交前读取最终骨骼和镜头位姿。
            UnityEngine.Canvas.preWillRenderCanvases += ProjectAll;
        }

        /// <summary>在行动表现及阵营提示结束后，按结算顺序播放实际恢复量。</summary>
        internal void PresentActionPointRecoveries()
        {
            var session = _runtime.Session;
            var logs = session.ActionLogs;
            while (_nextRecoveryLog < logs.Count)
            {
                var log = logs[_nextRecoveryLog++];
                // 切换未行动机兵的记录没有回合字段，沿用当前阵营回合。
                if ((log.RoundNumberAfter ?? session.CurrentRoundNumber) < 2 || !log.IsSuccess ||
                    log.NextUnitId is not int unitId || log.ActionPointAfter - log.ActionPointBefore is not int delta || delta <= 0)
                    continue;

                if (!log.ChangeTypes.Contains(BattleActionChangeType.ActionPointRestored)) continue;
                foreach (var unit in _nameplates.Keys)
                {
                    if (unit.UnitId != unitId) continue;
                    ShowResourcePopup(unit, "职业天赋", PopupResource.AP, delta);
                    break;
                }
            }
        }

        /// <summary>仅由确认的状态结果触发，不在普通状态刷新时重播。</summary>
        public void ShowStatusPopup(CombatUnit unit, string title, Sprite icon = null)
        {
            _statusChangeFeed.Enqueue(_nameplates[unit].view.rectTransform, title, icon);
        }

        /// <summary>独立展示一次资源变化。</summary>
        public void ShowResourcePopup(CombatUnit unit, string source, PopupResource resource, int delta)
        {
            _statusChangeFeed.EnqueueResource(_nameplates[unit].view.rectTransform, source, resource, delta);
        }

        /// <summary>只播放数值快照，不推断天赋是否可用。</summary>
        public void ShowValuePopup(CombatUnit unit, string title, int before, int? after = null, Sprite icon = null)
        {
            _statusChangeFeed.EnqueueValue(_nameplates[unit].view.rectTransform, title, before, after, icon);
        }

        /// <summary>在窗口更新中推进动画，避免同帧多次画布提交造成加速。</summary>
        protected override void OnUpdate()
        {
            _statusChangeFeed?.Tick(Time.deltaTime);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Input.GetKeyDown(KeyCode.F8)) _actionLogPresenter?.Toggle();
            _actionLogPresenter?.Update(Time.unscaledDeltaTime);
#endif
        }

        /// <summary>命中事件仅更新对应目标。</summary>
        private void Refresh(CombatUnit unit) => Refresh(unit, _nameplates[unit].view);

        /// <summary>行动切换时更新资源与结束标记。</summary>
        public void RefreshAll()
        {
            foreach (var pair in _nameplates) Refresh(pair.Key, pair.Value.view);
        }

        /// <summary>确认时逻辑已扣血，命中前全量刷新仍需更新 AP。</summary>
        private void Refresh(CombatUnit unit, BattleUnitNameplate view)
        {
            if (unit != _runtime.PendingHitTarget)
            {
                // 正式战斗目前只结算躯干，不能把未参与结算的部件上限当成剩余耐久。
                view.RefreshValue(unit.MechRuntime.CurrentDurability, unit.Mech.MaxDurability, 0, 0);
            }
            view.RefreshActionPoint(unit.PilotRuntime.CurrentActionPoint, unit.Pilot.MaxActionPoint, _runtime.Session.HasUnitActed(unit));
        }

        /// <summary>统一缩放，避免远排单位随透视缩小。</summary>
        private void ProjectAll()
        {
            float distance = _runtime.CameraController.CurrentDistance;
            float scale = distance < _settings.InitialDistance
                ? Mathf.Lerp(1f, 1.2f, Mathf.InverseLerp(_settings.InitialDistance, _settings.MinDistance, distance))
                : Mathf.Lerp(1f, .85f, Mathf.InverseLerp(_settings.InitialDistance, _settings.MaxDistance, distance));
            var root = Canvas.rootCanvas;
            var uiCamera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            foreach (var bar in _nameplates.Values)
            {
                // 混合稳定挂点与头部位移，避免待机和后仰带动整个面板剧烈摆动。
                var top = bar.head.position + Vector3.up * bar.anchor.lossyScale.y;
                bar.view.Project(Vector3.Lerp(bar.anchor.position, top, .5f), _runtime.BattleCamera, uiCamera, scale);
            }
            _statusChangeFeed.Project();
        }

        /// <summary>框架回收子条目与画布，此处只解除外部订阅。</summary>
        protected override void OnDestroy()
        {
            UnityEngine.Canvas.preWillRenderCanvases -= ProjectAll;
            _statusChangeFeed = null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _actionLogPresenter = null;
            if (_debugFont) GameModule.Resource.UnloadAsset(_debugFont);
#endif
            if (_statusChangeStyle) GameModule.Resource.UnloadAsset(_statusChangeStyle);
            // 窗口可能在异步打开完成、流程传入本场数据之前关闭。
            if (_runtime == null) return;
            _runtime.UnitHit -= Refresh;
            _runtime.UnitStatusChanged -= RefreshAll;
            _nameplates.Clear();
        }
    }
}
