using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UPlayGround.Manager;
using UPlayGround.Components;
using UPlayGround.Data.Combat;

namespace UPlayGround.Data.Event
{
    /// <summary>
    /// 파티클 이펙트 재생 이벤트
    /// </summary>
    [Serializable]
    [MovedFrom(true, sourceAssembly: "Assembly-CSharp")]
    [MotionEventDescriptor("Particle", "VFX / SFX", 0, "파티클 또는 VFX를 생성합니다.", "vfx", "effect", "fx", "이펙트", "파티클")]
    public class BeginParticleEvent : MotionEventBase
    {
        public GameObject particlePrefab;
        [Tooltip("무기 주효과에만 현재 부여된 속성 색을 입힌다.")]
        public bool replacesWeaponTrail;
        [Min(0f)] public float scale = 1f;
        [Min(0)] public int poolCapacity;
        [SerializeReference, Tooltip("같은 모션에서 준비한 지면 예고가 있으면 해당 위치에서 본체를 발동한다.")]
        public BodyWindupEvent preparedWindup;
        public string spawnPointName;
        public Vector3 offset;                    // 위치 보정용
        public Vector3 rotationOffset;            // 방향 보정용 오일러 각도
        public bool attachToTarget = true;        // 대상에 붙여서 생성할 지
        public bool detachAfterSpawn = false;     // 생성 이후, 끊어낼지
        public bool useSpawnRotation = true;
        public bool destroyOnFinish = true;
        public float particleLifeTime = 0f;
        [Tooltip("비부착 생성 위치를 아래 지면에 맞춥니다. 지면이 없으면 생성하지 않습니다.")]
        public bool projectToGround;
        [Tooltip("비부착 효과를 현재 공격으로 맞힌 대상의 위치에 생성한다. 대상이 없으면 기존 오프셋을 쓴다.")]
        public bool useCurrentHitTarget;
        [Tooltip("플레이어 주변 생성 거리(최소·최대). 최대가 0이면 기존 생성점을 사용한다.")]
        public Vector2 playerGroundRadius;
        [Min(0.01f)] public float groundProbeDistance = 2f;
        public LayerMask groundLayers = ~0;
        
        private GameObject _instance;
        private static ElementalWeaponTrailLibrarySO _elementLibrary;

        private static Color WeaponTint(GameObject target, out float durationScale)
        {
            // 교대 후에도 남은 공격은 퇴장한 캐릭터의 부여색과 지속 시간을 쓴다.
            CombatElement element;
            if (target.TryGetComponent(out SwapResidualAttackRunner residual))
            {
                durationScale = residual.WeaponTrailDurationScale;
                element = residual.WeaponImbue;
            }
            else
            {
                var actor = target.GetComponentInParent<GameActor>();
                durationScale = actor?.Abilities?.AbilitySet?.weaponTrailDurationScale ?? 1f;
                if (!actor || !actor.HasElementOverride) return default;
                element = actor.CurrentElement;
            }
            if (element == CombatElement.None) return default;
            if (!_elementLibrary)
                _elementLibrary = Resources.Load<ElementalWeaponTrailLibrarySO>(ElementalWeaponTrailLibrarySO.ResourcesPath);
            return _elementLibrary ? _elementLibrary.GetTint(element) : default;
        }

        // 월드 포즈를 스냅샷으로 고정하는 모드(비부착 생성, 또는 생성 직후 분리)만 본 평가 후(LateUpdate)에
        // 실행해야 한다. 순수 부착(attachToTarget && !detachAfterSpawn)은 파티클이 부모(본/소켓)를
        // 매 프레임 따라가므로 평가 순서와 무관하다.
        public override bool RequiresPostEvaluation => !attachToTarget || detachAfterSpawn;

        public override string GetDisplayName() => "Particle";

        public override string GetShortLabel()
        {
            if (particlePrefab != null)
                return $"Particle: {particlePrefab.name}";
            return "Particle: (None)";
        }

