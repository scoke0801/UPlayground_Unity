using UnityEngine;

namespace UPlayGround.Data.Combat
{
    /// <summary>실제 명중 시에만 사용하는 재질과 파편. 발사·휘두름은 모션에서 재생한다.</summary>
    [CreateAssetMenu(menuName = "UPlayGround/전투/접촉 효과")]
    public sealed class ContactFeedbackSO : ScriptableObject
    {
        public GameObject particles;
        [Min(1)] public int capacity;
        [Range(0f, 1f)] public float recoilScale = 1f;
        public string sound;
        public string haftSound;
        public string[] risingSounds;
        [Range(0f, 1f)] public float offbeatVolume = 1f;

        public string SoundAt(int spent, bool haft)
        {
            if (haft && !string.IsNullOrEmpty(haftSound)) return haftSound;
            return risingSounds is { Length: > 0 }
                ? risingSounds[Mathf.Clamp(spent, 0, risingSounds.Length - 1)] : sound;
        }
    }
}
