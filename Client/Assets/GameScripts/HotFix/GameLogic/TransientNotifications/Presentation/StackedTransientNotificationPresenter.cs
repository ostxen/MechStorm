using MechStorm.TransientNotifications.Core;
namespace MechStorm.TransientNotifications.Presentation
{
    /// <summary>行状态和视图同进同出，跳过整段寿命时无需创建控件。</summary>
    public sealed class TransientNotificationEntry<TContent, TView>
    {
        /// <summary>首帧绑定前保留的消息。</summary>
        internal TContent Content;
        /// <summary>首条标记来自入队时刻。</summary>
        internal bool First;
        /// <summary>只有到达最终显示帧才绑定。</summary>
        internal bool Bound;
        /// <summary>行移动不需要访问显示实例。</summary>
        internal TransientNotificationStackMotion Layout;
        /// <summary>已提交到窗口的实例。</summary>
        public TView View { get; internal set; }
    }

    /// <summary>按消息顺序重建目标位置，绑定和采样只发生在最终画面。</summary>
    public abstract class StackedTransientNotificationPresenter<TContent, TView> : TransientNotificationPresenter<TContent, TransientNotificationEntry<TContent, TView>>
    {
        /// <summary>上正下负。</summary>
        private readonly float _direction;
        /// <summary>默认行距。</summary>
        private readonly float _spacing;
        /// <summary>让位和补位用时。</summary>
        private readonly float _moveSeconds;
        /// <summary>同屏峰值内复用布局行，窗口独立管理实际控件。</summary>
        private readonly System.Collections.Generic.Stack<TransientNotificationEntry<TContent, TView>> _freeRows = new();

        /// <summary>布局时间与消息间隔分别配置。</summary>
        protected StackedTransientNotificationPresenter(int capacity, float interval, TransientNotificationStackDirection direction, float spacing, float moveSeconds,
            TransientNotificationOverflowPolicy overflow = TransientNotificationOverflowPolicy.Wait) : base(capacity, interval, overflow)
        {
            _direction = direction == TransientNotificationStackDirection.Up ? 1 : -1;
            _spacing = spacing;
            _moveSeconds = moveSeconds;
        }

        /// <summary>按消息提供行高，不要求跳帧期间创建控件。</summary>
        protected virtual float GetRowSpacing(TContent content) => _spacing;
        /// <summary>窗口提供显示实例。</summary>
        protected abstract TView AcquireView(TContent content, bool first);
        /// <summary>窗口收回已绑定实例。</summary>
        protected abstract void ReleaseView(TView view);
        /// <summary>将最终偏移和动画应用到实例。</summary>
        protected abstract void ApplyViewState(TView item, int index, float offset);

        /// <summary>分配行状态，不触碰实际 UI。</summary>
        protected sealed override TransientNotificationEntry<TContent, TView> BindEntry(TContent content, bool first)
        {
            var row = _freeRows.Count > 0 ? _freeRows.Pop() : new TransientNotificationEntry<TContent, TView>();
            row.Content = content;
            row.First = first;
            return row;
        }

        /// <summary>跳过的消息没有显示实例需要回收。</summary>
        protected sealed override void ReleaseEntry(TransientNotificationEntry<TContent, TView> row)
        {
            if (row.Bound) ReleaseView(row.View);
            row.Content = default;
            row.View = default;
            row.Bound = false;
            row.Layout = default;
            _freeRows.Push(row);
        }

        /// <summary>只在顺序变化时重新分配行距。</summary>
        protected sealed override void LayoutChanged(double time)
        {
            float target = 0;
            for (int i = Count - 1; i >= 0; i--)
            {
                var row = this[i];
                row.Layout.MoveTo(target, time, _moveSeconds);
                target += _direction * GetRowSpacing(row.Content);
            }
        }

        /// <summary>按入场顺序绑定，确保最后入场的消息位于上层。</summary>
        protected sealed override void Sample()
        {
            for (int i = 0; i < Count; i++)
            {
                var row = this[i];
                if (!row.Bound)
                {
                    row.View = AcquireView(row.Content, row.First);
                    row.Bound = true;
                }
                ApplyViewState(row.View, i, row.Layout.EvaluateOffset(Clock));
            }
        }
    }
}
