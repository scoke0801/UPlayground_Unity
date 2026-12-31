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
    }
}
