using UnityEngine;

namespace UPlayGround.Components
{
    public partial class EnemyCombat
    {
        // 공격으로 이어지지 못한 요청이 나중에 시작한 다른 공격을 늦추지 않게 한다.
        private const float WindupDelayLifetime = 1f;

        private float _windupDelay;
        private float _windupDelayExpiresAt;

        /// <summary>곧 시작할 공격의 첫 타격을 지정한 시간만큼 늦춘다.</summary>
        public void RequestWindupDelay(float seconds)
        {
            _windupDelay = Mathf.Max(0f, seconds);
            _windupDelayExpiresAt = Time.time + WindupDelayLifetime;
        }

        /// <summary>요청된 지연을 한 번만 꺼낸다.</summary>
        public float ConsumeWindupDelay()
        {
            float delay = Time.time <= _windupDelayExpiresAt ? _windupDelay : 0f;
            _windupDelay = 0f;
            return delay;
        }
    }
}
