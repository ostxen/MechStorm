using System;
using System.Collections.Generic;
using MechStorm.Battle.Units;
using MechStorm.Battle;
using MechStorm.Config;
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
        private readonly BoxCollider _boardCollider;
        private readonly Dictionary<CombatUnit, CombatUnitVisual> _combatUnitVisuals = new();
        private readonly Dictionary<Collider, CombatUnit> _combatUnitColliders = new();
        private readonly Dictionary<CombatUnit, Transform> _healthBarAnchors = new();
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
            try
            {
                CreateUnitViews(level.Units, cellSize);
                UnitStatusPresenter = new BattleUnitStatusPresenter(_healthBarAnchors, BattleCamera);
            }
            catch
            {
                Dispose();
                throw;
            }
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

        public void Tick(bool acceptInput)
        {
            if (!acceptInput) CancelPointerGesture();
            if (acceptInput && InteractionController.Tick(out _) != BattleInputAction.None)
            {
                UnitStatusPresenter.RefreshAll();
            }
            if (acceptInput)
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

        private void CreateUnitViews(IReadOnlyList<CombatUnit> combatUnits, float cellSize)
        {
            foreach (var combatUnit in combatUnits)
            {
                var unitObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
                unitObject.name = $"BattleUnit_{combatUnit.UnitId}_{combatUnit.Pilot.Name}";
                unitObject.transform.SetParent(UnitRoot, false);
                unitObject.transform.localScale = new Vector3(cellSize * 0.6f, cellSize, cellSize * 0.6f);

                var unitVisual = new CombatUnitVisual(unitObject.transform, Coordinates, unitObject.transform.localScale.y * 0.5f);
                unitVisual.RefreshPosition(combatUnit.Position);
                _combatUnitVisuals.Add(combatUnit, unitVisual);

                if (!unitObject.TryGetComponent<Collider>(out var unitCollider))
                {
                    throw new InvalidOperationException($"Combat unit {combatUnit.UnitId} requires a collider.");
                }

                _combatUnitColliders.Add(unitCollider, combatUnit);
                _healthBarAnchors.Add(combatUnit, CreateHealthBarAnchor(unitObject.transform));
            }
        }

        private static Transform CreateHealthBarAnchor(Transform unitTransform)
        {
            var anchorObject = new GameObject("HealthBarAnchor");
            anchorObject.transform.SetParent(unitTransform, false);
            anchorObject.transform.localPosition = Vector3.up * 0.8f;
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
