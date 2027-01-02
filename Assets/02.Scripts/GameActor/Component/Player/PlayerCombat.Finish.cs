using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Path;
using UPlayGround.Animation;
using UPlayGround.Combat;
using UPlayGround.Data;
using UPlayGround.Data.Combat;
using UPlayGround.Manager;
using UPlayGround.UI;
using UPlayGround.Input;
using UPlayGround.Gameplay.Tag;
using UPlayGround.MovementController;
using UPlayGround.Debugging;
using UPlayGround.Data.Event;

namespace UPlayGround.Components
{
    public partial class PlayerCombat : PlayerActorComponent, UPlayGround.Combat.ICombatCollisionExecutor, IDebugGizmoProvider
    {
        #region Finish Attack

        public bool IsFinishableTarget(Transform target, bool requirePositionCheck = true)
        {
            if (DefenseController?.Rules != null) return false;
            MonsterActor monsterActor = ResolveFinishTarget(target);
            if (monsterActor == null || !monsterActor.CanTakeDamage()) return false;
            var policy = Svc.Party?.ExecutionPolicy;
            if (policy == null || !policy.CanExecute(monsterActor.Grade,
                    monsterActor.GetCurrentHealth(), monsterActor.MaxHealth, IsInFinishAttackBreakState(monsterActor)))
                return false;

            if (!requirePositionCheck)
                return true;

            if (GetAttackWarpTarget(monsterActor.transform, policy.searchRange) == null)
                return false;

            Vector3 dir = monsterActor.transform.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > policy.searchRange * policy.searchRange) return false;
            if (dir.sqrMagnitude <= 0.001f) return true;

            return Vector3.Angle(transform.forward, dir) <= policy.searchAngle;
        }

