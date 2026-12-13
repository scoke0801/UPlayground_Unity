using UnityEngine;

namespace UPlayGround.Gameplay.World
{
    public sealed class SealHallSettingsSO : ScriptableObject
    {
        public DungeonMechanismFeedbackSO feedback;
        [Min(.1f)] public float dropHeight = 3f;
        [Min(.1f)] public float dropSeconds = .65f;
        [Min(.1f)] public float shieldTravel = 1.8f;
        [Min(.1f)] public float sightStep = .75f;
        public SealHallControl.Action[] spell;
        public int[] linkedShields;
        [Range(0, 7)] public int initialShields;
        public string[] archiveGuards;
        public string[] cryptGuards;
        public string[] galleryGuards;
        public string[] northCourtGuards;
        public string[] westCourtGuards;
        public string guardian;
        [Min(.1f)] public float crossInterval = 10;
        [Min(.1f)] public float warningSeconds = 2.2f;
        [Min(.1f)] public float recoverySeconds = 2;
        [Min(.1f)] public float flashSeconds = .3f;
        [Min(.1f)] public float pollSeconds = .25f;
        [Min(.1f)] public float crossRadius = 3;
        public float crossDamage = 45;
        public float poiseDamage = 20;
        public float arenaRadius = 20;
        public float rayWidth = .4f;
        public float rayThickness = .055f;
        public float rayLength = 8;
        public float wardHeight = 3.2f;
    }
}
