using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;
using UPlayGround.Data.World;

namespace UPlayGround.Data.Balance
{
    /// <summary>처치 경험치를 어떤 식으로 계산해 성장 곡선을 시뮬레이션할지 고르는 모델.</summary>
    public enum RegionExpRewardModel
    {
        /// <summary>레벨 곡선 보상을 끈 런타임. 첫 처치는 정의 보상 그대로, 재생성 처치만 등급 배율을 곱한다.</summary>
        DefinitionFlat = 0,
        /// <summary>정의 보상에 (1 + 레벨당 증가율)^(배치 레벨 - 정의 레벨)을 곱한다. 비교용.</summary>
        PlacementLevelScaled = 1,
        /// <summary>레벨 곡선 보상을 켠 런타임. MonsterRespawnSettingsSO.CalculateKillExp와 같다.</summary>
        LevelCurve = 2,
    }

    /// <summary>
    /// 권역별 성장 곡선 시뮬레이션의 가정값 묶음.
    /// 권역 구분·방문 순서·플레이 성향·판정 임계값을 데이터로 두어 코드에 지역 이름을 쓰지 않는다.
    /// </summary>
    [CreateAssetMenu(fileName = "RegionProgression_", menuName = "UPlayGround/도구/Region Progression Profile")]
    public sealed class RegionProgressionProfileSO : ScriptableObject
    {
        [Header("입력 데이터")]
        [Tooltip("시뮬레이션할 몬스터 배치 데이터. 비활성 레코드와 액터가 아닌 레코드는 제외된다.")]
        public List<WorldPlacementDataSO> placementData = new();

        [Tooltip("비어 있으면 첫 PartyMemberGrowthSO의 곡선, 그것도 없으면 PartyManager 폴백 곡선을 쓴다.")]
        public LevelCurveSO levelCurve;

        [Tooltip("런타임 처치 보상 설정. 비어 있으면 MonsterRespawnSettingsSO 코드 기본값을 쓴다.")]
        public MonsterRespawnSettingsSO respawnSettings;

        [Min(1)] public int initialPlayerLevel = 1;

        [Range(0f, 1f), Tooltip("출전 캐릭터 경험치 비율(PartyConfig.battleMemberExpRate와 맞춘다).")]
        public float battleMemberExpRate = 1f;

        [Header("권역")]
        public List<RegionProgressionRegion> regions = new();

        [Header("방문 경로")]
        public List<RegionProgressionRoute> routes = new();

        [Header("플레이 성향")]
        public List<RegionProgressionPlayStyle> playStyles = new();

        [Header("보상 모델 비교")]
        public RegionExpRewardModel rewardModel = RegionExpRewardModel.LevelCurve;

        [Min(0f), Tooltip("PlacementLevelScaled: 레벨 1당 경험치 증가율.")]
        public float placementExpPerLevelRate = 0.08f;

        [Header("파티")]
        [Tooltip("첫 항목이 조작 캐릭터다. 합류 권역이 비어 있으면 시작부터 있다.")]
        public List<RegionPartyMember> party = new();

        [Range(0f, 1f), Tooltip("벤치 캐릭터 경험치 비율(PartyConfig.reserveMemberExpRate와 맞춘다).")]
        public float reserveMemberExpRate = 0.5f;

        [Header("전투 가정")]
        [Min(0f), Tooltip("공격력 1.0 캐릭터의 기본 공격 루프 DPS. 아이템 경제 기준 DPS(B1 82)와 맞춘 값.")]
        public float referenceLoopDps = 55f;

        [Range(0f, 1f), Tooltip("동료 DPS가 실제 전투에 기여하는 비율(휴식·이동·대상 분산 포함).")]
        public float companionDamageUptime = 0.35f;

        [Tooltip("레벨 구간별 장비 밴드 가정. levelMin 오름차순.")]
        public List<RegionEquipmentBand> equipmentBands = new();

        [Header("합격 기준")]
        public RegionTimeRange weakTtk = new() { min = 1f, max = 2f };
        public RegionTimeRange normalTtk = new() { min = 3f, max = 6f };
        public RegionTimeRange eliteTtk = new() { min = 35f, max = 60f };
        public RegionTimeRange bossTtk = new() { min = 90f, max = 180f };

        [Min(0f), Tooltip("동레벨 Lv.1 일반 몬스터 대비 위험도(몬스터 공격력 ÷ 조작 캐릭터 유효 체력) 상한.")]
        public float maxDangerIndex = 1.35f;

        [Min(0f), Tooltip("동레벨 대비 위험도 하한. 이보다 낮으면 긴장감이 없다.")]
        public float minDangerIndex = 0.75f;

        [Min(1), Tooltip("보통 성향에서 한 권역을 지나며 오를 수 있는 최대 레벨 수.")]
        public int maxLevelsPerRegion = 3;

        [Header("판정 임계값")]
        [Tooltip("몬스터 레벨 - 도착 레벨이 이 값 이하이면 적정.")]
        public int comfortableGap = 2;

