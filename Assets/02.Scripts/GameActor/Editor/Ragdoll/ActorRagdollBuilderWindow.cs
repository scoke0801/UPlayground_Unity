using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace UPlayGround.Actor.Editor
{
    /// <summary>
    /// 액터 프리팹에 렉돌을 배치·제거하는 창. 프리팹을 목록에 넣고 배치하면
    /// 프록시 본(RagdollProxy)과 ActorRagdoll 컴포넌트가 프리팹에 기록된다.
    /// </summary>
    public sealed class ActorRagdollBuilderWindow : EditorWindow
    {
        private readonly List<GameObject> _prefabs = new List<GameObject>();
        private readonly ActorRagdollBuilder.Settings _settings = new ActorRagdollBuilder.Settings();
        private Vector2 _scroll;
        private string _log = string.Empty;

        [UPlayGround.EditorTools.UPlaygroundTool("UPlayGround/캐릭터/액터/렉돌 빌더", priority = 102)]
        public static void Open()
        {
            var window = GetWindow<ActorRagdollBuilderWindow>();
            window.titleContent = new GUIContent("렉돌 빌더");
            window.minSize = new Vector2(420f, 360f);
            window.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "프리팹에 렉돌 프록시를 배치합니다. Humanoid 아바타는 표준 본으로, 그 외는 스킨 본에서 주요 본을 골라 만듭니다. " +
                "배치 후 프리팹의 ActorRagdoll에서 사망·피격 임팩트 수치를 조정하세요.",
                MessageType.Info);

            DrawPrefabList();
            DrawSettings();
            DrawButtons();

            if (!string.IsNullOrEmpty(_log))
            {
                _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.MinHeight(100f));
                EditorGUILayout.TextArea(_log, EditorStyles.wordWrappedLabel);
                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawPrefabList()
        {
            EditorGUILayout.LabelField("대상 프리팹", EditorStyles.boldLabel);
            for (int i = 0; i < _prefabs.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                _prefabs[i] = (GameObject)EditorGUILayout.ObjectField(_prefabs[i], typeof(GameObject), false);
                if (GUILayout.Button("−", GUILayout.Width(24f)))
                {
                    _prefabs.RemoveAt(i);
                    i--;
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ 빈 칸 추가"))
                _prefabs.Add(null);
            if (GUILayout.Button("Project 선택 프리팹 추가"))
                AddSelectedPrefabs();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawSettings()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("생성 설정", EditorStyles.boldLabel);
            _settings.totalMass = EditorGUILayout.FloatField(
                new GUIContent("전체 질량(kg)", "본별 질량은 부위 비율로 나뉜다."), _settings.totalMass);
            _settings.limitScale = EditorGUILayout.Slider(
                new GUIContent("관절 제한각 배율", "부위별 기본 제한각에 곱한다."), _settings.limitScale, 0.3f, 2f);
            _settings.radiusScale = EditorGUILayout.Slider(
                new GUIContent("콜라이더 굵기 배율"), _settings.radiusScale, 0.5f, 1.5f);
        }

        private void DrawButtons()
        {
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(_prefabs.Count == 0))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("렉돌 배치 (다시 만들기)", GUILayout.Height(28f)))
                    Run(build: true);
                if (GUILayout.Button("렉돌 제거", GUILayout.Height(28f)))
                    Run(build: false);
                EditorGUILayout.EndHorizontal();
            }
        }

        private void AddSelectedPrefabs()
        {
            foreach (Object selected in Selection.objects)
            {
                var go = selected as GameObject;
                if (go != null && PrefabUtility.IsPartOfPrefabAsset(go) && !_prefabs.Contains(go))
                    _prefabs.Add(go);
            }
        }

        private void Run(bool build)
        {
            var log = new StringBuilder();
            foreach (GameObject prefab in _prefabs)
            {
                if (prefab == null)
                    continue;

                string path = AssetDatabase.GetAssetPath(prefab);
                ActorRagdollBuilder.BuildResult result = build
                    ? ActorRagdollBuilder.Build(path, _settings)
                    : ActorRagdollBuilder.Remove(path);
                log.AppendLine($"{(result.Success ? "완료" : "실패")} · {prefab.name} · {result.Message}");
            }

            AssetDatabase.SaveAssets();
            _log = log.ToString();
        }
    }
}
