using System;

namespace UPlayGround.Editor.World.EncounterPlan
{
    /// <summary>
    /// 몬스터 배치 확장 계획(JSON). 권역별 레벨 구간, 조우 구성, 자리 찾기 규칙을 코드 밖에 둔다.
    /// JsonUtility로 읽으므로 사전형 대신 배열을 쓴다.
    /// </summary>
    [Serializable]
    public sealed class EncounterPlanData
    {
        public string planId;
        public string worldScenePath;
        public string regionProfilePath;
        public string fieldAssetPath;
        public string bossAssetPath;
        public string interiorAssetPath;
        /// <summary>첫 여정 조우. 신규 조우를 이 주변에서 더 멀리 띄운다.</summary>
        public string openingAssetPath;
        public string[] remapAssetPaths = Array.Empty<string>();
        public PlanPoint levelOrigin = new();
        public PlanBand[] previousBands = Array.Empty<PlanBand>();
        public PlanBand[] bands = Array.Empty<PlanBand>();
        public PlanRules rules = new();
        public PlanHumanoidRules humanoid = new();
        public PlanSpeciesFamily[] speciesFamilyUpdates = Array.Empty<PlanSpeciesFamily>();
        public PlanEncounter[] encounters = Array.Empty<PlanEncounter>();
    }

    [Serializable]
    public sealed class PlanPoint
    {
        public float x;
        public float z;
    }

    [Serializable]
    public sealed class PlanBand
    {
        public string region;
        public int min;
        public int max;
        public string cellPrefix;
        /// <summary>0보다 크면 이 권역만 기존 조우에서 이 거리 안을 후보로 쓴다. 섬처럼 좁은 권역용.</summary>
        public float reach;
    }

    [Serializable]
    public sealed class PlanRules
    {
        public float gridStep = 22f;
        public float regionReach = 560f;
        /// <summary>다른 권역 조우보다 이만큼 더 가까워야 그 권역 자리로 본다.</summary>
        public float regionBoundaryMargin = 120f;
        /// <summary>지형 바깥 경계에서 이 거리 안은 후보로 쓰지 않는다.</summary>
        public float edgeMargin = 150f;
        /// <summary>떨어진 정도 점수의 상한(m).</summary>
        public float spreadCap = 200f;
        public float siteSpacing = 75f;
        public float existingSpacing = 60f;
        public float settlementSpacing = 95f;
        public float openingSpacing = 130f;
        public float bossSpacing = 320f;
        public float groupFlatRadius = 8f;
        public float groupMaxHeightDelta = 1.8f;
        public float bossFlatRadius = 16f;
        public float bossMaxHeightDelta = 2.6f;
        public float treeClearance = 2.4f;
        /// <summary>켜면 개체 자리가 길찾기 영역 위에 있어야 한다.</summary>
        public bool requireNavMesh;
        public float memberClearanceRadius = 0.6f;
        public float activationRadius = 80f;
        public float bossActivationRadius = 100f;
        public PlanActivationHeight[] activationHeights = Array.Empty<PlanActivationHeight>();
        public float chaseDistance = 16f;
        public float bossChaseDistance = 30f;
        public float interiorActivationRadius = 13f;
        public float interiorActivationHeight = 3.5f;
        public float interiorChaseDistance = 7f;
        /// <summary>실내 조우끼리·기존 실내 조우와의 최소 거리. 활성 거리보다 넓어야 한꺼번에 몰려오지 않는다.</summary>
        public float interiorSpacing = 18f;
    }

    [Serializable]
    public sealed class PlanActivationHeight
    {
        public string region;
        public float height;
    }

    [Serializable]
    public sealed class PlanHumanoidRules
    {
        public string idFormat = "Enemy_P09_Armor{0}_{1}";
        public PlanArmorTier[] armorByLevel = Array.Empty<PlanArmorTier>();
        public string memberArmorMax = "07";
        public string[] leaderWeapons = Array.Empty<string>();
        public string[] memberWeapons = Array.Empty<string>();
        public string spearActorId;
        public int spearMaxLevel;
    }

    [Serializable]
    public sealed class PlanArmorTier
    {
        public int maxLevel;
        public string armor;
    }

    [Serializable]
    public sealed class PlanSpeciesFamily
    {
        public string label;
        public string[] actorIdPrefixes = Array.Empty<string>();
        public string[] allowedRegionIds = Array.Empty<string>();
    }

    [Serializable]
    public sealed class PlanEncounter
    {
        public string region;
        /// <summary>humanoid · pack · boss · interior.</summary>
        public string kind;
        public int count = 1;
        /// <summary>humanoid 인원 [최소, 최대].</summary>
        public int[] size = Array.Empty<int>();
        public PlanMember[] members = Array.Empty<PlanMember>();
        /// <summary>0~1이면 권역 구간 안 위치를 고정한다. 음수면 시작 지점에서 먼 곳일수록 높게 매긴다.</summary>
        public float levelT = -1f;
    }

    [Serializable]
    public sealed class PlanMember
    {
        public string actorId;
        public int count = 1;
    }
}
