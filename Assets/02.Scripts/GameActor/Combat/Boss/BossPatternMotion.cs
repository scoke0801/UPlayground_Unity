using System;
using UnityEngine;
using UPlayGround.Animation;

namespace UPlayGround.Combat
{
    /// <summary>행동 시계에서 경계가 나타나는 순간과 접촉 시각을 정의한다.</summary>
    [Serializable]
    public struct StrikeCue
    {
        public float start, warn;
        public float Impact => start + warn;
    }

    /// <summary>접촉 도중 다른 행동이 끼어들 수 있는 전장 공격의 타임라인.</summary>
    public sealed class BossPatternMotion : MotionSetAsset
    {
        public StrikeCue[] cues;
        public AnimationCurve forwardTravel;
        public bool swordSeals;
        public MotionSetAsset fatigue;
        public AudioClip call, impact, flinch;
        public BossTrialEffects effects;
        public bool stoneImpact;
        public string hand;
        public float release, flight;
        public AudioClip jetSound;
        public enum BreathForm { Flame, Vortex, Lightning, Petal }
        public BreathForm jetForm;
        public Vector2 jetWindow;
        public Vector2 jetMuzzle;
        public float jetVolume, jetWidth;
        public Material fieldMaterial, stoneMaterial;
        public Mesh stone;
        public Color accent;
        public float voiceVolume, impactVolume;
        public string effect;
#if UNITY_EDITOR
        public static event Action<AudioClip,float> SoundPlayed;
        internal static void RecordSound(AudioClip clip,float volume) => SoundPlayed?.Invoke(clip,volume);
#endif
    }
}
