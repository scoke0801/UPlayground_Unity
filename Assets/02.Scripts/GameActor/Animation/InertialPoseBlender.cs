using System;
using Animancer;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace UPlayGround.Animation
{
    /// <summary>
    /// 지난 자세와 속도를 이어받아 새 동작과의 차이를 임계감쇠로 줄이는 관성 전환.
    /// 두 클립을 섞는 대신 새 클립만 재생하고 그 위에 남은 차이를 얹는다.
    /// </summary>
    public struct InertialPoseJob : IAnimationJob
    {
        internal const int Request = 0, Blend = 1, Age = 2, History = 3, StateCount = 4;
        // 빠르게 휘두르던 관절이 새 자세를 크게 지나치지 않게 한다.
        private const float MaxSpin = 13f;
        private const float MaxSpeed = 3f;

        internal NativeArray<TransformStreamHandle> bones;
        internal NativeArray<float> state;
        internal NativeArray<Quaternion> last;
        internal NativeArray<Vector3> spin;
        internal NativeArray<Quaternion> source;
        internal NativeArray<Vector3> offset;
        internal NativeArray<Vector3> velocity;
        // 0: 직전 골반 위치, 1: 골반 속도, 2: 새 동작의 첫 위치, 3: 위치 차이, 4: 속도 차이
        internal NativeArray<Vector3> hips;

        public void ProcessRootMotion(AnimationStream stream) { }

        public void ProcessAnimation(AnimationStream stream)
        {
            float dt = stream.deltaTime;
            // 속도를 잴 만큼 지난 자세가 쌓이지 않았으면 새 동작을 그대로 쓴다.
            bool begin = state[Request] > 0f && state[History] > 1f;
            if (begin) state[Age] = 0f;
            state[Request] = 0f;

            float age = state[Age];
            float blend = state[Blend];
            bool active = age >= 0f && blend > 0f && age <= blend * 2.4f;
            // 새 동작의 속도는 두 번째 프레임에야 잴 수 있으므로 그때 속도 차이를 확정한다.
            bool settle = active && !begin && age == 0f && dt > 0f;
            float y = active ? 4.8f / blend : 0f;
            float next = age + dt;
            float e = active ? Mathf.Exp(-y * next) : 0f;
            float a = e * (1f + y * next), b = e * next;

            for (int i = 0; i < bones.Length; i++)
            {
                var bone = bones[i];
                Quaternion target = bone.GetLocalRotation(stream);
                Quaternion pose = target;
                if (begin)
                {
                    pose = FromVector(spin[i] * dt) * last[i];
                    source[i] = target;
                    offset[i] = ToVector(pose * Quaternion.Inverse(target));
                    velocity[i] = spin[i];
                }
                else if (active)
                {
                    if (settle)
                        velocity[i] = Vector3.ClampMagnitude(
                            velocity[i] - ToVector(target * Quaternion.Inverse(source[i])) / dt, MaxSpin);
                    pose = FromVector(offset[i] * a + velocity[i] * b) * target;
                }

                if (dt > 0f)
                    spin[i] = Vector3.ClampMagnitude(ToVector(pose * Quaternion.Inverse(last[i])) / dt, MaxSpin * 1.5f);
                last[i] = pose;
                if (active || begin) bone.SetLocalRotation(stream, pose);
            }

            Hips(stream, dt, begin, active, settle, a, b);
            if (active && !begin) state[Age] = next;
            if (dt > 0f) state[History] = Mathf.Min(state[History] + 1f, 2f);
        }

        private void Hips(AnimationStream stream, float dt, bool begin, bool active, bool settle, float a, float b)
        {
            var bone = bones[0];
            Vector3 target = bone.GetLocalPosition(stream);
            Vector3 pose = target;
            if (begin)
            {
                pose = hips[0] + hips[1] * dt;
                hips[2] = target;
                hips[3] = pose - target;
                hips[4] = hips[1];
            }
            else if (active)
            {
                if (settle) hips[4] = Vector3.ClampMagnitude(hips[4] - (target - hips[2]) / dt, MaxSpeed);
                pose = target + hips[3] * a + hips[4] * b;
            }
            if (dt > 0f) hips[1] = Vector3.ClampMagnitude((pose - hips[0]) / dt, MaxSpeed);
            hips[0] = pose;
            if (active || begin) bone.SetLocalPosition(stream, pose);
        }

        internal static Vector3 ToVector(Quaternion q)
        {
            if (q.w < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            var axis = new Vector3(q.x, q.y, q.z);
            float s = axis.magnitude;
            return s < 1e-6f ? axis * 2f : axis * (2f * Mathf.Atan2(s, q.w) / s);
        }

        internal static Quaternion FromVector(Vector3 v)
        {
            float angle = v.magnitude;
            if (angle < 1e-6f) return new Quaternion(v.x * 0.5f, v.y * 0.5f, v.z * 0.5f, 1f).normalized;
            float s = Mathf.Sin(angle * 0.5f) / angle;
            return new Quaternion(v.x * s, v.y * s, v.z * s, Mathf.Cos(angle * 0.5f));
        }
    }

    /// <summary>Animancer 출력 끝에 관성 전환 작업을 붙이고 수명을 함께 관리한다.</summary>
    public sealed class InertialPoseBlender : IDisposable
    {
        private InertialPoseJob _job;
        private readonly AnimancerGraph _graph;
        private AnimationScriptPlayable _playable;

        public bool IsValid => _job.state.IsCreated && _playable.IsValid();

        /// <summary>휴머노이드 뼈대에 작업을 붙인다. 휴머노이드가 아니면 null을 반환한다.</summary>
        public static InertialPoseBlender TryCreate(AnimancerComponent animancer)
        {
            var animator = animancer != null ? animancer.Animator : null;
            if (animator == null || !animator.isHuman) return null;
            var bones = new System.Collections.Generic.List<Transform>((int)HumanBodyBones.LastBone);
            for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
            {
                // 눈과 턱은 표정이 맡는다.
                if (i is (int)HumanBodyBones.LeftEye or (int)HumanBodyBones.RightEye or (int)HumanBodyBones.Jaw) continue;
                var bone = animator.GetBoneTransform((HumanBodyBones)i);
                if (bone != null) bones.Add(bone);
            }
            return bones.Count > 0 ? new InertialPoseBlender(animancer, animator, bones) : null;
        }

        private InertialPoseBlender(AnimancerComponent animancer, Animator animator,
            System.Collections.Generic.List<Transform> bones)
        {
            _graph = animancer.Graph;
            int count = bones.Count;
            _job = new InertialPoseJob
            {
                bones = new NativeArray<TransformStreamHandle>(count, Allocator.Persistent),
                state = new NativeArray<float>(InertialPoseJob.StateCount, Allocator.Persistent),
                last = new NativeArray<Quaternion>(count, Allocator.Persistent),
                spin = new NativeArray<Vector3>(count, Allocator.Persistent),
                source = new NativeArray<Quaternion>(count, Allocator.Persistent),
                offset = new NativeArray<Vector3>(count, Allocator.Persistent),
                velocity = new NativeArray<Vector3>(count, Allocator.Persistent),
                hips = new NativeArray<Vector3>(5, Allocator.Persistent),
            };
            for (int i = 0; i < count; i++)
            {
                _job.bones[i] = animator.BindStreamTransform(bones[i]);
                _job.last[i] = bones[i].localRotation;
            }
            _job.hips[0] = bones[0].localPosition;
            _job.state[InertialPoseJob.Age] = -1f;
            _playable = _graph.InsertOutputJob(_job);
            _graph.Disposables.Add(this);
        }

        /// <summary>다음 평가에서 지금까지의 자세와 속도를 이어받아 새 동작으로 넘어간다.</summary>
        public void Begin(float blendSeconds)
        {
            if (!IsValid) return;
            _job.state[InertialPoseJob.Blend] = blendSeconds;
            _job.state[InertialPoseJob.Request] = 1f;
        }

        public void Dispose()
        {
            if (!_job.state.IsCreated) return;
            _job.bones.Dispose();
            _job.state.Dispose();
            _job.last.Dispose();
            _job.spin.Dispose();
            _job.source.Dispose();
            _job.offset.Dispose();
            _job.velocity.Dispose();
            _job.hips.Dispose();
        }
    }
}
