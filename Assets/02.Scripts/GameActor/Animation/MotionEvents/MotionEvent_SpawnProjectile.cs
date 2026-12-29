using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UPlayGround.Components;
using UPlayGround.Manager;
using UPlayGround.Data.Projectile;
using UPlayGround.Data.Ability;
using UPlayGround.Gameplay.Ability;
using UPlayGround.Animation;
using System.Collections.Generic;

namespace UPlayGround.Data.Event
{
    public enum ProjectileTargetMode
    {
        Forward,
        LockOnTarget,
        EnemySkillTarget,
        TargetPosition,
        TelegraphPosition
    }

    /// <summary>
    /// 투사체 발사 이벤트
    /// </summary>
    [Serializable]
    [MovedFrom(true, sourceAssembly: "Assembly-CSharp")]
    [MotionEventDescriptor("SpawnProjectile", "VFX / SFX", 0, "투사체를 지정 위치에서 발사합니다.", "projectile", "bullet", "arrow", "shot", "투사체", "화살")]
    public class SpawnProjectileEvent : MotionEventBase
    {
        [Header("Weapon Aim")]
        public bool suppressWeaponAim;
        [Min(0f)] public float weaponAimBlendIn = 0.2f;
        [Min(0f)] public float weaponAimBlendOut = 0.12f;
        [Tooltip("TargetPosition·지면 투영 발사에서도 상체와 팔을 실제 착탄점으로 조준한다. 자세만 보정하며 발사 방향은 바꾸지 않는다.")]
        public bool aimPoseAtResolvedTarget;

        /// <summary>무기 조준 IK가 이 발사 구간에서 자세를 보정하는지 여부.</summary>
        public bool UsesWeaponAimPose => !suppressWeaponAim
            && (aimPoseAtResolvedTarget
                || (!projectTargetToGround && (targetMode == ProjectileTargetMode.Forward || targetMode == ProjectileTargetMode.LockOnTarget)));

        /// <summary>조준 대상 좌표를 이 발사가 실제로 향하는 점(오프셋·지면 투영)으로 바꾼다.</summary>
        public Vector3 ResolveWeaponAimPoint(Vector3 targetPoint)
        {
            targetPoint += targetOffset;
            return aimPoseAtResolvedTarget && projectTargetToGround ? ProjectToGround(targetPoint) : targetPoint;
        }

        /// <summary>대상이 없을 때 플레이어 정면 폴백 착탄점을 자세 조준점으로 쓴다.</summary>
        public bool TryGetFallbackWeaponAimPoint(Transform actorRoot, out Vector3 point)
        {
            point = default;
            if (!aimPoseAtResolvedTarget || targetMode != ProjectileTargetMode.TargetPosition
                || playerTargetFallbackDistance <= 0f || actorRoot == null) return false;
            point = ResolveWeaponAimPoint(actorRoot.position
                + Vector3.ProjectOnPlane(actorRoot.forward, Vector3.up).normalized * playerTargetFallbackDistance);
            return true;
        }

        private static readonly List<ProjectilePatternShot> PatternShots = new(16);

        [Header("Projectile Setting")]
        public BaseProjectile projectilePrefab;
        public ProjectileDefinitionSO projectileDefinition;
        [SerializeReference] public ProjectileSpawnPattern spawnPattern = new SingleShotPattern();
        public string spawnPointName;             // 스폰 기준 본/트랜스폼 이름
        public Vector3 spawnOffset;               // 위치 보정 (로컬)
        public Vector3 rotationOffset;            // 방향 보정 오일러 각도
        public bool useSpawnRotation = true;      // 스폰 포인트 회전을 기준으로 할지
        [Tooltip("AbilityAttackInfo.hitPhases 인덱스. -1이면 레거시 damage 값을 사용합니다.")]
        public int hitPhaseIndex = -1;

