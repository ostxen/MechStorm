using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using MechStorm.Battle.Statistics;
using MechStorm.Battle.Units;
using MechStorm.Runtime;
using MechStorm.Config;
using TEngine;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameLogic
{
    /// <summary>
    /// 正式战斗流程：管理准备、目标/阵营提示、HUD 与本场 Runtime 的生命周期。
    /// </summary>
    public sealed partial class ProcedureBattle : ProcedureBase, IDisposable
    {
        private const string SceneLocation = "Battle";
        private const string ObjectiveDescription = "全灭敌方单位";
        private CancellationTokenSource _lifetime;
        private BattleRuntime _runtime;
        private GameObject _mapInstance;
        private LoadingUI _loading;
        /// <summary>战前准备至离场的机兵头顶信息展示决策。</summary>
        private BattleUnitOverheadPresenter _overheadPresenter;
        private BattleHUDUI _hud;
        private BattleMenuUI _battleMenu;
        private BattleHUDPresenter _hudPresenter;
        private BattleStatisticsReport _statisticsReport;
        private int _announcedRound;
        private CombatFaction _announcedFaction;
        private Type _nextProcedureType;

        protected override void OnEnter(IFsm<IProcedureModule> fsm)
        {
            _nextProcedureType = null;
            _announcedRound = 0;
            _lifetime = new CancellationTokenSource();
            InitializeBattleAsync(_lifetime, _lifetime.Token).Forget();
        }

        protected override void OnUpdate(IFsm<IProcedureModule> fsm, float elapseSeconds, float realElapseSeconds)
        {
            if (_nextProcedureType != null)
            {
                ChangeState(fsm, _nextProcedureType);
                return;
            }

            UpdateBattleFlow();
            // 输入和目标同步后再推进镜头；阶段内提前返回不阻断已接受的缓动，加载期间Runtime可为空。
            _runtime?.TickCamera(UnityEngine.Time.unscaledDeltaTime);
            _runtime?.TickCombatFeedback(Time.deltaTime, Time.unscaledDeltaTime);
        }

        private bool IsCurrent(CancellationTokenSource lifetime)
        {
            return ReferenceEquals(_lifetime, lifetime);
        }

        private async UniTask InitializeBattleAsync(CancellationTokenSource lifetime, CancellationToken cancellationToken)
        {
            var loading = await ShowWindowAsync<LoadingUI>(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            _loading = loading;
            if (!GameModule.Resource.CheckLocationValid(SceneLocation))
            {
                throw new GameFrameworkException("Battle 场景地址无效，请检查 YooAsset 收集配置。");
            }

            // TE 场景 API 不支持取消，等待真实操作结束；退出后不再更新 UI 或继续业务。
            var scene = await GameModule.Scene.LoadSceneAsync(SceneLocation, LoadSceneMode.Single,
                progressCallBack: progress =>
                {
                    if (IsCurrent(lifetime))
                    {
                        _loading.SetProgress(progress * 0.7f);
                    }
                });
            cancellationToken.ThrowIfCancellationRequested();
            if (!scene.IsValid())
            {
                throw new GameFrameworkException("Battle 场景加载失败。");
            }

            await CreateRuntimeAsync(scene, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            _loading.SetProgress(0.85f);
            ChangeBattlePhase(BattleFlowPhase.Preparation);
        }

        private async UniTask ShowObjectiveAsync(CancellationToken cancellationToken)
        {
            var objective = await ShowWindowAsync<BattleObjectiveUI>(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            await objective.PlayAsync(ObjectiveDescription, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            GameModule.UI.CloseUI<BattleObjectiveUI>();
        }

        private async UniTask ShowRoundAsync(CancellationToken cancellationToken)
        {
            int roundNumber = _runtime.Session.CurrentRoundNumber;
            var faction = _runtime.Session.CurrentFaction;
            var round = await ShowWindowAsync<BattleRoundIntroUI>(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            await round.PlayAsync(roundNumber, faction == CombatFaction.TeamA, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            GameModule.UI.CloseUI<BattleRoundIntroUI>();
            _announcedRound = roundNumber;
            _announcedFaction = faction;
        }

        private async UniTask WaitForBattleStartAsync(CancellationToken cancellationToken)
        {
            var preparation = await ShowWindowAsync<BattlePreparationUI>(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            var enterBattle = new UniTaskCompletionSource();
            preparation.EnterBattleRequested += () => enterBattle.TrySetResult();
            preparation.MenuRequested += OnBattleMenuRequested;
            await preparation.DisplayAsync(_runtime.Session.GetFactionCombatUnits(CombatFaction.TeamA),
                ObjectiveDescription, cancellationToken);
            _loading.SetProgress(1f);
            await UniTask.Yield(cancellationToken);
            CloseLoading();
            preparation.ShowStartControls();
            await enterBattle.Task.AttachExternalCancellation(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            GameModule.UI.CloseUI<BattlePreparationUI>();
        }

        private void OnBattleMenuRequested()
        {
            if (IsBattleModalOpen() || (CurrentPhase != BattleFlowPhase.Preparation && !CanAcceptBattleInput())) return;
            _runtime.CancelPointerGesture();
            ShowBattleMenuAsync(_lifetime.Token).Forget();
        }

        private async UniTask ShowBattleMenuAsync(CancellationToken cancellationToken)
        {
            // 新菜单加载期间不复用上次已关闭窗口的遮罩引用。
            _battleMenu = null;
            var menu = await ShowWindowAsync<BattleMenuUI>(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            _battleMenu = menu;
            menu.ExitRequested += ReturnToMain;
            menu.RestartRequested += RestartBattle;
        }

        private async UniTask InitializeHUDAsync(CancellationToken cancellationToken)
        {
            var hud = await ShowWindowAsync<BattleHUDUI>(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            _hud = hud;
            _hud.MenuRequested += OnBattleMenuRequested;
            _hud.SetObjective(ObjectiveDescription);
            int maxAbilityCount = 0;
            foreach (var abilities in _runtime.Level.AbilitiesByUnitId.Values)
            {
                maxAbilityCount = Math.Max(maxAbilityCount, abilities.Count);
            }
            await _hud.InitializeActionsAsync(maxAbilityCount);
            cancellationToken.ThrowIfCancellationRequested();
            _hudPresenter = new BattleHUDPresenter(_runtime.Session, _runtime.InteractionController,
                _hud, CanAcceptBattleInput, _overheadPresenter.RefreshAll);
        }

        private void ShowBattleHUD()
        {
            _runtime.InteractionController.SelectCurrentCombatUnit();
            _runtime.RefreshCameraFocus();
            _hudPresenter.RefreshIfChanged(true);
            _hud.SetDisplayEnabled(true);
            _overheadPresenter.PresentActionPointRecoveries();
        }

        private async UniTask ShowResultAsync(CancellationToken cancellationToken)
        {
            _statisticsReport = BattleStatisticsBuilder.Build(_runtime.Session);
            var result = await ShowWindowAsync<BattleResultUI>(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            result.ShowOutcome(_runtime.Session.Outcome.WinningFaction == CombatFaction.TeamA);
            result.StatisticsRequested += OnStatisticsRequested;
            result.ExitRequested += ReturnToMain;
            result.RestartRequested += RestartBattle;
        }

        private void OnStatisticsRequested()
        {
            if (GameModule.UI.HasWindow<BattleStatisticsUI>())
            {
                return;
            }
            ShowStatisticsAsync(_lifetime.Token).Forget();
        }

        private async UniTask ShowStatisticsAsync(CancellationToken cancellationToken)
        {
            var statistics = await ShowWindowAsync<BattleStatisticsUI>(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            statistics.BackRequested += CloseStatistics;
            statistics.HomeRequested += ReturnToMain;
            await statistics.DisplayAsync(_statisticsReport);
        }

        private void CloseStatistics()
        {
            GameModule.UI.CloseUI<BattleStatisticsUI>();
        }

        private void ReturnToMain()
        {
            Dispose();
            // 下一次流程更新切回主界面，避免按钮或异步回调直接重入 FSM。
            _nextProcedureType = typeof(ProcedureMain);
        }

        private void RestartBattle()
        {
            Dispose();
            _nextProcedureType = typeof(ProcedureBattle);
        }

        private async UniTask CreateRuntimeAsync(Scene scene, CancellationToken cancellationToken)
        {
            var bindings = GetSceneBindings(scene);
            var tables = ConfigSystem.Instance.Tables;
            const int levelId = 1;
            var level = new LubanBattleLevelBuilder().Build(tables, levelId);
            var mapConfig = tables.TbBattleLevel.Get(levelId).MapId_Ref;
            var address = mapConfig.PrefabAddress;
            var map = await GameModule.Resource.LoadGameObjectAsync(address, bindings.MapRoot, cancellationToken);
            BattleRuntime runtime = null;
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!map || !map.TryGetComponent<BoxCollider>(out var boardCollider))
                    throw new GameFrameworkException($"地图 {address} 未加载或根节点缺少 BoxCollider。");
                runtime = new BattleRuntime(level, boardCollider, bindings.BattleCamera, bindings.UnitParent, mapConfig.CellSize);
                await runtime.LoadUnitViewsAsync(unit => tables.TbMechLoadout.Get(unit.Mech.Id).BodyPartId_Ref.MechId_Ref.PrefabAddress, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                runtime.InitializePresentation(bindings);
                var status = await ShowWindowAsync<BattleUnitOverheadUI>(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                var presenter = new BattleUnitOverheadPresenter(runtime, status);
                await presenter.InitializeAsync(bindings.CameraSettings, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                _overheadPresenter = presenter;
                _runtime = runtime;
                _mapInstance = map;
            }
            catch
            {
                if (!cancellationToken.IsCancellationRequested) GameModule.UI.CloseUI<BattleUnitOverheadUI>();
                runtime?.Dispose();
                ReleaseMap(map);
                throw;
            }
        }

        private static BattleSceneBindings GetSceneBindings(Scene scene)
        {
            BattleSceneBindings bindings = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var candidate in root.GetComponentsInChildren<BattleSceneBindings>(true))
                {
                    if (bindings != null)
                    {
                        throw new GameFrameworkException("Battle 场景只能有一个 BattleSceneBindings。");
                    }
                    bindings = candidate;
                }
            }
            if (bindings == null || !bindings.isActiveAndEnabled)
            {
                throw new GameFrameworkException("Battle 场景缺少启用的 BattleSceneBindings，请检查场景引用配置。");
            }
            bindings.Validate();
            return bindings;
        }

        private async UniTask<T> ShowWindowAsync<T>(CancellationToken cancellationToken) where T : UIWindow, new()
        {
            var window = await GameModule.UI.ShowUIAsyncAwait<T>().AttachExternalCancellation(cancellationToken);
            if (!window.IsLoadDone)
            {
                throw new GameFrameworkException($"{typeof(T).Name} 加载未完成，请检查 YooAsset 收集配置或加载耗时。");
            }
            return window;
        }

        protected override void OnLeave(IFsm<IProcedureModule> fsm, bool isShutdown)
        {
            Dispose();
        }

        protected override void OnDestroy(IFsm<IProcedureModule> fsm)
        {
            Dispose();
        }

        public void Dispose()
        {
            if (_lifetime == null)
            {
                return;
            }

            var lifetime = _lifetime;
            _lifetime = null;
            lifetime.Cancel();
            lifetime.Dispose();
            ReleaseBattle();
            CloseLoading();
        }

        private void ReleaseBattle()
        {
            StopBattleFlow();
            GameModule.UI.CloseUI<SettingsUI>();
            GameModule.UI.CloseUI<BattleMenuUI>();
            _battleMenu = null;
            GameModule.UI.CloseUI<BattlePreparationUI>();
            GameModule.UI.CloseUI<BattleObjectiveUI>();
            GameModule.UI.CloseUI<BattleRoundIntroUI>();
            GameModule.UI.CloseUI<BattleStatisticsUI>();
            GameModule.UI.CloseUI<BattleResultUI>();
            GameModule.UI.CloseUI<BattleHUDUI>();
            _statisticsReport = null;
            _hudPresenter?.Dispose();
            _hudPresenter = null;
            _hud = null;
            _overheadPresenter?.Dispose();
            _overheadPresenter = null;
            GameModule.UI.CloseUI<BattleUnitOverheadUI>();
            _runtime?.Dispose();
            _runtime = null;
            ReleaseMap(_mapInstance);
            _mapInstance = null;
        }

        private static void ReleaseMap(GameObject map)
        {
            if (!map) return;
            map.SetActive(false);
            UnityEngine.Object.Destroy(map);
        }

        private void CloseLoading()
        {
            GameModule.UI.CloseUI<LoadingUI>();
            _loading = null;
        }
    }
}
