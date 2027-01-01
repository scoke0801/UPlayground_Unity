using UnityEngine;

namespace UPlayGround.Data.Combat
{
    /// <summary>실제 명중 시에만 사용하는 재질과 파편. 발사·휘두름은 모션에서 재생한다.</summary>
    [CreateAssetMenu(menuName = "UPlayGround/전투/접촉 효과")]
    public sealed class ContactFeedbackSO : ScriptableObject
    {
        public GameObject particles;
        [Tooltip("창대 판정에서만 창끝 효과를 교체한다.")]
        public GameObject haftParticles;
        [Tooltip("지상 피격 시 대상의 발 높이에서 위로 터뜨린다.")]
        public bool groundImpact;
        [Tooltip("얇은 절단면이 측면에서 사라지지 않게 카메라 쪽으로 돌린다.")]
        public bool faceCamera;
        [Min(1)] public int capacity;
        [Range(0f, 2f)] public float recoilScale = 1f;
        [Range(0, 1)] public float reactionBlend;
        [Min(0)] public float tremorSeconds;
        [Range(0, 1)] public float tremorRatio;
        [Range(0, 1)] public float downwardKick;
        [Min(0)] public float particleScale = 1f;
        [Tooltip("강타·치명타에서만 기본 충돌음에 겹치는 짧은 보조음")]
        public string accentSound;
        [Range(0, 1)] public float accentVolume;
        public string sound;
        public string haftSound;
        public string[] risingSounds;
        [Range(0f, 1f)] public float offbeatVolume = 1f;

        /// <summary>창대 전용 효과가 없는 경우 기본 명중 효과를 유지한다.</summary>
        public GameObject ParticlesAt(bool haft) => haft && haftParticles != null ? haftParticles : particles;

        public string SoundAt(int spent, bool haft)
        {
            if (haft && !string.IsNullOrEmpty(haftSound)) return haftSound;
            return risingSounds is { Length: > 0 }
                ? risingSounds[Mathf.Clamp(spent, 0, risingSounds.Length - 1)] : sound;
        }
    }
}
