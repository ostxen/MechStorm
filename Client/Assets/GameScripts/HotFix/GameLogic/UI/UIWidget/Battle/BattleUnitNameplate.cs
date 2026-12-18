using MechStorm.Battle.Units;
using MechStorm.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameLogic
{
    /// <summary>单台机兵的常驻头顶铭牌。</summary>
    public sealed class BattleUnitNameplate : UIWidget
    {
        /// <summary>机兵编号底板，初始颜色为我方色。</summary>
        private Image _badge;
        /// <summary>单位编号。</summary>
        private TextMeshProUGUI _id;
        /// <summary>当前阵营的行动完成标志。</summary>
        private GameObject _ended;
        /// <summary>躯干耐久填充。</summary>
        private Image _bodyFill;
        /// <summary>其他部位合计，与躯干段相邻。</summary>
        private Image _partsFill;
        /// <summary>可移除的调试读数，默认关闭。</summary>
        private TextMeshProUGUI _debugValue;
        /// <summary>行动点分段。</summary>
        private SegmentedSlider _ap;
        /// <summary>敌方色。</summary>
        private static readonly Color _enemyColor = new Color32(255, 93, 83, 255);
        /// <summary>中立色。</summary>
        private static readonly Color _neutralColor = new Color32(206, 213, 220, 255);
        /// <summary>敌方其他部位的填充色。</summary>
        private static readonly Color _enemyPartsColor = new Color32(168, 61, 66, 255);
        /// <summary>中立单位其他部位的填充色。</summary>
        private static readonly Color _neutralPartsColor = new Color32(131, 141, 154, 255);
        /// <summary>行动后的编号底色。</summary>
        private static readonly Color _endedColor = Color.gray;
        /// <summary>行动标记解除时恢复此颜色。</summary>
        private Color _badgeColor;
        /// <summary>以展示耐久决定显隐，避免致死攻击起手时提前消失。</summary>
        private bool _destroyed;

        /// <summary>框架每个实例只绑定一次，调试节点允许从预制体移除。</summary>
        protected override void BindMemberProperty()
        {
            _badge = FindChildComponent<Image>("Badge");
            _id = FindChildComponent<TextMeshProUGUI>("Badge/UnitId");
            _ended = FindChild("End").gameObject;
            _bodyFill = FindChildComponent<Image>("Durability/BodyFill");
            _partsFill = FindChildComponent<Image>("Durability/PartsFill");
            _debugValue = FindChildComponent<TextMeshProUGUI>("Durability/DebugValue");
            _ap = FindChildComponent<SegmentedSlider>("AP");
        }

        /// <summary>每台机兵独占一个实例，保留预制体的我方配色。</summary>
        public void Bind(int id, CombatFaction faction)
        {
            gameObject.name = $"Nameplate_{id}";
            _id.text = id.ToString("D2");
            if (faction != CombatFaction.TeamA)
            {
                bool enemy = faction == CombatFaction.TeamB;
                _bodyFill.color = _badge.color = enemy ? _enemyColor : _neutralColor;
                _partsFill.color = enemy ? _enemyPartsColor : _neutralPartsColor;
            }
            _badgeColor = _badge.color;
        }

        /// <summary>左右臂与双腿合为右段；两段都相对固定的整机上限计算。</summary>
        public void RefreshValue(int body, int maxBody, int parts, int maxParts)
        {
            body = Mathf.Clamp(body, 0, maxBody);
            parts = Mathf.Clamp(parts, 0, maxParts);
            long maximum = (long)maxBody + maxParts;
            long current = (long)body + parts;
            float boundary = maximum > 0 ? (float)body / maximum : 0f;
            float end = maximum > 0 ? (float)current / maximum : 0f;
            _bodyFill.rectTransform.anchorMax = new Vector2(boundary, 1f);
            _partsFill.rectTransform.anchorMin = new Vector2(boundary, 0f);
            _partsFill.rectTransform.anchorMax = new Vector2(end, 1f);
            if (_debugValue && _debugValue.gameObject.activeSelf) _debugValue.text = $"{current}/{maximum}";
            _destroyed = body == 0;
            if (_destroyed) Visible = false;
        }

        /// <summary>已行动与剩余 AP 相互独立。</summary>
        public void RefreshActionPoint(int current, int maximum, bool ended)
        {
            _ap.SetValue(current, maximum);
            _badge.color = ended ? _endedColor : _badgeColor;
            _ended.SetActive(ended);
        }

        /// <summary>场景相机决定落点，界面相机转换到画布局部坐标。</summary>
        public void Project(Vector3 world, Camera battleCamera, Camera uiCamera, float scale)
        {
            if (_destroyed) return;
            var point = battleCamera.WorldToScreenPoint(world);
            bool visible = point.z >= battleCamera.nearClipPlane && point.z <= battleCamera.farClipPlane && battleCamera.pixelRect.Contains(point);
            if (Visible != visible) Visible = visible;
            if (!visible) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rectTransform.parent, point, uiCamera, out var local);
            rectTransform.anchoredPosition = local;
            rectTransform.localScale = Vector3.one * scale;
        }
    }
}
