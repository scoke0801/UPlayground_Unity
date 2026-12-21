using System;
using MagicaCloth2;
using UnityEngine;

namespace UPlayGround.Manager
{
    /// <summary>무릎이 올라오는 방향으로 치맛단을 열고, 양옆 물리 본의 잔진동을 나눠 전달한다.</summary>
    [DisallowMultipleComponent]
    public sealed class ActorClothHem : MonoBehaviour
    {
        [Serializable]
        private struct Leg
        {
            public Transform thigh;
            public Transform knee;
            public Transform hem;
            public Vector3 restOffset;

            public bool IsReady => thigh && knee && hem;
        }

        private struct Lift
        {
            public Vector3 direction;
            public Vector3 drift;
            public float radians;
        }

        [SerializeField] private Transform pelvis;
        [SerializeField] private Quaternion restRotation = Quaternion.identity;
        [SerializeField] private Leg left;
        [SerializeField] private Leg right;
        [SerializeField] private Transform[] panels = Array.Empty<Transform>();
        [SerializeField, Range(0f, 1f)] private float kneeInfluence = .7f;
        [SerializeField, Range(0f, 1f)] private float sideSpread = .08f;
        [SerializeField, Min(.1f)] private float falloff = 1.22f;
        [SerializeField, Min(0f)] private float idleAngle = .126f;
        [SerializeField, Range(.1f, 1.57f)] private float liftLimit = 1.45f;
        [SerializeField, Range(0f, .5f)] private float fold = .29f;
        [SerializeField, Range(0f, 1f)] private float sway = .5f;
        [SerializeField, Min(.001f)] private float segmentLength = .17f;
        [SerializeField, Min(0f)] private float inwardLimit = .115f;
        [SerializeField, Min(.01f)] private float swayFade = 1.15f;

        private Vector3[] _directions;
        private bool _subscribed;

        private void OnEnable()
        {
            if (!pelvis || !left.IsReady || !right.IsReady || panels == null || panels.Length == 0)
                return;

            foreach (Transform panel in panels)
            {
                if (!panel || panel.parent != pelvis)
                    return;
            }

            if (_directions == null || _directions.Length != panels.Length)
                _directions = new Vector3[panels.Length];

            Quaternion fromPelvis = Quaternion.Inverse(restRotation);
            for (int i = 0; i < panels.Length; i++)
            {
                Vector3 radial = fromPelvis * panels[i].localPosition;
                radial.y = 0f;
                _directions[i] = radial.normalized;
            }

            MagicaManager.OnPostSimulation += ApplyHem;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (!_subscribed)
                return;

            MagicaManager.OnPostSimulation -= ApplyHem;
            _subscribed = false;

            foreach (Transform panel in panels)
            {
                if (!panel)
                    continue;

                panel.localRotation = restRotation;
                panel.localScale = Vector3.one;
            }
        }

        private void ApplyHem()
        {
            if (!pelvis || !left.IsReady || !right.IsReady)
                return;

            Matrix4x4 toLocal = Matrix4x4.Rotate(Quaternion.Inverse(restRotation)) * pelvis.worldToLocalMatrix;
            Lift a = MeasureLift(in left, in toLocal);
            Lift b = MeasureLift(in right, in toLocal);
            for (int i = 0; i < panels.Length; i++)
            {
                Transform panel = panels[i];
                if (!panel)
                    continue;

                Vector3 radial = _directions[i];
                float opening = Mathf.Max(ProjectLift(in a, radial), ProjectLift(in b, radial));
                Vector3 drift = Vector3.Lerp(a.drift, b.drift, .5f * (radial.x + 1f));
                float angle = CalculateAngle(opening, Vector3.Dot(drift, radial));
                Vector3 axis = Vector3.Cross(radial, Vector3.up);
                panel.localRotation = restRotation * Quaternion.AngleAxis(angle * Mathf.Rad2Deg, axis);
                panel.localScale = new Vector3(1f, 1f - fold * (1f - Mathf.Cos(angle)), 1f);
            }
        }

        private Lift MeasureLift(in Leg leg, in Matrix4x4 toLocal)
        {
            Vector3 start = toLocal.MultiplyPoint3x4(leg.thigh.position);
            Vector3 end = toLocal.MultiplyPoint3x4(leg.knee.position);
            Vector3 radial = Vector3.Lerp(start, end, kneeInfluence);
            radial.y = 0f;
            Vector3 axis = end - start;
            float rise = Mathf.Atan2(new Vector2(axis.x, axis.z).magnitude, -axis.y);
            // 허벅지 자체의 회전은 이미 반영했다. 시뮬레이션으로 달라진 위치만 더한다.
            Vector3 offset = leg.hem.position - leg.thigh.TransformPoint(leg.restOffset);
            return new Lift
            {
                direction = radial.normalized,
                drift = toLocal.MultiplyVector(offset),
                radians = Mathf.Max(0f, rise - idleAngle)
            };
        }

        private float ProjectLift(in Lift leg, Vector3 radial)
        {
            float alignment = (Vector3.Dot(leg.direction, radial) + sideSpread) / (1f + sideSpread);
            return Mathf.Min(liftLimit, leg.radians * Mathf.Pow(Mathf.Clamp01(alignment), falloff));
        }

        private float CalculateAngle(float opening, float drift)
        {
            // 무릎이 천에 닿으면 뒤늦게 따라오는 관성 때문에 다시 파고들지 않도록 한다.
            float free = Mathf.SmoothStep(1f, 0f, opening / swayFade);
            return Mathf.Clamp(opening + drift * sway * free / segmentLength, -inwardLimit, liftLimit);
        }
    }
}
