using UnityEngine;

namespace UPlayGround.Animation
{
    /// <summary>Animator 평가 델타를 누적하고 물리 스텝별 스냅샷으로 한 번만 전달한다.</summary>
    public struct RootMotionStepBuffer
    {
        public Vector3 PendingPosition { get; private set; }
        public Quaternion PendingRotation { get; private set; }
        public float PendingDuration { get; private set; }
        public float StepDuration { get; private set; }
        public Vector3 StepPosition { get; private set; }
        public Quaternion StepRotation { get; private set; }

        public static RootMotionStepBuffer Create()
            => new()
            {
                PendingRotation = Quaternion.identity,
                StepRotation = Quaternion.identity,
            };

        public void Accumulate(Vector3 position, Quaternion rotation, float duration = 0f)
        {
            PendingDuration += Mathf.Max(0f, duration);
            PendingPosition += position;
            PendingRotation = (PendingRotation * rotation).normalized;
        }

        public void BeginStep()
        {
            StepDuration = PendingDuration;
            StepPosition = PendingPosition;
            StepRotation = PendingRotation;
            PendingDuration = 0f;
            PendingPosition = Vector3.zero;
            PendingRotation = Quaternion.identity;
        }

        public void EndStep()
        {
            StepDuration = 0f;
            StepPosition = Vector3.zero;
            StepRotation = Quaternion.identity;
        }

        public void ConsumePending(out Vector3 position, out Quaternion rotation)
        {
            position = PendingPosition;
            rotation = PendingRotation;
            PendingDuration = 0f;
            PendingPosition = Vector3.zero;
            PendingRotation = Quaternion.identity;
        }

        public void Flush()
        {
            PendingDuration = 0f;
            PendingPosition = Vector3.zero;
            PendingRotation = Quaternion.identity;
            EndStep();
        }
    }

    /// <summary>물리 스텝이 더 자주 돌 때 회피의 평가 시간만큼 이동을 나눠 쓴다. 상태에 진입할 때 비운다.</summary>
    public struct RootMotionStepDistributor
    {
        private Vector3 _remaining;
        private float _duration;

        public Vector3 Consume(Vector3 position, float duration, float deltaTime)
        {
            _remaining += position;
            _duration += Mathf.Max(0f, duration);
            if (deltaTime <= 0f) return Vector3.zero;
            if (_duration <= deltaTime)
            {
                var last = _remaining;
                this = default;
                return last;
            }

            var step = _remaining * (deltaTime / _duration);
            _duration -= deltaTime;
            _remaining -= step;
            return step;
        }
    }
}
