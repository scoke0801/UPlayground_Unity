using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;

namespace UPlayGround.Components
{
    public partial class PlayerEquipment
    {
        private struct GripOffsetRequest
        {
            public ParentConstraint constraint;
            public Vector3 offset;
            public Vector3 baseline;
            public Vector3 baseRotation;
            public Vector3? rotation;
            public Vector3 baseScale;
            public float lengthScale;
        }

        private readonly Dictionary<int, GripOffsetRequest> _gripOffsetRequests = new(4);
        private int _gripOffsetToken;

        /// <summary>캐시한 장착 슬롯에 모션 전용 파지 위치를 적용하고 복구 토큰을 반환한다.</summary>
        public int OverrideWeaponGripOffset(WeaponVisibilitySlot slot, Vector3 offset, Vector3? rotation = null)
        {
            if (slot != WeaponVisibilitySlot.Main && slot != WeaponVisibilitySlot.Sub) return 0;
            ParentConstraint constraint = slot == WeaponVisibilitySlot.Main ? _mainWeaponConstraint : _subWeaponConstraint;
            if (constraint == null || constraint.sourceCount == 0) return 0;
            Vector3 baseline = constraint.GetTranslationOffset(0);
            Vector3 baseRotation = constraint.GetRotationOffset(0);
            Vector3 baseScale = constraint.transform.localScale;
            foreach (var entry in _gripOffsetRequests)
                if (entry.Value.constraint == constraint)
                {
                    baseline = entry.Value.baseline;
                    baseRotation = entry.Value.baseRotation;
                    baseScale = entry.Value.baseScale;
                    if (entry.Value.lengthScale != 1f) constraint.transform.localScale = baseScale;
                }

            int token = ++_gripOffsetToken;
            _gripOffsetRequests.Add(token, new GripOffsetRequest
            {
                constraint = constraint, offset = offset, baseline = baseline,
                baseRotation = baseRotation, rotation = rotation,
                baseScale = baseScale, lengthScale = 1f
            });
            constraint.SetTranslationOffset(0, offset);
            if (rotation.HasValue) constraint.SetRotationOffset(0, rotation.Value);
            return token;
        }

        // 무기 로컬 Y축만 늘린다. 가려진 요청은 진행값만 기록하고 최신 요청 종료 시 이어받는다.
        public void SetGripLengthScale(int token, float scale)
        {
            if (!_gripOffsetRequests.TryGetValue(token, out var request) || request.constraint == null ||
                !float.IsFinite(scale) || scale <= 0f || request.lengthScale == scale) return;
            request.lengthScale = scale;
            _gripOffsetRequests[token] = request;
            foreach (var entry in _gripOffsetRequests)
                if (entry.Key > token && entry.Value.constraint == request.constraint) return;
            ApplyLength(request);
        }

        // 현재 평가된 손 기준으로 환산해 투척 중에도 기존 파지 요청의 우선순위와 복구 경로를 유지한다.
        public Pose BlendFlightPose(int token, Pose grip, Pose flight, float weight)
        {
            if (!_gripOffsetRequests.TryGetValue(token, out var request) || request.constraint == null ||
                request.constraint.sourceCount == 0) return grip;
            Transform hand = request.constraint.GetSource(0).sourceTransform;
            if (hand == null) return grip;
            Quaternion inverse = Quaternion.Inverse(hand.rotation);
            Vector3 offset = inverse * (transform.TransformPoint(flight.position) - hand.position);
            Quaternion rotation = inverse * transform.rotation * flight.rotation;
            return new Pose(Vector3.Lerp(grip.position, offset, weight),
                Quaternion.Slerp(grip.rotation, rotation, weight));
        }

