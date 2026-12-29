using UnityEngine;
using UPlayGround.Data.EnumType;

namespace UPlayGround.UI
{
    [CreateAssetMenu(menuName = "UPlayGround/UI/무기 자원 표시")]
    public sealed class WeaponResourceStyleSO : ScriptableObject
    {
        [System.Flags]
        public enum Placement { Corner = 1, Beside = 2, Target = 4 }

        [System.Serializable]
        public struct Appearance
        {
            public WeaponType weapon;
            public Placement placement;
            public Texture2D icon;
            [Tooltip("기본 위치에서 이동할 거리. 기준 크기 350의 캔버스 단위")]
            public Vector2 iconOffset;
            [Min(.01f)] public float iconScale;
            public float iconRotation;
            [Tooltip("왼쪽부터 미충전 선화, 채움 명암, 반사광이 같은 크기로 담긴 가로 3칸 텍스처")]
            public Texture2D cellMasks;
            [Min(.01f)] public float cellScale;
            public Vector2 cellOffset;
            public Color empty, tint, highlight;
        }

        public Appearance[] weapons;
        [Header("월드 표시 · 1440 기준 캔버스")]
        public Vector2 waistOffset, markOffset, bossOffset;
        public float waistHeight, fallbackHeight, cellSize, spacing, markSize, arcRadius;
        public float expirySeconds, coolingSeconds, pulseFrequency;
        public Color breath, warning, burning, ember;
        public string fullMarkSound, coolingSound;
        [Range(0, 1)] public float cueVolume;

        internal Appearance Look(WeaponType weapon)
        {
            foreach (var look in weapons)
                if (look.weapon == weapon) return look;
            return default;
        }

        public Material readyMaterial;
        public Texture2D background, glow, glint, stroke;
        public Color trim, unlit;
        public Vector2 offset;
        [Min(1)] public float size;
        [Min(.01f)] public float riseSeconds;
        [Min(.01f)] public float spendSeconds;
        [Range(0, 1)] public float idleAlpha, pulseAlpha;
    }
}