        public enum LightRelease { Any, Early, Full }
        [Tooltip("약공격을 모으는 동작에서 놓은 시점에 맞는 탄만 발사한다.")]
        public LightRelease lightRelease;
        [Min(0)] public int requiredBladeEnergy;
        [Tooltip("연속 발사의 회차. 첫 발은 0입니다.")] [Min(0)] public int volleyIndex;
        public bool spendStar;
        [Tooltip("레거시 폴백 전용. 신규 투사체는 hitPhaseIndex로 Ability 히트 페이즈를 사용하세요.")]
        public float damage = 10f;
        [Min(0f)] public float barrelBlendTime;
        public Material trailMaterial;
        public Color trailTint = Color.white;
        [Min(0)] public float trailSeconds, trailWidth;

        [Header("Targeting Setting")]
        public ProjectileTargetMode targetMode = ProjectileTargetMode.Forward;
        public Vector3 targetOffset;
        public bool projectTargetToGround;
        public LayerMask groundLayerMask = -1;
        public float groundProbeHeight = 10f;
        public float groundProbeDistance = 20f;
        [Tooltip("플레이어 TargetPosition 전용. 공격 보조 대상이 없으면 액터 정면의 이 거리로 발사한다. 0이면 기존 동작을 유지한다.")]
        [Min(0f)] public float playerTargetFallbackDistance;

        [Header("Move Setting")]
        public float speed = 10f;
        public float duration = 3f;
        public bool overrideDefinitionSpeed;
        public bool overrideDefinitionDuration;

        [Header("Hit Setting")]
        [Tooltip("Player/Monster 오너는 ActorDefinition 또는 ActorType 기본 규칙으로 자동 결정한다. 그 외 액터의 fallback 값으로 사용한다.")]
        public LayerMask targetHitLayer;
        public string hitParticleName;

        internal bool IsCompanionShot => hitPhaseIndex >= 0 && !projectTargetToGround
            && targetMode is ProjectileTargetMode.Forward or ProjectileTargetMode.LockOnTarget;

        public override string GetDisplayName() => "Projectile";

        public override string GetShortLabel()
        {
            if (projectileDefinition != null)
                return $"Spawn: {projectileDefinition.name}";
            if (projectilePrefab != null)
                return $"Spawn: {projectilePrefab.name}";
            return "Projectile: (None)";
        }

