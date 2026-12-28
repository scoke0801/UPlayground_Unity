using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UPlayGround.Animation
{
    /// <summary>IK 이후의 관절 자세에 맞춰 해당 메시의 보정 키와 스킨 전용 본을 갱신한다.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(510)]
    public sealed class JointPoseCorrective : MonoBehaviour
    {
        [System.Serializable]
        private sealed class Sample
        {
            public string key;
            public Vector3 middleShift;
            public Vector3 endShift;
            public Quaternion rotation = Quaternion.identity;
            public Quaternion pairedRotation = Quaternion.identity;
            [System.NonSerialized] public int index = -1;
            [System.NonSerialized] public float influence;
        }

        /// <summary>
        /// 긴 팔다리의 접촉은 메시 전용 보조 본으로 나눈다. 원래 구동 본과 무기, 피격 판정은 그대로 둔다.
        /// 보조 본은 원본 바로 아래에 있으며, 손과 손가락은 끝점 변위만 공유한다.
        /// </summary>
        [System.Serializable]
        private sealed class Limb
        {
            public Transform upper;
            public Transform lower;
            public Transform tip;
            public Vector3 startPivot;
            public Vector3 middlePivot;
            public Vector3 endPivot;
            public Transform[] followers;

            [System.NonSerialized] public Vector3 middleShift;
            [System.NonSerialized] public Vector3 endShift;
            [System.NonSerialized] private bool _moved;

            public void Apply()
            {
                if (!upper || !lower || !tip || (middleShift.sqrMagnitude + endShift.sqrMagnitude < 1e-12f))
                {
                    Reset();
                    return;
                }

                Vector3 a = upper.parent.TransformPoint(startPivot);
                Vector3 b = lower.parent.TransformPoint(middlePivot);
                Vector3 c = tip.TransformPoint(endPivot);
                Move(upper, a, b, Vector3.zero, middleShift);
                Move(lower, b, c, middleShift, endShift);
                if (followers != null)
                {
                    foreach (var t in followers)
                        if (t) t.localPosition = t.parent.InverseTransformVector(endShift);
                }
                _moved = true;
                middleShift = endShift = Vector3.zero;
            }

            private static void Move(Transform helper, Vector3 a, Vector3 b, Vector3 da, Vector3 db)
            {
                // 양 끝의 오차를 절반씩 나눠 관절 길이를 유지한다.
                var parent = helper.parent;
                Quaternion turn = Quaternion.FromToRotation(b - a, b + db - a - da);
                Vector3 center = (a + b) * 0.5f;
                Vector3 point = center + (da + db) * 0.5f + turn * (parent.position - center);
                helper.SetPositionAndRotation(point, turn * parent.rotation);
            }

            public void Reset()
            {
                middleShift = endShift = Vector3.zero;
                if (!_moved) return;
                if (upper) upper.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (lower) lower.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (followers != null)
                {
                    foreach (var t in followers)
                        if (t) t.localPosition = Vector3.zero;
                }
                _moved = false;
            }
        }

        [System.Serializable]
        private sealed class Joint
        {
            public Transform reference;
            [Min(0)] public int limb;
            public Transform joint;
            public Transform pairedJoint;
            [Min(0.0001f)] public float sineSquared = 0.1f;
            [Min(0.0001f)] public float minimumSupport = 0.075f;
            public Sample[] samples;

            /// <summary>빈 키는 원형을 유지할 기준 자세로 보간에만 참여한다.</summary>
            public void Bind(Mesh mesh)
            {
                if (samples == null) return;
                foreach (var sample in samples)
                    sample.index = string.IsNullOrEmpty(sample.key) ? -1 : mesh.GetBlendShapeIndex(sample.key);
            }

            /// <summary>같은 회전을 가리키는 q와 -q가 같은 가중치를 갖도록 내적의 제곱을 쓴다.</summary>
            public void Apply(SkinnedMeshRenderer body, Limb[] limbs)
            {
                if (samples == null) return;
                if (!reference || !joint || sineSquared <= 0f)
                {
                    ResetWeights(body);
                    return;
                }

                Quaternion inverse = Quaternion.Inverse(reference.rotation);
                Quaternion current = inverse * joint.rotation;
                bool hasPair = pairedJoint;
                Quaternion paired = hasPair ? inverse * pairedJoint.rotation : Quaternion.identity;
                float sum = 0f;
                foreach (var sample in samples)
                {
                    float dot = Quaternion.Dot(current, sample.rotation);
                    float similarity = dot * dot;
                    // 교차 보행은 한쪽 자세만으로 같은 다리의 뻗기와 구별하기 어렵다.
                    if (hasPair)
                    {
                        float other = Quaternion.Dot(paired, sample.pairedRotation);
                        similarity = (similarity + other * other) * 0.5f;
                    }
                    float t = Mathf.Clamp01(1f - (1f - similarity) / sineSquared);
                    sample.influence = t * t * t;
                    sum += sample.influence;
                }

                // 저작한 자세에서 멀어질수록 마지막 키가 고정되지 않게 원형으로 복귀시킨다.
                float scale = 1f / Mathf.Max(sum, Mathf.Max(minimumSupport, 0.0001f));
                // 0은 메시 키만 구동하고 1부터 보조 본 묶음을 가리킨다.
                if (limb > 0 && limbs != null && limb <= limbs.Length)
                {
                    Vector3 middle = Vector3.zero;
                    Vector3 end = Vector3.zero;
                    foreach (var sample in samples)
                    {
                        middle += sample.middleShift * sample.influence;
                        end += sample.endShift * sample.influence;
                    }
                    var target = limbs[limb - 1];
                    target.middleShift += reference.TransformVector(middle * scale);
                    target.endShift += reference.TransformVector(end * scale);
                }
                scale *= 100f;
                foreach (var sample in samples)
                    SetWeight(body, sample.index, sample.influence * scale);
            }

            /// <summary>표정 등 다른 컴포넌트가 구동하는 키는 유지한다.</summary>
            public void ResetWeights(SkinnedMeshRenderer body)
            {
                if (samples == null) return;
                foreach (var sample in samples)
                    SetWeight(body, sample.index, 0f);
            }

            private static void SetWeight(SkinnedMeshRenderer body, int index, float weight)
            {
                if (index >= 0 && body.GetBlendShapeWeight(index) != weight)
                    body.SetBlendShapeWeight(index, weight);
            }
        }

        /// <summary>관절의 원래 폭을 복원하면서 다음 관절을 향해 스킨의 방향을 맞춘다.</summary>
        [System.Serializable]
        private struct SkinPivot
        {
            public Transform helper;
            public Transform anchor;
            public Transform end;

            public void Apply()
            {
                if (!helper) return;
                // 보조 본은 위치와 회전이 초기화된 직계 자식이다. 이전 프레임의 보정을 누적하지 않는다.
                var source = helper.parent;
                if (!source || !anchor || !end)
                {
                    Reset();
                    return;
                }

                Vector3 origin = anchor.position;
                Vector3 tip = end.position;
                Quaternion turn = Quaternion.FromToRotation(tip - source.position, tip - origin);
                helper.SetPositionAndRotation(origin, turn * source.rotation);
            }

            public void Reset()
            {
                if (helper) helper.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
        }

        [SerializeField] private SkinnedMeshRenderer _body;
        [SerializeField] private Joint[] _joints;
        [SerializeField] private Limb[] _limbs;
        [SerializeField] private SkinPivot[] _skinPivots;
        private Mesh _mesh;

        private void OnEnable()
        {
            RenderPipelineManager.beginContextRendering += BeforeRender;
        }

        private void BeforeRender(ScriptableRenderContext context, List<Camera> cameras)
        {
            // 의상 가림과 IK가 결정된 뒤 그릴 몸체에만 적용한다.
            if (_body && _body.enabled && !_body.forceRenderingOff && _body.gameObject.activeInHierarchy)
                RefreshPose();
        }

        /// <summary>렌더링 직전이나 프리뷰 베이크 직전에 현재 자세의 보정을 갱신한다.</summary>
        public void RefreshPose()
        {
            if (!_body) return;
            Mesh mesh = _body.sharedMesh;
            if (!mesh) return;
            // 무기 파지가 제약 계산 이후에도 팔을 돌리므로 그리기 직전의 자세를 사용한다.
            if (_skinPivots != null)
                foreach (var pivot in _skinPivots) pivot.Apply();
            if (_joints == null) return;
            if (_mesh != mesh)
            {
                _mesh = mesh;
                foreach (var group in _joints)
                    group.Bind(mesh);
            }
            foreach (var group in _joints)
                group.Apply(_body, _limbs);
            if (_limbs != null)
                foreach (var limb in _limbs) limb.Apply();
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginContextRendering -= BeforeRender;
            if (_skinPivots != null)
                foreach (var pivot in _skinPivots) pivot.Reset();
            if (_limbs != null)
                foreach (var limb in _limbs) limb.Reset();
            if (!_body || !_mesh || _mesh != _body.sharedMesh || _joints == null) return;
            foreach (var group in _joints)
                group.ResetWeights(_body);
        }
    }
}
