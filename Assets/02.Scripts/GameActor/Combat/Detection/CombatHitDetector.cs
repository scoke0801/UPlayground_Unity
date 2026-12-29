using System.Collections.Generic;
using UnityEngine;

namespace UPlayGround.Combat
{
    public static class CombatHitDetector
    {
        private const int DamageableCacheLimit = 512;

        // Collider→IDamageable 해석 결과 캐시. 매 프레임 GetComponentInParent 계층 탐색을 반복하지 않도록
        // 한다. 피격 대상이 아닌 콜라이더(null)도 캐시해 환경 콜라이더의 반복 탐색을 막는다.
        // 키는 참조 동등성으로 비교되므로(파괴된 콜라이더는 잔존) 상한 도달 시 통째로 비운다.
        // Overlap이 돌려주는 콜라이더는 항상 현재 프레임 살아있는 인스턴스라 조회 자체는 안전하다.
        private static readonly Dictionary<Collider, IDamageable> _damageableCache = new();

        private static bool _bufferOverflowWarned;
        private static int _environmentLayerMask = -1;

        // Enter Play Mode Options(도메인 리로드 비활성)에서도 정적 상태가 새 세션에 누수되지 않도록 초기화한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _damageableCache.Clear();
            _bufferOverflowWarned = false;
            _environmentLayerMask = -1;
        }

        /// <summary>자동 조준 마스크를 바꾸지 않고 실제 타격 질의에만 환경 대상을 포함한다.</summary>
        public static LayerMask IncludeEnvironmentTargets(LayerMask actorLayers)
        {
            if (_environmentLayerMask == -1) _environmentLayerMask = LayerMask.GetMask("InteractableObject");
            return actorLayers.value | _environmentLayerMask;
        }

        public static int DetectAttachedHits(
            Transform ownerRoot,
            IReadOnlyList<CombatHitbox> hitboxes,
            LayerMask targetLayer,
            Collider[] overlapBuffer,
            ISet<IDamageable> ignoredDamageables,
            ISet<IDamageable> collectedDamageables,
            List<CombatHit> results,
            bool includeInvincibleTargets = false,
            float padding = 0f,
            CombatHitboxShape? bridge = null)
        {
            results.Clear();
            if (hitboxes == null || overlapBuffer == null || overlapBuffer.Length == 0)
                return 0;

            if (collectedDamageables == null)
                return 0;

            for (int i = 0; i < hitboxes.Count; i++)
            {
                CombatHitbox hitbox = hitboxes[i];
                if (hitbox == null || !hitbox.TryGetWorldShape(out CombatHitboxShape current))
                    continue;

                int sampleCount = 1;
                Vector3 sweepDirection = Vector3.zero;
                if (hitbox.UseSweep && hitbox.HasPreviousShape)
                {
                    float distance = Vector3.Distance(hitbox.PreviousShape.Center, current.Center);
                    // 중심 이동이 작아도 회전하는 칼끝은 멀리 움직인다.
                    if (bridge.HasValue && current.Type == CombatHitboxShapeType.Box)
                        distance += Quaternion.Angle(hitbox.PreviousShape.Rotation, current.Rotation)
                                    * Mathf.Deg2Rad * current.HalfExtents.magnitude;
                    sweepDirection = current.Center - hitbox.PreviousShape.Center;
                    sampleCount = Mathf.Clamp(
                        Mathf.CeilToInt(distance / hitbox.SweepStepDistance),
                        1,
                        hitbox.MaxSweepSteps);
                }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
                hitbox.BeginDebugDetectionSamples();
#endif
                for (int sample = 1; sample <= sampleCount; sample++)
                {
                    float t = sample / (float)sampleCount;
                    CombatHitboxShape shape = hitbox.HasPreviousShape
                        ? CombatHitboxShape.Lerp(hitbox.PreviousShape, current, t)
                        : current;
                    shape = shape.Expanded(padding);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    hitbox.AddDebugDetectionSample(shape);
#endif
                    CollectShapeHits(
                        ownerRoot,
                        shape,
                        targetLayer,
                        overlapBuffer,
                        ignoredDamageables,
                        collectedDamageables,
                        results,
                        includeInvincibleTargets,
                        sweepDirection,
                        null);
                }

                hitbox.CommitShape(current);
            }

            // 실제 날에 접점 우선권을 주고 같은 창의 대상별 중복 제한을 공유한다.
            if (bridge.HasValue && hitboxes.Count != 0)
                CollectShapeHits(ownerRoot, bridge.Value, targetLayer, overlapBuffer, ignoredDamageables,
                    collectedDamageables, results, includeInvincibleTargets, ownerRoot.forward, null);

            return results.Count;
        }

