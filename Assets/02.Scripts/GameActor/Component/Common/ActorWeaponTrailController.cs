using System.Collections;
using System.Collections.Generic;
using INab.Common;
using UnityEngine;
using UPlayGround.Data.Combat;

namespace UPlayGround.Components
{
    /// <summary>
    /// 적의 공격 상태에 맞춰 장착된 INab 효과를 제어한다.
    /// Animancer/MotionSet 구조에서는 AnimationClip 이벤트에 의존하지 않기 위한 런타임 브리지다.
    /// </summary>
    public partial class ActorWeaponTrailController : MonoBehaviour
    {
        private const float DefaultFadeInDuration = 0.04f;
        private const float DefaultFadeOutDuration = 0.08f;
        private const float DefaultTrailLengthLifetime = 0.35f;
        private const float MinimumVisibleDuration = 0.12f;

        [SerializeField] private bool _debugLog;

        private readonly List<WeaponTrailEffect> _trails = new List<WeaponTrailEffect>();
        private static ElementalWeaponTrailLibrarySO _elementLibrary;
        private MonsterActor _owner;
        private bool _isDirty = true;
        private bool _elementDrawing;
        internal bool HasBladeStroke => _elementDrawing;
        private float _lastStartTime = -999f;
        private Coroutine _pendingStopCoroutine;

        private void Awake()
        {
            BindOwner();
            RefreshTrails();
        }

        private void OnEnable()
        {
            BindOwner();
        }

        private void OnDisable()
        {
            // 비활성화/파괴 캐스케이드 중에는 StartCoroutine이 거부되어 경고 로그가 남는다
            // (isActiveAndEnabled 체크로는 이 창을 못 거른다). 이 계층의 실행 중 코루틴은
            // Unity가 알아서 정지시키고, ForceStopTrailProperties가 VFX 상태를 직접 정리하므로
            // 코루틴 기반 StopTrail 경로는 건너뛴다.
            StopCachedAttackTrails(immediate: true, allowCoroutine: false);
            UnbindOwner();
        }

        /// <summary>적의 속성 무기만 기존 궤적을 사용한다. 플레이어와 잔류 공격은 모션 이벤트가 담당한다.</summary>
        public static void StartAttackTrails(GameActor owner)
        {
            if (owner is not MonsterActor || !owner) return;
            if (!owner.TryGetComponent(out ActorWeaponTrailController controller))
                controller = owner.gameObject.AddComponent<ActorWeaponTrailController>();
            controller.PlayAttackTrails();
        }

        public static void StopAttackTrails(GameActor owner)
        {
            if (owner && owner.TryGetComponent(out ActorWeaponTrailController controller))
                controller.StopCachedAttackTrails();
        }

        public void MarkDirty()
        {
            _isDirty = true;
        }

        public void RefreshTrails()
        {
            _trails.Clear();
            GetComponentsInChildren(true, _trails);
            // 공유 클립에 특정 모델 인스턴스를 담은 이벤트가 남지 않도록 실행 주체를 통일한다.
            for (int i = 0; i < _trails.Count; i++)
            {
                if (_trails[i] != null)
                    _trails[i].trailUsageType = WeaponTrailEffect.TrailUsageType.Manual;
            }
            _isDirty = false;

            StopCachedAttackTrails(immediate: true);
            if (_owner == null || !_owner.HasElementOverride)
                ClearElementTrailPrefabs();
            else
                ApplyElementTrailPrefabs();

            if (_debugLog)
                Debug.Log($"[ActorWeaponTrailController] RefreshTrails owner={name}, count={_trails.Count}");
        }

        private void PlayAttackTrails()
        {
            EnsureCache();
            CancelPendingStop();
            if (!ApplyElementTrailPrefabs()) return;
            _lastStartTime = Time.unscaledTime;

            if (_debugLog)
                Debug.Log($"[ActorWeaponTrailController] StartAttackTrails owner={name}, count={_trails.Count}");

            for (int i = 0; i < _trails.Count; i++)
            {
                var trail = _trails[i];
                if (!CanUseTrail(trail, i)) continue;

                SetTrailPrefabInstanceActive(trail, true);
                ResetTrailForStart(trail);
                trail.SetTrailLength(DefaultTrailLengthLifetime);
                trail.StartTrail(DefaultFadeInDuration);
                _elementDrawing = true;
            }
        }

        private void StopCachedAttackTrails()
        {
            StopCachedAttackTrails(immediate: false);
        }

