namespace UPlayGround.Animation
{
    /// <summary>관성 전환 연결. 한 번도 쓰지 않는 액터에는 작업을 만들지 않는다.</summary>
    public partial class ActorAnimator
    {
        private InertialPoseBlender _inertialBlender;
        private bool _inertialUnsupported;

        /// <summary>
        /// 다음에 재생할 동작을 관성 전환으로 잇는다. 준비되면 true를 반환하며,
        /// 호출자는 그 동작을 페이드 없이 재생해야 한다. 첫 호출은 지난 자세를 기록하기 시작할 뿐이므로 false다.
        /// </summary>
        public bool TryBeginInertialBlend(float blendSeconds)
        {
            if (_inertialUnsupported || blendSeconds <= 0f) return false;
            if (_inertialBlender == null || !_inertialBlender.IsValid)
            {
                PrepareInertialBlend();
                return false;
            }
            _inertialBlender.Begin(blendSeconds);
            return true;
        }

        /// <summary>전환에 앞서 지난 자세를 기록하기 시작한다.</summary>
        public void PrepareInertialBlend()
        {
            if (_inertialUnsupported || _inertialBlender is { IsValid: true }) return;
            _inertialBlender = InertialPoseBlender.TryCreate(_animator);
            _inertialUnsupported = _inertialBlender == null;
        }
    }
}
