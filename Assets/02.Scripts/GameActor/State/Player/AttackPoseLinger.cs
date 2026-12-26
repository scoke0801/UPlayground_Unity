using UnityEngine;

namespace UPlayGround.State
{
    /// <summary>
    /// 벤 자세를 느리게 보여 준 뒤 늦어진 만큼 되갚아, 콤보 창과 모션이 끝나는 실제 시각을 지키는 재생 배율 계산.
    /// 시각은 모두 MotionSet 타임라인 기준이라 히트스톱으로 멈춘 동안에는 늦어진 시간으로 세지 않는다.
    /// </summary>
    public struct AttackPoseLinger
    {
        private float _end;
        private float _settle;
        private float _lingerRate;
        private float _catchUpRate;
        private float _lastTime;
        private float _debt;
        private bool _released;

        public bool IsActive { get; private set; }
        public float Rate { get; private set; }

        /// <summary>end까지 lingerRate로 재생하고, 늦어진 시간을 settle까지 catchUpRate 이하로 되갚는다.</summary>
        public void Begin(float time, float end, float settle, float lingerRate, float catchUpRate)
        {
            this = default;
            _lingerRate = Mathf.Clamp(lingerRate, 0.1f, 1f);
            _catchUpRate = Mathf.Max(1f, catchUpRate);
            _end = end;
            _settle = settle;
            _lastTime = time;
            Rate = 1f;
            IsActive = _lingerRate < 1f && _catchUpRate > 1f && end > time && settle > end;
        }

        public void Reset()
        {
            this = default;
            Rate = 1f;
        }

        /// <summary>현재 타임라인 시각과 입력 여부로 이번 프레임의 재생 배율을 정한다. 입력이 한 번 들어오면 다시 느려지지 않는다.</summary>
        public float Step(float time, bool hasInput)
        {
            if (!IsActive) return 1f;

            float elapsed = time - _lastTime;
            _lastTime = time;
            if (elapsed > 0f) _debt = Mathf.Max(0f, _debt + elapsed * (1f / Rate - 1f));
            _released |= hasInput || time >= _end;

            float remaining = _settle - time;
            if (!_released && _debt < remaining * (1f - 1f / _catchUpRate))
                return Rate = _lingerRate;

            _released = true;
            if (_debt <= 0.0005f)
            {
                Reset();
                return 1f;
            }
            float required = remaining > _debt ? remaining / (remaining - _debt) : _catchUpRate;
            return Rate = Mathf.Min(_catchUpRate, required);
        }
    }
}
