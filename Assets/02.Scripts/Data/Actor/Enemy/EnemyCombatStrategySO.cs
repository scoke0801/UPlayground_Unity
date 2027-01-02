using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Gameplay.Tag;

namespace UPlayGround.Data.Enemy
{
    /// <summary>적의 행동 의도와 Ability 선택 정책을 보관한다.</summary>
    [CreateAssetMenu(
        fileName = "EnemyCombatStrategy",
        menuName = "UPlayGround/적/Combat Strategy")]
    public sealed class EnemyCombatStrategySO : ScriptableObject
    {
        [Header("Intent")]
        [Tooltip("이 전략의 Intent 점수 프로파일. null이면 EnemyBehaviorSO.intentWeights를 사용합니다.")]
        public EnemyIntentWeightsSO intentWeights;

        [Header("Ability Tactical Tags")]
        [Tooltip("후보 점수에 가산할 GameplayAbilitySO.abilityTagIds")]
        public List<GameplayTag> preferredAbilityTags = new();
        [Tooltip("후보에서 제외할 GameplayAbilitySO.abilityTagIds")]
        public List<GameplayTag> blockedAbilityTags = new();
        [Min(0f)] public float preferredTagScoreBonus = 2f;

        [Header("반복·Commitment")]
        [Range(0f, 1f)] public float repeatedAbilityScoreMultiplier = 0.45f;
        [Min(0)] public int maxConsecutiveSameAbility = 2;
        [Tooltip("고른 의도를 빈틈이나 행동 준비 완료로도 바꾸지 않는 최소 시간(초). 최대 유지 시간이 0이면 쓰지 않는다.")]
        [Min(0f)] public float minimumCommitmentSeconds = 0.15f;
        [Tooltip("고른 의도를 유지하는 최대 시간(초). 0이면 판단할 때마다 다시 고른다.")]
        [Min(0f)] public float maximumCommitmentSeconds;
        [Tooltip("점수 차이를 얼마나 뚜렷하게 따를지. 1이면 점수에 비례해 섞고, 클수록 가장 높은 의도를 고른다.")]
        [Range(0.5f, 4f)] public float intentSharpness = 1f;

        [Header("반응")]
        [Tooltip("플레이어의 행동을 보고 알아차리기까지 걸리는 시간(초). 0이면 즉시 안다.")]
        [Min(0f)] public float reactionDelayMin;
        [Min(0f)] public float reactionDelayMax;

        [Header("측면 기동")]
        [Tooltip("플레이어의 정면에서 이 각도만큼 돌아 들어간다. 0이면 무리 진형의 빈 칸으로 간다.")]
        [Range(0f, 180f)] public float flankAngle;
        [Tooltip("돌아 들어가는 동안 유지할 거리")]
        [Min(0.5f)] public float flankRadius = 3f;

        [Header("그룹")]
        [Range(0f, 2f)] public float groupPressureMultiplier = 1f;
        [Range(0f, 2f)] public float groupBreatherMultiplier = 1f;
        [Tooltip("이 전략을 쓰는 구성원이 무리를 이끌 때 적용할 전술. 비우면 교전 프로필의 기본 전술을 쓴다.")]
        public MonsterGroupTacticsSO groupTactics;
        [Tooltip("무리를 이끄는 정도. 0이면 이끌지 않는다. 가장 높은 구성원이 쓰러지면 나머지가 움찔하고 전술의 반응을 보인다. 정예와 보스는 값이 없어도 대장이다.")]
        [Range(0, 3)] public int leadership;
    }

}
