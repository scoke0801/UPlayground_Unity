using System.Collections.Generic;
using UnityEngine;

namespace UPlayGround.Data.Party
{
    /// <summary>
    /// 레벨업에 필요한 경험치(EXP) 곡선.
    /// 여러 캐릭터가 한 곡선을 공유할 수 있으며, 필요 시 캐릭터별로 분리한다.
    /// PartyMemberGrowthSO.levelCurve로 참조된다.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelCurve_", menuName = "UPlayGround/파티/Level Curve")]
    public class LevelCurveSO : ScriptableObject
    {
        [Header("공식 기반 (explicitTable이 비어 있을 때 사용)")]
        [Tooltip("required(L) = round(baseExp * pow(L, exponent))")]
        [Min(1)] public int baseExp = 100;

        [Min(1f)] public float exponent = 1.5f;

        [Header("명시 테이블 (공식과 택1)")]
        [Tooltip("인덱스 i = 레벨 (i+1) → (i+2) 로 가는 데 필요한 경험치. 비어 있으면 공식 사용.")]
        public List<int> explicitTable = new();

        [Header("처치 경험치 레벨 차 보정")]
        [Tooltip("몬스터가 받는 캐릭터보다 1레벨 높을 때마다 더하는 비율. 낮으면 같은 비율로 뺀다. 0이면 보정 없음.")]
        [Min(0f)] public float levelGapExpStep = 0.1f;

        [Tooltip("보정 배율 하한. 훨씬 낮은 몬스터를 반복 사냥할 때의 최소 효율.")]
        [Min(0f)] public float minLevelGapExpMultiplier = 0.3f;

        [Tooltip("보정 배율 상한. 늦게 합류했거나 벤치에 있던 캐릭터가 따라잡는 최대 속도.")]
        [Min(0f)] public float maxLevelGapExpMultiplier = 2f;

        [Tooltip("파티 최고 레벨보다 이 레벨 수를 넘게 높은 몬스터는 '파티 최고 레벨 + 이 값' 몬스터의 경험치로 본다. " +
                 "몬스터 체력이 레벨에 거의 비례하지 않아 고레벨 지역 돌진·재생성 레벨 상승 사냥이 과도한 경험치를 주는 것을 막는다. " +
                 "기준이 파티 최고 레벨이라 낮은 벤치·후발 동료의 따라잡기는 유지된다. 음수면 제한 없음.")]
        public int maxBonusLevelGap = 3;

        /// <summary>파티 최고 레벨을 따로 모를 때(단독 계산) 캐릭터 레벨을 기준으로 쓴다.</summary>
        public float GetLevelGapMultiplier(int sourceLevel, int memberLevel)
            => GetLevelGapMultiplier(sourceLevel, memberLevel, memberLevel);

        /// <summary>
        /// 처치 경험치 배율. 몬스터 레벨을 파티 최고 레벨 + maxBonusLevelGap까지로 제한하고(처치 경험치가 필요 경험치에 비례한다고 보고 비율로 낮춤),
        /// 제한된 레벨로 clamp(1 + 단계 × (몬스터 레벨 - 캐릭터 레벨), 하한, 상한)을 곱한다.
        /// 몬스터 레벨이 0 이하(퀘스트 등 레벨 없는 보상)면 1이다.
        /// </summary>
        public float GetLevelGapMultiplier(int sourceLevel, int memberLevel, int partyTopLevel)
        {
            if (sourceLevel <= 0)
                return 1f;

            int member = Mathf.Max(1, memberLevel);
            int top = Mathf.Max(member, partyTopLevel);
            int effective = sourceLevel;
            float scale = 1f;
            if (maxBonusLevelGap >= 0 && sourceLevel > top + maxBonusLevelGap)
            {
                effective = top + maxBonusLevelGap;
                scale = (float)GetRequiredExp(effective) / Mathf.Max(1, GetRequiredExp(sourceLevel));
            }

            if (levelGapExpStep <= 0f)
                return scale;

            float raw = 1f + levelGapExpStep * (effective - member);
            return scale * Mathf.Clamp(raw, minLevelGapExpMultiplier, Mathf.Max(minLevelGapExpMultiplier, maxLevelGapExpMultiplier));
        }

        /// <summary>
        /// 레벨 L 에서 L+1 로 가는 데 필요한 경험치.
        /// 명시 테이블이 있으면 우선 사용하고, 범위를 벗어나면 마지막 값으로 클램프한다.
        /// </summary>
        public long GetRequiredExp(int level)
        {
            int clamped = Mathf.Max(1, level);

            if (explicitTable != null && explicitTable.Count > 0)
            {
                int index = Mathf.Clamp(clamped - 1, 0, explicitTable.Count - 1);
                return Mathf.Max(1, explicitTable[index]);
            }

            double required = baseExp * System.Math.Pow(clamped, exponent);
            return (long)System.Math.Max(1.0, System.Math.Round(required, System.MidpointRounding.AwayFromZero));
        }
    }
}
