using UnityEngine;
using UPlayGround.Data.Enemy;

namespace UPlayGround.Components
{
    /// <summary>
    /// 적 하나가 쌓는 낌새. 차오르고 가라앉는 값과 살피기 단계만 맡고, 보고 듣는 판정은 EnemyDetection이 한다.
    /// </summary>
    public sealed class EnemyNotice
    {
        // 확신할 조건이 없으면 가득 차기 직전에서 멈춘다.
        private const float UnconfirmedLimit = 0.95f;

        private float _quietSeconds;

        /// <summary>0~1. 1이 되면 표적으로 삼는다.</summary>
        public float Amount { get; private set; }
        /// <summary>돌아보거나 살피러 가는 중인지 여부.</summary>
        public bool IsInvestigating { get; private set; }
        /// <summary>돌아보는 데 그치지 않고 가까이 가서 살피는지 여부.</summary>
        public bool WantsApproach { get; private set; }
        /// <summary>마지막으로 낌새를 챈 자리.</summary>
        public Vector3 Focus { get; private set; }

        /// <summary>낌새를 한 번 갱신하고, 확신해서 표적으로 삼을 때 true를 반환한다.</summary>
        public bool Step(EnemyNoticeProfileSO profile, float deltaTime, float gainPerSecond, Vector3 focus, bool canConfirm)
        {
            if (gainPerSecond > 0f)
            {
                _quietSeconds = 0f;
                Focus = focus;
                float limit = canConfirm ? 1f : Mathf.Max(UnconfirmedLimit, Amount);
                Amount = Mathf.Min(limit, Amount + gainPerSecond * deltaTime);
            }
            else
            {
                _quietSeconds += deltaTime;
                // 살피러 가는 동안에는 도착하기 전에 흥미를 잃지 않게 한다.
                float floor = WantsApproach && _quietSeconds < profile.searchSeconds
                    ? Mathf.Min(Amount, profile.lookAmount) : 0f;
                Amount = Mathf.Max(floor, Amount - profile.decayPerSecond * deltaTime);
            }

            if (Amount >= profile.lookAmount) IsInvestigating = true;
            if (Amount >= profile.approachAmount) WantsApproach = true;
            // 경계에서 돌아봤다 말았다 하지 않도록 절반까지 가라앉아야 그만둔다.
            if (Amount < profile.lookAmount * 0.5f) IsInvestigating = WantsApproach = false;
            return canConfirm && Amount >= 1f;
        }

        /// <summary>표적을 놓친 직후의 남은 낌새로 되돌린다.</summary>
        public void Remain(EnemyNoticeProfileSO profile, Vector3 focus)
        {
            Reset();
            Amount = profile.remainAfterLost;
            Focus = focus;
            IsInvestigating = Amount >= profile.lookAmount;
        }

        /// <summary>낌새를 모두 지운다.</summary>
        public void Reset()
        {
            Amount = _quietSeconds = 0f;
            IsInvestigating = WantsApproach = false;
        }
    }
}
