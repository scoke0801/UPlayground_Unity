using UnityEngine;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;

namespace UPlayGround.Components
{
    /// <summary>
    /// 약공격만 이어 맞은 적이 빛나며 버티고 되받아치는 동안의 상태.
    /// 시작 판단은 BT가 하고 수치는 CombatReactionPolicySO.DefianceRule이 갖는다. 꺼져 있을 때는 비활성 컴포넌트로 남아 비용이 없다.
    /// </summary>
    public sealed class EnemyDefiance : MonoBehaviour
    {
        // 공격으로 이어지지 못한 버티기가 빛난 채 남지 않게 한다.
        private const float AttackStartTimeout = 2.5f;

        private static EnemyDefiance s_active;

        private GameActor _owner;
        private ActorColorChanger _color;
        private CombatReactionPolicySO.DefianceRule _rule;
        private float _elapsed;
        private bool _attacking;

        public bool IsActive => enabled && _rule != null;

        /// <summary>빛나기 시작한 뒤 첫 타격까지 지켜야 하는 남은 시간(초).</summary>
        public float RemainingWarning => IsActive ? Mathf.Max(0f, _rule.warningSeconds - _elapsed) : 0f;

        /// <summary>버티는 공격을 약공격으로 쳐낼 수 없는지 여부. 완벽한 방어와 회피는 막지 않는다.</summary>
        public bool DeniesLightClash => IsActive && _rule.deniesLightClash;

        public float LightPoiseRate => IsActive ? _rule.lightPoiseRate : 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_active = null;

        /// <summary>플레이어를 상대로 동시에 한 명만 버틴다. 이미 버티는 적이 있으면 시작할 수 없다.</summary>
        public static bool IsAvailableFor(EnemyDefiance candidate)
            => s_active == null || !s_active.IsActive || s_active == candidate;

        /// <summary>강공격·기술·차지·마무리와 반격만 버티기를 끊는다.</summary>
        public static bool Shatters(AttackKind kind, bool isCounterAttack) => isCounterAttack
            || kind is AttackKind.HeavyAttack or AttackKind.SkillAttack or AttackKind.ChargeAttack or AttackKind.FinishAttack;

        /// <summary>첫 타격까지 warning초가 남도록 공격 앞부분을 늦추는 배율. 마지막 swing초는 원래 빠르기로 친다.</summary>
        public static float ResolveWindupRate(float untilHit, float swing, float warning, float minimumRate)
        {
            float windup = untilHit - swing;
            float available = warning - swing;
            if (windup <= 0f || available <= windup) return 1f;
            return Mathf.Clamp(windup / available, minimumRate, 1f);
        }

        private void Awake()
        {
            _owner = GetComponent<GameActor>();
            _color = GetComponent<ActorColorChanger>();
            if (_rule == null) enabled = false;
        }

        /// <summary>버티기를 시작한다.</summary>
        public void Begin(CombatReactionPolicySO.DefianceRule rule)
        {
            _rule = rule;
            _elapsed = 0f;
            _attacking = false;
            s_active = this;
            enabled = true;
            ApplyGlow();
            Play(rule.startFxKey, rule.startSoundKey);
        }

        /// <summary>버티던 공격이 실제로 시작됐음을 알린다. 이후에는 공격 상태가 끝낸다.</summary>
        public void MarkAttackStarted() => _attacking = true;

        /// <summary>강공격이나 기술에 끊겼다.</summary>
        public void Shatter()
        {
            if (!IsActive) return;
            CombatReactionPolicySO.DefianceRule rule = _rule;
            End();
            Play(rule.shatterFxKey, rule.shatterSoundKey);
        }

        public void End()
        {
            if (s_active == this) s_active = null;
            if (_rule == null) return;
            _rule = null;
            _color?.ClearSustainedColor();
            enabled = false;
        }

        private void Update()
        {
            if (_rule == null) { enabled = false; return; }
            _elapsed += _owner != null ? _owner.DeltaTime : Time.deltaTime;
            if (!_attacking && _elapsed >= AttackStartTimeout) { End(); return; }
            ApplyGlow();
        }

        private void OnDisable() => End();

        private void ApplyGlow()
        {
            float pulse = 1f + _rule.glowPulse * Mathf.Sin(_elapsed * _rule.glowPulseSpeed);
            _color?.SetSustainedColor(_rule.glowColor * pulse);
        }

        private void Play(string fxKey, string soundKey)
        {
            Vector3 position = _owner != null && _owner.TryGetSocket(ActorSocketType.Center, out Transform center)
                ? center.position : transform.position;
            if (!string.IsNullOrEmpty(fxKey)) ActorSvc.Objects?.ShowFX(fxKey, position);
            if (!string.IsNullOrEmpty(soundKey)) Svc.Sound?.PlaySfx(soundKey, position);
        }
    }
}
