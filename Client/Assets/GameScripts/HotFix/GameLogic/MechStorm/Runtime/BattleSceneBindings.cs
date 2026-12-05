using System;
using MechStorm.Presentation.Board;
using MechStorm.Presentation.Cameras;
using UnityEngine;

namespace MechStorm.Runtime
{
    /// <summary>
    /// 保存战斗场景的依赖，不自行创建或更新战斗。启动与释放由 ProcedureBattle 控制。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleSceneBindings : MonoBehaviour
    {
        [SerializeField] private Transform _mapRoot;
        [SerializeField] private Camera _camera;
        [SerializeField] private Transform _unitParent;
        [SerializeField] private Color _gridFocusColor = new Color(1f, 0.85f, 0.1f);
        [SerializeField] private LayerMask _battleInputLayerMask = Physics.DefaultRaycastLayers;
        [SerializeField] private BattleCameraSettings _cameraSettings = new();

        [SerializeField] private BattleGridOverlayStyle _gridOverlayStyle;
        public BattleGridOverlayStyle GridOverlayStyle => _gridOverlayStyle;

        public Transform MapRoot => _mapRoot;
        public Camera BattleCamera => _camera;
        public Transform UnitParent => _unitParent;
        public Color GridFocusColor => _gridFocusColor;
        public int BattleInputLayerMask => _battleInputLayerMask.value;
        public BattleCameraSettings CameraSettings => _cameraSettings;

        public void Validate()
        {
            if (!_gridOverlayStyle) throw new InvalidOperationException("BattleSceneBindings 缺少 BattleGridOverlayStyle 样式引用。");
            if (_mapRoot == null || _camera == null || _unitParent == null)
            {
                throw new InvalidOperationException(
                    "BattleSceneBindings 缺少地面、相机或单位父节点，请先完成场景绑定。");
            }
        }
    }
}
