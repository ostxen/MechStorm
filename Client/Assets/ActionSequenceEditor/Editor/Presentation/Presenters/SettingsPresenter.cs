using System;
using ActionSequenceEditor.Application;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>协调一个偏好视图的草稿、提交和取消。</summary>
    public sealed class SettingsPresenter : IDisposable
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SettingsSession session;
        /// <summary>接收状态并展示结果的视图。</summary>
        private readonly ISettingsView view;
        /// <summary>尚未正式提交的编辑内容。</summary>
        private EditorSettings draft;
        /// <summary>开始编辑时用于对照的原值。</summary>
        private EditorSettings baseline;
        /// <summary>是否已释放此实例。</summary>
        private bool disposed;

        /// <summary>用当前编辑的序列会话和接收状态并展示结果的视图初始化 SettingsPresenter。</summary>
        public SettingsPresenter(SettingsSession session, ISettingsView view)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            view.Render(session.Current);
            session.Changed += OnChanged;
        }

        /// <summary>显示尚未提交的修改。</summary>
        public void Preview(EditorSettings candidate)
        {
            ThrowIfDisposed();
            if (candidate == null) throw new ArgumentNullException(nameof(candidate));
            baseline ??= session.Current;
            draft = candidate;
            view.ShowError(null); view.Render(draft);
        }

        /// <summary>即时控件仍经过草稿与同一提交边界，校验或落盘失败只反馈给当前视图。</summary>
        public SettingsResult Change(TimeStepMode? timeStepMode = null, float? snapIntervalSeconds = null, int? frameRate = null,
            bool? magnetSnapping = null, bool? scrollWheelZooms = null, int? autoSaveIntervalSeconds = null, string defaultSaveDirectory = null)
        {
            ThrowIfDisposed();
            EditorSettings candidate;
            try
            {
                var current = draft ?? session.Current;
                var nextMode = timeStepMode ?? current.TimeStepMode;
                var modeChanged = nextMode != current.TimeStepMode;
                var frameRateValue = frameRate ?? (modeChanged ? nextMode == TimeStepMode.Frames ? 30 : 10 : current.FrameRate);
                var snapIntervalSecondsValue = snapIntervalSeconds ?? (frameRate.HasValue || modeChanged ? 1f / frameRateValue : current.SnapInterval);
                candidate = new EditorSettings(nextMode, snapIntervalSecondsValue, frameRateValue, magnetSnapping ?? current.MagnetSnapping,
                    scrollWheelZooms ?? current.ScrollWheelZooms, autoSaveIntervalSeconds ?? current.AutoSaveIntervalSeconds, defaultSaveDirectory ?? current.DefaultSaveDirectory);
            }
            catch (ArgumentException error) { view.ShowError(error.Message); return SettingsResult.Failure(error.Message); }
            Preview(candidate);
            return Apply();
        }

        /// <summary>陈旧草稿不能覆盖另一窗口已经提交的偏好。</summary>
        public SettingsResult Apply()
        {
            ThrowIfDisposed();
            if (draft == null) return SettingsResult.Success(false);
            if (!baseline.Equals(session.Current))
            {
                Cancel();
                const string conflict = "偏好已由其他窗口修改，请重新编辑。";
                view.ShowError(conflict);
                return SettingsResult.Failure(conflict);
            }
            var result = session.Commit(draft);
            if (result.Succeeded) { draft = baseline = null; view.ShowError(result.Warning); view.Render(session.Current); }
            else view.ShowError(result.Error);
            return result;
        }

        /// <summary>放弃未提交的操作。</summary>
        public void Cancel()
        {
            ThrowIfDisposed();
            draft = baseline = null; view.ShowError(null); view.Render(session.Current);
        }

        /// <summary>接收状态变更并更新视图。</summary>
        private void OnChanged()
        {
            if (draft == null) view.Render(session.Current);
        }

        /// <summary>防止已释放的实例继续接受操作。</summary>
        private void ThrowIfDisposed()
        {
            if (disposed) throw new ObjectDisposedException(nameof(SettingsPresenter));
        }

        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            session.Changed -= OnChanged;
            draft = baseline = null;
        }
    }
}
