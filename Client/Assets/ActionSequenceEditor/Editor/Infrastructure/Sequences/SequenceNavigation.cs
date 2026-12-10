using System;
using ActionSequenceEditor.Presentation;
using UnityEditor;
using UnityEngine;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>Unity来源身份和资源加载留在边界；Presenter决定何时执行切换。</summary>
    public sealed class SequenceNavigation : ISequenceNavigation
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly Application.SequenceSession session;
        /// <summary>处理文档打开、保存和切换的服务。</summary>
        private readonly Application.SequenceLifecycle lifecycle;
        /// <summary>序列文档的读写入口。</summary>
        private readonly SequenceFileRepository repository;
        /// <summary>控制预览播放的入口。</summary>
        private readonly Application.SequencePlayback playback;
        /// <summary>当前打开的来源资源。</summary>
        private TextAsset source;
        /// <summary>当前文档的来源资源。</summary>
        public TextAsset Source => string.IsNullOrEmpty(session.Path) ? source : repository.Load(session.Path);
        /// <summary>用当前编辑的序列会话和处理文档打开、保存和切换的服务初始化 SequenceNavigation。</summary>
        public SequenceNavigation(Application.SequenceSession session, Application.SequenceLifecycle lifecycle,
            SequenceFileRepository repository, Application.SequencePlayback playback)
        { this.session = session; this.lifecycle = lifecycle; this.repository = repository; this.playback = playback; }
        /// <summary>打开用户选中的序列资源。</summary>
        public bool OpenPicked(object value, Func<bool> confirmSwitch)
        {
            if (value is not TextAsset candidate) throw new InvalidOperationException(EditorText.InvalidSequence);
            Application.SequenceOpenData data;
            // 先验证候选，再询问是否切换；无效 JSON 不应打断当前编辑。
            try { data = repository.ReadSource(candidate); }
            catch (System.IO.InvalidDataException error) { throw new System.IO.InvalidDataException(EditorText.InvalidSequence + " " + error.Message, error); }
            if (!ReferenceEquals(candidate, Source))
            {
                if (!confirmSwitch()) return false;
                Switch(data, candidate);
            }
            if (!string.IsNullOrEmpty(data.Path)) SequenceFileRepository.RegisterFile(candidate);
            return true;
        }
        /// <summary>在不同文档之间切换。</summary>
        private void Switch(Application.SequenceOpenData data, TextAsset candidate)
        {
            var result = lifecycle.Open(data);
            if (!result.Succeeded) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(result.Exception).Throw();
            source = candidate;
            playback.Stop(false);
        }
        /// <summary>从指定路径打开并校验序列。</summary>
        public void OpenPath(string path)
        {
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (source == null) throw new InvalidOperationException("Unity 未返回已创建的文档资源。");
            Switch(repository.ReadSource(source), source);
        }
        /// <summary>关闭当前文档或窗口。</summary>
        public void Close() => Switch(null, null);
    }
}
