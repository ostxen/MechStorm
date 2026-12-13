using System;
using System.Linq;
using ActionSequenceEditor.Infrastructure;
using ActionSequenceEditor.Presentation;
using MechStorm.Presentation.Actions;
using MechStorm.Presentation.Units;
using ActionSequenceEditor.AnimationPreview;
using UnityEditor;
using UnityEngine;

namespace MechStorm.ActionSequence.Editor
{
    /// <summary>新建时从项目动画库同步长度，打开已有文档时保留作者裁剪。</summary>
    public sealed class MechActionPreset : ISequencePreset, ISequenceFrameSource
    {
        /// <summary>未打开模型预览时也按当前动作的源帧率定位。</summary>
        public FrameGrid? GetFrames(ActionSequenceEditor.Model.ActionSequence sequence, float time)
        {
            MechAnimationClip active = null;
            foreach (var track in sequence.AllTracks)
            {
                if (!(track is MechAnimationTrack) || !track.IsActive) continue;
                foreach (var item in track.Clips)
                    if (item is MechAnimationClip clip && clip.StartTime <= time && time <= clip.EndTime
                        && (active == null || active.StartTime < clip.StartTime)) active = clip;
            }
            if (active == null || !active.IsValid) return null;
            var source = MechAnimationCatalog.Current.Resolve(active.AnimationKey);
            if (!source) return null;
            return new FrameGrid(active.StartTime, Mathf.Min(active.Length, source.length), source.frameRate);
        }

        /// <summary>仅初始化机兵动作序列。</summary>
        public Type SequenceType => typeof(MechActionSequence);

        /// <summary>使用正式动作资源的实际时长。</summary>
        public void Initialize(ActionSequenceEditor.Model.ActionSequence sequence)
        {
            var clip = sequence.AllTracks.OfType<MechAnimationTrack>().Single().Clips.Single();
            clip.Length = MechActionPreview.Resolve(MechAnimationClip.Attack).length;
            sequence.UpdateMaxTime();
            sequence.RangeMax = sequence.Length;
        }
    }

    /// <summary>单个动画资源的预览副本，模型与挂件均由原生预览场景持有。</summary>
    public sealed class MechActionPreview : IDisposable
    {
        /// <summary>编辑模式的正式角色资源根目录。</summary>
        private const string Root = "Assets/AssetRaw/Actor/";
        /// <summary>隔离的模型及采样图。</summary>
        private readonly AnimationPreviewStage _preview;
        /// <summary>当前正在预览的业务键。</summary>
        public string Key { get; }
        /// <summary>动画的原始帧率。</summary>
        public float FrameRate { get; }
        /// <summary>动画源时长。</summary>
        public float Duration { get; }
        /// <summary>预览场景内的模型，非原始预制体。</summary>
        public Animator Animator => _preview.Animator;

        /// <summary>缺失或歧义键不能静默替换成另一姿势。</summary>
        internal static AnimationClip Resolve(string key)
        {
            var clip = MechAnimationCatalog.Current.Resolve(key);
            if (!clip) throw new InvalidOperationException($"无法预览动作：{key}，请检查动画库中是否存在重复键或缺失引用。");
            return clip;
        }

        /// <summary>预览所需的项目资源缺失时给出可定位的路径。</summary>
        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Root + path);
            return asset ? asset : throw new InvalidOperationException("缺少机兵预览资源：" + Root + path);
        }

        public MechActionPreview(string key) : this(key, "MechUnit_01", "自动") { }

        public MechActionPreview(string key, string model, string outfit)
        {
            Key = key;
            var clip = Resolve(key);
            Duration = clip.length;
            FrameRate = clip.frameRate;
            _preview = new AnimationPreviewStage(Model(model), clip, copy => Assemble(copy, key, outfit));
        }

        internal static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}Mechs/{name}.prefab");

        internal static void Assemble(Animator copy, string key, string outfit)
        {
            if (!copy.isHuman) throw new InvalidOperationException("机兵预览需要人形 Animator。");
            if (outfit == "自动") outfit = key.Split('.')[0];
            var accessory = outfit switch
            {
                "DualSword" => "Sword",
                "MachineGun" or "Shotgun" or "Sniper" => outfit,
                _ => null
            };
            var visual = accessory == null ? null : Load<GameObject>($"Weapons/MechWeapon_{accessory}_01.prefab");
            var poses = outfit == "DualSword" ? JsonUtility.FromJson<MechGripPoses>(Load<TextAsset>("Animations/MechGripPoses.json").text) : null;
            if (outfit == "DualSword") Attach(HumanBodyBones.LeftHand, "WeaponSocket_L", false);
            if (visual) Attach(HumanBodyBones.RightHand, "WeaponSocket_R", true);

            void Attach(HumanBodyBones bone, string socketName, bool right)
            {
                var socket = copy.GetBoneTransform(bone)?.Find(socketName);
                if (!socket) throw new InvalidOperationException("机兵预览缺少挂点：" + socketName);
                var instance = UnityEngine.Object.Instantiate(visual, socket, false);
                poses?.Apply(instance.transform, "DualSword.Idle", right);
            }
        }

        /// <summary>相邻片段交界处优先取后段首帧，孤立片段允许定位到末姿势。</summary>
        public static SequenceNodeSnapshot ActiveClip(SequenceViewSnapshot snapshot)
        {
            if (snapshot.Type != typeof(MechActionSequence)) return null;
            SequenceNodeSnapshot active = null;
            foreach (var clip in snapshot.Clips)
                if (clip.Type == typeof(MechAnimationClip) && snapshot.Time >= clip.Start && snapshot.Time <= clip.End
                    && (active == null || clip.Start > active.Start)) active = clip;
            return active;
        }

        /// <summary>不允许将裁剪片段的标记吸附到区间以外。</summary>
        private FrameGrid Grid(SequenceNodeSnapshot clip) => new FrameGrid(clip.Start, Mathf.Min(clip.Length, Duration), FrameRate);

        /// <summary>片段内最后的源帧。</summary>
        public int LastFrame(SequenceNodeSnapshot clip) => Grid(clip).Last;

        /// <summary>起点为第零帧，连续采样时显示最近的源帧。</summary>
        public int FrameAt(SequenceNodeSnapshot clip, float time) => Grid(clip).FrameAt(time);

        /// <summary>从整数源帧重新计算序列时间，不累加时间步长误差。</summary>
        public float TimeAt(SequenceNodeSnapshot clip, int frame)
            => Grid(clip).TimeAt(frame);

        /// <summary>按播放头连续采样，超出源动画时保持末姿势。</summary>
        public void Sample(SequenceNodeSnapshot clip, float time) => _preview.Seek(Mathf.Clamp(time - clip.Start, 0, Mathf.Min(Duration, clip.Length)));
        /// <summary>释放采样图和预览场景。</summary>
        public void Dispose() => _preview.Dispose();
    }
}
