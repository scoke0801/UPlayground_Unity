using UnityEngine;

namespace UPlayGround.Combat
{
    /// <summary>예고의 진행률이 경계에 도달하면 연결된 파티클을 재생한다.</summary>
    public sealed class GroundTelegraphEffectSequence : MonoBehaviour
    {
        [SerializeField] private GroundTelegraphZoneView _warning;
        [SerializeField, Min(0.01f)] private float _warningSeconds = 1.1f;
        [SerializeField] private GameObject _effect;
        [SerializeField] private ParticleSystem[] _particles;

        private float _remaining;
        private bool _waiting;
        private bool _motionDriven;
        public float WarningSeconds => _warningSeconds;

        private void OnEnable()
        {
            _effect.SetActive(false);
            _warning.gameObject.SetActive(true);
            _remaining = Mathf.Max(0.01f, _warningSeconds);
            _warning.Begin(_remaining);
            _waiting = true;
            _motionDriven = false;
        }

        public void FollowMotion() => _motionDriven = true;

        public void SetMotionTime(float elapsed) =>
            _warning.SetRemainingTime(Mathf.Max(0f, _warningSeconds - elapsed));

        private void Update()
        {
            if (!_waiting || _motionDriven) return;
            // 완충된 경계를 한 프레임 표시한 뒤 본체를 켠다.
            if (_remaining > 0f)
            {
                _remaining = Mathf.Max(0f, _remaining - Time.deltaTime);
                _warning.SetRemainingTime(_remaining);
                return;
            }

            Release();
        }

        public void Release()
        {
            if (!_waiting) return;
            _waiting = false;
            _warning.gameObject.SetActive(false);
            _effect.SetActive(true);
            foreach (var particle in _particles)
                particle.Play(false);
        }

        private void OnDisable()
        {
            _waiting = false;
            foreach (var particle in _particles)
                particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