        public override void Execute(GameObject target)
        {
            if (preparedWindup != null)
            {
                preparedWindup.Release(target);
                return;
            }
            if (particlePrefab == null) return;

            if (destroyOnFinish == true)
            {
                particleLifeTime = 0f;
            }

            Transform spawnPoint = target.transform;
            if (String.IsNullOrEmpty(spawnPointName) == false)
            {
                spawnPoint = FindTransformByName(target.transform, spawnPointName);
            }

            if (spawnPoint == null) spawnPoint = target.transform;

            ICinematicStageService stageService = Svc.CinematicStage;
            CinematicStageTicket stageTicket = stageService?.ActiveTicket ?? default;
            Transform presentationSpawnPoint = null;
            bool useStagePresentation = stageTicket.IsValid
                                        && stageService.TryResolvePresentationTransform(
                                            spawnPoint,
                                            out presentationSpawnPoint);
            if (useStagePresentation)
                spawnPoint = presentationSpawnPoint;

            if (attachToTarget)
            {
                _instance = GameObject.Instantiate(particlePrefab, spawnPoint);

                _instance.transform.localPosition = offset;
                _instance.transform.localRotation = particlePrefab.transform.rotation * Quaternion.Euler(rotationOffset);

                // 생성 직후 부모 해제 → 월드 위치/회전은 유지된 채 독립
                if (detachAfterSpawn)
                    _instance.transform.SetParent(null);
            }
            else
            {
                Vector3 worldPos = spawnPoint.position + spawnPoint.TransformDirection(offset);
                if (useCurrentHitTarget && !useStagePresentation)
                {
                    var victim = SignatureMotionEventTarget.ResolvePlayer(target)?.GetCombat()?.CurrentAttackData?.hitTarget;
                    if (victim != null && victim.activeInHierarchy)
                        worldPos = victim.transform.position;
                }
                Quaternion baseRot = useSpawnRotation ? spawnPoint.rotation : Quaternion.identity;
                Quaternion finalRot = baseRot * Quaternion.Euler(rotationOffset);

                if (playerGroundRadius.y > 0f)
                {
                    if (!TrySamplePlayerGround(playerGroundRadius, groundLayers, groundProbeDistance, out worldPos))
                        return;
                }
                else if (projectToGround)
                {
                    var actor = target.GetComponentInParent<GameActor>();
                    Transform actorRoot = actor != null ? actor.transform : target.transform;
                    if (!TryGetGroundPose(worldPos, actorRoot, out RaycastHit ground)) return;
                    worldPos = ground.point;
                    finalRot = Quaternion.FromToRotation(Vector3.up, ground.normal) * finalRot;
                }

                if (!useStagePresentation && !destroyOnFinish && poolCapacity > 0 &&
                    Services.TryGet<IParticleEffectService>(out var pool))
                {
                    ParticleSystem particles;
                    if (replacesWeaponTrail)
                    {
                        var tint = WeaponTint(target, out float durationScale);
                        particles = pool.RentParticles(particlePrefab, poolCapacity, tint, durationScale);
                    }
                    else particles = pool.RentParticles(particlePrefab, poolCapacity);
                    if (!particles) return;
                    particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    particles.transform.SetPositionAndRotation(worldPos, finalRot);
                    particles.transform.localScale = particlePrefab.transform.localScale * (scale > 0 ? scale : 1);
                    particles.Play(true);
                    pool.ReturnAfterPlayback(particles);
                    return;
                }
                _instance = GameObject.Instantiate(particlePrefab, worldPos, finalRot);
            }

            if (scale > 0 && scale != 1) _instance.transform.localScale *= scale;
            if (useStagePresentation)
            {
                UPlayGround.Data.CinematicStageRuntimeUtility.SetLayerRecursively(
                    _instance,
                    "UltimateVFX");
                stageService.RegisterTransient(stageTicket, _instance);
            }

            if (destroyOnFinish == false && particleLifeTime > 0f)
            {
                ActorSvc.Objects?.RegisterFXInstance(_instance, particleLifeTime);
            }
        }

        private string DescribeOrigin()
        {
            return SourceExecutor != null ? SourceExecutor.DescribeEventOrigin(this) : "origin=(unknown)";
        }

        internal static bool TrySamplePlayerGround(Vector2 radius, LayerMask layers, float probeDistance,
            out Vector3 point)
        {
            point = default;
            var player = ActorSvc.Objects?.Player;
            if (player == null) return false;
            float inner = Mathf.Clamp(radius.x, 0f, radius.y);
            for (int i = 0; i < 6; i++)
            {
                float angle = UnityEngine.Random.value * Mathf.PI * 2f;
                float distance = Mathf.Sqrt(UnityEngine.Random.Range(inner * inner, radius.y * radius.y));
                Vector3 origin = player.transform.position + new Vector3(Mathf.Cos(angle) * distance, 2f,
                    Mathf.Sin(angle) * distance);
                if (!Physics.Raycast(origin, Vector3.down, out var hit, probeDistance, layers,
                        QueryTriggerInteraction.Ignore) || hit.normal.y < 0.65f)
                    continue;
                point = hit.point;
                return true;
            }
            return false;
        }

        /// <summary>도약 프레임의 루트 높이와 무관하게 액터 외부의 가장 가까운 지면을 찾는다.</summary>
        private bool TryGetGroundPose(Vector3 position, Transform actorRoot, out RaycastHit ground)
        {
            ground = default;
            float nearest = float.PositiveInfinity;
            // 이벤트 발화 때 한 번만 조회하며, 겹친 자기 콜라이더를 제외한다.
            var hits = Physics.RaycastAll(position, Vector3.down, groundProbeDistance,
                groundLayers, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                if (hit.transform.IsChildOf(actorRoot) || hit.distance >= nearest) continue;
                nearest = hit.distance;
                ground = hit;
            }
            return nearest < float.PositiveInfinity;
        }

        private Transform FindTransformByName(Transform parent, string name)
        {
            if (string.IsNullOrEmpty(name)) return null;

            Transform[] children = parent.GetComponentsInChildren<Transform>();
            foreach (Transform child in children)
            {
                if (child.name == name)
                    return child;
            }
            return null;
        }
        public override void OnCompleteEvent(GameObject target)
        {
            if (_instance != null && destroyOnFinish == true)
            {
                Debug.Log($"PlayParticleEvent - OnComplete target={target.name}, {DescribeOrigin()}");
                GameObject.Destroy(_instance);
                _instance = null;
            }
        }
    }

}
