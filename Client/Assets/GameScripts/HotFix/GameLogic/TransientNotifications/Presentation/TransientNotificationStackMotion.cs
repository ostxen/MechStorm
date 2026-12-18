using System;

namespace MechStorm.TransientNotifications.Presentation
{
    /// <summary>旧消息相对最新消息的方向。</summary>
    public enum TransientNotificationStackDirection { Up, Down }

    /// <summary>单条的纵向运动，只接收目标距离和时间，不引用任何视图。</summary>
    public struct TransientNotificationStackMotion
    {
        /// <summary>中途改向时保留当时位置。</summary>
        private float _from, _to;
        /// <summary>本段起点及移动秒数。</summary>
        private double _start, _seconds;

        /// <summary>目标不变时不重启动画，避免删除最旧行影响其他行。</summary>
        public void MoveTo(float offset, double time, float seconds)
        {
            if (offset == _to) return;
            _from = EvaluateOffset(time);
            _to = offset;
            _start = time;
            _seconds = seconds;
        }

        /// <summary>三次平滑插值，零时长直接到位。</summary>
        public readonly float EvaluateOffset(double time)
        {
            if (_seconds <= 0) return _to;
            float t = (float)Math.Clamp((time - _start) / _seconds, 0, 1);
            return _from + (_to - _from) * (t * t * (3 - 2 * t));
        }
    }
}
