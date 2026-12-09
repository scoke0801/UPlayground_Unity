using UnityEngine;

namespace UPlayGround.State
{
    /// <summary>낙하 높이를 재는 방식.</summary>
    public enum FallTrackingMode
    {
        /// <summary>공중의 최고점을 낙하 시작 높이로 갱신한다.</summary>
        Track,
        /// <summary>자기 능력으로 얻은 고도는 낙하 높이에 넣지 않는다. 착지하거나 Reset될 때까지 유지한다.</summary>
        Hold,
        /// <summary>활공·수영처럼 안전하게 내려오는 동안 현재 높이에서 다시 잰다.</summary>
        Reset,
    }

    public enum FallSeverity { None, Damage, Fatal }

    /// <summary>한 물리 스텝의 낙하 판정 결과.</summary>
    public readonly struct FallStep
    {
        public FallStep(float landedHeight, float airborneDrop, bool isTeleported)
        {
            LandedHeight = landedHeight;
            AirborneDrop = airborneDrop;
            IsTeleported = isTeleported;
        }

        /// <summary>이번 스텝에 착지했을 때의 낙하 높이. 착지가 아니면 0.</summary>
        public float LandedHeight { get; }

        /// <summary>아직 공중일 때 낙하 시작 높이에서 내려온 거리.</summary>
        public float AirborneDrop { get; }

        public bool IsTeleported { get; }
    }

    /// <summary>상태와 무관하게 낙하 시작 높이를 추적한다. 공중 공격·대시 중 착지도 같은 기준으로 잰다.</summary>
    public struct PlayerFallTracker
    {
        private float _originY;
        private Vector3 _lastPosition;
        private bool _hasSample;
        private bool _isAirborne;
        private bool _isOriginHeld;

        public void Reset() => this = default;

        public FallStep Step(Vector3 position, bool isGrounded, FallTrackingMode mode, float teleportStepDistance)
        {
            // 같은 높이로의 포탈·지도 이동도 감지해야 이전 장소로 복귀하지 않는다.
            bool isTeleported = _hasSample
                && (position - _lastPosition).sqrMagnitude > teleportStepDistance * teleportStepDistance;
            _lastPosition = position;
            float y = position.y;
            if (!_hasSample || isTeleported)
            {
                _hasSample = true;
                _originY = y;
                _isAirborne = false;
                _isOriginHeld = false;
                return new FallStep(0f, 0f, isTeleported);
            }

            if (mode == FallTrackingMode.Reset)
            {
                _originY = y;
                _isOriginHeld = false;
                _isAirborne = !isGrounded;
                return default;
            }

            if (isGrounded)
            {
                float landed = _isAirborne ? Mathf.Max(0f, _originY - y) : 0f;
                _originY = y;
                _isAirborne = false;
                _isOriginHeld = false;
                return new FallStep(landed, 0f, false);
            }

            _isAirborne = true;
            _isOriginHeld |= mode == FallTrackingMode.Hold;
            if (!_isOriginHeld) _originY = Mathf.Max(_originY, y);
            return new FallStep(0f, Mathf.Max(0f, _originY - y), false);
        }
    }

    /// <summary>낙하 높이를 피해로 바꾸는 순수 규칙.</summary>
    public static class PlayerFallRules
    {
        public static FallSeverity Classify(float height, float safeHeight, float lethalHeight)
        {
            if (height >= lethalHeight) return FallSeverity.Fatal;
            return height > safeHeight ? FallSeverity.Damage : FallSeverity.None;
        }

        /// <summary>안전 높이와 치명 높이 사이를 선형 보간한 피해 비율.</summary>
        public static float ResolveDamageRatio(
            float height, float safeHeight, float lethalHeight, float minRatio, float maxRatio) =>
            height <= safeHeight ? 0f
                : Mathf.Lerp(minRatio, maxRatio, Mathf.InverseLerp(safeHeight, lethalHeight, height));
    }
}