        public override void Execute(GameObject target)
        {
            var actor = target.GetComponent<GameActor>();
            if (actor == null) return;
            if (actor is PlayerActor caster && caster.GetCombat()?.CurrentAttackData is { } current)
            {
                if (current.canHoldLight && caster.PlayerController?.CurrentState is State.PlayerAttackState state
                    && state.DeferLightShot()) return;
                if (lightRelease != LightRelease.Any &&
                    (!current.heldLight || current.fullLight != (lightRelease == LightRelease.Full))) return;
            }
            if (requiredBladeEnergy > 0 && (actor is not PlayerActor wielder ||
                (wielder.GetCombat()?.CurrentAttackData?.spentBladeEnergy ?? 0) < requiredBladeEnergy)) return;
            if (spendStar && actor.Techniques?.SpendOne() != true) return;
            if (actor is CompanionActor companion && (!IsCompanionShot || companion.ShotTarget == null)) return;
            ProjectileDefinitionSO resolvedDefinition = ResolveDefinition(actor);
            bool usesLegacyCompatibility = false;
            if (resolvedDefinition == null && projectilePrefab != null && Svc.Projectile != null)
            {
                resolvedDefinition = LegacyProjectileDefinitionCache.GetOrCreate(projectilePrefab);
                usesLegacyCompatibility = resolvedDefinition != null;
            }
            if (resolvedDefinition == null && projectilePrefab == null) return;
            target.GetComponent<UPlayGround.MovementController.MotionWarpController>()?.CommitTargetTracking();

            // 스폰 기준점 (무기 본/트랜스폼)
            Transform spawnPoint = string.IsNullOrEmpty(spawnPointName)
                ? target.transform
                : FindTransformByName(target.transform, spawnPointName) ?? target.transform;

            // 물리적 이동 궤적 (캐릭터 정면 수평)
            Vector3 flyDirection = target.transform.forward;
            flyDirection.y = 0f;
            if (flyDirection == Vector3.zero) flyDirection = target.transform.forward;
            flyDirection.Normalize();

            // 무기의 현재 회전값 및 축 보정
            Quaternion weaponRot = useSpawnRotation ? spawnPoint.rotation : target.transform.rotation;
            weaponRot *= Quaternion.Euler(rotationOffset);

            Vector3 weaponUp = weaponRot * Vector3.up;
            Vector3 projectedUp = Vector3.ProjectOnPlane(weaponUp, flyDirection).normalized;

            if (projectedUp == Vector3.zero)
            {
                projectedUp = Vector3.up;
            }

            Vector3 worldPos = spawnPoint.TransformPoint(spawnOffset);
            bool hasTargetPosition = TryResolveTargetPosition(actor, worldPos, flyDirection, out Vector3 targetPosition);
            if (TryResolveWeaponAim(actor, out Vector3 aimPosition, out _))
            {
                targetPosition = aimPosition;
                hasTargetPosition = true;
            }

            if (hasTargetPosition)
            {
                targetPosition += targetOffset;
                if (projectTargetToGround)
                    targetPosition = ProjectToGround(targetPosition);

                Vector3 targetDirection = targetPosition - worldPos;
                if (targetDirection.sqrMagnitude > 0.001f)
                {
                    flyDirection = targetDirection.normalized;
                    projectedUp = Vector3.ProjectOnPlane(weaponUp, flyDirection).normalized;
                    if (projectedUp == Vector3.zero)
                        projectedUp = Vector3.up;
                }

                if (projectilePrefab is AOEProjectile
                    || resolvedDefinition?.motion is StationaryProjectileMotion)
                    worldPos = targetPosition;
            }

            Quaternion finalRot = Quaternion.LookRotation(flyDirection, projectedUp);

            if (resolvedDefinition != null && Svc.Projectile != null)
            {
                SpawnDefinitionProjectiles(
                    actor,
                    resolvedDefinition,
                    worldPos,
                    flyDirection,
                    hasTargetPosition,
                    targetPosition,
                    usesLegacyCompatibility);
                if (actor is MonsterActor definitionMonster)
                    definitionMonster.Combat?.CompleteDangerRing();
                return;
            }

            var instance = GameObject.Instantiate(projectilePrefab, worldPos, finalRot);
            var projectile = instance.GetComponent<BaseProjectile>();

            if (projectile != null)
            {
                LayerMask hitLayer = ResolveTargetHitLayer(actor);
                AttackData attackTemplate = ResolveProjectileAttackData(actor);
                projectile.Initialize(
                    worldPos,
                    flyDirection,
                    damage,
                    speed,
                    actor,
                    duration,
                    hitLayer,
                    hitParticleName,
                    attackTemplate);

                if (hasTargetPosition && projectile is AOEProjectile aoeProjectile)
                    aoeProjectile.SetCenterPosition(targetPosition);

                if (hasTargetPosition && projectile is ArcingProjectile arcingProjectile)
                    arcingProjectile.SetTargetPosition(targetPosition);
            }

            if (actor is MonsterActor monsterActor)
                monsterActor.Combat?.CompleteDangerRing();
        }

        private LayerMask ResolveTargetHitLayer(GameActor actor)
        {
            if (actor == null) return targetHitLayer;

            LayerMask actorTargetLayer = actor.GetAttackTargetLayerMask();
            return actorTargetLayer.value != 0 ? actorTargetLayer : targetHitLayer;
        }

        private bool TryResolveWeaponAim(GameActor actor, out Vector3 position, out Transform aimTarget)
        {
            position = default;
            aimTarget = null;
            if (actor is CompanionActor companion)
            {
                aimTarget = companion.ShotTarget;
                if (aimTarget == null) return false;
                position = GetActorTargetPosition(aimTarget, true);
                return true;
            }
            return !suppressWeaponAim && !projectTargetToGround
                && (targetMode == ProjectileTargetMode.Forward || targetMode == ProjectileTargetMode.LockOnTarget)
                && actor.Animator is PlayerActorAnimator animator
                && animator.TryGetWeaponAimTarget(out position, out aimTarget);
        }

