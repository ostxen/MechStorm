
namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>按时间边界转发预览回调，所有权由预览会话管理。</summary>
    public interface IDirectableTimePointer
    {
        /// <summary>当前操作的目标对象。</summary>
        SequenceNodePreview target { get; }
        /// <summary>计算或读取时间的位置。</summary>
        float time { get; }
        /// <summary>检查正向跨越边界并通知预览。</summary>
        void TriggerForward(float currentTime, float previousTime);
        /// <summary>检查反向跨越边界并通知预览。</summary>
        void TriggerBackward(float currentTime, float previousTime);
        /// <summary>按当前输入推进状态。</summary>
        void Update(float currentTime, float previousTime);
    }

    /// <summary>起点维护进入状态，回调之间重验会话是否仍拥有实例。</summary>
    public struct StartTimePointer : IDirectableTimePointer
    {
        /// <summary>该边界是否已被触发。</summary>
        private bool triggered;
        /// <summary>上次更新时的目标起始时间。</summary>
        private float lastTargetStartTime;
        /// <summary>判断目标当前是否启用。</summary>
        private readonly System.Func<bool> active;
        /// <summary>当前操作的目标对象。</summary>
        public SequenceNodePreview target { get; private set; }
        /// <summary>计算或读取时间的位置。</summary>
        float IDirectableTimePointer.time => target.directable.StartTime;

        /// <summary>用当前操作的目标对象和判断目标当前是否启用初始化 StartTimePointer。</summary>
        public StartTimePointer(SequenceNodePreview target, System.Func<bool> active = null)
        {
            this.target = target;
            this.active = active;
            triggered = false;
            lastTargetStartTime = target.directable.StartTime;
        }

        /// <summary>检查正向跨越边界并通知预览。</summary>
        void IDirectableTimePointer.TriggerForward(float currentTime, float previousTime)
        {
            if (!target.directable.IsActive) return;
            if (currentTime >= target.directable.StartTime)
            {
                if (!triggered)
                {
                    triggered = true;
                    target.Enter();
                    if (active != null && !active()) return;
                    target.Update(target.directable.ToLocalTime(currentTime), 0);
                }
            }
        }

        /// <summary>按当前输入推进状态。</summary>
        void IDirectableTimePointer.Update(float currentTime, float previousTime)
        {
            if (!target.directable.IsActive) return;
            if (currentTime >= target.directable.StartTime && currentTime < target.directable.EndTime &&
                currentTime > 0)
            {
                var deltaMoveClip = target.directable.StartTime - lastTargetStartTime;
                var localCurrentTime = target.directable.ToLocalTime(currentTime);
                var localPreviousTime = target.directable.ToLocalTime(previousTime + deltaMoveClip);

                target.Update(localCurrentTime, localPreviousTime);
                // 更新回调也可能释放预览并清空目标，失效后不再读取作者对象。
                if (active != null && !active()) return;
                lastTargetStartTime = target.directable.StartTime;
            }
        }

        /// <summary>检查反向跨越边界并通知预览。</summary>
        void IDirectableTimePointer.TriggerBackward(float currentTime, float previousTime)
        {
            if (!target.directable.IsActive) return;
            if (currentTime < target.directable.StartTime || currentTime <= 0)
            {
                if (triggered)
                {
                    triggered = false;
                    target.Update(0, target.directable.ToLocalTime(previousTime));
                    if (active != null && !active()) return;
                    target.Reverse();
                }
            }
        }
    }

    /// <summary>终点负责退出和反向进入，不能继续调用已被同步释放的实例。</summary>
    public struct EndTimePointer : IDirectableTimePointer
    {
        /// <summary>该边界是否已被触发。</summary>
        private bool triggered;
        /// <summary>判断目标当前是否启用。</summary>
        private readonly System.Func<bool> active;
        /// <summary>当前操作的目标对象。</summary>
        public SequenceNodePreview target { get; private set; }
        /// <summary>计算或读取时间的位置。</summary>
        float IDirectableTimePointer.time => target.directable.EndTime;

        /// <summary>用当前操作的目标对象和判断目标当前是否启用初始化 EndTimePointer。</summary>
        public EndTimePointer(SequenceNodePreview target, System.Func<bool> active = null)
        {
            this.target = target;
            this.active = active;
            triggered = false;
        }

        /// <summary>检查正向跨越边界并通知预览。</summary>
        void IDirectableTimePointer.TriggerForward(float currentTime, float previousTime)
        {
            if (!target.directable.IsActive) return;
            if (currentTime >= target.directable.EndTime)
            {
                if (!triggered)
                {
                    triggered = true;
                    target.Update(target.directable.GetLength(), target.directable.ToLocalTime(previousTime));
                    if (active != null && !active()) return;
                    target.Exit();
                }
            }
        }


        /// <summary>按当前输入推进状态。</summary>
        void IDirectableTimePointer.Update(float currentTime, float previousTime)
        {
            
        }


        /// <summary>检查反向跨越边界并通知预览。</summary>
        void IDirectableTimePointer.TriggerBackward(float currentTime, float previousTime)
        {
            if (!target.directable.IsActive) return;
            if (currentTime < target.directable.EndTime || currentTime <= 0)
            {
                if (triggered)
                {
                    triggered = false;
                    target.ReverseEnter();
                    if (active != null && !active()) return;
                    target.Update(target.directable.ToLocalTime(currentTime), target.directable.GetLength());
                }
            }
        }
    }
}