        // 위치 전용 요청이 겹치면 아래 요청의 회전은 계속 반영한다.
        public void SetGripPose(int token, Vector3 offset, Vector3 rotation)
        {
            if (!_gripOffsetRequests.TryGetValue(token, out var request) || request.constraint == null ||
                !request.rotation.HasValue || request.constraint.sourceCount == 0) return;
            request.offset = offset;
            request.rotation = rotation;
            _gripOffsetRequests[token] = request;
            bool applyPosition = true;
            foreach (var entry in _gripOffsetRequests)
            {
                if (entry.Key <= token || entry.Value.constraint != request.constraint) continue;
                if (entry.Value.rotation.HasValue) return;
                applyPosition = false;
            }
            if (applyPosition) request.constraint.SetTranslationOffset(0, offset);
            request.constraint.SetRotationOffset(0, rotation);
            SyncEvaluatedGrip(request.constraint, applyPosition, offset, rotation);
        }

        // 파지 표본은 ParentConstraint 평가가 끝난 LateUpdate에 도착한다.
        // 손에 완전히 고정된 경우에만 현재 프레임의 본과 표본을 즉시 맞춘다.
        private static void SyncEvaluatedGrip(ParentConstraint constraint, bool applyPosition,
            Vector3 offset, Vector3 rotation)
        {
            const Axis all = Axis.X | Axis.Y | Axis.Z;
            if (!constraint.isActiveAndEnabled || !constraint.constraintActive || constraint.weight != 1f ||
                constraint.rotationAxis != all || constraint.translationAxis != all) return;

            ConstraintSource hand = constraint.GetSource(0);
            if (hand.sourceTransform == null || hand.weight != 1f) return;
            for (int i = 1; i < constraint.sourceCount; i++)
                if (constraint.GetSource(i).weight != 0f) return;

            Transform source = hand.sourceTransform;
            Quaternion orientation = source.rotation * Quaternion.Euler(rotation);
            if (applyPosition)
                constraint.transform.SetPositionAndRotation(source.position + source.rotation * offset, orientation);
            else
                constraint.transform.rotation = orientation;
        }

        private static void ApplyLength(GripOffsetRequest request)
        {
            Vector3 scale = request.baseScale;
            scale.y *= request.lengthScale;
            request.constraint.transform.localScale = scale;
        }

        /// <summary>겹친 요청이 있으면 최신 값을 유지하고 마지막 요청 종료 시 원래 파지를 복구한다.</summary>
        public void RestoreWeaponGripOffset(int token)
        {
            if (!_gripOffsetRequests.TryGetValue(token, out GripOffsetRequest request)) return;
            _gripOffsetRequests.Remove(token);
            if (request.constraint == null) return;
            int latest = 0;
            int latestRotation = 0;
            Vector3 rotation = request.baseRotation;
            Vector3 offset = request.baseline;
            GripOffsetRequest restored = request;
            restored.lengthScale = 1f;
            // 위치만 바꾸는 요청은 아래 구간의 회전을 유지한다.
            foreach (var entry in _gripOffsetRequests)
            {
                if (entry.Value.constraint != request.constraint) continue;
                if (entry.Value.rotation.HasValue && entry.Key > latestRotation)
                {
                    latestRotation = entry.Key;
                    rotation = entry.Value.rotation.Value;
                }
                if (entry.Key > latest)
                {
                    latest = entry.Key;
                    offset = entry.Value.offset;
                    restored = entry.Value;
                }
            }
            if (request.lengthScale != 1f || restored.lengthScale != 1f) ApplyLength(restored);
            if (request.constraint.sourceCount > 0) request.constraint.SetTranslationOffset(0, offset);
            if (request.rotation.HasValue && request.constraint.sourceCount > 0)
                request.constraint.SetRotationOffset(0, rotation);
        }

        private void RestoreWeaponGripOffsets()
        {
            foreach (var entry in _gripOffsetRequests)
            {
                var request = entry.Value;
                if (request.constraint == null) continue;
                if (request.lengthScale != 1f) request.constraint.transform.localScale = request.baseScale;
                if (request.constraint.sourceCount > 0) request.constraint.SetTranslationOffset(0, request.baseline);
                if (request.rotation.HasValue && request.constraint.sourceCount > 0)
                    request.constraint.SetRotationOffset(0, request.baseRotation);
            }
            _gripOffsetRequests.Clear();
        }
    }
}
