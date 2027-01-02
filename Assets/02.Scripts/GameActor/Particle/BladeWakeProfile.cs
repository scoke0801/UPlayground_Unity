using UnityEngine;

namespace UPlayGround.Particle
{
    /// <summary>모션마다 달라지는 방출 구간을 제외한 검흔과 잔류 입자의 공통 설정.</summary>
    public sealed class BladeWakeProfile : ScriptableObject
    {
        public GameObject prefab;
        [Min(1)] public int capacity = 8;
        [Min(.01f)] public float trailLife = .25f;
        [Range(0, .5f)] public float fadeIn = .11f, fadeOut = .132f;
        public Vector2 speedRange = new(1.65f, 10f);
        public float lift = .09f;
        [Min(0)] public float particlesPerMetre = 39f;
        [Range(0, 1)] public float smokeRatio = .45f;
        public Vector2 particleLife = new(.23f, .57f);
        public Vector2 smokeRadius = new(.105f, .295f);
        public Vector2 ashRadius = new(.009f, .045f);
        public Vector2 drift = new(.46f, 2.76f);
        public Vector2 spread = new(1.7f, 3.4f);
        public Vector2 opacity = new(.45f, .95f);
    }
}
