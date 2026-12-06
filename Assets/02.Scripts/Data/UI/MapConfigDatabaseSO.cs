using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.Item;

namespace UPlayGround.Data.UI
{
    /// <summary>
    /// MapID → MinimapIconConfigSO 매핑 테이블.
    ///
    /// SceneContext.MapID 와 일치하는 항목을 찾아 미니맵·전체맵 UI에 공급한다.
    /// Assets/10.Datas/ 에 하나만 생성하고 UI_HUD_Minimap / UI_Scene_Map 인스펙터에 할당할 것.
    /// </summary>
    [CreateAssetMenu(fileName = "MapConfigDatabase", menuName = "UPlayGround/UI/Map Config Database")]
    public class MapConfigDatabaseSO : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            [Tooltip("SceneContext.MapID 와 동일한 문자열")]
            public string             mapId;
            public MinimapIconConfigSO config;

            [Tooltip("좌하단 지역 정보 패널 / 상단 브레드크럼에 표시할 지역 메타데이터")]
            public MapRegionInfoSO     regionInfo;

            [Tooltip("이 맵에서 새 게임을 시작할 때 선택 캐릭터에게 기본 지급할 스킬 노드 ID입니다.")]
            public string[] newGameStartingSkillNodeIds;

            [Tooltip("이 맵에서 새 게임을 시작할 때 지급하고 장착할 행글라이더. 비우면 날 수 없는 상태로 시작합니다.")]
            public EquipmentSO newGameStartingGlider;
        }

        [SerializeField] private List<Entry> _entries = new();

        [Header("게임 흐름")]
        [Tooltip("새 게임 시작 시 진입할 씬(mapId). Entry.mapId 중 하나와 일치시킬 것.")]
        [SerializeField] private string _defaultStartMapId;

        [Header("탐험 안개")]
        [SerializeField] private MapFogSettingsSO _fogSettings;

        /// <summary>탐험 안개 공통 설정. 비어 있으면 안개 기능 전체가 꺼진다.</summary>
        public MapFogSettingsSO FogSettings => _fogSettings;

        /// <summary> 등록된 모든 엔트리 (지역 선택 UI 등에서 순회용). </summary>
        public IReadOnlyList<Entry> Entries => _entries;

        /// <summary> 새 게임 시작 씬(mapId). 미설정 시 빈 문자열. </summary>
        public string DefaultStartMapId => _defaultStartMapId;

        public IReadOnlyList<string> GetNewGameStartingSkillNodeIds(string mapId)
        {
            foreach (var entry in _entries)
                if (entry.mapId == mapId) return entry.newGameStartingSkillNodeIds;

            return null;
        }

        /// <summary>이 맵의 새 게임에서 지급할 행글라이더. 항목이 없거나 비었으면 null.</summary>
        public EquipmentSO GetNewGameStartingGlider(string mapId)
        {
            foreach (var entry in _entries)
                if (entry.mapId == mapId) return entry.newGameStartingGlider;

            return null;
        }

        /// <summary>
        /// mapId 에 해당하는 Config를 반환. 없으면 null.
        /// </summary>
        public MinimapIconConfigSO GetConfig(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return null;

            foreach (var entry in _entries)
                if (entry.mapId == mapId) return entry.config;

            Debug.LogWarning($"[MapConfigDatabase] MapID '{mapId}'에 해당하는 Config를 찾을 수 없습니다.");
            return null;
        }

        /// <summary>
        /// mapId 에 해당하는 지역 메타데이터를 반환. 없으면 null (호출측 인스펙터 기본값으로 폴백).
        /// </summary>
        public MapRegionInfoSO GetRegionInfo(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return null;

            foreach (var entry in _entries)
                if (entry.mapId == mapId) return entry.regionInfo;

            return null;
        }

        /// <summary>플레이어에게 보여 줄 지역 이름을 반환하며 내부 식별자는 노출하지 않는다.</summary>
        public string GetDisplayName(string mapId)
        {
            var region = GetRegionInfo(mapId);
            if (region != null && !string.IsNullOrWhiteSpace(region.continentName))
                return region.continentName;

            WarnMissingDisplayName(mapId);
            return string.Empty;
        }

        /// <summary>이름이 지정되고 공개된 지역만 지도 지역 목록에 포함한다.</summary>
        public bool IsRegionListed(string mapId)
        {
            var region = GetRegionInfo(mapId);
            return region != null && region.showContinentName
                                  && !string.IsNullOrWhiteSpace(region.continentName);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void WarnMissingDisplayName(string mapId)
        {
            Debug.LogWarning($"[MapConfigDatabase] MapID '{mapId}'의 지역 표시 이름이 없습니다.", this);
        }
    }
}
