using UnityEngine;

namespace UPlayGround.Combat
{
    // 훈련장 전용. 공용 몬스터와 원본 효과의 값을 바꾸지 않는다.
    public sealed class BossTrialEffects : ScriptableObject
    {
        public Mesh sword, projector;
        public Material steel, dust, decal;
        public GameObject cyclone;
        public float bladeLength=1.82f, cycloneScale=1f, webScale=1.09f;
        public int motes=2560, streamCount=250, surfaceCount=74;
        public float fireSize=1.18f, soulSize=1.04f, sparkSize=.15f, turnRate=8.8f;
        public float launchSize=.19f, finalSize=.89f, lift=2.8f;
        public Vector3 palm=new(0,.23f,.53f);
        public float counterSize=.54f, counterOffset=1.08f;
        public float flightHeight=2.12f, silhouetteRadius=.86f;

        [Header("연속 요격")]
        [ColorUsage(false,true)] public Color seeking=new(2.3f,.61f,.09f), linked=new(.07f,1.85f,1.21f);
        [ColorUsage(false,true)] public Color rupture=new(2.4f,.075f,.21f);
        [Min(.01f)] public float coreHeight=.98f, coreExtent=.83f, shatterTime=.38f;
        public GameObject coreShatter, groundBurst;
        [Min(.01f)] public float shatterScale=.93f, burstScale=1.52f;
        [Min(1)] public int impactCapacity=12;
        public Mesh sphere;
        public Material plasma, refraction;
        [Min(.01f)] public float waveRadius=1.56f;
        [Range(0,.35f)] public float refractionStrength=.16f;
    }
}
