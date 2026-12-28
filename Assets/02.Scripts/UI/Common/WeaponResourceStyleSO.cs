using UnityEngine;
using UPlayGround.Data.EnumType;

namespace UPlayGround.UI
{
    [CreateAssetMenu(menuName = "UPlayGround/UI/무기 자원 표시")]
    public sealed class WeaponResourceStyleSO : ScriptableObject
    {
        [System.Serializable]
        public struct Appearance
        {
            public WeaponType weapon;
            public Texture2D icon;
            public Color tint;
        }

        public Appearance[] weapons;
        public Texture2D background, glow, glint, stroke;
        public Color trim, unlit;
        public Vector2 offset;
        [Min(1)] public float size;
        [Min(.01f)] public float riseSeconds;
        public float riseDistance;
        [Range(0, 1)] public float idleAlpha, pulseAlpha;
    }
}
