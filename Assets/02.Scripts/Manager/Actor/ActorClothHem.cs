using System;
using MagicaCloth2;
using UnityEngine;

namespace UPlayGround.Manager
{
    /// <summary>무릎과 뒤꿈치가 올라오는 방향으로 치맛단을 열고 양옆 물리 본의 잔진동을 나눠 전달한다.</summary>
    [DisallowMultipleComponent]
    public sealed class ActorClothHem : MonoBehaviour
    {
        [Serializable]
        private struct Leg
        {
            public Transform thigh;
            public Transform knee;
            public Transform foot;
            public Transform hem;
            public Vector3 restOffset;

            public bool IsReady => thigh && knee && hem;
        }

        private struct Lift
        {
            public Vector3 direction;
            public Vector3 drift;
            public float radians;
            public float heelRadians;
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
        [SerializeField, Range(0f, 1.57f)] private float heelLiftLimit;
        [SerializeField] private Vector2 heelDropRange = new Vector2(1.59f, .95f);
        [SerializeField] private Vector2 heelForwardRange = new Vector2(.15f, -.25f);
        [SerializeField, Range(0f, 1f)] private float heelSide = .48f;
        [SerializeField, Range(0f, 1f)] private float heelSpread = .1f;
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

            // MeshCloth가 현재 자세의 지지 본을 읽도록 먼저 펼친다.
            // 별도 천 메시 없이 물리 본의 흔들림을 전달할 때는 계산 결과를 기다린다.
            if (TryGetComponent<MagicaCloth>(out var cloth) &&
                cloth.SerializeData.clothType == ClothProcess.ClothType.MeshCloth)
                MagicaManager.OnPreSimulation += ApplyHem;
            else
                MagicaManager.OnPostSimulation += ApplyHem;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (!_subscribed)
                return;

            MagicaManager.OnPreSimulation -= ApplyHem;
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
            bool liftHeel = a.heelRadians > 0f || b.heelRadians > 0f;
            float rearWeight = liftHeel ? Mathf.Sqrt(Mathf.Max(0f, 1f - heelSide * heelSide)) : 0f;
            for (int i = 0; i < panels.Length; i++)
            {
                Transform panel = panels[i];
                if (!panel)
                    continue;

                Vector3 radial = _directions[i];
                float opening = Mathf.Max(ProjectLift(in a, radial), ProjectLift(in b, radial));
                Vector3 drift = Vector3.Lerp(a.drift, b.drift, .5f * (radial.x + 1f));
                float angle = CalculateAngle(opening, Vector3.Dot(drift, radial));
                if (liftHeel)
                {
                    // 뒤꿈치에 가까운 뒷자락만 연다. 앞자락까지 움직이면 구를 때 손목에 걸린다.
                    float rear = -radial.z * rearWeight + heelSpread;
                    float side = radial.x * heelSide;
                    float heel = Mathf.Max(a.heelRadians * Mathf.Clamp01((rear - side) / (1f + heelSpread)),
                        b.heelRadians * Mathf.Clamp01((rear + side) / (1f + heelSpread)));
                    if (heel > Mathf.Abs(angle))
                        angle = heel;
                }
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
                heelRadians = MeasureHeel(in leg, in toLocal, axis),
                radians = Mathf.Max(0f, rise - idleAngle)
            };
        }

        private float MeasureHeel(in Leg leg, in Matrix4x4 toLocal, Vector3 thighAxis)
        {
            if (!leg.foot || heelLiftLimit <= 0f)
                return 0f;

            // 허벅지 길이로 정규화해 체형과 루트 배율이 달라도 같은 높이에서 반응한다.
            float length = thighAxis.magnitude;
            if (length < 1e-5f)
                return 0f;

            Vector3 ankle = toLocal.MultiplyVector(leg.foot.position - leg.thigh.position) / length;
            float raised = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(heelDropRange.x, heelDropRange.y, -ankle.y));
            float behind = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(heelForwardRange.x, heelForwardRange.y, ankle.z));
            return heelLiftLimit * raised * behind;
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
