using UnityEngine;

namespace MechStorm.Runtime
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class BattleMapView : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float _cellSize = 5f;
        public float CellSize => _cellSize;
        public BoxCollider BoardCollider => GetComponent<BoxCollider>();
    }
}
