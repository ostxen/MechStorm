namespace ActionSequenceEditor
{
    /// <summary>为业务预览提供明确类型的目标访问。</summary>
    public abstract class SequenceNodePreview<T> : SequenceNodePreview where T : IDirectable
    {
        /// <summary>当前操作关联的目标。</summary>
        public T Target => (T)directable;
    }

    /// <summary>定义预览回调与释放契约，调用顺序由预览会话管理。</summary>
    public abstract class SequenceNodePreview
    {
        /// <summary>与预览绑定的序列节点。</summary>
        public IDirectable directable;

        /// <summary>绑定要预览或编辑的目标。</summary>
        public void SetTarget(IDirectable t)
        {
            directable = t;
        }

        /// <summary>正向经过节点起点时进入预览。</summary>
        public virtual void Enter()
        {
        }

        /// <summary>正向离开节点时退出预览。</summary>
        public virtual void Exit()
        {
        }

        /// <summary>反向经过节点终点时进入预览。</summary>
        public virtual void ReverseEnter()
        {
        }

        /// <summary>反向越过起点时撤回预览效果。</summary>
        public virtual void Reverse()
        {
        }

        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public virtual void Dispose()
        {
            Reverse();
        }


        /// <summary>按当前输入推进状态。</summary>
        public abstract void Update(float time, float previousTime);
    }
}