using AYellowpaper.SerializedCollections;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Ability;
using UPlayGround.Data.EnumType;
using UPlayGround.Gameplay.Tag;

namespace UPlayGround.Data.Actor.Animation
{
    /// <summary>
    /// 액터 소유 MotionSet을 조회하는 독립 키.
    /// Ability 식별자와 Variant 식별자를 포함하지 않으며, GAS는 이 값만 전달한다.
    /// </summary>
    [System.Serializable]
    public struct MotionKey : System.IEquatable<MotionKey>
    {
        public string value;

        public bool IsValid =>
            !string.IsNullOrWhiteSpace(value);

        public MotionKey(string value)
        {
            this.value = value?.Trim();
        }

        /// <summary>
        /// 비교·해시 전에 공백을 떨어낸다. struct는 역직렬화와 인스펙터 편집이 생성자를
        /// 거치지 않으므로, 생성자 Trim만 믿으면 " Id"와 "Id"가 조용히 다른 키가 된다.
        /// </summary>
        private static string Normalize(string value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        public bool Equals(MotionKey other) =>
            string.Equals(
                Normalize(value),
                Normalize(other.value),
                System.StringComparison.Ordinal);

        public override bool Equals(object obj) =>
            obj is MotionKey other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                string normalizedValue = Normalize(value);
                return normalizedValue != null
                    ? System.StringComparer.Ordinal.GetHashCode(
                        normalizedValue)
                    : 0;
            }
        }

        public override string ToString() =>
            IsValid ? value : "<Invalid Motion Key>";

        public static bool operator ==(
            MotionKey left,
            MotionKey right) => left.Equals(right);

