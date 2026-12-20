using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Manager;

namespace UPlayGround.Data.Path
{
    /// <summary>
    /// UI 프리팹 데이터베이스
    /// UIManager가 자동으로 로드
    /// </summary>
    [CreateAssetMenu(fileName = "UIPrefabDatabase", menuName = "UPlayGround/데이터베이스/UI Prefab")]
    public class UIPrefabDatabase : ScriptableObject
    {
        [Header("수묵 메뉴")]
        public GameObject menuFrame;
        public Sprite menuPaper;
        public Texture2D menuIcons;
        public Texture2D menuLandscape;
        public string[] menuLabels;
        public UPlayGround.Data.UI.TrainingGroundConfigSO menuTraining;
        [Range(0.05f, 0.3f)] public float menuTransition = 0.14f;

        [System.Serializable]
        public class UIPrefabEntry
        {
            [Tooltip("UI 식별 키 (ShowUI 호출 시 사용)")] public string key;

            [Tooltip("UI 프리팹")] public GameObject prefab;

            [Tooltip("기본 캔버스 레이어")] public CanvasLayer defaultLayer = CanvasLayer.Popup;

            [Tooltip("설명 (선택)")] public string description;
        }

        [SerializeField] private List<UIPrefabEntry> prefabs = new List<UIPrefabEntry>();

        // 빠른 검색을 위한 딕셔너리
        private Dictionary<string, UIPrefabEntry> _prefabDictionary;

        /// <summary>
        /// 초기화 (UIManager가 호출)
        /// </summary>
        public void Initialize()
        {
            _prefabDictionary = new Dictionary<string, UIPrefabEntry>();

            foreach (var entry in prefabs)
            {
                if (string.IsNullOrEmpty(entry.key))
                {
                    Debug.LogWarning("[UIPrefabDatabase] 키가 비어있는 항목이 있습니다.");
                    continue;
                }

                if (_prefabDictionary.ContainsKey(entry.key))
                {
                    Debug.LogWarning($"[UIPrefabDatabase] 중복된 키가 있습니다: {entry.key}");
                    continue;
                }

                _prefabDictionary.Add(entry.key, entry);
            }

            Debug.Log($"[UIPrefabDatabase] {_prefabDictionary.Count}개의 UI 프리팹 로드 완료");
        }

        public UIPrefabEntry GetPrefabEntry(UIKeyType key) => GetPrefabEntry(key.ToKey());
        public GameObject    GetPrefab(UIKeyType key)      => GetPrefab(key.ToKey());

        /// <summary>
        /// 키로 프리팹 엔트리 가져오기
        /// </summary>
        public UIPrefabEntry GetPrefabEntry(string key)
        {
            if (_prefabDictionary == null)
            {
                Debug.LogError("[UIPrefabDatabase] 초기화되지 않았습니다!");
                return null;
            }

            if (_prefabDictionary.TryGetValue(key, out UIPrefabEntry entry))
            {
                return entry;
            }

            return null;
        }

        /// <summary>
        /// 키로 프리팹 직접 가져오기
        /// </summary>
        public GameObject GetPrefab(string key)
        {
            var entry = GetPrefabEntry(key);
            return entry?.prefab;
        }

        /// <summary>
        /// 등록된 모든 키 목록
        /// </summary>
        public List<string> GetAllKeys()
        {
            return new List<string>(_prefabDictionary.Keys);
        }

        /// <summary>
        /// 직렬화된 목록에 해당 키가 있는지 검사한다(에디터/런타임 모두 안전, Initialize 불필요).
        /// </summary>
        public bool HasKey(string key)
        {
            foreach (var entry in prefabs)
                if (entry != null && entry.key == key)
                    return true;
            return false;
        }

        /// <summary>
        /// Editor용: 프리팹 추가
        /// </summary>
        public void AddPrefab(string key, GameObject prefab, CanvasLayer layer, string description = "")
        {
            prefabs.Add(new UIPrefabEntry
            {
                key = key,
                prefab = prefab,
                defaultLayer = layer,
                description = description
            });

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        /// <summary>
        /// Editor용: 프리팹 제거
        /// </summary>
        public void RemovePrefab(string key)
        {
            prefabs.RemoveAll(p => p.key == key);

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}