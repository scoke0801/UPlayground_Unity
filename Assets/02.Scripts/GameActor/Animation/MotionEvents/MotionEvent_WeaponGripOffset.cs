using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Components;

namespace UPlayGround.Data.Event
{
    /// <summary>클립에 잔류하는 Constraint 커브 대신 실행 구간에만 파지 보정을 적용한다.</summary>
    [Serializable]
    [MotionEventDescriptor("WeaponGripOffset", "Utility", 0, "무기 파지 위치를 구간 동안 보정하고 중단·종료 시 복구합니다.", "weapon", "grip", "파지")]
    public sealed class WeaponGripOffsetEvent : MotionEventBase, IMotionEventTick
    {
        public WeaponVisibilitySlot slot;
        public Vector3 translationOffset;
        [Tooltip("손에 대한 무기의 회전도 이 구간에만 지정한다.")]
        public bool overrideRotation;
        public Vector3 rotationOffset;
        [Tooltip("회전 보정 시 사용하는 손 로컬 파지 자세. 구간 전체를 등간격으로 샘플링하며 비우면 고정 파지를 쓴다.")]
        public Pose[] gripPoses;
        [Tooltip("투척 시작 표본 번호. 비행 자세는 파지와 같은 간격의 액터 로컬 좌표다.")]
        public int flightStartFrame;
        public Pose[] flightPoses;
        [Tooltip("비행 진행률에 따른 손에서의 분리 비율")]
        public AnimationCurve flightWeight;

        public Pose SampleGrip(float progress)
        {
            if (gripPoses == null || gripPoses.Length == 0)
                return new Pose(translationOffset, Quaternion.Euler(rotationOffset));
            float frame = Mathf.Clamp01(progress) * (gripPoses.Length - 1);
            int index = Mathf.FloorToInt(frame);
            if (index >= gripPoses.Length - 1) return gripPoses[gripPoses.Length - 1];
            Pose from = gripPoses[index], to = gripPoses[index + 1];
            float t = frame - index;
            return new Pose(Vector3.Lerp(from.position, to.position, t),
                Quaternion.Slerp(from.rotation, to.rotation, t));
        }
        [Tooltip("진행률에 따른 무기 로컬 Y축 길이 배율. 비워 두면 원본 크기를 유지한다.")]
        public AnimationCurve lengthScale;

        private struct ActiveRequest
        {
            public PlayerEquipment equipment;
            public int token;
        }

        [NonSerialized] private readonly Dictionary<int, ActiveRequest> _requests = new(4);
        public override MotionEventEnemyExecutionPolicy EnemyExecutionPolicy => MotionEventEnemyExecutionPolicy.Ignored;
        public override string GetDisplayName() => "무기 파지 보정";

        public override void Execute(GameObject target)
        {
            if (target == null || !PlayerEquipment.TryGetForMotionEvent(target, out PlayerEquipment equipment)) return;
            int key = target.GetInstanceID();
            Release(key);
            int token = equipment.OverrideWeaponGripOffset(slot, translationOffset,
                overrideRotation ? rotationOffset : (Vector3?)null);
            _requests[key] = new ActiveRequest { equipment = equipment, token = token };
            Tick(target, 0f, 0f);
        }

        public void Tick(GameObject target, float normalizedTime, float deltaTime)
        {
            if (target == null || !_requests.TryGetValue(target.GetInstanceID(), out var request) ||
                request.equipment == null) return;
            if (overrideRotation && gripPoses != null && gripPoses.Length > 0)
            {
                Pose pose = SampleGrip(normalizedTime);
                float frame = normalizedTime * (gripPoses.Length - 1) - flightStartFrame;
                if (flightPoses != null && flightPoses.Length > 1 && frame >= 0 && frame <= flightPoses.Length - 1)
                {
                    int i = Mathf.Min((int)frame, flightPoses.Length - 2);
                    Pose a = flightPoses[i], b = flightPoses[i + 1];
                    Pose flight = new Pose(Vector3.Lerp(a.position, b.position, frame - i),
                        Quaternion.Slerp(a.rotation, b.rotation, frame - i));
                    float weight = flightWeight != null && flightWeight.length > 0
                        ? flightWeight.Evaluate(frame / (flightPoses.Length - 1)) : 1f;
                    pose = request.equipment.BlendFlightPose(request.token, pose, flight, weight);
                }
                request.equipment.SetGripPose(request.token, pose.position, pose.rotation.eulerAngles);
            }
            if (lengthScale != null && lengthScale.length > 0)
                request.equipment.SetGripLengthScale(request.token, lengthScale.Evaluate(Mathf.Clamp01(normalizedTime)));
        }

        public override void OnCompleteEvent(GameObject target)
        {
            if (target != null) Release(target.GetInstanceID());
        }

        private void Release(int key)
        {
            if (!_requests.TryGetValue(key, out ActiveRequest request)) return;
            _requests.Remove(key);
            if (request.equipment != null) request.equipment.RestoreWeaponGripOffset(request.token);
        }
    }
}
