using Animancer;
using UnityEngine;
using UPlayGround.Data.Actor.Animation;

namespace UPlayGround.Animation
{
    /// <summary>주 동작의 이벤트와 재생 속도를 보존하면서 실제 이동량에 맞춰 다리만 걷게 한다.</summary>
    public partial class ActorAnimator
    {
        private ManualMixerState _actionWalkMixer;
        private ActorAnimationMotionSet _actionWalkSource;
        private AnimancerLayer _actionWalkLayer;
        private AvatarMask _previousWalkMask;
        private StrideFoot _actionLeft, _actionRight;
        private float _actionPhase, _actionWeight, _leftSupport, _rightSupport, _actionSize;
        private int _lastGaitFrame = -1;

        protected virtual ActorAnimationMotionSet ResolveActionWalkSource() =>
            _actor is MonsterActor monster && monster.Combat && monster.Combat.ActivePattern?.UsesActionWalk == true && _motionSet
                ? _motionSet.GetActionWalkSource() : null;

        private void UpdateActionWalk()
        {
            // 저프레임에서 모으기 루프를 넘기면 타임라인은 끝나도 마지막 자세와 이동 입력은 유지된다.
            // 보행 종료는 시위를 놓거나 이동 허용 구간을 벗어날 때 상태에서 결정한다.
            var source = _currentMotionLayerIndex == 0 &&
                _motionLayerPlaybacks.Count == 0 ? ResolveActionWalkSource() : null;
            if (!source && _actionWalkLayer == null) return;

            var motor = _actor ? _actor.ActorController?.Motor : null;
            bool grounded = motor && motor.GroundingStatus.IsStableOnGround;
            Vector3 velocity = grounded ? motor.BaseVelocity : Vector3.zero;
            float speed = velocity.magnitude;
            bool moving = source && speed > source.actionWalk.minSpeed;
            if (!moving && _actionWalkLayer == null) return;

            float dt = _actor ? _actor.DeltaTime : Time.deltaTime;
            if (dt <= 0f) return;
            if (moving && (_actionWalkLayer == null || source != _actionWalkSource))
            {
                if (!StartActionWalk(source)) return;
            }

            var walk = _actionWalkSource.actionWalk;
            float change = walk.fadeSeconds > 0f ? dt / walk.fadeSeconds : 1f;
            // 조준을 풀어도 같은 바닥 이동 모션이 계속 재생되는 경우가 있다.
            if (!moving && _actionWeight >= 1f && _continuousGait && _stride.stance.y > 0f)
                SetGaitPhase(_stride.StartAtPhase(_actionPhase));
            _actionWeight = Mathf.MoveTowards(_actionWeight, moving ? 1f : 0f, change);
            if (_actionWeight <= 0f)
            {
                StopActionWalk();
                return;
            }
            _actionWalkLayer.Weight = Mathf.SmoothStep(0f, 1f, _actionWeight);
            if (!moving) return;

            var local = Quaternion.Inverse(motor.TransientRotation) * velocity;
            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            ActorAnimationMotionSet.ActionWalkLayer.Blend(yaw, out int first, out int second, out float blend);
            // 방향을 반전해도 반 바퀴를 돌아가거나 반대쪽 발로 새 걸음을 시작하지 않는다.
            float response = _actionWeight <= change ? 1f : 1f - Mathf.Exp(-4f * change);
            float distance = 0f;
            _leftSupport = _rightSupport = 0f;
            for (int i = 0; i < walk.steps.Length; i++)
            {
                var state = _actionWalkMixer.GetChild(i);
                float target = i == first ? 1f - blend : i == second ? blend : 0f;
                float weight = Mathf.Lerp(state.Weight, target, response);
                state.Weight = weight < .0001f ? 0f : weight;
                if (state.Weight <= 0f) continue;
                var step = walk.steps[i];
                var stride = step.stride;
                distance += state.Weight * step.Distance;
                _leftSupport += state.Weight * stride.Left.y;
                _rightSupport += state.Weight * stride.stance.y;
            }

            // 공격 속도·무한 루프가 바뀌어도 디딤은 KCC가 실제 이동한 거리로만 진행한다.
            _actionPhase = Mathf.Repeat(_actionPhase + speed * dt / (distance * _actionSize), 1f);
            for (int i = 0; i < walk.steps.Length; i++)
            {
                var state = _actionWalkMixer.GetChild(i);
                if (state.Weight <= 0f) continue;
                state.NormalizedTime = walk.steps[i].SampleTime(_actionPhase);
            }
        }