        private void StopCachedAttackTrails(bool immediate, bool allowCoroutine = true)
        {
            _elementDrawing = false;
            EnsureCache();

            if (_debugLog)
                Debug.Log($"[ActorWeaponTrailController] StopAttackTrails owner={name}, count={_trails.Count}");

            if (immediate)
                CancelPendingStop();

            if (!immediate)
            {
                float remainingVisibleTime = MinimumVisibleDuration - (Time.unscaledTime - _lastStartTime);
                if (remainingVisibleTime > 0f)
                {
                    CancelPendingStop();
                    _pendingStopCoroutine = StartCoroutine(CoStopAfterDelay(remainingVisibleTime));
                    return;
                }
            }

            for (int i = 0; i < _trails.Count; i++)
            {
                var trail = _trails[i];

                // 한 트레일 정지에서 예외가 나도 나머지(특히 활성 모델 트레일) 정지를 막지 않는다.
                try
                {
                    if (immediate)
                        StopTrailImmediate(trail, allowCoroutine);
                    else
                        StopTrailIfAvailable(trail);
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[ActorWeaponTrailController] 트레일 정지 실패 trail={(trail != null ? trail.name : "null")}, owner={name}: {e}");
                }
            }
        }

        private IEnumerator CoStopAfterDelay(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            _pendingStopCoroutine = null;
            StopCachedAttackTrails(immediate: false);
        }

        private void CancelPendingStop()
        {
            if (_pendingStopCoroutine == null) return;

            StopCoroutine(_pendingStopCoroutine);
            _pendingStopCoroutine = null;
        }

        private void BindOwner()
        {
            var owner = GetComponentInParent<MonsterActor>();
            if (ReferenceEquals(_owner, owner))
                return;

            UnbindOwner();
            _owner = owner;
            if (_owner != null)
            {
                _owner.ElementChanged += OnElementChanged;
                _owner.ElementOverrideChanged += OnElementOverrideChanged;
            }
        }

        private void UnbindOwner()
        {
            if (_owner != null)
            {
                _owner.ElementChanged -= OnElementChanged;
                _owner.ElementOverrideChanged -= OnElementOverrideChanged;
            }
            _owner = null;
        }

        private void OnElementChanged(CombatElement _)
        {
            if (_trails.Count == 0)
                return;

            StopCachedAttackTrails(immediate: true);
            if (!ApplyElementTrailPrefabs())
                ClearElementTrailPrefabs();
        }

        private void OnElementOverrideChanged()
        {
            StopCachedAttackTrails(immediate: true);
            if (_owner == null || !_owner.HasElementOverride)
                ClearElementTrailPrefabs();
            else
                ApplyElementTrailPrefabs();
        }

        private bool ApplyElementTrailPrefabs()
        {
            BindOwner();
            if (!_owner || !_owner.HasElementOverride) return false;
            _elementLibrary ??= Resources.Load<ElementalWeaponTrailLibrarySO>(
                ElementalWeaponTrailLibrarySO.ResourcesPath);
            if (!_elementLibrary)
            {
                return false;
            }

            GameObject prefab = _elementLibrary.GetPrefab(_owner.CurrentElement);
            if (prefab == null)
                return false;

            for (int i = 0; i < _trails.Count; i++)
            {
                WeaponTrailEffect trail = _trails[i];
                if (trail == null || trail.trailPrefab == prefab)
                    continue;

                StopTrailImmediate(trail);
                trail.SetNewTrailPrefab(prefab);
                SetTrailPrefabInstanceActive(trail, false);
            }

            return true;
        }

        private void ClearElementTrailPrefabs()
        {
            for (int i = 0; i < _trails.Count; i++)
            {
                WeaponTrailEffect trail = _trails[i];
                if (trail == null)
                    continue;

                StopTrailImmediate(trail);
                if (trail.instantiatedTrailPrefab != null)
                {
                    GameObject instance = trail.instantiatedTrailPrefab;
                    instance.SetActive(false);
                    trail.instantiatedTrailPrefab = null;
                    Destroy(instance);
                }

                trail.trailPrefab = null;
                trail.vfxComponent = null;
                trail.currentEffectState = WeaponTrailEffect.EffectState.Off;
            }
        }

        private void EnsureCache()
        {
            if (_isDirty || HasMissingReference())
                RefreshTrails();
        }

        private bool HasMissingReference()
        {
            for (int i = 0; i < _trails.Count; i++)
            {
                if (_trails[i] == null)
                    return true;
            }

            return false;
        }
    }
}
