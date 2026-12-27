using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.Enemy;
using UPlayGround.Manager;
using UPlayGround.State;

namespace UPlayGround.Components
{
    /// <summary>탐지와 표적 획득 사이의 낌새. 규칙이 없거나 꺼져 있으면 이 파일의 코드를 거치지 않는다.</summary>
    public partial class EnemyDetection
    {
        private static readonly List<EnemyDetection> s_noticing = new(64);
        private static EnemyNoticeProfileSO s_noticeProfile;

        private readonly EnemyNotice _notice = new();
        private bool _noticeEligible;
        private float _lastNoticeTime;

        private GameActor _noticeActor;
        private GameActor _noticeScanned;
        private float _noticeGain;
        private bool _noticeConfirm;
        private bool _noticeCrouching;

        /// <summary>활성 몬스터의 감지 목록. 표시 계층이 가까운 적을 고를 때만 읽는다.</summary>
        public static IReadOnlyList<EnemyDetection> Noticing => s_noticing;
        /// <summary>모든 몬스터가 함께 쓰는 낌새 규칙.</summary>
        public static EnemyNoticeProfileSO NoticeProfile => s_noticeProfile;
        public EnemyNotice Notice => _notice;
        /// <summary>표적이 없고 낌새를 쌓는 중인지 여부.</summary>
        public bool IsNoticing => _noticeEligible && !HasTarget && !IsAggroLocked
            && s_noticeProfile != null && s_noticeProfile.IsEnabled;
        /// <summary>낌새를 챈 쪽을 돌아보거나 살피러 가야 하는지 여부. 숨어 기다리는 적은 정체를 드러내지 않는다.</summary>
        public bool IsInvestigating => IsNoticing && _notice.IsInvestigating && !IsHiding;

        /// <summary>물건인 척 제자리에서 기다리는 적인지 여부. 낌새를 채도 움직이거나 표시하지 않는다.</summary>
        public bool IsHiding
        {
            get
            {
                var ai = _owner is MonsterActor monster ? monster.GroundAIController : null;
                var behavior = ai != null ? ai.BehaviorData : null;
                return behavior != null && behavior.engagementMotion != null && !behavior.enablePatrol;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetNoticing()
        {
            s_noticing.Clear();
            s_noticeProfile = null;
        }

        /// <summary>모든 몬스터가 쓸 낌새 규칙을 연결한다. null이면 보는 즉시 표적으로 삼는다.</summary>
        public static void SetNoticeProfile(EnemyNoticeProfileSO profile) => s_noticeProfile = profile;

        private void BeginNoticing()
        {
            _noticeEligible = _owner is MonsterActor;
            _notice.Reset();
            _lastNoticeTime = Time.time;
            s_noticing.Remove(this);
            if (_noticeEligible) s_noticing.Add(this);
        }

        private void BeginNoticeScan()
        {
            _noticeActor = _noticeScanned = null;
            _noticeGain = 0f;
            _noticeConfirm = false;
            _noticeCrouching = IsPlayerCrouching();
        }

        /// <summary>플레이어 쪽 액터를 보고 듣는다. 그 밖의 적은 지금처럼 즉시 표적이 되도록 false를 반환한다.</summary>
        private bool ScanNotice(GameActor actor, float distance)
        {
            if (actor is not (PlayerActor or CompanionActor)) return false;
            if (actor == _noticeScanned) return true;
            _noticeScanned = actor;

            Transform target = actor.transform;
            // 동료는 스스로 몸을 낮추지 않으므로 플레이어의 자세를 함께 따른다.
            bool crouching = _noticeCrouching;
            var state = actor.ActorController != null ? actor.ActorController.CurrentState : null;
            bool fighting = state != null && IsLoud(state.StateId);
            var motor = actor.ActorController != null ? actor.ActorController.Motor : null;
            Vector3 velocity = motor != null ? motor.BaseVelocity : Vector3.zero;
            velocity.y = 0f;

            bool heard = distance <= s_noticeProfile.NoiseRadius(crouching, fighting, velocity.magnitude);
            bool inView = distance <= s_noticeProfile.SightRadius(crouching, _detectionRadius)
                && IsInFieldOfView(target);
            if (!heard && !inView) return true;

            bool clear = !IsObstructed(target);
            if (!heard && !clear) return true;
            float gain = s_noticeProfile.GainPerSecond(distance, crouching, heard, _detectionRadius);
            if (gain <= _noticeGain) return true;
            _noticeGain = gain;
            _noticeActor = actor;
            _noticeConfirm = distance <= _detectionRadius && (clear || distance <= s_noticeProfile.closeDistance);
            return true;
        }

        private void EndNoticeScan()
        {
            float elapsed = Mathf.Min(Time.time - _lastNoticeTime, 1f);
            _lastNoticeTime = Time.time;
            Vector3 focus = _noticeActor != null ? _noticeActor.transform.position : _notice.Focus;
            if (_notice.Step(s_noticeProfile, elapsed, _noticeGain, focus, _noticeConfirm) && !HasTarget)
                AcquireTarget(_noticeActor.transform, false);
        }

        // 놓친 표적이 살아 있으면 사라진 쪽을 잠시 더 살핀다.
        private void RemainNotice(Transform lost)
        {
            if (!_noticeEligible || s_noticeProfile == null || !s_noticeProfile.IsEnabled) return;
            _lastNoticeTime = Time.time;
            if (lost != null && lost.GetComponentInParent<GameActor>() is { IsCombatAvailable: true })
                _notice.Remain(s_noticeProfile, lost.position);
            else
                _notice.Reset();
        }

        /// <summary>조작 중인 플레이어가 몸을 낮췄는지 반환한다.</summary>
        public static bool IsPlayerCrouching()
            => ActorSvc.Objects?.Player is { } player && player != null
               && player.ActorController?.CurrentState?.StateId == ActorStateId.Crouching;

        private static bool IsLoud(ActorStateId state)
            => state is ActorStateId.Attack or ActorStateId.DashAttack or ActorStateId.JumpAttack
                or ActorStateId.JumpDashAttack or ActorStateId.Ultimate or ActorStateId.Charge or ActorStateId.Dash
                or ActorStateId.Land;
    }
}