        /// <summary>
        /// Collision Event가 직접 소유한 명시적 Shape를 1회 질의한다.
        /// 부착형 경로와 동일한 owner 제외·Damageable 캐시·중복 제거·정책 판정을 공유한다.
        /// </summary>
        public static int DetectExplicitHits(
            Transform ownerRoot,
            in ResolvedCollisionShape resolvedShape,
            LayerMask targetLayer,
            Collider[] overlapBuffer,
            ISet<IDamageable> ignoredDamageables,
            ISet<IDamageable> collectedDamageables,
            List<CombatHit> results,
            bool includeInvincibleTargets = false,
            CombatHitboxShape? sweptShape = null)
        {
            results.Clear();
            if (overlapBuffer == null || overlapBuffer.Length == 0 || collectedDamageables == null)
                return 0;
            if (!resolvedShape.IsValid)
                return 0;

            CombatHitboxShape shape;
            if (sweptShape.HasValue)
                shape = sweptShape.Value;
            else if (!resolvedShape.TryGetWorldShape(out shape))
                return 0;

            CollectShapeHits(
                ownerRoot,
                shape,
                targetLayer,
                overlapBuffer,
                ignoredDamageables,
                collectedDamageables,
                results,
                includeInvincibleTargets,
                Vector3.zero,
                resolvedShape);

            return results.Count;
        }

