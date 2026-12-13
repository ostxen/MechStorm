using System;

namespace TEngine.Extensions.PlayableAnimation
{
    /// <summary>区分大小写的稳定动作标识，独立于资源名和播放层。</summary>
    public readonly struct AnimationId : IEquatable<AnimationId>
    {
        public string Value { get; }
        public bool IsValid => !string.IsNullOrWhiteSpace(Value);

        public AnimationId(string value) => Value = value;

        public bool Equals(AnimationId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is AnimationId other && Equals(other);
        public override int GetHashCode() => Value?.GetHashCode() ?? 0;
        public override string ToString() => Value ?? string.Empty;
        public static bool operator ==(AnimationId left, AnimationId right) => left.Equals(right);
        public static bool operator !=(AnimationId left, AnimationId right) => !left.Equals(right);
    }
}
