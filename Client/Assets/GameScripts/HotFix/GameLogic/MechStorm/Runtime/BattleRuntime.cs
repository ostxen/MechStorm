using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameLogic;
using GameConfig.Skill;
using MechStorm.Battle.Actions;
using TEngine.Extensions.PlayableAnimation;
using MechStorm.Battle.Units;
using MechStorm.Battle;
using MechStorm.Config;
using MechStorm.Presentation.Actions;
using MechStorm.Presentation.Board;
using MechStorm.Presentation.Cameras;
using MechStorm.Presentation.Interaction;
using MechStorm.Presentation.Input;
using MechStorm.Presentation.Units;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MechStorm.Runtime
{
    /// <summary>
    /// 客户端本场战斗的装配与生命周期容器，拥有 Session、场景表现和交互对象。
    /// 战斗规则由 BattleSession 负责，此类不持有 HUD 或复制规则。
    /// </summary>
    public sealed class BattleRuntime : IDisposable
    {
        /// <summary>机兵以一倍缩放显示时，每格对应的 Unity 世界单位数。</summary>
        private const float ArtReferenceCellSize = 5f;

        private readonly BoxCollider _boardCollider;
        private readonly Dictionary<CombatUnit, CombatUnitVisual> _combatUnitVisuals = new();
        private readonly Dictionary<Collider, CombatUnit> _combatUnitColliders = new();
        private readonly Dictionary<CombatUnit, Transform> _healthBarAnchors = new();
        private AnimationClipLibrary _commonClips;
        /// <summary>本场所有机兵共享的上半身遮罩。</summary>
        private AvatarMask _upperBody;
        /// <summary>机兵与其独立动画播放状态。</summary>
        private readonly Dictionary<CombatUnit, MechAnimationDriver> _animations = new();
        /// <summary>本场已加载的攻击动作键与所属库。</summary>
        private readonly Dictionary<AnimationId, AnimationClipLibrary> _attackClips = new();
        /// <summary>仅在本场首次加载双剑攻击时解析一次。</summary>
        private AnimationEventMarker _dualSwordHit;
        /// <summary>战斗行动串行，只有本次攻击者的标记能消费已结算结果。</summary>
        private (AnimationStateHandle attack, BattleActionResult result)? _pendingHit;
        /// <summary>本场行动严格递增，重投旧结果不能重新开始一次连击。</summary>
        private int _lastAttackSequence;
        /// <summary>只有中文标签使用源字体。</summary>
        private Font _captionFont;
        private readonly YooAsset.AssetHandle[] _digitHandles = new YooAsset.AssetHandle[10];
        /// <summary>尚未创建配置时，本场持有临时默认样式，不归资源池管理。</summary>
        private DamageTextStyles _damageStyles;
        private bool _ownsDefaultStyles;
        /// <summary>本场相机的局部数字。</summary>
        private DamageTextPresenter _damageText;
        /// <summary>单次攻击的全局汇总。</summary>
        private DamageSummaryPresenter _damageSummary;
        /// <summary>命中帧已经提交首帧，不能再扣掉命中之前的帧时间。</summary>
        private int _hitFrame = -1;
        /// <summary>按地址持有本场武器动作库，每个资源只释放一次。</summary>
        private readonly Dictionary<string, AnimationClipLibrary> _weaponLibraries = new();
        private bool _disposed;
        private BattleRangeHighlighter _rangeHighlighter;
        private BattleGridFocusIndicator _gridFocusIndicator;
        private Material _overlayMaterial;
        private BattleBoardInputReader _boardInputReader;

        public BattleLevelBuildResult Level { get; private set; }
        public BattleSession Session => Level?.BattleSession;
        public GridCoordinateConverter Coordinates { get; private set; }
        public Camera BattleCamera { get; private set; }
        public Transform UnitRoot { get; private set; }
        public IReadOnlyDictionary<CombatUnit, CombatUnitVisual> CombatUnitVisuals => _combatUnitVisuals;
        public IReadOnlyDictionary<Collider, CombatUnit> CombatUnitColliders => _combatUnitColliders;
        public IReadOnlyDictionary<CombatUnit, Transform> HealthBarAnchors => _healthBarAnchors;
        public BattleUnitStatusPresenter UnitStatusPresenter { get; private set; }
        public BattleInteractionController InteractionController { get; private set; }
        public BattleCameraController CameraController { get; private set; }

        public BattleRuntime(BattleLevelBuildResult level, BoxCollider boardCollider, Camera battleCamera, Transform unitParent, float cellSize)
        {
            Level = level;
            _boardCollider = boardCollider;
            var bounds = boardCollider.bounds;
            // 逻辑格数来自关卡，地面不随配置拉伸。误配时在显示单位前报错。
            if (cellSize <= 0f || !Mathf.Approximately(bounds.size.x, Session.Grid.Width * cellSize) ||
                !Mathf.Approximately(bounds.size.z, Session.Grid.Height * cellSize))
                throw new InvalidOperationException($"地图点选范围 {bounds.size} 与逻辑棋盘 {Session.Grid.Width}×{Session.Grid.Height}、格宽 {cellSize} 不匹配。");
            Coordinates = new GridCoordinateConverter(cellSize, new Vector3(bounds.min.x, bounds.max.y, bounds.min.z));
            BattleCamera = battleCamera;
            UnitRoot = new GameObject("BattleCombatUnits").transform;
            UnitRoot.SetParent(unitParent, true);
        }

        public void InitializePresentation(BattleSceneBindings bindings)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(BattleRuntime));
            }
            if (InteractionController != null)
            {
                throw new InvalidOperationException("Battle presentation has already been initialized.");
            }

            try
            {
                bindings.CameraSettings.Validate();
                CameraController = new BattleCameraController(BattleCamera, Coordinates,
                    bindings.CameraSettings, new Rect(Coordinates.Origin.x, Coordinates.Origin.z,
                        Session.Grid.Width * Coordinates.CellSize, Session.Grid.Height * Coordinates.CellSize));
                CameraController.SynchronizeActor(Session.CurrentCombatUnit);
                _overlayMaterial = new Material(Shader.Find("Sprites/Default")) { name = "BattleOverlayMaterial" };
                _rangeHighlighter = new BattleRangeHighlighter(Session.Grid.Width, Session.Grid.Height,
                    Coordinates, _overlayMaterial, bindings.GridOverlayStyle);
                _gridFocusIndicator = new BattleGridFocusIndicator(Coordinates.CellSize, Coordinates,
                    _overlayMaterial, bindings.GridFocusColor);
                _boardInputReader = new BattleBoardInputReader(BattleCamera, _boardCollider,
                    Coordinates, _combatUnitColliders, bindings.BattleInputLayerMask,
                    bindings.CameraSettings.DragThreshold, CameraController.Pan, IsPointerOverUI);
                InteractionController = new BattleInteractionController(Session, _combatUnitVisuals,
                    _boardInputReader, _rangeHighlighter, _gridFocusIndicator, Level.AbilitiesByUnitId);
                InteractionController.AttackConfirmed += PlayAttackResult;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private static bool IsPointerOverUI()
        {
            return IsPointerOverUI(null);
        }

        private static bool IsPointerOverUI(GameObject ignoredGraphic)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            // 在点击当帧直接射线检测，不依赖 EventSystem 与 Procedure 的 Update 顺序。
            var pointer = new PointerEventData(eventSystem) { position = UnityEngine.Input.mousePosition };
            var hits = new List<RaycastResult>();
            eventSystem.RaycastAll(pointer, hits);
            return hits.Exists(hit => hit.module is GraphicRaycaster && hit.gameObject != ignoredGraphic);
        }

        /// <summary>移动、攻击及其目标的受击或死亡尚未全部结束。</summary>
        public bool IsPresentingAction
        {
            get
            {
                foreach (var animation in _animations.Values)
                    if (animation.IsPresenting) return true;
                // 普通行动不等待飘字；终局才等最后一击的数字和汇总自然结束。
                return Session.IsBattleEnded && (_damageSummary.Visible || _damageText.Count > 0);
            }
        }

        /// <summary>镜头推进后重新投影，回合提示期间也让上一击自然结束。</summary>
        public void TickDamageFeedback(float deltaTime, float unscaledDeltaTime)
        {
            if (_hitFrame == Time.frameCount) return;
            _damageText?.Tick(deltaTime);
            _damageSummary?.Tick(unscaledDeltaTime);
        }

        public void Tick(bool acceptInput)
        {
            foreach (var animation in _animations.Values) animation.TickAnimation(Time.deltaTime);
            if (!acceptInput) CancelPointerGesture();
            if (acceptInput && InteractionController.Tick(out _) != BattleInputAction.None)
            {
                UnitStatusPresenter.RefreshAll();
            }
            // 点击可能在本帧启动动作并提前推进逻辑行动者。
            if (acceptInput && !IsPresentingAction)
            {
                RefreshCameraFocus();
            }
            UnitStatusPresenter.RefreshFacing();
        }

        public void RefreshCameraFocus()
        {
            CameraController.SynchronizeActor(Session.CurrentCombatUnit);
            UnitStatusPresenter.RefreshFacing();
        }

        public void CancelPointerGesture()
        {
            _boardInputReader.CancelGesture();
        }

        public void TickCamera(float unscaledDeltaTime)
        {
            CameraController.Tick(unscaledDeltaTime);
            UnitStatusPresenter.RefreshFacing();
        }

        public void RotateCamera(int direction)
        {
            CameraController.SynchronizeActor(Session.CurrentCombatUnit);
            CameraController.Rotate(direction);
            UnitStatusPresenter.RefreshFacing();
        }

        public void ZoomCamera(float scrollDelta, GameObject ignoredGraphic = null)
        {
            if (IsPointerOverUI(ignoredGraphic)) return;
            CameraController.Zoom(scrollDelta);
        }

        public void MoveCamera(Vector2 direction, float unscaledDeltaTime)
        {
            CameraController.SynchronizeActor(Session.CurrentCombatUnit);
            CameraController.Move(direction, unscaledDeltaTime);
        }

        public async UniTask LoadUnitViewsAsync(Func<CombatUnit, string> modelAddress, CancellationToken cancellationToken)
        {
            _commonClips = await GameModule.Resource.LoadAssetAsync<AnimationClipLibrary>("MechCommonClips", cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (!_commonClips) throw new InvalidOperationException("无法加载公共机兵动画库 MechCommonClips。");
            var gripAsset = await GameModule.Resource.LoadAssetAsync<TextAsset>("MechGripPoses", cancellationToken);
            MechGripPoses grips;
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!gripAsset) throw new InvalidOperationException("无法加载机兵握姿配置 MechGripPoses。");
                grips = JsonUtility.FromJson<MechGripPoses>(gripAsset.text);
            }
            finally
            {
                if (gripAsset) GameModule.Resource.UnloadAsset(gripAsset);
            }
            var cellSize = Coordinates.CellSize;
            _upperBody = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                var part = (AvatarMaskBodyPart)i;
                _upperBody.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head ||
                    part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm ||
                    part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers);
            }
            foreach (var combatUnit in Level.Units)
            {
                var basicSkill = Level.BasicSkillsByUnitId[combatUnit.UnitId];
                await LoadAttackLibraryAsync(basicSkill, cancellationToken);
                foreach (var ability in Level.GetAbilitiesForUnit(combatUnit.UnitId))
                    await LoadAttackLibraryAsync(ConfigSystem.Instance.Tables.TbSkill.Get(ability.AbilityId), cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                string address = modelAddress(combatUnit);
                var attackId = new AnimationId(basicSkill.AttackAnimationKey);
                var stanceId = new AnimationId(attackId.Value.Substring(0, attackId.Value.IndexOf('.')) + ".Idle");
                var mounts = ConfigSystem.Instance.Tables.TbMechLoadoutWeapon.DataList.Where(m => m.LoadoutId == combatUnit.Mech.Id);
                var unitObject = await MechModelAssembler.AssembleAsync(address, UnitRoot, mounts, grips, stanceId.Value, cancellationToken);
                unitObject.name = $"BattleUnit_{combatUnit.UnitId}_{address}";
                unitObject.transform.localScale = Vector3.one * (cellSize / ArtReferenceCellSize);
                var unitVisual = new CombatUnitVisual(unitObject.transform, Coordinates, 0f);
                unitVisual.RefreshPosition(combatUnit.Position);
                _combatUnitVisuals.Add(combatUnit, unitVisual);

                foreach (var collider in unitObject.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                var unitCollider = unitObject.AddComponent<BoxCollider>();
                unitCollider.center = new Vector3(0, 2.75f, 0);
                unitCollider.size = new Vector3(3.5f, 5.5f, 3.5f);
                _combatUnitColliders.Add(unitCollider, combatUnit);
                _healthBarAnchors.Add(combatUnit, CreateHealthBarAnchor(unitObject.transform));
                var player = unitObject.GetComponent<PlayableAnimationController>() ?? unitObject.AddComponent<PlayableAnimationController>();
                var animation = new MechAnimationDriver(player, _commonClips, stanceId, _attackClips[attackId], _upperBody, cellSize);
                _animations.Add(combatUnit, animation);
                unitVisual.PositionRequested += animation.MoveTo;
            }
            UnitStatusPresenter = new BattleUnitStatusPresenter(_healthBarAnchors, BattleCamera, () => _pendingHit?.result.TargetUnit);
            _ownsDefaultStyles = !GameModule.Resource.CheckLocationValid(DamageTextStyles.Address);
            _damageStyles = _ownsDefaultStyles ? ScriptableObject.CreateInstance<DamageTextStyles>()
                : await GameModule.Resource.LoadAssetAsync<DamageTextStyles>(DamageTextStyles.Address, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (!_damageStyles) throw new InvalidOperationException("无法加载伤害飘字配置 DamageTextStyles。");
            _captionFont = await GameModule.Resource.LoadAssetAsync<Font>("SourceHanSansSC-Regular", cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (!_captionFont) throw new InvalidOperationException("战斗汇总缺少思源黑体。");
            // 集中网格没有逐字组件持有图片，按本场生命周期持有十个源图句柄。
            var sprites = new Sprite[_digitHandles.Length];
            for (int i = 0; i < sprites.Length; i++)
                _digitHandles[i] = GameModule.Resource.LoadAssetAsyncHandle<Sprite>($"DamageNumber_{i}");
            for (int i = 0; i < sprites.Length; i++)
            {
                var handle = _digitHandles[i];
                await handle.Task.AsUniTask().AttachExternalCancellation(cancellationToken);
                sprites[i] = handle.AssetObject as Sprite;
                if (!sprites[i]) throw new InvalidOperationException($"无法加载 DamageNumber_{i}：{handle.LastError}");
            }
            var digits = new DamageDigitAtlas(sprites);
            const float width = 1920;
            _damageText = new DamageTextPresenter(BattleCamera, digits, width, _damageStyles.FontSize);
            _damageSummary = new DamageSummaryPresenter(BattleCamera, digits, _captionFont, width, _damageStyles);
        }

        /// <summary>按“动作族.动作”约定加载本场用到的库，并验证动作键。</summary>
        private async UniTask LoadAttackLibraryAsync(SkillDefinition skill, CancellationToken token)
        {
            var id = new AnimationId(skill.AttackAnimationKey);
            if (_attackClips.ContainsKey(id)) return;
            int dot = id.Value.IndexOf('.');
            if (dot <= 0) throw new InvalidOperationException($"技能 {skill.Id} 的攻击动作键无效：{id}");
            string address = $"Mech{id.Value.Substring(0, dot)}Clips";
            if (!_weaponLibraries.TryGetValue(address, out var library))
            {
                library = await GameModule.Resource.LoadAssetAsync<AnimationClipLibrary>(address, token);
                if (library) _weaponLibraries.Add(address, library);
                token.ThrowIfCancellationRequested();
            }
            if (!library || !library.TryGet(id, out var entry) || !entry.Clip)
                throw new InvalidOperationException($"技能 {skill.Id} 的动作 {id} 不在 {address} 中。");
            if (id == Animations.DualSword.Attack01)
            {
                var asset = await GameModule.Resource.LoadAssetAsync<TextAsset>("MechDualSwordAttack01", token);
                token.ThrowIfCancellationRequested();
                if (!asset) throw new InvalidOperationException($"{id} 缺少 MechDualSwordAttack01 序列。");
                var bytes = asset.bytes;
                GameModule.Resource.UnloadAsset(asset);
                _dualSwordHit = new AnimationEventMarker("Hit", MechAttackTiming.ReadHitTime(bytes, id.Value, entry.Clip.length));
            }
            _attackClips.Add(id, library);
        }

        /// <summary>攻击者使用技能动作，目标按实际结算播放受击或死亡。</summary>
        private void PlayAttackResult(BattleActionResult result)
        {
            if (result.Sequence <= _lastAttackSequence) return;
            _lastAttackSequence = result.Sequence;
            _damageSummary.BeginAttack();
            var skill = result.AbilityId.HasValue ? ConfigSystem.Instance.Tables.TbSkill.Get(result.AbilityId.Value)
                : Level.BasicSkillsByUnitId[result.ActorUnit.UnitId];
            var id = new AnimationId(skill.AttackAnimationKey);
            var actor = _animations[result.ActorUnit];
            var marker = id == Animations.DualSword.Attack01 ? _dualSwordHit : null;
            var attack = actor.PlayAttack(_attackClips[id], id, marker);
            if (marker == null)
            {
                PresentHit(result);
                return;
            }
            _pendingHit = (attack, result);
            attack.MarkerReached += OnAttackMarker;
        }

        /// <summary>只响应本场序列注册的标记，避免同名事件提前触发受击。</summary>
        private void OnAttackMarker(AnimationEventRecord record)
        {
            if (record.Marker != _dualSwordHit) return;
            var result = _pendingHit.Value.result;
            ClearPendingHit();
            PresentHit(result);
        }

        /// <summary>当前一次攻击只有一条结算记录，动画标记和即时路径共用同一消费点。</summary>
        private void PresentHit(BattleActionResult result)
        {
            int damage = result.DurabilityBefore.Value - result.DurabilityAfter.Value;
            if (!_damageSummary.TryRecord(result.Sequence, damage)) return;
            _damageText.Show(damage, _healthBarAnchors[result.TargetUnit].position, _damageStyles.Normal);
            _damageSummary.EndAttack();
            _hitFrame = Time.frameCount;
            _damageText.Tick(0);
            _damageSummary.Tick(0);
            if (damage == 0) return;
            _animations[result.TargetUnit].PlayImpact(result.DurabilityAfter == 0);
            UnitStatusPresenter.Refresh(result.TargetUnit);
        }

        /// <summary>命中与提前离场都要在模型销毁前解除本次订阅。</summary>
        private void ClearPendingHit()
        {
            if (_pendingHit is not { } hit) return;
            hit.attack.MarkerReached -= OnAttackMarker;
            _pendingHit = null;
        }

        private static Transform CreateHealthBarAnchor(Transform unitTransform)
        {
            var anchorObject = new GameObject("HealthBarAnchor");
            anchorObject.transform.SetParent(unitTransform, false);
            anchorObject.transform.localPosition = Vector3.up * 6f;
            anchorObject.transform.localScale = Vector3.one;
            return anchorObject.transform;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            // 交互状态随本场对象一并丢弃，释放时不再重画可能已经卸载的棋盘。
            if (InteractionController != null) InteractionController.AttackConfirmed -= PlayAttackResult;
            ClearPendingHit();
            _damageText?.Dispose();
            _damageSummary?.Dispose();
            _damageText = null;
            _damageSummary = null;
            foreach (var handle in _digitHandles) handle?.Dispose();
            if (_ownsDefaultStyles) UnityEngine.Object.Destroy(_damageStyles);
            else if (_damageStyles) GameModule.Resource.UnloadAsset(_damageStyles);
            _damageStyles = null;
            if (_captionFont) GameModule.Resource.UnloadAsset(_captionFont);
            _captionFont = null;
            InteractionController = null;
            _boardInputReader = null;
            CameraController?.Dispose();
            CameraController = null;
            _gridFocusIndicator?.Dispose();
            _rangeHighlighter?.Dispose();
            _gridFocusIndicator = null;
            _rangeHighlighter = null;
            if (_overlayMaterial) UnityEngine.Object.Destroy(_overlayMaterial);
            _overlayMaterial = null;
            if (UnitRoot != null)
            {
                // Destroy 延迟到帧末，先禁用整棵对象树，避免重建当帧残留 Collider 响应。
                UnitRoot.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(UnitRoot.gameObject);
            }

            UnitRoot = null;
            if (_upperBody) UnityEngine.Object.Destroy(_upperBody);
            if (_commonClips) GameModule.Resource.UnloadAsset(_commonClips);
            foreach (var library in _weaponLibraries.Values) GameModule.Resource.UnloadAsset(library);
            _weaponLibraries.Clear();
            _attackClips.Clear();
            _animations.Clear();
            _commonClips = null;
            BattleCamera = null;
            Coordinates = null;
            Level = null;
            UnitStatusPresenter = null;
            _combatUnitVisuals.Clear();
            _combatUnitColliders.Clear();
            _healthBarAnchors.Clear();
        }
    }
}