        private bool StartActionWalk(ActorAnimationMotionSet source)
        {
            if (!_animator || !_strideAvatar || _legLength <= 0f) return false;
            if (_actionWalkSource != source || _actionWalkMixer == null)
            {
                ClearActionWalk();
                var steps = source.actionWalk.steps;
                foreach (var step in steps)
                    if (!step.clip || !step.clip.isLooping || !step.clip.isHumanMotion || step.Distance <= 0f ||
                        step.loop.x < 0f || step.loop.y > 1f)
                        return false;
                _actionWalkSource = source;
                float reference = source.actionWalk.referenceLegLength > 0f
                    ? source.actionWalk.referenceLegLength : source.referenceLegLength;
                _actionSize = reference > 0f ? _legLength / reference : 1f;
                _actionWalkMixer = new ManualMixerState();
                foreach (var step in steps) _actionWalkMixer.Add(step.clip);
                _actionWalkMixer.DontSynchronizeChildren();
            }

            // 상체 오버레이와 별도의 채널을 쓴다. 이 레이어에서는 MotionEvent를 다시 실행하지 않는다.
            var layer = _animator.Layers[Mathf.Max(1, _upperBodyLayerIndex) + 1];
            if (layer.CurrentState != null && layer.Weight > 0f) return false;
            _actionWalkLayer = layer;
            _previousWalkMask = layer.Mask ? layer.Mask : _upperBodyMask;
            _actionWalkLayer.Mask = source.actionWalk.mask;
            _actionWalkLayer.IsAdditive = false;
            _actionWalkLayer.Play(_actionWalkMixer);
            // 사격 골반을 유지해도 발은 걸음 원본의 루트 기준 목표를 따라야 한다.
            _actionWalkMixer.ApplyFootIK = true;
            _actionWalkMixer.Speed = 0f;
            if (_continuousGait && _currentState != null && _stride.stance.y > 0f)
                _actionPhase = Mathf.Repeat(_stride.Contact(_currentState.NormalizedTime * _stride.Cycles, false).x, 1f);
            else if (_lastGaitFrame < 0 || Time.frameCount - _lastGaitFrame > 1)
                _actionPhase = 0f;
            _leftFoot.Release();
            _rightFoot.Release();
            return true;
        }

        private void AlignActionWalkFeet(ref Vector3 left, ref Vector3 right, bool grounded)
        {
            if (!grounded || _actionWeight < 1f)
            {
                _actionLeft.Release();
                _actionRight.Release();
                return;
            }
            float limit = _actionWalkSource.maxPlantCorrection * _actionSize;
            left += _actionLeft.Horizontal(left, _actionPhase - .5f, _leftSupport, limit);
            right += _actionRight.Horizontal(right, _actionPhase, _rightSupport, limit);
        }

        private void StopActionWalk()
        {
            if (_actionWalkLayer == null) return;
            if (_actionWalkLayer.CurrentState == _actionWalkMixer)
            {
                _actionWalkLayer.Stop();
                // 미리보기 씬 전환으로 파괴될 수 있는 Animancer의 임시 기본 마스크를 만들지 않는다.
                if (_previousWalkMask) _actionWalkLayer.Mask = _previousWalkMask;
            }
            _previousWalkMask = null;
            _actionWalkLayer = null;
            _actionWeight = 0f;
            _actionLeft.Release();
            _actionRight.Release();
        }

        private void ClearActionWalk()
        {
            StopActionWalk();
            _actionWalkMixer?.Destroy();
            _actionWalkMixer = null;
            _actionWalkSource = null;
        }
    }
}