        private ProjectileDefinitionSO ResolveDefinition(GameActor actor)
        {
            if (projectileDefinition != null)
                return projectileDefinition;
            if (hitPhaseIndex < 0)
                return null;
            if (actor is PlayerActor player)
                return player.GetCombat()?.GetProjectileDefinition(hitPhaseIndex);
            if (actor is CompanionActor companion)
                return companion.GetShotDefinition(hitPhaseIndex);
            return actor.GetComponent<EnemyCombat>()?.GetProjectileDefinition(hitPhaseIndex);
        }

        private void SpawnDefinitionProjectiles(
            GameActor actor,
            ProjectileDefinitionSO definition,
            Vector3 origin,
            Vector3 forward,
            bool hasTargetPosition,
            Vector3 targetPosition,
            bool usesLegacyCompatibility)
        {
            LayerMask hitLayer = ResolveTargetHitLayer(actor);
            Transform targetTransform = ResolveTargetTransform(actor);

            // 플레이어 지면 지정은 위에서 결정한 보조 대상·폴백 좌표를 끝까지 유지한다.
            if (actor is not CompanionActor && !UsesPlayerTargetFallback(actor) && actor.Abilities != null
                && actor.Abilities.TryGetPrimaryTargetReservation(
                    out AbilityTargetReservation reservation)
                && reservation.IsConfirmed
                && reservation.Mode != AbilityTargetingMode.None)
            {
                forward = reservation.Direction;
                hasTargetPosition = true;
                targetPosition = reservation.Position;
                targetTransform = reservation.Target != null
                    ? reservation.Target.transform
                    : null;
                if (targetMode == ProjectileTargetMode.EnemySkillTarget)
                {
                    // 예약한 위치는 유지하고 발밑 기준 좌표에 몸통 높이만 반영한다.
                    if (targetTransform != null)
                        targetPosition += GetActorTargetPosition(targetTransform, !projectTargetToGround)
                                          - targetTransform.position;
                    targetPosition += targetOffset;
                    if (projectTargetToGround)
                        targetPosition = ProjectToGround(targetPosition);
                    Vector3 targetDirection = targetPosition - origin;
                    if (targetDirection.sqrMagnitude > 0.000001f)
                        forward = targetDirection.normalized;
                }
            }

            if (TryResolveWeaponAim(actor, out Vector3 aimPosition, out Transform aimTarget))
            {
                targetPosition = aimPosition + targetOffset;
                targetTransform = aimTarget;
                hasTargetPosition = true;
                Vector3 aimDirection = targetPosition - origin;
                if (aimDirection.sqrMagnitude > 0.000001f) forward = aimDirection.normalized;
            }

            if (spawnPattern is MultiTargetShotPattern multiTarget
                && actor.GetComponent<EnemyCombat>() is { } enemyCombat
                && enemyCombat.SkillTargetList != null
                && enemyCombat.SkillTargetList.Count > 0)
            {
                int count = Mathf.Min(multiTarget.maxTargets, enemyCombat.SkillTargetList.Count);
                for (int i = 0; i < count; i++)
                {
                    Transform multiTransform = enemyCombat.SkillTargetList[i]?.GetTransform();
                    if (multiTransform == null) continue;
                    Vector3 multiPosition = GetActorTargetPosition(multiTransform,
                        targetMode == ProjectileTargetMode.EnemySkillTarget && !projectTargetToGround) + targetOffset;
                    if (projectTargetToGround)
                        multiPosition = ProjectToGround(multiPosition);
                    Vector3 multiDirection = (multiPosition - origin).normalized;
                    SpawnRequest(
                        actor, definition, origin, multiDirection, hitLayer,
                        true, multiPosition, multiTransform, 0f,
                        usesLegacyCompatibility, count);
                }
                return;
            }

            PatternShots.Clear();
            (spawnPattern ?? new SingleShotPattern()).Build(forward, PatternShots);
            for (int i = 0; i < PatternShots.Count; i++)
            {
                ProjectilePatternShot shot = PatternShots[i];
                SpawnRequest(
                    actor, definition, origin, shot.Direction, hitLayer,
                    hasTargetPosition, targetPosition, targetTransform, shot.Delay,
                    usesLegacyCompatibility, PatternShots.Count);
            }
        }