        public Transform FindFinishableTarget()
        {
            if (DefenseController?.Rules != null) return null;
            var policy = Svc.Party?.ExecutionPolicy;
            if (policy == null) return null;
            Vector3    origin  = transform.position;
            Collider[] hits    = Physics.OverlapSphere(origin, policy.searchRange, _targetLayerMask);

            Transform bestTarget   = null;
            float     bestDistSq   = float.MaxValue;
            Transform lockOnTarget = CameraManager.Instance.GetLockOnTarget();

            foreach (var hit in hits)
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;

                MonsterActor monsterActor = ResolveFinishTarget(hit.transform);
                if (monsterActor == null || !IsFinishableTarget(monsterActor.transform)) continue;

                Vector3 dir = monsterActor.transform.position - origin;
                dir.y = 0f;

                if (lockOnTarget != null &&
                    (monsterActor.transform == lockOnTarget || lockOnTarget.IsChildOf(monsterActor.transform)))
                    return monsterActor.transform;

                float distSq = dir.sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    bestTarget = monsterActor.transform;
                }
            }
            return bestTarget;
        }

        private static MonsterActor ResolveFinishTarget(Transform target)
        {
            if (target == null) return null;
            return target.GetComponent<MonsterActor>()
                   ?? target.GetComponentInParent<MonsterActor>();
        }

        private static bool IsInFinishAttackBreakState(MonsterActor monsterActor)
        {
            if (monsterActor.BreakGauge != null && monsterActor.BreakGauge.IsExposed)
                return true;

            PoiseStat poise = monsterActor.GetComponent<PoiseStat>();
            return poise != null && poise.IsPoiseBroken;
        }

        public Transform FindSpecialBreakAttackTarget() => SelectBreakTarget()?.transform;

        internal LayerMask BreakObstacleMask => _attackAssistObstacleLayers;

        internal SpecialBreakAttackAsset.RangedShot BreakShot => _equipment && _specialBreakAttackData
            ? _specialBreakAttackData.GetShot(_equipment.GetMainWeaponType()) : null;

        internal bool IsLinkedBreak(MonsterActor enemy) => enemy.BreakGauge.HasLink && IsRemote(enemy);

        public bool IsRemote(MonsterActor enemy)
        {
            Vector3 delta = enemy.transform.position - transform.position;
            delta.y = 0;
            return delta.magnitude > (_specialBreakAttackData != null
                ? _specialBreakAttackData.searchRange : _specialBreakAttackSearchRange);
        }

        internal bool CanReachBreak(MonsterActor enemy)
        {
            if (!enemy || !enemy.isActiveAndEnabled || !enemy.CanTakeDamage()
                || !enemy.BreakGauge || !enemy.BreakGauge.IsExposed || enemy.BreakGauge.ExposureLocked) return false;
            Vector3 delta = enemy.transform.position - transform.position;
            Vector3 flat = new Vector3(delta.x, 0, delta.z);
            if (flat.sqrMagnitude <= .001f) return false;
            bool linked = enemy.BreakGauge.HasLink;
            var shot = BreakShot;
            var dash = _specialBreakAttackData?.linkDash;
            if (shot != null)
            {
                if (delta.sqrMagnitude > shot.range * shot.range
                    || (!linked && Vector3.Angle(transform.forward, flat) > _specialBreakAttackData.searchAngle)
                    || (linked && (dash == null || !dash.Allows(delta, true,
                        _playerActor.PlayerController.Motor.GroundingStatus.IsStableOnGround, false)))) return false;

                // 사격은 몸이 통과할 공간 대신 발사선이 열려 있는지 확인한다.
                return !Physics.Linecast(transform.position + Vector3.up, enemy.BreakAimPoint,
                    BreakObstacleMask, QueryTriggerInteraction.Ignore);
            }
            if (!IsRemote(enemy) && !linked)
                return Vector3.Angle(transform.forward, flat) <= (_specialBreakAttackData != null
                    ? _specialBreakAttackData.searchAngle : _specialBreakAttackSearchAngle);
            var motor = _playerActor.PlayerController.Motor;
            if (dash == null || !dash.Allows(delta, linked, motor.GroundingStatus.IsStableOnGround, false))
                return false;
            float radius = motor.Capsule.radius;
            Vector3 bottom = transform.position + Vector3.up * (radius + .15f);
            Vector3 top = transform.position + Vector3.up * (motor.Capsule.height - radius);
            return !Physics.CapsuleCast(bottom, top, radius, delta.normalized, delta.magnitude,
                _attackAssistObstacleLayers, QueryTriggerInteraction.Ignore);
        }

        private MonsterActor SelectBreakTarget()
        {
            var exposed = MonsterActor.ExposedMonsters;
            Transform locked = CameraManager.Instance.GetLockOnTarget();
            MonsterActor best = null;
            bool remote = true, preferred = false;
            float nearest = float.MaxValue;
            for (int i = 0; i < exposed.Count; i++)
            {
                var enemy = exposed[i];
                if (!CanReachBreak(enemy)) continue;
                bool far = IsRemote(enemy);
                bool focus = locked && (locked == enemy.transform || locked.IsChildOf(enemy.transform));
                float distance = (enemy.transform.position - transform.position).sqrMagnitude;
                if (best && (far != remote ? far : focus != preferred ? !focus : distance >= nearest)) continue;
                best = enemy;
                remote = far;
                nearest = distance;
                preferred = focus;
            }
            return best;
        }

        public List<IEnemyAIController> GetEnemyAIControllersInRadius(float radius)
        {
            var        result = new List<IEnemyAIController>();
            FillEnemyAIControllersInRadius(radius, result);
            return result;
        }

        public void FillEnemyAIControllersInRadius(float radius, List<IEnemyAIController> result, Vector3? origin = null)
        {
            _targetingController?.FillEnemyControllers(radius, _targetLayerMask, result, origin);
        }

        #endregion

        #region Homing Target Search

        /// <summary>이동 가능 여부와 독립적으로 일반 공격의 회전 대상을 유지한다.</summary>
        public Transform FindNormalAttackFacingTarget(MotionSet motion = null)
            => FindAttackFacingTarget(AttackAssistSearchRange, _attackAssistSearchAngle, motion);

        /// <summary>방어를 시작할 때 바라볼 적. 이동 입력이 있으면 그쪽, 없으면 정면의 적을 고른다.</summary>
        public Transform FindGuardFacingTarget(float range) => FindAttackFacingTarget(range, 180f);

        /// <summary>접근 공격의 입력 방향에 맞는 대상을 선택한다.</summary>
        public Transform FindDashAttackFacingTarget()
            => FindAttackFacingTarget(DashAttackAssistSearchRange, _attackAssistSearchAngle);

        // 워프의 물리적 상한만으로 멀리 있는 적까지 선택하지 않는다.
        internal float UltimateAssistRange => Mathf.Min(WarpMaxDistance, DashAttackAssistSearchRange);

        // 앞선 시전자가 적을 통과한 경우도 포함한다. 이동 입력으로 궁극기 방향을 덮지 않는다.
        public Transform FindUltimateTarget(Transform preferred = null)
        {
            if (preferred == null) preferred = CameraManager.Instance?.GetLockOnTarget();
            if (preferred != null && preferred.gameObject.activeInHierarchy
                && GetAttackWarpTarget(preferred, UltimateAssistRange) != null)
                return preferred;

            return _targetingController?.FindAttackTarget(UltimateAssistRange, 180f, Vector3.zero,
                _targetLayerMask, _attackAssistObstacleLayers, _attackAssistMaxHeightDifference);
        }

        internal void FaceUltimateTarget(Transform target)
        {
            var motor = _playerActor.PlayerController.Motor;
            Vector3 direction = Vector3.ProjectOnPlane(target.position - motor.TransientPosition, motor.CharacterUp);
            if (direction.sqrMagnitude > 0.0001f)
                motor.SetRotation(Quaternion.LookRotation(direction, motor.CharacterUp));
        }

        /// <summary>명시적 조준 대상도 해당 공격의 접근 반경 밖이면 이동 워프에서 제외한다.</summary>
        public Transform GetAttackWarpTarget(Transform target, float searchRange)
        {
            if (target == null) return null;
            return _targetingController != null && _targetingController.CanSelectTarget(target,
                searchRange, _attackAssistMaxHeightDifference, _attackAssistObstacleLayers) ? target : null;
        }

        private Transform FindAttackFacingTarget(float searchRange, float searchAngle, MotionSet motion = null)
        {
            Vector3 direction = _playerActor?.PlayerController != null
                ? _playerActor.PlayerController.MoveInputVector
                : Vector3.zero;
            // 가까운 적의 존재는 이동 생략 조건이지 회전 대상 취소 조건이 아니다.
            return _targetingController?.FindAttackTarget(searchRange,
                ResolveAttackFacingSearchAngle(searchAngle, direction, motion), direction,
                _targetLayerMask, _attackAssistObstacleLayers, _attackAssistMaxHeightDifference);
        }

        private float ResolveAttackFacingSearchAngle(float searchAngle, Vector3 direction, MotionSet motion)
        {
            if (direction.sqrMagnitude <= 0.0001f)
                return _freeAttackFacingSearchAngle;

            float limit = Mathf.Min(searchAngle, _freeAttackFacingSearchAngle);
            return Mathf.Min(limit, MotionWarpController.GetOpeningAimLimit(motion));
        }
        #endregion
    }
}
