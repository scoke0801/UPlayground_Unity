using INab.Common;
using UnityEngine;

namespace UPlayGround.Components
{
    public partial class ActorWeaponTrailController
    {
        private bool CanUseTrail(WeaponTrailEffect trail, int index)
        {
            if (trail == null)
            {
                if (_debugLog)
                    Debug.LogWarning($"[ActorWeaponTrailController] Trail[{index}] is null. owner={name}");
                return false;
            }

            if (!trail.isActiveAndEnabled)
            {
                if (_debugLog)
                    Debug.LogWarning($"[ActorWeaponTrailController] Trail[{index}] is inactive. trail={trail.name}, owner={name}");
                return false;
            }

            if (trail.vfxComponent == null)
            {
                TryInstantiateTrailPrefab(trail);
            }

            if (trail.vfxComponent == null)
            {
                if (_debugLog)
                    Debug.LogWarning($"[ActorWeaponTrailController] Trail[{index}] has no vfxComponent. trail={trail.name}, owner={name}");
                return false;
            }

            if (trail.lineTipTransform == null || trail.lineBottomTransform == null)
            {
                if (_debugLog)
                    Debug.LogWarning($"[ActorWeaponTrailController] Trail[{index}] missing line transforms. trail={trail.name}, owner={name}");
                return false;
            }

            return true;
        }

        private static void ResetTrailForStart(WeaponTrailEffect trail)
        {
            if (trail == null || trail.vfxComponent == null) return;

            trail.vfxComponent.Reinit();
            trail.SetProperty_EffectActive(false);
            trail.SetProperty_EffectAlive(0f);
        }

        private static void StopTrailImmediate(WeaponTrailEffect trail, bool allowCoroutine = true)
        {
            if (trail == null || trail.vfxComponent == null) return;

            // 활성 트레일은 StopTrail(0f)로 실행 중인 코루틴을 먼저 끊고,
            // 이후 VFX Graph 시뮬레이션까지 직접 초기화해 월드 공간 잔여 Trail을 제거한다.
            if (allowCoroutine && trail.isActiveAndEnabled)
                trail.StopTrail(0f);

            ForceStopTrailProperties(trail);
        }

        private static void StopTrailIfAvailable(WeaponTrailEffect trail)
        {
            if (trail == null || trail.vfxComponent == null) return;

            // StopTrailImmediate와 동일한 이유로 비활성 트레일은 코루틴을 거치지 않는다.
            if (!trail.isActiveAndEnabled)
            {
                ForceStopTrailProperties(trail);
                return;
            }

            trail.StopTrail(DefaultFadeOutDuration);
        }

        private static void ForceStopTrailProperties(WeaponTrailEffect trail)
        {
            if (trail == null || trail.vfxComponent == null) return;

            trail.vfxComponent.pause = false;
            trail.vfxComponent.Reinit();
            trail.SetProperty_EffectActive(false);
            trail.SetProperty_EffectAlive(0f);
            trail.SendStopEvent();
            trail.currentEffectState = WeaponTrailEffect.EffectState.Off;
            SetTrailPrefabInstanceActive(trail, false);
        }

        private static void SetTrailPrefabInstanceActive(WeaponTrailEffect trail, bool active)
        {
            if (trail == null || trail.instantiatedTrailPrefab == null) return;

            trail.instantiatedTrailPrefab.SetActive(active);
        }

        private void TryInstantiateTrailPrefab(WeaponTrailEffect trail)
        {
            if (trail == null || trail.trailPrefab == null) return;

            if (_debugLog)
                Debug.Log($"[ActorWeaponTrailController] Instantiate missing trail prefab. trail={trail.name}, prefab={trail.trailPrefab.name}, owner={name}");

            trail._InstantiateTrailPrefab();
            SetTrailPrefabInstanceActive(trail, false);
        }
    }
}