        private void SpawnRequest(
            GameActor actor,
            ProjectileDefinitionSO definition,
            Vector3 origin,
            Vector3 shotDirection,
            LayerMask hitLayer,
            bool hasTargetPosition,
            Vector3 targetPosition,
            Transform targetTransform,
            float delay,
            bool usesLegacyCompatibility,
            int environmentImpulseDivisor)
        {
            Svc.Projectile.Spawn(new ProjectileSpawnRequest
            {
                definition = definition,
                owner = actor.gameObject,
                origin = origin,
                logicalOrigin = actor.transform.position,
                barrelBlendTime = barrelBlendTime,
                trailMaterial = trailMaterial,
                trailTint = trailTint,
                trailSeconds = trailSeconds,
                trailWidth = trailWidth,
                direction = shotDirection,
                volleyIndex = volleyIndex,
                hasTargetPosition = hasTargetPosition,
                targetPosition = targetPosition,
                targetTransform = targetTransform,
                orbitCenter = actor.transform,
                hitPhaseIndex = hitPhaseIndex,
                hitLayers = hitLayer,
                damageScale = 1f,
                environmentImpulseDivisor = environmentImpulseDivisor,
                generation = 0,
                delay = delay,
                legacyDamage = damage,
                speedOverride = usesLegacyCompatibility || overrideDefinitionSpeed ? speed : 0f,
                durationOverride = usesLegacyCompatibility || overrideDefinitionDuration ? duration : 0f,
                hitEffectOverride = hitParticleName,
            });
        }

        private Transform ResolveTargetTransform(GameActor actor)
        {
            if (actor is CompanionActor companion) return companion.ShotTarget;
            if (UsesPlayerTargetFallback(actor))
                return ResolvePlayerAssistedTarget((PlayerActor)actor);
            if (targetMode == ProjectileTargetMode.LockOnTarget)
                return CameraManager.Instance != null ? CameraManager.Instance.GetLockOnTarget() : null;
            EnemyCombat combat = actor != null ? actor.GetComponent<EnemyCombat>() : null;
            if (combat?.SkillTargetList != null && combat.SkillTargetList.Count > 0)
                return combat.SkillTargetList[0]?.GetTransform();
            return targetMode == ProjectileTargetMode.TargetPosition && CameraManager.Instance != null
                ? CameraManager.Instance.GetLockOnTarget()
                : null;
        }

        private AttackData ResolveProjectileAttackData(GameActor actor)
        {
            if (actor == null || hitPhaseIndex < 0)
                return null;

            if (actor is CompanionActor companion)
                return companion.CreateProjectileAttackData(hitPhaseIndex);
            if (actor is PlayerActor playerActor)
                return playerActor.GetCombat()?.CreateProjectileAttackData(hitPhaseIndex);

            EnemyCombat enemyCombat = actor.GetComponent<EnemyCombat>();
            return enemyCombat != null
                ? enemyCombat.CreateProjectileAttackData(hitPhaseIndex)
                : null;
        }

        private bool TryResolveTargetPosition(GameActor actor, Vector3 spawnPosition, Vector3 fallbackDirection, out Vector3 position)
        {
            position = spawnPosition + fallbackDirection.normalized * Mathf.Max(0f, speed);
            if (actor is CompanionActor) return false;
            Vector3 resolvedPosition;

            switch (targetMode)
            {
                case ProjectileTargetMode.Forward:
                    return false;

                case ProjectileTargetMode.LockOnTarget:
                    if (TryGetLockOnTargetPosition(out resolvedPosition))
                    {
                        position = resolvedPosition;
                        return true;
                    }
                    return false;

                case ProjectileTargetMode.EnemySkillTarget:
                    if (TryGetEnemySkillTargetPosition(actor, out resolvedPosition, !projectTargetToGround))
                    {
                        position = resolvedPosition;
                        return true;
                    }
                    return false;

                case ProjectileTargetMode.TargetPosition:
                    if (UsesPlayerTargetFallback(actor))
                    {
                        Transform assistedTarget = ResolvePlayerAssistedTarget((PlayerActor)actor);
                        position = assistedTarget != null
                            ? assistedTarget.position
                            : actor.transform.position + Vector3.ProjectOnPlane(actor.transform.forward, Vector3.up).normalized
                              * playerTargetFallbackDistance;
                        return true;
                    }
                    if (TryGetPrimaryTargetPosition(actor, out resolvedPosition))
                    {
                        position = resolvedPosition;
                        return true;
                    }
                    return false;

                case ProjectileTargetMode.TelegraphPosition:
                    if (TryGetTelegraphPosition(actor, out resolvedPosition))
                    {
                        position = resolvedPosition;
                        return true;
                    }
                    return false;

                default:
                    return false;
            }
        }

