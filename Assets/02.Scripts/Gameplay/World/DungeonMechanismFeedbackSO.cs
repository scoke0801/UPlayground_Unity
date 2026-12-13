using UnityEngine;
using UPlayGround.Data.Sound;
using UPlayGround.Manager;

namespace UPlayGround.Gameplay.World
{
    /// <summary>관측소 장치의 구동 시간과 공간 음향을 함께 조정한다.</summary>
    [CreateAssetMenu(menuName = "UPlayGround/World/Dungeon Mechanism Feedback")]
    public sealed class DungeonMechanismFeedbackSO : ScriptableObject
    {
        [Min(.1f)] public float waterStepSeconds = 1.8f;
        [Min(.1f)] public float gateSeconds = 1.2f;
        [Min(.1f)] public float orbitSeconds = 9f;
        [Min(.1f)] public float orbitTilt = 24f;
        [Min(.1f)] public float chargeSeconds = 1.35f;
        [Min(0f)] public float starIntensity = 2.4f;
        [Min(0f)] public float arcHeight = .8f;
        [Min(.1f)] public float echoBeat = 0.85f;
        [Min(.1f)] public float raceSeconds = 6f;
        [Min(.1f)] public float holdSeconds = 4f;
        [Min(.1f)] public float sightSeconds = 1f;
        [Min(.1f)] public float leapHeight = 0.75f;
        [SerializeField] private AudioClip _engage;
        [SerializeField] private AudioClip _water;
        [SerializeField] private AudioClip _latch;
        [Range(0, 1), SerializeField] private float _mechanismVolume = .55f;
        [Range(0, 1), SerializeField] private float _waterVolume = .25f;

        /// <summary>동력을 전달하는 순간의 금속음.</summary>
        public void Engage(Vector3 position) => Play(_engage, position, _mechanismVolume);

        /// <summary>수위가 변하기 시작할 때의 물소리.</summary>
        public void Flow(Vector3 position) => Play(_water, position, _waterVolume);

        /// <summary>장치가 끝 위치에 고정되는 소리.</summary>
        public void Latch(Vector3 position) => Play(_latch, position, _mechanismVolume);

        private static void Play(AudioClip clip, Vector3 position, float volume)
        {
            if (clip != null) Svc.Sound?.PlayClip(clip, SoundBusType.SFX, position, volume);
        }
    }
}