        /// <summary>
        /// Shape 종류와 무관한 공용 수집 함수. 부착형 Sweep 샘플과 명시적 Shape가 함께 사용한다.
        /// <paramref name="directionPolicy"/>가 지정되면 명시적 Shape의 방향 정책이 우선한다.
        /// </summary>
        private static void CollectShapeHits(
            Transform ownerRoot,
            in CombatHitboxShape shape,
            LayerMask targetLayer,
            Collider[] overlapBuffer,
            ISet<IDamageable> ignoredDamageables,
            ISet<IDamageable> collected,
            List<CombatHit> results,
            bool includeInvincibleTargets,
            Vector3 preferredAttackDirection,
            ResolvedCollisionShape? directionPolicy)
        {
            if (UPlayGround.Manager.Services.TryGet<IEnvironmentCellHitService>(out var environment))
                environment.CollectCellHits(ownerRoot, shape, ignoredDamageables, collected, results);
            int hitCount = OverlapNonAlloc(shape, overlapBuffer, targetLayer);

            Collider[] hits = overlapBuffer;
            if (hitCount == overlapBuffer.Length)
            {
                if (!_bufferOverflowWarned)
                {
                    _bufferOverflowWarned = true;
                    Debug.LogWarning(
                        $"[CombatHitDetector] Overlap 버퍼({overlapBuffer.Length})가 가득 차 임시 배열을 할당합니다(GC). " +
                        "버퍼 크기 상향 또는 HitBox 범위 축소를 고려하세요. (이 경고는 1회만 출력)");
                }
                hits = OverlapAlloc(shape, targetLayer);
                hitCount = hits.Length;
            }

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = hits[i];
                if (hit == null)
                    continue;
                if (ownerRoot != null && (hit.transform == ownerRoot || hit.transform.IsChildOf(ownerRoot)))
                    continue;

                IDamageable damageable = ResolveDamageable(hit);
                if (IsUnityNull(damageable) || collected.Contains(damageable))
                    continue;

                bool deliverable = includeInvincibleTargets ? damageable.IsAlive() : damageable.CanTakeDamage();
                if (!deliverable || ignoredDamageables != null && ignoredDamageables.Contains(damageable))
                    continue;

                Vector3 hitPoint = hit.ClosestPoint(shape.Center);
                Vector3 attackDirection;
                if (directionPolicy.HasValue)
                {
                    attackDirection = directionPolicy.Value.ResolveAttackDirection(hitPoint, shape.Center, ownerRoot);
                }
                else
                {
                    attackDirection = preferredAttackDirection;
                    if (attackDirection.sqrMagnitude < 0.0001f)
                        attackDirection = hitPoint - shape.Center;
                    if (attackDirection.sqrMagnitude < 0.0001f && ownerRoot != null)
                        attackDirection = hit.transform.position - ownerRoot.position;
                    if (attackDirection.sqrMagnitude < 0.0001f)
                        attackDirection = ownerRoot != null ? ownerRoot.forward : Vector3.forward;
                    attackDirection = attackDirection.normalized;
                }

                collected.Add(damageable);
                results.Add(new CombatHit(
                    damageable,
                    hit,
                    hitPoint,
                    attackDirection));
            }
        }

        private static int OverlapNonAlloc(in CombatHitboxShape shape, Collider[] buffer, LayerMask targetLayer)
            => shape.Type switch
            {
                CombatHitboxShapeType.Box => Physics.OverlapBoxNonAlloc(
                    shape.Center,
                    shape.HalfExtents,
                    buffer,
                    shape.Rotation,
                    targetLayer,
                    QueryTriggerInteraction.Collide),
                CombatHitboxShapeType.Sphere => Physics.OverlapSphereNonAlloc(
                    shape.Center,
                    shape.Radius,
                    buffer,
                    targetLayer,
                    QueryTriggerInteraction.Collide),
                _ => Physics.OverlapCapsuleNonAlloc(
                    shape.Point0,
                    shape.Point1,
                    shape.Radius,
                    buffer,
                    targetLayer,
                    QueryTriggerInteraction.Collide),
            };

        private static Collider[] OverlapAlloc(in CombatHitboxShape shape, LayerMask targetLayer)
            => shape.Type switch
            {
                CombatHitboxShapeType.Box => Physics.OverlapBox(
                    shape.Center,
                    shape.HalfExtents,
                    shape.Rotation,
                    targetLayer,
                    QueryTriggerInteraction.Collide),
                CombatHitboxShapeType.Sphere => Physics.OverlapSphere(
                    shape.Center,
                    shape.Radius,
                    targetLayer,
                    QueryTriggerInteraction.Collide),
                _ => Physics.OverlapCapsule(
                    shape.Point0,
                    shape.Point1,
                    shape.Radius,
                    targetLayer,
                    QueryTriggerInteraction.Collide),
            };

        /// <summary>근접·투사체가 동일한 환경 Collider 허용 목록과 해석 캐시를 사용한다.</summary>
        public static IDamageable ResolveDamageable(Collider collider)
        {
            if (collider == null) return null;
            if (_damageableCache.TryGetValue(collider, out IDamageable cached))
            {
                if (!IsUnityNull(cached))
                    return cached is IEnvironmentHitRedirect redirect ? redirect.HitTarget : cached;

                if (cached is UnityEngine.Object)
                    _damageableCache.Remove(collider);
                else
                    return null;
            }

            IDamageable resolved = collider.GetComponent<IDamageable>();
            if (IsUnityNull(resolved))
                resolved = collider.GetComponentInParent<IDamageable>();
            if (_damageableCache.Count >= DamageableCacheLimit)
                _damageableCache.Clear();
            if (resolved is IEnvironmentColliderFilter filter && !filter.CanReceiveCollider(collider)) resolved = null;
            _damageableCache[collider] = resolved;
            return resolved is IEnvironmentHitRedirect initialRedirect ? initialRedirect.HitTarget : resolved;
        }

        private static bool IsUnityNull(IDamageable damageable)
            => damageable == null
               || damageable is UnityEngine.Object unityObject && unityObject == null;
    }
}
