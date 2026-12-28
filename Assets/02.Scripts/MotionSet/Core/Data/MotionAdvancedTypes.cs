using System;
using UnityEngine;

namespace UPlayGround.Animation
{
    public enum MotionSectionEndPolicy
    {
        Continue,
        Stop,
        Hold,
        LoopSelf,
    }

    public enum MotionSetEndReason
    {
        Completed,
        Interrupted,
        Stopped,
        Invalidated,
    }

    public enum MotionInterruptionPolicy
    {
        Allow,
        InterruptSameGroup,
        RejectWhilePlaying,
    }

    public enum MotionMarkerKind
    {
        Generic,
        Anticipation,
        Impact,
        Recovery,
        CancelOpen,
        CancelClose,
        LeftFoot,
        RightFoot,
    }

    public enum MotionCurveChannel
    {
        PlaybackRate,
        LayerWeight,
        WarpTranslationWeight,
        WarpRotationWeight,
        CameraWeight,
        VfxIntensity,
        TimeStretch,
        TravelProgress,
        SheatheWeight,
        SheathTravel,
    }

    public enum MotionSyncRole
    {
        CanLead,
        Leader,
        Follower,
    }

    public enum MotionSyncFallback
    {
        None,
        NormalizedTime,
    }

    [Serializable]
    public sealed class MotionSection
    {
        public string id;
        public string displayName = "Section";
        [Min(0f)] public float startTime;
        public string defaultNextId;
        public MotionSectionEndPolicy endPolicy = MotionSectionEndPolicy.Continue;
    }

    [Serializable]
    public sealed class MotionMarker
    {
        public string id;
        public string displayName = "Marker";
        [Range(0f, 1f)] public float normalizedTime;
        public MotionMarkerKind kind;
    }

    [Serializable]
    public sealed class MotionCurveTrack
    {
        public string id;
        public string displayName = "Curve";
        public MotionCurveChannel channel;
        public string targetId;
        public bool enabled = true;
        public AnimationCurve curve = AnimationCurve.Linear(0f, 1f, 1f, 1f);
        [Tooltip("재생 배속을 다음 키 직전까지 유지합니다. 한 프레임 안에서 바뀌는 배속도 반영합니다.")]
        public bool steppedRate;

        // 키 사이의 속도가 일정하므로 구간 경계까지 쓴 시간만 빼고 다음 속도로 남은 시간을 보낸다.
        // curve.keys는 배열을 복사하므로 재생 중에는 인덱서로만 접근한다.
        public float PlaybackRate(float normalizedTime, float normalizedDelta)
        {
            if (!steppedRate || !enabled || curve == null || curve.length == 0)
                return Evaluate(normalizedTime);

            int count = curve.length;
            int index = 0;
            while (index + 1 < count && curve[index + 1].time <= normalizedTime)
                index++;

            float rate = Mathf.Max(0f, curve[index].value);
            if (normalizedDelta <= 0f || index + 1 == count || rate == 0f) return rate;
            float position = normalizedTime;
            float remaining = normalizedDelta;
            for (; index + 1 < count; index++)
            {
                Keyframe next = curve[index + 1];
                float span = next.time - position;
                if (span >= remaining * rate) break;
                remaining -= span / rate;
                position = next.time;
                rate = Mathf.Max(0f, next.value);
                if (rate == 0f) break;
            }
            return (position - normalizedTime + remaining * rate) / normalizedDelta;
        }

        public float Evaluate(float normalizedTime, float fallback = 1f)
        {
            return enabled && curve != null
                ? curve.Evaluate(Mathf.Clamp01(normalizedTime))
                : fallback;
        }
    }

    [Serializable]
    public sealed class MotionSyncSettings
    {
        public string groupId;
        public MotionSyncRole role = MotionSyncRole.CanLead;
        public MotionSyncFallback fallback = MotionSyncFallback.NormalizedTime;
        public bool triggerFollowerEvents;
    }

    [Serializable]
    public sealed class MotionTimeStretchSettings
    {
        public bool enabled;
        public bool protectImpact = true;
        [Min(0f)] public float protectionBefore = 0.03f;
        [Min(0f)] public float protectionAfter = 0.05f;
        [Min(0.01f)] public float minimumRate = 0.1f;
        [Min(0.01f)] public float maximumRate = 4f;
    }

    [Serializable]
    public readonly struct MotionSectionRange
    {
        public readonly MotionSection section;
        public readonly float startTime;
        public readonly float endTime;

        public MotionSectionRange(MotionSection section, float startTime, float endTime)
        {
            this.section = section;
            this.startTime = startTime;
            this.endTime = endTime;
        }

        public float Duration => Mathf.Max(0f, endTime - startTime);
        public bool Contains(float time) => time >= startTime && time < endTime;
    }

    public readonly struct MotionPlaybackRequest
    {
        public readonly MotionSetAsset asset;
        public readonly string startSectionId;
        public readonly float playRate;
        public readonly float? blendInOverride;

        public MotionPlaybackRequest(
            MotionSetAsset asset,
            string startSectionId = null,
            float playRate = 1f,
            float? blendInOverride = null)
        {
            this.asset = asset;
            this.startSectionId = startSectionId;
            this.playRate = playRate > 0f ? playRate : 1f;
            this.blendInOverride = blendInOverride;
        }
    }
}
