using UnityEngine;
using UPlayGround.Data.Actor;

namespace UPlayGround
{
    /// <summary>주변 벽·천장·바닥에 맞춰 정한 등장 도약 궤적. 모든 값은 보스 기준 좌표다.</summary>
    internal readonly struct MonsterIntroLeapPath
    {
        private const float ProbeRadius = .6f;
        private const float ProbeHeight = 1.4f;
        private const float MaxFloorStep = 3f;
        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        public readonly Vector3 Start;
        private readonly float _apex;

        private MonsterIntroLeapPath(Vector3 start, float apex)
        {
            Start = start;
            _apex = apex;
        }

        public static MonsterIntroLeapPath Resolve(Transform actor, MonsterIntro intro)
        {
            if (intro.LeapSeconds <= 0) return default;
            var leap = intro.leap;
            var physics = actor.gameObject.scene.GetPhysicsScene();
            Vector3 up = Vector3.up;
            Vector3 chest = actor.position + up * ProbeHeight;
            Vector3 back = -actor.forward;
            float distance = Cast(physics, chest, back, leap.distance);

            Vector3 above = chest + back * distance;
            float drop = Cast(physics, above, Vector3.down, ProbeHeight + MaxFloorStep);
            bool hasFloor = drop < ProbeHeight + MaxFloorStep;
            // 구의 중심은 바닥에서 반지름만큼 떨어진 곳에서 멈춘다.
            float floor = hasFloor ? ProbeHeight - drop - ProbeRadius : 0;

            float ceiling = float.MaxValue;
            for (int i = 0; i <= 4; i++)
            {
                Vector3 point = chest + back * (distance * i / 4f);
                ceiling = Mathf.Min(ceiling, Cast(physics, point, up, leap.height + leap.bodyHeight));
            }
            float apex = Mathf.Clamp(ceiling + ProbeHeight + ProbeRadius - leap.bodyHeight, 0, leap.height);
            return new MonsterIntroLeapPath(new Vector3(0, floor, -distance), apex);
        }

        /// <summary>착지점에서 본 현재 위치. progress는 이륙 0, 착지 1이다.</summary>
        public Vector3 Evaluate(float progress, AnimationCurve heightCurve)
        {
            bool hasCurve = heightCurve != null && heightCurve.length > 0;
            float height = hasCurve ? heightCurve.Evaluate(progress) : 4 * progress * (1 - progress);
            return Start * (1 - progress) + Vector3.up * (_apex * height);
        }

        // 연출 중에 비켜 설 수 있는 액터는 장애물로 세지 않는다.
        private static float Cast(PhysicsScene physics, Vector3 origin, Vector3 direction, float distance)
        {
            int count = physics.SphereCast(origin, ProbeRadius, direction, Hits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = distance;
            for (int i = 0; i < count; i++)
                if (Hits[i].collider.GetComponentInParent<GameActor>() == null)
                    nearest = Mathf.Min(nearest, Hits[i].distance);
            return nearest;
        }
    }
}
