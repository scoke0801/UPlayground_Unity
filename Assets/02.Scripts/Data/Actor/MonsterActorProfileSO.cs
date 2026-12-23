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
        public float LeapSeconds => leap?.clip != null ? leap.seconds : 0;
        public float EndTime => LeapSeconds + duration + (holdSeconds > 0 ? holdSeconds + returnSeconds : 0);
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
        [Tooltip("재생 비율별 클립 시각. 키가 있으면 clipRange 대신 쓰며, 왕복시키면 같은 동작을 되풀이한다.")]
        public AnimationCurve clipCurve;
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
        [Tooltip("재생 비율별 전신 클립 시각. 키가 있으면 finaleRange 대신 쓴다. 평평한 구간은 그 자세로 버틴다.")]
        public AnimationCurve finaleCurve;
        [Tooltip("전신 클립의 골반과 다리를 그대로 쓰고 발만 바닥에 맞춘다. 끄면 대기 자세의 하체로 고정한다.")]
        public bool finaleGrounded;
        [Tooltip("내려찍은 소품 끝이 바닥에 박히는 깊이(m)")]
        [Min(0)] public float strikeDepth;
        public float FinaleSource(float time) => finaleCurve != null && finaleCurve.length > 0
            ? finaleCurve.Evaluate(time)
            : Mathf.Lerp(finaleRange.x, finaleRange.y, Mathf.InverseLerp(finaleStart, 1, time));
        [Tooltip("전신 클립의 소품 끝 방향과 지면 접촉 구간")]
        public Vector4 strikeWindow;
        public Vector2 impactWindow;
        [Tooltip("월드 공간 충격파를 effects에 넣은 보스는 화면 공간 착지 효과를 끈다.")]
        public bool hideImpactCue;
        public bool IsImpact(float time) => time > impactWindow.x && time < impactWindow.y;
        public Frame[] frames;
        [Tooltip("본편 앞에 붙는 도약 등장. 클립이 없으면 본편부터 시작한다.")]
        public Leap leap;
        [Tooltip("연출 시계로 진행하는 월드 효과·효과음·화면 흔들림")]
        public Effect[] effects;

        [System.Serializable]
        public sealed class Leap
        {
            public AnimationClip clip;
            [Min(0)] public float seconds;
            [Tooltip("구간 비율별 클립 시각")]
            public AnimationCurve clipCurve;
            [Tooltip("발이 떨어지는 시점과 착지하는 시점의 구간 비율")]
            public Vector2 airWindow;
            [Tooltip("착지점 뒤로 떨어진 출발 거리. 벽이 가까우면 실행 시 줄어든다.")]
            [Min(0)] public float distance;
            [Tooltip("도약 정점의 높이. 천장이 낮으면 실행 시 줄어든다.")]
            [Min(0)] public float height;
            [Tooltip("체공 진행도별 높이 비율. 키가 없으면 포물선이다. 정점에서 머물다 급히 떨어지게 하면 무겁게 보인다.")]
            public AnimationCurve heightCurve;
            [Tooltip("천장 여유를 계산할 때 쓰는, 치켜든 무기까지 포함한 키")]
            [Min(0)] public float bodyHeight;
            [Tooltip("무릎 본에서 갑옷 바닥까지의 거리. 무릎 꿇은 착지의 접지에 쓴다.")]
            [Min(0)] public float kneeRadius;
            [Tooltip("착지하며 소품 끝을 바닥에 대는 구간 비율: 시작, 완전 접촉, 해제 시작, 해제 완료")]
            public Vector4 propGroundWindow;
            [Tooltip("착지한 소품 끝이 바닥에 박히는 깊이(m)")]
            [Min(0)] public float propGroundDepth;
            [Tooltip("고개를 숙일 수 있는 최대 각도. 웅크려도 정면에서 투구가 보이게 넘는 만큼 목과 머리를 든다.")]
            [Range(0, 90)] public float headPitchLimit;
            [Tooltip("목과 머리를 드는 최대 각도")]
            [Range(0, 90)] public float headLiftLimit;
            [Tooltip("검은 화면에서 밝아지는 시간. 배치 위치에서 출발점으로 옮겨 가는 순간을 가린다.")]
            [Min(0)] public float openSeconds;
            [Tooltip("카메라 초점이 몸을 따라가는 비율")]
            [Range(0, 1)] public float focusTracking;
            public Frame[] frames;
        }

        public enum EffectAnchor { Landing, LeapStart, PropContact }

        [System.Serializable]
        public struct Effect
        {
            [Tooltip("연출 시작부터의 초")]
            [Min(0)] public float time;
            [Min(0)] public float seconds;
            public GameObject prefab;
            public EffectAnchor anchor;
            [Tooltip("기준점에서 보스 방향으로 잰 위치")]
            public Vector3 offset;
            public float scale;
            public AudioClip sound;
            [Range(0, 1)] public float volume;
            [Tooltip("카메라가 흔들리는 최대 거리(m)")]
            [Min(0)] public float shake;
            [Min(0)] public float shakeSeconds;
        }

        public float PlaybackTime(float elapsed)
        {
            float t = Mathf.Clamp01((elapsed - LeapSeconds) / duration);
            return t * (1 + t * (1 - t));
        }

        /// <summary>도약과 본편을 통틀어 현재 시각의 카메라를 구한다.</summary>
        public Frame EvaluateCamera(float elapsed, Vector3 leapOffset, float shakeScale)
        {
            Frame frame;
            if (elapsed < LeapSeconds)
            {
                frame = Evaluate(leap.frames, elapsed / leap.seconds);
                frame.focus += leapOffset * leap.focusTracking;
            }
            else frame = Evaluate(PlaybackTime(elapsed));

            Vector3 shake = EvaluateShake(elapsed) * shakeScale;
            frame.position += shake;
            frame.focus += shake;
            return frame;
        }

        private Vector3 EvaluateShake(float elapsed)
        {
            const float frequency = 24f;
            if (effects == null) return Vector3.zero;
            Vector3 total = Vector3.zero;
            for (int i = 0; i < effects.Length; i++)
            {
                float age = elapsed - effects[i].time;
                if (effects[i].shake <= 0 || age < 0 || age >= effects[i].shakeSeconds) continue;
                float decay = 1 - age / effects[i].shakeSeconds;
                float amplitude = effects[i].shake * decay * decay * 2;
                total.x += amplitude * (Mathf.PerlinNoise(age * frequency, 3.7f) - .5f);
                total.y += amplitude * (Mathf.PerlinNoise(11.3f, age * frequency) - .5f);
            }
            return total;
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

        public Frame Evaluate(float time) => Evaluate(frames, time);

        private static Frame Evaluate(Frame[] frames, float time)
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