        [Tooltip("이 값을 넘으면 벽(진행 차단 수준).")]
        public int wallGap = 5;

        [Tooltip("도착 레벨 - 권역 최고 레벨이 이 값 이상이면 너무 쉬움.")]
        public int trivialGap = 5;

        [Header("인접 조우 비교")]
        [Min(10f), Tooltip("서로 다른 조우가 이 수평 거리(m) 안에 있으면 인접으로 본다.")]
        public float adjacencyRadius = 350f;

        [Min(1), Tooltip("인접 조우 레벨 차가 이 값 이상이면 표시한다.")]
        public int adjacencyLevelGap = 5;

        [Min(0f), Tooltip("높이 차가 이 값(m)을 넘으면 다른 층(갱도·지상 등)으로 보고 인접 비교에서 뺀다. 0이면 높이를 보지 않는다.")]
        public float adjacencyMaxHeightDifference = 12f;

        [Header("종 구성")]
        [Tooltip("종 계열과 허용 권역. actorId가 접두로 시작하면 그 계열이다.")]
        public List<RegionSpeciesFamily> speciesFamilies = new();

        [Range(0f, 1f), Tooltip("한 권역에서 가장 많은 계열이 이 비율을 넘으면 단조롭다고 본다.")]
        public float maxDominantFamilyShare = 0.5f;

        public RegionProgressionRegion FindRegion(string regionId)
        {
            for (int i = 0; i < regions.Count; i++)
            {
                if (regions[i] != null && string.Equals(regions[i].regionId, regionId, StringComparison.Ordinal))
                    return regions[i];
            }

            return null;
        }
    }

    /// <summary>권역 하나의 식별·기준 레벨·조우 귀속 규칙.</summary>
    [Serializable]
    public sealed class RegionProgressionRegion
    {
        public string regionId;
        public string displayName;
        [Tooltip("설계상 단계(T0=0 ...).")]
        [Min(0)] public int tier;
        [Min(1)] public int targetLevelMin = 1;
        [Min(1)] public int targetLevelMax = 1;

        [Tooltip("이 접두로 시작하는 cellId 조우를 이 권역에 넣는다.")]
        public List<string> cellIdPrefixes = new();

        [Tooltip("cellId가 비어 있는 레코드는 가장 가까운 권역 기준점으로 귀속한다.")]
        public Vector2 anchorXZ;

        [Min(0), Tooltip("레벨이 비어 있는(0) 레코드에 쓸 기준 레벨. 0이면 정의 레벨을 쓴다.")]
        public int defaultPlacementLevel;

        [Min(0), Tooltip("이 권역 의뢰를 모두 했을 때 받는 경험치 합.")]
        public long questExp;
    }

    /// <summary>종 계열 묶음과 그 계열이 어울리는 권역.</summary>
    [Serializable]
    public sealed class RegionSpeciesFamily
    {
        public string label;
        public List<string> actorIdPrefixes = new();
        [Tooltip("비어 있으면 모든 권역 허용.")]
        public List<string> allowedRegionIds = new();
    }

    /// <summary>파티 구성원과 합류 시점.</summary>
    [Serializable]
    public sealed class RegionPartyMember
    {
        public CharacterActorType character = CharacterActorType.Raon;
        [Tooltip("이 권역에 도착할 때 합류한다. 비어 있으면 시작부터 있다.")]
        public string joinRegionId;
        public bool battleMember = true;
    }

    /// <summary>레벨 구간별 장비 밴드 수치(아이템 경제 BalanceBands와 맞춘다).</summary>
    [Serializable]
    public sealed class RegionEquipmentBand
    {
        [Min(1)] public int levelMin = 1;
        [Tooltip("세트 체력 증가율(곱 1+값).")]
        public float healthBonus;
        [Tooltip("주 무기 공격력 증가율(곱 1+값).")]
        public float attackBonus;
        public float defenseAdd;
        public float critAdd;
    }

    /// <summary>처치 시간 허용 범위(초).</summary>
    [Serializable]
    public struct RegionTimeRange
    {
        public float min;
        public float max;

        public bool Contains(float value) => value >= min && value <= max;
    }

    /// <summary>권역 방문 순서 하나.</summary>
    [Serializable]
    public sealed class RegionProgressionRoute
    {
        public string routeName;
        public List<string> regionOrder = new();
    }

    /// <summary>플레이 성향. 조우 소화율과 반복 사냥량을 정한다.</summary>
    [Serializable]
    public sealed class RegionProgressionPlayStyle
    {
        public string styleName;
        [Range(0f, 1f)] public float encounterClearRatio = 0.6f;
        public bool fightsBosses = true;
        [Min(0f), Tooltip("권역을 떠나기 전 재생성 조우를 추가로 몇 번 전부 처치하는가.")]
        public float respawnClears;
        [Range(0f, 1f)] public float questCompletionRatio = 0.5f;
    }
}