        private static bool TryGetPrimaryTargetPosition(GameActor actor, out Vector3 position)
        {
            if (TryGetEnemySkillTargetPosition(actor, out position))
                return true;

            return TryGetLockOnTargetPosition(out position);
        }

        private bool UsesPlayerTargetFallback(GameActor actor)
            => actor is PlayerActor && targetMode == ProjectileTargetMode.TargetPosition
               && playerTargetFallbackDistance > 0f;

        private static Transform ResolvePlayerAssistedTarget(PlayerActor player)
        {
            PlayerCombat combat = player.GetCombat();
            Transform preferred = combat?.CurrentAttackPreferredTarget;
            if (preferred != null) return preferred;
            // 공격 진입 시 확정한 조준 대상은 근접 워프 반경 밖에서도 유지된다.
            if (player.Animator is PlayerActorAnimator animator
                && animator.TryGetWeaponAimTarget(out _, out Transform aimTarget) && aimTarget != null)
                return aimTarget;
            // 무기 조준 IK를 사용하지 않는 활·방패도 원거리 락온 위치를 유지한다.
            Transform lockOnTarget = Services.TryGet<ILockOnTargetService>(out var lockOnService)
                ? lockOnService.GetLockOnTarget()
                : null;
            if (lockOnTarget != null) return lockOnTarget;
            return combat?.FindNormalAttackFacingTarget();
        }

        private static bool TryGetLockOnTargetPosition(out Vector3 position)
        {
            position = default;

            Transform lockOnTarget = CameraManager.Instance != null
                ? CameraManager.Instance.GetLockOnTarget()
                : null;
            if (lockOnTarget == null)
                return false;

            position = lockOnTarget.position;
            return true;
        }

        private static bool TryGetEnemySkillTargetPosition(GameActor actor, out Vector3 position, bool aimAtBody = false)
        {
            position = default;

            EnemyCombat combat = actor != null ? actor.GetComponent<EnemyCombat>() : null;
            if (combat == null || combat.SkillTargetList == null || combat.SkillTargetList.Count == 0)
                return false;

            Transform targetTransform = combat.SkillTargetList[0]?.GetTransform();
            if (targetTransform == null)
                return false;

            position = GetActorTargetPosition(targetTransform, aimAtBody);
            return true;
        }

        private static Vector3 GetActorTargetPosition(Transform target, bool aimAtBody)
        {
            // 지면 지정 공격은 루트 좌표를 유지하고 직접 사격만 캡슐 중심을 조준한다.
            if (aimAtBody && target.TryGetComponent(out CapsuleCollider capsule))
                return capsule.transform.TransformPoint(capsule.center);
            return target.position;
        }

        private static bool TryGetTelegraphPosition(GameActor actor, out Vector3 position)
        {
            position = default;

            EnemyCombat combat = actor != null ? actor.GetComponent<EnemyCombat>() : null;
            if (combat == null)
                return false;

            position = combat.GetCurrentAttackPosition();
            return true;
        }

        private Vector3 ProjectToGround(Vector3 position)
        {
            Vector3 origin = position + Vector3.up * Mathf.Max(0f, groundProbeHeight);
            float distance = Mathf.Max(0.01f, groundProbeHeight + groundProbeDistance);

            return Physics.Raycast(origin, Vector3.down, out RaycastHit hit, distance, groundLayerMask, QueryTriggerInteraction.Ignore)
                ? hit.point
                : position;
        }

        private Transform FindTransformByName(Transform parent, string name)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>())
            {
                if (child.name == name) return child;
            }
            return null;
        }

        public override void OnCompleteEvent(GameObject target)
        {
        }
    }
}
