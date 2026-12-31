using UnityEngine;
using UPlayGround.Components;

namespace UPlayGround
{
    /// <summary>플레이어가 밟고 있는 환경의 Effect 부여와, 그 결과인 이동속도 배율을 다룬다.</summary>
    public partial class PlayerActor
    {
        // Effect 지속 시간보다 충분히 짧아야 늪 안에서 끊기지 않는다. 매 프레임 갱신은 HUD를 계속 다시 그린다.
        private const float WaterEffectRefreshInterval = 0.25f;
        private const float MinimumMoveSpeedScale = 0.1f;

        private float _nextWaterEffectTime;
        private FootstepWaterSurface _lastWaterSurface;
        private WaterSurfaceEffectSource _lastWaterEffectSource;

        /// <summary>
        /// 지상 이동에 곱하는 배율. 이동속도 속성의 기본값 대비 현재값이라 보정 Effect가 없으면 1이다.
        /// </summary>
        public float MoveSpeedScale
        {
            get
            {
                var attributeId = global::UPlayGround.Data.Stat.Attributes.Movement.MoveSpeed;
                if (AbilitySystem == null
                    || !AbilitySystem.TryGetAttribute(attributeId, false, out float baseValue)
                    || baseValue <= 0f
                    || !AbilitySystem.TryGetAttribute(attributeId, true, out float currentValue))
                    return 1f-_ailment.slow;

                return Mathf.Max(MinimumMoveSpeedScale, currentValue / baseValue * (1f-_ailment.slow));
            }
        }

        private void UpdateWaterSurfaceEffect()
        {
            if (ActorTime < _nextWaterEffectTime) return;
            _nextWaterEffectTime = ActorTime + WaterEffectRefreshInterval;

            // 수면보다 위(다리·점프)는 제외하고, 깊이 상한은 두지 않아 헤엄치는 깊이도 포함한다.
            Vector3 footPosition = transform.position;
            if (!FootstepWaterSurface.TryResolveSurface(
                    footPosition, out FootstepWaterSurface surface, out Vector3 waterPoint)
                || waterPoint.y - footPosition.y < surface.minimumDepth)
                return;

            if (surface != _lastWaterSurface)
            {
                _lastWaterSurface = surface;
                _lastWaterEffectSource = surface.GetComponentInParent<WaterSurfaceEffectSource>();
            }

            if (_lastWaterEffectSource != null && _lastWaterEffectSource.isActiveAndEnabled)
                Effects?.ApplyEffect(_lastWaterEffectSource.Effect, this);
        }
    }
}
