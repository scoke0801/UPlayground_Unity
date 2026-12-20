using UnityEngine;
using UPlayGround.CameraSystem;

namespace UPlayGround.Manager
{
    public partial class CameraManager
    {
        private GlidingSpeedLines _glidingSpeedLines;

        private void UpdateGlidingFeedback(bool canShow)
        {
            CameraMotionContext motion = CameraMotionContext.Unavailable;
            if (_targetMotion != null) _targetMotion.TryGetCameraMotionContext(out motion);
            UpdateRadialBlur(canShow && _mainCamera != null, motion);
            bool isVisible = canShow && settings != null && _mainCamera != null
                && (_approachLines > 0 || (settings.enableGlidingSpeedFeedback && motion.IsGliding));
            float strength = _approachLines > 0 ? _approachLines : motion.SpeedFeedback;
            if (_glidingSpeedLines == null && isVisible && strength > 0f
                && settings.glidingSpeedLineMaterial != null)
                _glidingSpeedLines = new GlidingSpeedLines(_mainCamera, settings);
            _glidingSpeedLines?.Advance(isVisible ? strength : 0f,
                motion.PlanarVelocity, Time.deltaTime, isVisible, _approachLines > 0f);
        }

        private void DisposeGlidingFeedback()
        {
            _speedRadialBlur.Reset();
            SpeedRadialBlurState.Clear();
            _glidingSpeedLines?.Dispose();
            _glidingSpeedLines = null;
        }
    }
}
