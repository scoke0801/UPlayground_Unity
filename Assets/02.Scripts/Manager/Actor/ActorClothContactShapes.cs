using System;
using MagicaCloth2;
using UnityEngine;

namespace UPlayGround.Manager
{
    /// <summary>옷감 시뮬레이션이 끝나면 팔다리와 기준점의 거리로 접촉 부위의 보정 셰이프를 구동한다.</summary>
    [DisallowMultipleComponent]
    public sealed class ActorClothContactShapes : MonoBehaviour
    {
        [Serializable]
        private sealed class Contact
        {
            public string shape;
            public Transform start;
            public Transform end;
            public Vector3 point;
            [Min(0)] public float fullDistance;
            [Min(0)] public float releaseDistance;

            [NonSerialized] public int index;
            [NonSerialized] public float lastWeight;

            /// <summary>기준 본 공간에서 거리를 재서 프리팹 크기에 관계없이 같은 자세에 같은 가중치를 적용한다.</summary>
            public float Evaluate(in Matrix4x4 worldToReference)
            {
                Vector3 a = worldToReference.MultiplyPoint3x4(start.position);
                Vector3 axis = worldToReference.MultiplyPoint3x4(end.position) - a;
                Vector3 offset = point - a;
                float lengthSquared = axis.sqrMagnitude;
                float along = lengthSquared > 0f ? Mathf.Clamp01(Vector3.Dot(offset, axis) / lengthSquared) : 0f;
                float distance = (offset - axis * along).magnitude;
                float amount = Mathf.InverseLerp(releaseDistance, fullDistance, distance);
                return Mathf.SmoothStep(0f, 100f, amount);
            }
        }

        [SerializeField] private Transform reference;
        [SerializeField] private SkinnedMeshRenderer target;
        [SerializeField] private Contact[] contacts = Array.Empty<Contact>();
        private Mesh _boundMesh;

        private void OnEnable()
        {
            if (!reference || !target || !target.sharedMesh || contacts == null || contacts.Length == 0)
                return;

            _boundMesh = target.sharedMesh;
            foreach (Contact contact in contacts)
            {
                if (contact == null)
                    continue;

                contact.index = string.IsNullOrEmpty(contact.shape) ? -1 : _boundMesh.GetBlendShapeIndex(contact.shape);
                contact.lastWeight = -1f;
            }

            MagicaManager.OnPostSimulation += ApplyContacts;
        }

        private void OnDisable()
        {
            MagicaManager.OnPostSimulation -= ApplyContacts;
            if (!_boundMesh || !target || target.sharedMesh != _boundMesh)
                return;

            foreach (Contact contact in contacts)
            {
                if (contact != null && contact.index >= 0 && contact.lastWeight > 0f)
                    target.SetBlendShapeWeight(contact.index, 0f);
            }
            _boundMesh = null;
        }

        private void ApplyContacts()
        {
            if (!reference || !target || !target.enabled || !_boundMesh || target.sharedMesh != _boundMesh)
                return;

            Matrix4x4 worldToReference = reference.worldToLocalMatrix;
            foreach (Contact contact in contacts)
            {
                if (contact == null || contact.index < 0)
                    continue;

                float weight = contact.start && contact.end ? contact.Evaluate(worldToReference) : 0f;
                if (weight == 0f && contact.lastWeight == 0f)
                    continue;

                target.SetBlendShapeWeight(contact.index, weight);
                contact.lastWeight = weight;
            }
        }
    }
}
