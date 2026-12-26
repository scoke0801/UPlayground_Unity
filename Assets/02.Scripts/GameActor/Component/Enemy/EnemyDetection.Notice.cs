using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.Enemy;
using UPlayGround.Manager;
using UPlayGround.State;

namespace UPlayGround.Components
{
    /// <summary>탐지와 표적 획득 사이의 낌새. 규칙이 없는 적은 이 파일의 코드를 거치지 않는다.</summary>
    public partial class EnemyDetection
    {
        private static readonly List<EnemyDetection> s_noticing = new(64);

        private EnemyNoticeProfileSO _noticeProfile;
        private readonly EnemyNotice _notice = new();
        private bool _noticeEligible;
        private float _lastNoticeTime;

        private GameActor _noticeActor;
        private GameActor _noticeScanned;
        private float _noticeGain;
        private bool _noticeConfirm;
        private bool _noticeCrouching;

        /// <summary>낌새 규칙이 적용된 활성 적 목록. 표시 계층이 가까운 적을 고를 때만 읽는다.</summary>
        public static IReadOnlyList<EnemyDetection> Noticing => s_noticing;
        public EnemyNoticeProfileSO NoticeProfile => _noticeProfile;
        public EnemyNotice Notice => _notice;
        /// <summary>표적이 없고 낌새를 쌓는 중인지 여부.</summary>
        public bool IsNoticing => _noticeEligible && !HasTarget && !IsAggroLocked && _noticeProfile.IsEnabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetNoticing() => s_noticing.Clear();

        /// <summary>배치 데이터의 낌새 규칙을 적용한다. null이면 즉시 감지로 되돌린다.</summary>
        public void SetNoticeProfile(EnemyNoticeProfileSO profile)
        {
            _owner ??= GetComponent<GameActor>();
            _noticeProfile = profile;
            _notice.Reset();
            _lastNoticeTime = Time.time;
            _noticeEligible = profile != null && _owner is MonsterActor monster
                && profile.AppliesTo(monster.Grade) && CanInvestigate(monster);
            RefreshNoticing();
        }

        // 뿌리내린 적과 물건인 척하는 적은 돌아보거나 걸어올 수 없으므로 지금 감지를 유지한다.
        private static bool CanInvestigate(MonsterActor monster)
        {
            var behavior = monster.GroundAIController != null ? monster.GroundAIController.BehaviorData : null;
            return behavior != null && !behavior.stationary && behavior.engagementMotion == null;
        }

        private void RefreshNoticing()
        {
            s_noticing.Remove(this);
            if (_noticeEligible && isActiveAndEnabled) s_noticing.Add(this);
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

            bool heard = distance <= _noticeProfile.NoiseRadius(crouching, fighting, velocity.magnitude);
            bool inView = distance <= (crouching ? _noticeProfile.crouchingSight : _noticeProfile.standingSight)
                && IsInFieldOfView(target);
            if (!heard && !inView) return true;

            bool clear = !IsObstructed(target);
            if (!heard && !clear) return true;
            float gain = _noticeProfile.GainPerSecond(distance, crouching, heard, _detectionRadius);
            if (gain <= _noticeGain) return true;
            _noticeGain = gain;
            _noticeActor = actor;
            _noticeConfirm = distance <= _detectionRadius && (clear || distance <= _noticeProfile.closeDistance);
            return true;
        }

        private void EndNoticeScan()
        {
            float elapsed = Mathf.Min(Time.time - _lastNoticeTime, 1f);
            _lastNoticeTime = Time.time;
            Vector3 focus = _noticeActor != null ? _noticeActor.transform.position : _notice.Focus;
            if (_notice.Step(_noticeProfile, elapsed, _noticeGain, focus, _noticeConfirm) && !HasTarget)
                AcquireTarget(_noticeActor.transform, false);
        }

        // 놓친 표적이 살아 있으면 사라진 쪽을 잠시 더 살핀다.
        private void RemainNotice(Transform lost)
        {
            if (!_noticeEligible || !_noticeProfile.IsEnabled) return;
            _lastNoticeTime = Time.time;
            if (lost != null && lost.GetComponentInParent<GameActor>() is { IsCombatAvailable: true })
                _notice.Remain(_noticeProfile, lost.position);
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
