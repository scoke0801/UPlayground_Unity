using UnityEngine;

namespace UPlayGround.Combat
{
    /// <summary>
    /// 바닥 원형 장판 표시. 프리팹은 반지름 1로 만들어 루트 스케일이 곧 판정 반경(m)이 된다.
    /// 안쪽 원이 테두리에 닿는 순간이 판정 시점이라 범위와 타이밍을 함께 알려준다.
    /// </summary>
    public sealed class GroundTelegraphZoneView : MonoBehaviour
    {
        private const float PassedTargetTolerance = 0.05f;

        [SerializeField] private Transform _fill;
        [SerializeField] private CircularTelegraphSurface _surface;
        [SerializeField] private Transform _windPattern;
        [SerializeField] private float _windDegreesPerSecond;
        private Quaternion _windStartRotation;

        private bool _hasWindStartRotation;

        private float _duration;

        /// <summary>예고 전체 시간을 받아 안쪽 원을 비운다.</summary>
        public void Begin(float durationSeconds)
        {
            if (_surface != null) _surface.FitToGround();
            if (_windPattern != null && !_hasWindStartRotation)
            {
                _windStartRotation = _windPattern.localRotation;
                _hasWindStartRotation = true;
            }
            _duration = Mathf.Max(0.01f, durationSeconds);
            ApplyFill(0f);
        }

        /// <summary>판정까지 남은 시간에 맞춰 안쪽 원을 채운다. 시간의 기준은 호출자가 소유한다.</summary>
        public void SetRemainingTime(float remainingSeconds)
        {
            if (_duration <= 0f) return;

            // 예고 시간보다 많이 남았다면 이번 판정은 이미 지났고 연속 장판의 다음 판정을 읽은 것이다.
            bool targetPassed = remainingSeconds > _duration + PassedTargetTolerance;
            ApplyFill(targetPassed ? 1f : Mathf.Clamp01(1f - remainingSeconds / _duration));
        }

        private void ApplyFill(float ratio)
        {
            if (_surface != null)
                _surface.SetProgress(ratio, ratio * _duration * _windDegreesPerSecond);
            if (_fill != null)
                _fill.localScale = new Vector3(ratio, 1f, ratio);
            if (_windPattern != null)
                _windPattern.localRotation = Quaternion.AngleAxis(ratio * _duration * _windDegreesPerSecond, Vector3.up) * _windStartRotation;
        }
    }
}
