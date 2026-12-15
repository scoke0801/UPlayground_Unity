using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Enemy;
using UPlayGround.Data.EnumType;
using UnityEngine;

namespace UPlayGround.Data.Actor
{
    /// <summary>
    /// 몬스터 전용 정적 프로필.
    /// ActorDefinitionSO의 공통 식별/프리팹/스탯과 분리해 몬스터 전용 데이터만 묶는다.
    /// </summary>
    [CreateAssetMenu(fileName = "MonsterProfile_", menuName = "UPlayGround/액터/Monster Profile")]
    public sealed class MonsterActorProfileSO : ScriptableObject
    {
        [Header("레벨/등급")]
        public MonsterActorGrade grade = MonsterActorGrade.Normal;

        [Min(1)]
        public int level = 1;

        public MonsterScalingSO monsterScaling;

        [Header("강인도/브레이크")]
        public MonsterBreakGaugeSO breakGaugeData;

        [Header("전투/AI")]
        [Tooltip("이 몬스터에게 부여할 공용 AbilitySet입니다. BT는 이 Set에 포함된 Ability만 활성화합니다.")]
        public AbilitySetSO abilitySet;
        public CombatDefensePolicySO combatDefensePolicy;
        public CombatReactionPolicySO combatReactionPolicy;
        public EnemyBehaviorSO behaviorData;

        [Header("첫 조우 연출")]
        public MonsterIntro intro;

        [Header("드랍/합류")]
        public EnemyDropTableSO dropTable;
        public CharacterActorType recruitableAs = CharacterActorType.None;

        [Header("성장 보상")]
        [Min(0)]
        public long expReward;

        [Min(0)]
        public int goldReward;
    }

    [System.Serializable]
    public sealed class MonsterIntro
    {
        public AnimationClip clip;
        [Min(0)] public float duration;
        [Tooltip("최종 구도를 유지하는 시간. 암전은 유지 시간이 지난 뒤에 시작한다.")]
        [Min(0)] public float holdSeconds;
        [Min(0)] public float returnSeconds;
        public float EndTime => duration + (holdSeconds > 0 ? holdSeconds + returnSeconds : 0);
        public GameObject presentation;
        public float titleSeconds;
        public enum Cue { None, Blade, Landing, Roar }
        public Cue cue;
        public Vector2 cueWindow;
        [Tooltip("효과 기준 본. 지정하면 cueOrigin은 해당 본의 로컬 좌표다.")]
        public string cueBone;
        public Vector3 cueOrigin;
        public float cueSize;
        [Tooltip("시작 시각, 마지막 시각을 클립 길이 비율로 지정")]
        public Vector2 clipRange;
        [Tooltip("마지막 구도에서 재생할 대기 클립. 하체 고정이 필요하면 첫 자세도 사용한다.")]
        public AnimationClip stance;
        [Tooltip("카메라가 멈추기 전 등장 동작에서 대기로 전환하는 시간")]
        [Min(0)] public float idleBlendSeconds;
        public string motionBone;
        public string[] plantedChains;
        [Tooltip("골반부터 상체 흔들림을 줄일 마지막 본까지의 상대 경로")]
        public string steadyChain;
        [Range(0, 1)] public float steadyWeight;
        [Range(0, 1)] public float steadyReference;
        public Vector3 gripPosition;
        public Vector3 fingerCurl;
        [Tooltip("오른손 직속 소품과 왼손 접촉 본의 Animator 기준 경로")]
        public string propPath;
        public string contactPath;
        [Tooltip("장갑과 소품의 두께를 포함해 접촉 본에서 소품 중심축까지의 모델 공간 거리")]
        public Vector3 contactOffset;
        [Tooltip("접촉 시작, 완전 접촉, 해제 시작, 해제 완료의 정규화 시각")]
        public Vector4 contactWindow;
        [Tooltip("카메라 컷과 함께 이어지는 전신 클립. 위치 보정은 모델 공간에만 적용")]
        public AnimationClip finale;
        public float finaleStart;
        public Vector2 finaleRange;
        public Vector3 finaleOffset;
        [Tooltip("전신 클립의 소품 끝 방향과 지면 접촉 구간")]
        public Vector4 strikeWindow;
        public Vector2 impactWindow;
        public bool IsImpact(float time) => time > impactWindow.x && time < impactWindow.y;
        public Frame[] frames;

        public float PlaybackTime(float elapsed)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            return t * (1 + t * (1 - t));
        }

        [System.Serializable]
        public struct Frame
        {
            [Range(0, 1)] public float time;
            [Tooltip("직전 구도에서 보간하지 않고 이 시점에 전환")]
            public bool cut;
            public Vector3 position;
            public Vector3 focus;
            [Range(1, 179)] public float fov;
        }

        public Frame Evaluate(float time)
        {
            Frame previous = frames[0];
            for (int i = 1; i < frames.Length; i++)
            {
                Frame next = frames[i];
                if (time < next.time)
                {
                    if (next.cut) return previous;
                    float t = Mathf.InverseLerp(previous.time, next.time, time);
                    previous.position = Vector3.Lerp(previous.position, next.position, t);
                    previous.focus = Vector3.Lerp(previous.focus, next.focus, t);
                    previous.fov = Mathf.Lerp(previous.fov, next.fov, t);
                    return previous;
                }
                previous = next;
            }
            return previous;
        }
    }
}
