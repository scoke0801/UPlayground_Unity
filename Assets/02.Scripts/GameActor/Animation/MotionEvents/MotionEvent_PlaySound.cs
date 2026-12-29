using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UPlayGround.Data.Sound;
using UPlayGround.Manager;

namespace UPlayGround.Data.Event
{
    /// <summary>
    /// 사운드 재생 이벤트
    /// </summary>
    [Serializable]
    [MovedFrom(true, sourceAssembly: "Assembly-CSharp")]
    [MotionEventDescriptor("PlaySound", "VFX / SFX", 0, "오디오 클립을 재생합니다.", "audio", "sfx", "sound", "소리", "사운드")]
    public class PlaySoundEvent : MotionEventBase
    {
        public string soundKey = "";
        public AudioClip audioClip;
        [Range(0f, 1f)] public float volume = 1f;
        public bool is3D = true;

        public override string GetDisplayName() => "Sound";

        public override string GetShortLabel()
        {
            if (!string.IsNullOrWhiteSpace(soundKey))
                return $"Sound: {soundKey}";
            if (audioClip != null)
                return $"Sound: {audioClip.name}";
            return "Sound: (None)";
        }

        public override void Execute(GameObject target)
        {
            Vector3? position = is3D && target != null
                ? target.transform.position
                : null;

            if (!string.IsNullOrWhiteSpace(soundKey) && (audioClip == null || Svc.Sound?.HasSound(soundKey) == true))
            {
                Svc.Sound?.Play(soundKey, position, volume);
                return;
            }

            if (audioClip == null) return;

            Svc.Sound?.PlayClip(audioClip, SoundBusType.SFX, position, volume);
        }

        public override void OnCompleteEvent(GameObject target)
        {
        }
    }
}