        public static bool operator !=(
            MotionKey left,
            MotionKey right) => !left.Equals(right);
    }

    [CreateAssetMenu(fileName = "ActorAnimationMotionSet", menuName = "UPlayGround/애니메이션/Actor")]
    public class ActorAnimationMotionSet : ScriptableObject
    {
        [Tooltip("이 SO에 없는 키는 여기서 탐색 (공용 휴머노이드 모션 등)")]
        public ActorAnimationMotionSet fallbackMotionSet;

        [System.Serializable]
        public struct Footfall
        {
            public Vector2 left, right;
        }

        [System.Serializable]
        public struct Stride
        {
            [Tooltip("원속도에서 디딘 발이 뒤로 이동하는 속도(m/s)")]
            [Min(0)] public float speed;
            [Tooltip("한 주기에서 오른발 착지 시점과 지지 구간 길이")]
            public Vector2 stance;
            [Tooltip("왼발 착지 시점과 지지 길이. 길이 0은 좌우 대칭을 확인한 기존 클립용")]
            public Vector2 leftStance;
            [Tooltip("클립 안의 보행 주기 수. 0과 1은 한 주기")]
            [Min(0)] public int cycles;
            [Tooltip("첫 주기와 다른 두 번째 이후 걸음의 독립 착지·지지 구간")]
            public Footfall[] extra;

            public Vector2 Left => leftStance.y > 0f ? leftStance : new Vector2(stance.x + 0.5f, stance.y);
            public int Cycles => Mathf.Max(1, cycles);

            Vector2 Window(int index, bool left)
            {
                if (index == 0) return left ? Left : stance;
                var step = extra[index - 1];
                return left ? step.left : step.right;
            }

            /// <summary>각 발의 직전 착지부터 다음 착지까지를 1로 환산한다. 정수부는 실제 걸음 번호다.</summary>
            public Vector2 Contact(float cycle, bool left)
            {
                var first = left ? Left : stance;
                if (cycles < 2 || extra == null || extra.Length != cycles - 1)
                    return new Vector2(cycle - first.x, first.y);
                int number = Mathf.FloorToInt(cycle - first.x);
                int index = (number % cycles + cycles) % cycles;
                var current = Window(index, left);
                if (cycle < number + current.x)
                {
                    number--;
                    index = (index + cycles - 1) % cycles;
                    current = Window(index, left);
                }
                else if (cycle >= number + 1 + Window((index + 1) % cycles, left).x)
                {
                    number++;
                    index = (index + 1) % cycles;
                    current = Window(index, left);
                }
                float interval = Mathf.Max(.001f, 1f + Window((index + 1) % cycles, left).x - current.x);
                return new Vector2(number + (cycle - number - current.x) / interval, current.y / interval);
            }

            // 보행 주기 단위로 미리 진입한다. 왼발은 대칭을 가정하지 않고 실측 착지점을 쓴다.
            public float BeforeContact(bool left, float lead) =>
                Mathf.Repeat(((left ? Left.x : stance.x) - lead) / Cycles, 1f);

            public float StartAtPhase(float phase)
            {
                float length = cycles >= 2 && extra != null && extra.Length == cycles - 1
                    ? 1f + extra[0].right.x - stance.x : 1f;
                return Mathf.Repeat((stance.x + phase * length) / Cycles, 1f);
            }
        }

        [System.Serializable]
        public struct SlotStride
        {
            public GameplayTag slot;
            public AnimationClip clip;
            public Stride stride;
        }

        [System.Serializable]
        public struct RigStride
        {
            public Avatar avatar;
            public SlotStride measured;
        }

        /// <summary>상체 동작과 별도로 재생할 방향별 제자리 걸음과 실측 보폭.</summary>
        [System.Serializable]
        public struct ActionStep
        {
            public AnimationClip clip;
            [Tooltip("이음새에서 양발의 위치와 속도가 일치하는 한 주기의 시작과 끝(정규화 시간)")]
            public Vector2 loop;
            public Stride stride;

            public float Distance => stride.speed * clip.length * (loop.y - loop.x);

            /// <summary>오른발과 왼발 착지를 각각 공통 위상의 0과 0.5에 맞춘다.</summary>
            public float SampleTime(float phase)
            {
                float half = Mathf.Repeat(stride.Left.x - stride.stance.x, 1f);
                float t = phase < .5f ? phase * 2f * half : Mathf.Lerp(half, 1f, (phase - .5f) * 2f);
                return Mathf.Lerp(loop.x, loop.y, Mathf.Repeat(stride.stance.x + t, 1f));
            }
        }

        /// <summary>공격이나 조준을 유지하며 걷는 하체 레이어. 이동을 허용하는 구간은 각 동작이 정한다.</summary>
        [System.Serializable]
        public struct ActionWalkLayer
        {
            public AvatarMask mask;
            [Tooltip("기본 보행과 다른 리그에서 측정한 경우에만 지정한다.")]
            [Min(0f)] public float referenceLegLength;
            [Min(0f)] public float fadeSeconds;
            [Min(0f)] public float minSpeed;
            [Tooltip("정면에서 오른쪽으로 45도씩, 앞·우전·우·우후·뒤·좌후·좌·좌전 순서")]
            public ActionStep[] steps;

            /// <summary>인접한 두 방향과 두 번째 방향의 가중치를 구한다. 정면 경계에서도 끊기지 않는다.</summary>
            public static void Blend(float yaw, out int first, out int second, out float blend)
            {
                float sector = Mathf.Repeat(yaw, 360f) / 45f;
                int index = Mathf.FloorToInt(sector);
                first = index % 8;
                second = (first + 1) % 8;
                blend = sector - index;
            }
        }

        public ActionWalkLayer actionWalk;

        /// <summary>캐릭터별 교체 세트가 공용 무기 세트의 걸음과 실측 기준을 함께 상속한다.</summary>
        public ActorAnimationMotionSet GetActionWalkSource()
        {
            var set = this;
            for (int i = 0; set && i < 8; i++, set = set.fallbackMotionSet)
                if (set.actionWalk.mask && set.actionWalk.steps is { Length: 8 }) return set;
            return null;
        }

        [Header("지상 이동 보폭과 접지")]
        [Tooltip("정면 이동 클립만 있으면 추격·배회 중 진행 방향으로 몸을 돌린다.")]
        public bool faceTravel;
        [Tooltip("제자리 도약 대신 방향별 지상 회피로 거리를 벌린다. 점프 슬롯은 일반 점프에만 쓴다.")]
        public bool groundRetreat;
        public Stride walkStride;
        public Stride runStride;
        [Tooltip("공용 슬롯의 원본을 보존하고 이 셋에서만 긴 보폭으로 달린다.")]
        public MotionSetAsset runOverride;
        [Tooltip("달리기와 같은 클립을 재사용하던 셋에 독립 질주를 지정한다.")]
        public MotionSetAsset sprintOverride;
        [Tooltip("자동 측정한 클립이 바뀌면 오래된 보폭을 사용하지 않는다. 비어 있으면 기존 수동 설정이다.")]
        public AnimationClip measuredWalkClip, measuredRunClip;
        [Tooltip("슬롯과 원본 클립이 모두 일치할 때만 사용한다. 무기·방향·질주별로 따로 측정한다.")]
        public SlotStride[] slotStrides;
        [Tooltip("리타게팅 후 지지 시점이 달라지는 경우에만 사용한다. 같은 아바타와 클립의 표본만 적용한다.")]
        public RigStride[] rigStrides;
        [Tooltip("같은 휴머노이드 클립을 공유할 때 기준 리그의 허벅지와 종아리 길이 합(m). 0은 크기 고정")]
        [Min(0)] public float referenceLegLength;
        [Tooltip("정면으로 달릴 때 보폭이 더 긴 별도 질주 클립의 기준 속도")]
        [Min(0)] public float sprintSpeed;
        [Tooltip("질주에서 달리기로 복귀하는 속도와 질주를 시작하는 속도(m/s)")]
        public Vector2 sprintThresholds;
        [Tooltip("보행·달리기 최대 배율. 0이면 기존 이동 속도를 사용한다.")]
        [Min(0)] public float maxStrideRate;
        [Tooltip("보행으로 복귀하는 속도와 달리기를 시작하는 속도(m/s)")]
        public Vector2 gaitThresholds;
        [Min(0)] public float strideAcceleration;
        [Min(0)] public float strideBraking;

        /// <summary>방향별 실측을 우선하며 무기 교체나 다른 클립에 이전 측정값을 사용하지 않는다.</summary>
        public Stride GetStride(GameplayTag slot)
        {
            if (slotStrides != null)
            {
                foreach (var entry in slotStrides)
                {
                    if (entry.slot != slot) continue;
                    var motions = GetMotionSet(slot)?.motions;
                    return entry.clip && motions?.Count == 1 && motions[0]?.motionClip == entry.clip
                        ? entry.stride : default;
                }
            }
            if (slot == MotionTags.Walk) return Matches(slot, measuredWalkClip) ? walkStride : default;
            if (slot == MotionTags.Run) return Matches(slot, measuredRunClip) ? runStride : default;
            return slot == MotionTags.Sprint ? new Stride { speed = sprintSpeed } : default;
        }

        /// <summary>새 모델이나 교체된 클립에 다른 리그의 접지 구간이 전파되지 않게 한다.</summary>
        public Stride GetModelStride(GameplayTag slot, Avatar avatar)
        {
            if (avatar && rigStrides != null)
            {
                foreach (var entry in rigStrides)
                {
                    if (entry.measured.slot != slot || entry.avatar != avatar) continue;
                    var clip = entry.measured.clip;
                    if (clip && Matches(slot, clip)) return entry.measured.stride;
                    break;
                }
            }
            return GetStride(slot);
        }

        /// <summary>모션을 물려준 대체 세트의 방향별 실측과 그 실측에 쓴 다리 길이를 찾는다. 없으면 빈 값을 돌려준다.</summary>
        public Stride GetInheritedStride(GameplayTag slot, out float legLength)
        {
            legLength = 0f;
            var set = fallbackMotionSet;
            for (int depth = 0; set != null && depth < 8; depth++, set = set.fallbackMotionSet)
            {
                var stride = set.GetStride(slot);
                if (stride.speed <= 0f) continue;
                legLength = set.referenceLegLength;
                return stride;
            }
            return default;
        }

        bool Matches(GameplayTag slot, AnimationClip clip)
        {
            if (!clip) return true;
            var motions = GetMotionSet(slot)?.motions;
            return motions?.Count == 1 && motions[0]?.motionClip == clip;
        }

        public bool UsesStrideLimits => maxStrideRate > 0f && walkStride.speed > 0f && runStride.speed > 0f
            && gaitThresholds.x > 0f && gaitThresholds.y > gaitThresholds.x
            && strideAcceleration > 0f && strideBraking > 0f &&
            Matches(MotionTags.Walk, measuredWalkClip) && Matches(MotionTags.Run, measuredRunClip);

        /// <summary>가속·감속 경계를 구분해 경계 속도에서 보행이 반복 전환되는 것을 막는다.</summary>
        public bool ShouldRun(float speed, bool running) =>
            running ? speed > gaitThresholds.x : speed >= gaitThresholds.y;

        public bool HasSprintStride => sprintSpeed > runStride.speed &&
            sprintThresholds.x > gaitThresholds.y && sprintThresholds.y > sprintThresholds.x &&
            sprintThresholds.y <= runStride.speed * maxStrideRate &&
            GetMotionSet(MotionTags.Sprint)?.motions?.Count == 1 &&
            GetMotionSet(MotionTags.Sprint).motions[0]?.motionClip != null && GetStride(MotionTags.Sprint).speed > 0f;

        public bool ShouldSprint(float speed, bool sprinting) =>
            HasSprintStride && (sprinting ? speed > sprintThresholds.x : speed >= sprintThresholds.y);

        /// <summary>실측 보폭 안에서 목적지까지 남은 거리에 따라 제동한다.</summary>
        public float LimitTravelSpeed(float requested, bool run, float remaining = float.PositiveInfinity, float scale = 1f)
        {
            if (!UsesStrideLimits) return requested;
            float maximum = run ? (HasSprintStride ? sprintSpeed : runStride.speed) * maxStrideRate : gaitThresholds.x;
            return Mathf.Min(Mathf.Min(requested, maximum * scale),
                Mathf.Sqrt(2f * strideBraking * scale * Mathf.Max(0f, remaining)));
        }

        /// <summary>가속 후 한 발도 내딛지 못할 짧은 접근은 걷기로 마무리한다.</summary>
        public float LimitApproach(float requested, float remaining, float currentSpeed, bool running)
        {
            if (!UsesStrideLimits) return requested;
            float limit = LimitTravelSpeed(requested, true, remaining);
            if (running || currentSpeed >= gaitThresholds.y || limit < gaitThresholds.y) return limit;
            var motions = GetMotionSet(MotionTags.Run)?.motions;
            if (motions?.Count != 1 || motions[0] == null || motions[0].playbackSpeed <= 0f) return limit;
            var clip = motions[0];
            float step = runStride.speed * (clip.ClipEndTime - clip.ClipStartTime) /
                         (2f * runStride.Cycles * clip.playbackSpeed);
            // 짧은 접근에서 달리기를 막 시작한 뒤 바로 제동하지 않도록 한 발과 가감속 거리를 모두 남긴다.
            float peak = Mathf.Min(limit, runStride.speed);
            float start = Mathf.Max(0f, peak * peak - currentSpeed * currentSpeed) / (2f * strideAcceleration);
            float brake = peak * peak / (2f * strideBraking);
            return remaining < start + step + brake ? Mathf.Min(limit, gaitThresholds.x) : limit;
        }

        // 8방향 이동의 전방 구역과 제자리 선회가 같은 반각을 쓴다.
        public const float ForwardCone = 360f / 8f / 2f;

        /// <summary>전진 전용은 몸이 돌아서는 진행 방향을 따라 곡선으로 가속한다.</summary>
        public Vector3 AlignTravel(Vector3 forward, Vector3 target)
        {
            if (!faceTravel || target.sqrMagnitude < 0.0001f) return target;
            forward.y = 0f;
            forward.Normalize();
            var planar = new Vector3(target.x, 0f, target.z);
            var direction = planar.normalized;
            float alignment = Vector3.Dot(forward, direction);
            if (alignment <= 0f) return Vector3.zero;
            // 회전 중에는 발이 가슴보다 전방 구역의 절반만큼만 먼저 나가게 한다.
            Vector3 aim = Vector3.RotateTowards(forward, direction, ForwardCone * 0.5f * Mathf.Deg2Rad, 0f);
            var velocity = aim * planar.magnitude;
            velocity.y = target.y;
            return velocity * Mathf.SmoothStep(0f, 1f, alignment * alignment);
        }

        /// <summary>급반전은 감속으로 처리해 발이 몸을 따라 끌려가는 시간을 줄인다.</summary>
        public Vector3 AdvanceStride(Vector3 current, Vector3 target, float deltaTime, float scale = 1f)
        {
            bool braking = Vector3.Dot(current, target - current) < 0f;
            return Vector3.MoveTowards(current, target, (braking ? strideBraking : strideAcceleration) * deltaTime * scale);
        }

        public string leftToePath;
        public string rightToePath;
        [Min(0)] public float maxPlantCorrection;

        [Header("공격 모션")]
        [Tooltip("이 모션셋이 담당하는 공격 무기 타입입니다.")]
        public WeaponType attackWeaponType = WeaponType.NoWeapon;

        [Tooltip("이 액터 모션 세트에서 함께 저작할 공격 Ability 모음입니다.")]
        public AbilitySetSO attackAbilitySet;

        [Tooltip("독립 Motion Key에 대응하는 공격 모션입니다. GAS는 Key만 전달하고 실제 모션은 액터가 해석합니다.")]
        public SerializedDictionary<MotionKey, MotionSetAsset> abilityMotions;

        [Tooltip("이 모델/무기의 실측 운동 데이터. 전투 모션 분석에서 베이크한다.")]
        public UPlayGround.Data.Combat.MotionImpactCatalogSO motionImpactCatalog;

        /// <summary>실제 모션을 소유한 세트의 운동 정보만 사용해 폴백의 다른 공격 데이터가 섞이지 않게 한다.</summary>
        public UPlayGround.Data.Combat.MotionImpactCatalogSO GetMotionImpactCatalog(MotionKey key, int depth = 0)
        {
            if (depth > 8 || !key.IsValid) return null;
            if (abilityMotions != null && abilityMotions.TryGetValue(key, out var motion) && motion != null)
                return motionImpactCatalog;
            return fallbackMotionSet?.GetMotionImpactCatalog(key, depth + 1);
        }

        [Header("상태 모션")]
        [Tooltip("액터 상태가 사용하는 의미 슬롯 매핑입니다.")]
        public SerializedDictionary<GameplayTag, MotionSetAsset> motionSlots;

        public MotionSetAsset GetMotionSetAsset(GameplayTag slot, int depth = 0)
        {
            if (depth > 8 || !slot.IsValid()) return null;
            if (slot == MotionTags.Run && runOverride) return runOverride;
            if (slot == MotionTags.Sprint && sprintOverride) return sprintOverride;
            if (motionSlots != null
                && motionSlots.TryGetValue(slot, out MotionSetAsset result)
                && result != null)
                return result;
            return fallbackMotionSet?.GetMotionSetAsset(slot, depth + 1);
        }

        public MotionSet GetMotionSet(GameplayTag slot, int depth = 0) =>
            GetMotionSetAsset(slot, depth)?.motionSet;

        public MotionSetAsset GetAbilityMotionAsset(
            MotionKey key,
            int depth = 0)
        {
            if (depth > 8 || !key.IsValid)
                return null;
            if (abilityMotions != null
                && abilityMotions.TryGetValue(key, out MotionSetAsset result)
                && result != null)
                return result;
            return fallbackMotionSet?.GetAbilityMotionAsset(key, depth + 1);
        }

        public void SetAbilityMotionAsset(
            MotionKey key,
            MotionSetAsset motion)
        {
            if (!key.IsValid)
                throw new System.ArgumentException(
                    "유효한 Ability Motion Key가 필요합니다.",
                    nameof(key));

            abilityMotions ??=
                new SerializedDictionary<MotionKey, MotionSetAsset>();
            abilityMotions[key] = motion;
        }
    }
}
