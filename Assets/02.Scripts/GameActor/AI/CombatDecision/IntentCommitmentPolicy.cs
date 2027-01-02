using UPlayGround.Data.Enemy;
using UPlayGround.Data.EnumType;
using UPlayGround.Group;
using UnityEngine;

namespace UPlayGround.AI.CombatDecision
{
    /// <summary>의도를 고른 순간의 상황.</summary>
    public readonly struct IntentCommitment
    {
        public IntentCommitment(
            CombatIntent intent, float startedAt, float minimumUntil, float until,
            bool hadOpening, bool wasReady, int targetId, GroupMorale morale)
        {
            Intent = intent;
            StartedAt = startedAt;
            MinimumUntil = minimumUntil;
            Until = until;
            HadOpening = hadOpening;
            WasReady = wasReady;
            TargetId = targetId;
            Morale = morale;
        }

        public CombatIntent Intent { get; }
        public float StartedAt { get; }
        public float MinimumUntil { get; }
        public float Until { get; }
        public bool HadOpening { get; }
        public bool WasReady { get; }
        public int TargetId { get; }
        public GroupMorale Morale { get; }
    }

    /// <summary>판단 시점의 상황.</summary>
    public struct IntentCommitmentInput
    {
        public float Now;
        public float Score;
        public float LastHitTime;
        public float LastActionTime;
        public bool IsPoiseBroken;
        public bool HasOpening;
        public bool IsReady;
        public int TargetId;
        public GroupMorale Morale;
    }

    /// <summary>한 번 고른 의도를 언제까지 지킬지 정한다. 매 판단마다 다시 뽑아 몸짓이 갈팡질팡하지 않게 한다.</summary>
    public static class IntentCommitmentPolicy
    {
        private const float DeadIntentScore = 0.01f;

        public static bool CanKeep(in IntentCommitment commitment, in IntentCommitmentInput input)
        {
            if (input.Now >= commitment.Until) return false;
            // 맞았거나, 자세가 무너졌거나, 상대나 사기가 바뀌었거나, 이미 행동으로 옮겼으면 새로 판단한다.
            if (input.LastHitTime > commitment.StartedAt
                || input.LastActionTime > commitment.StartedAt
                || input.IsPoiseBroken
                || input.TargetId != commitment.TargetId
                || input.Morale != commitment.Morale
                || input.Score <= DeadIntentScore)
                return false;
            if (input.Now < commitment.MinimumUntil) return true;

            bool openingAppeared = input.HasOpening && !commitment.HadOpening;
            bool becameReady = input.IsReady && !commitment.WasReady;
            return !openingAppeared && !(becameReady && !IsOffensive(commitment.Intent));
        }

        public static bool IsOffensive(CombatIntent intent)
            => intent is CombatIntent.Attack or CombatIntent.Punish or CombatIntent.Counter;

        /// <summary>점수를 추첨 무게로 바꾼다. 선명도가 1이면 점수 그대로다.</summary>
        public static float ToWeight(float score, float sharpness)
            => Mathf.Max(0.01f, Mathf.Approximately(sharpness, 1f) ? score : Mathf.Pow(Mathf.Max(0f, score), sharpness));
    }
}
