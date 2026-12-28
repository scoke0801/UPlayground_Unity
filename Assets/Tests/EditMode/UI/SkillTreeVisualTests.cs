using System;
using System.Collections;
using System.Collections.Generic;
using UPlayGround.Data.EnumType;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.TestTools;
using UPlayGround.Manager;
using UPlayGround.Data.Party;

namespace UPlayGround.UI.Tests
{
    /// <summary>성장 경로의 메시, 셰이더 및 저작된 아이콘 참조를 검증한다.</summary>
    public sealed class SkillTreeVisualTests
    {
        [UnityTest]
        public IEnumerator 실제_성장화면의_곡선은_일시정지중에도_흐른다()
        {
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            yield return new EnterPlayMode();
            float originalTimeScale = Time.timeScale;
            IUIPartyService service = DispatchProxy.Create<IUIPartyService, SkillTreePreviewParty>();
            var preview = (SkillTreePreviewParty)(object)service;
            preview.Tree = AssetDatabase.LoadAssetAtPath<CharacterSkillTreeSO>(
                "Assets/10.Datas/Party/SkillTree/CharacterSkillTree_Reine.asset");
            Services.Register(service);
            var cameraObject = new GameObject("성장 화면 검증 카메라", typeof(UnityEngine.Camera));
            var camera = cameraObject.GetComponent<UnityEngine.Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            var texture = new RenderTexture(1920, 1080, 24);
            camera.targetTexture = texture;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/03.Prefabs/UI/Scene/Growth/UI_Scene_SkillTree.prefab");
            GameObject root = UnityEngine.Object.Instantiate(prefab);
            var view = root.GetComponent<UI_Scene_SkillTree>();
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            try
            {
                view.Initialize();
                view.Configure(preview.Tree.characterType);
                Invoke(view, "StartFlow");
                Invoke(view, "RebuildAll");
                yield return null;
                Transform tabs = root.transform.Find("SkillTreeRuntimeRoot/Window/CharacterTabs");
                Transform window = tabs.parent;
                Assert.That(window.Find("Ultimate").GetComponent<TMPro.TextMeshProUGUI>().text,
                    Does.Contain("처음부터 사용 가능"));
                Transform graph = window.Find("Graph/Path/Nodes");
                Assert.That(graph.Find("Basic"), Is.Not.Null);
                Assert.That(window.Find("Graph").GetComponent<ScrollRect>().vertical, Is.True);
                int free = 0;
                foreach (SkillNodeDefinition node in preview.Tree.nodes)
                {
                    bool starting = node.IsGrantedByDefault && node.effects[0] is AbilityUnlockEffect unlock &&
                        service.GetPoolSkillName(preview.Tree.characterType, unlock.abilityId) != null;
                    if (starting) free++;
                    Assert.That(graph.Find("Node_" + node.NormalizedId) != null,
                        Is.EqualTo(!node.IsGrantedByDefault || starting), node.NormalizedId);
                }
                Assert.That(free, Is.EqualTo(2));
                Assert.That(tabs.Find("Character_H09"), Is.Null);
                Assert.That(tabs.childCount, Is.EqualTo(1));
                Invoke(view, "SelectCharacterTab", 0);
                Assert.That(tabs.Find($"Character_{preview.Tree.characterType}"), Is.Not.Null);
                var previewText = window.Find("Detail/Preview").GetComponent<TMPro.TextMeshProUGUI>();
                Invoke(view, "Respec");
                Assert.That(previewText.text, Does.Contain("비워질 칸"));
                view.PerformBackFunction();
                Assert.That(previewText.text, Does.Not.Contain("비워질 칸"));
                typeof(UI_Scene_SkillTree).GetMethod("ChooseSlot", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(view, new object[] { "preview" });
                var slot = window.Find("Skill0/Label").GetComponent<TMPro.TextMeshProUGUI>();
                Assert.That(slot.text, Does.Contain("→ 시험 기술"));
                Assert.That(window.Find("Challenge0").gameObject.activeSelf, Is.False);
                Canvas.ForceUpdateCanvases();
                previewText.ForceMeshUpdate();
                Assert.That(previewText.isTextTruncated || previewText.isTextOverflowing, Is.False, previewText.text);
                view.PerformBackFunction();
                Assert.That(window.Find("Challenge0").gameObject.activeSelf, Is.True);
                Assert.That(slot.text, Does.Not.Contain("시험 기술"));
                Assert.That(preview.Changes, Is.Zero);
                view.PerformBackFunction();
                var curves = root.GetComponentsInChildren<UISkillTreeCurve>();
                Assert.That(curves.Length, Is.GreaterThan(0));
                Material material = curves[0].material;
                float before = material.GetFloat("_UnscaledTime");
                Time.timeScale = 0f;
                yield return new WaitForSecondsRealtime(0.15f);
                Assert.That(material.GetFloat("_UnscaledTime"), Is.GreaterThan(before));
                Assert.That(root.GetComponentsInChildren<TMPro.TextMeshProUGUI>()
                    .Any(text => text.name == "Glyph"), Is.False);
                preview.RosterTrees = AssetDatabase.FindAssets("t:CharacterSkillTreeSO", new[] { "Assets/10.Datas/Party/SkillTree" })
                    .Select(id => AssetDatabase.LoadAssetAtPath<CharacterSkillTreeSO>(AssetDatabase.GUIDToAssetPath(id)))
                    .OrderBy(t => t.characterType).ToArray();
                Invoke(view, "RebuildAll");
                Canvas.ForceUpdateCanvases();
                Assert.That(tabs.childCount, Is.EqualTo(preview.RosterTrees.Length));
                Assert.That(tabs.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
                preview.Tree = preview.RosterTrees.Single(t => t.characterType == CharacterActorType.Arin);
                view.Configure(preview.Tree.characterType);
                Invoke(view, "RebuildAll");
                yield return null;
                Assert.That(window.Find("Detail/Attribute").gameObject.activeInHierarchy, Is.True);
                Assert.That(window.Find("Challenge0").GetComponent<TMPro.TextMeshProUGUI>().text, Does.Contain("2/3"));
                Assert.That(window.Find("Challenge2").GetComponent<TMPro.TextMeshProUGUI>().text, Does.Contain("달성"));
                graph.Find("Node_Arin.Special.StormEdge").GetComponent<Button>().onClick.Invoke();
                var action = window.Find("Detail/Acquire").GetComponent<Button>();
                Assert.That(action.interactable, Is.False);
                Assert.That(previewText.text, Does.Contain("1회 남음   +2점"));
                Assert.That(previewText.text, Does.Contain("최대 체력").And.Contain("최대 스태미나"));
                Assert.That(action.GetComponentInChildren<TMPro.TextMeshProUGUI>().text, Does.Contain("3개 함께 습득"));
                Assert.That(preview.Changes, Is.Zero);
                preview.Points = 4;
                Invoke(view, "RefreshProgress");
                Invoke(view, "RefreshDetail");
                Assert.That(action.interactable, Is.True);
                action.onClick.Invoke();
                Assert.That(preview.RequestedPath.Cost, Is.EqualTo(4));
                Assert.That(preview.RequestedPath.Steps.Count, Is.EqualTo(3));
                preview.Points = 2;
                Invoke(view, "RefreshProgress");
                var skill = graph.Find("Node_Arin.Special.ShortBreath").GetComponent<Button>();
                skill.onClick.Invoke();
                yield return null;
                var renderer = root.GetComponentInChildren<UICharacterPreviewRenderer>();
                Assert.That(renderer && renderer.IsPreviewVisible, Is.True);
                var model = (GameObject)typeof(UICharacterPreviewRenderer)
                    .GetField("_currentPreviewCharacter", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(renderer);
                Assert.That(model.GetComponentsInChildren<Renderer>().Any(m => m.enabled &&
                    m.transform.parent.name == "InteractionObject"), Is.False);
                var socket = model.GetComponentsInChildren<UnityEngine.Animations.ParentConstraint>()
                    .First(s => s.name == "Katana");
                for (int f = 0; f < 8; f++)
                {
                    yield return null;
                    var hand = socket.GetSource(0).sourceTransform;
                    Assert.That(Vector3.Distance(socket.transform.position,
                        hand.position + hand.rotation * socket.GetTranslationOffset(0)), Is.LessThan(.001f));
                }
                // 섬광난무 전 구간에서 실제 무기 메시가 잘린 텍스처 영역 안에 들어오는지 확인한다.
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(UICharacterPreviewRenderer);
                var lens = (Camera)type.GetField("_previewCamera", flags).GetValue(renderer);
                var crop = ((RawImage)type.GetField("_display", flags).GetValue(renderer)).uvRect;
                var motion = type.GetField("_skillMotion", flags).GetValue(renderer);
                float duration = (float)motion.GetType().GetProperty("TotalDuration").GetValue(motion);
                var elapsed = type.GetField("_elapsed", flags);
                var sample = type.GetMethod("SampleSkill", flags);
                var weapons = socket.GetComponentsInChildren<Renderer>()
                    .Where(m => m.enabled && (m is MeshRenderer || m is SkinnedMeshRenderer)).ToArray();
                Assert.That(weapons, Is.Not.Empty);
                float peak = 0, peakTime = 0;
                int frames = Mathf.CeilToInt(duration * 120);
                for (int frame = 0; frame < frames; frame++)
                {
                    float time = duration * frame / frames;
                    elapsed.SetValue(renderer, time);
                    sample.Invoke(renderer, null);
                    foreach (var weapon in weapons)
                    {
                        var box = weapon.localBounds;
                        for (int corner = 0; corner < 8; corner++)
                        {
                            var point = box.center + Vector3.Scale(box.extents, new Vector3(
                                (corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                            var projected = lens.WorldToViewportPoint(weapon.transform.TransformPoint(point));
                            var uv = Rect.PointToNormalized(crop, projected);
                            if (uv.y > peak) { peak = uv.y; peakTime = time; }
                            if (projected.z <= lens.nearClipPlane || projected.z >= lens.farClipPlane ||
                                uv.x < .02f || uv.x > .98f || uv.y < .02f || uv.y > .98f)
                                Assert.Fail($"무기 잘림 {time:F3}초 {weapon.name} {uv}");
                        }
                    }
                }
                Directory.CreateDirectory("output/SkillTreeVisuals");
                foreach (var size in new[] { new Vector2Int(1920, 1080), new(1280, 720), new(1920, 1200),
                             new(2520, 1080), new(1440, 1080) })
                {
                    camera.targetTexture = null;
                    texture.Release();
                    texture.width = size.x;
                    texture.height = size.y;
                    texture.Create();
                    camera.targetTexture = texture;
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    var scroll = window.Find("Graph").GetComponent<ScrollRect>();
                    Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height));
                    Assert.That(scroll.viewport.rect.width, Is.GreaterThan(700));
                    foreach (var state in new[] { "Branches", "Merge", "Route", "Batch" })
                    {
                        if (state is "Route" or "Batch")
                        {
                            if (size.x != 1920 || size.y != 1080) continue;
                            preview.Points = state == "Batch" ? 4 : 2;
                            Invoke(view, "RefreshProgress");
                            graph.Find("Node_Arin.Special.StormEdge").GetComponent<Button>().onClick.Invoke();
                            yield return new WaitForSecondsRealtime(.24f);
                        }
                        scroll.content.anchoredPosition = new Vector2(0, state == "Merge" ? 180 : 0);
                        yield return null;
                        if (state == "Merge")
                        {
                            // 다음 LateUpdate에서 최고점을 재생하고 실제 렌더링이 끝난 텍스처를 읽는다.
                            elapsed.SetValue(renderer, peakTime - Time.unscaledDeltaTime);
                            yield return null;
                        }
                        camera.Render();
                        RenderTexture previous = RenderTexture.active;
                        RenderTexture.active = texture;
                        var capture = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
                        try
                        {
                            capture.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
                            capture.Apply();
                            File.WriteAllBytes($"output/SkillTreeVisuals/SkillTree-{state}-{size.x}x{size.y}.png",
                                capture.EncodeToPNG());
                        }
                        finally
                        {
                            UnityEngine.Object.Destroy(capture);
                            RenderTexture.active = previous;
                            if (state is "Route" or "Batch")
                            {
                                preview.Points = 2;
                                Invoke(view, "RefreshProgress");
                                skill.onClick.Invoke();
                            }
                        }
                    }
                }
                Invoke(view, "StopFlow");
                float stopped = material.GetFloat("_UnscaledTime");
                yield return new WaitForSecondsRealtime(0.05f);
                Assert.That(material.GetFloat("_UnscaledTime"), Is.EqualTo(stopped));
            }
            finally
            {
                Time.timeScale = originalTimeScale;
                UnityEngine.Object.Destroy(root);
                UnityEngine.Object.Destroy(cameraObject);
                texture.Release();
                UnityEngine.Object.Destroy(texture);
                Services.Unregister(service);
            }
            yield return new ExitPlayMode();
        }

        private static void Invoke(UI_Scene_SkillTree view, string method) =>
            typeof(UI_Scene_SkillTree).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);

        private static void Invoke(UI_Scene_SkillTree view, string method, int index) =>
            typeof(UI_Scene_SkillTree).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(view, new object[] { index });

        [Test]
        public void 목표비용은_공통선행을_한번만_더하고_이미_배운_선행을_제외한다()
        {
            var tree = ScriptableObject.CreateInstance<CharacterSkillTreeSO>();
            try
            {
                tree.nodes.Add(new SkillNodeDefinition { nodeId = "root", cost = 2, maxRank = 3 });
                tree.nodes.Add(new SkillNodeDefinition { nodeId = "left", cost = 1, requiredNodeIds = new() { "root" } });
                tree.nodes.Add(new SkillNodeDefinition { nodeId = "right", cost = 3, requiredNodeIds = new() { "root" } });
                tree.nodes.Add(new SkillNodeDefinition { nodeId = "target", cost = 4, requiredNodeIds = new() { "left", "right" } });
                int Cost(string target, Func<string, int> rank) =>
                    SkillPurchasePlan.Build(tree, tree.FindNode(target), 5, rank).Cost;
                Assert.That(Cost("target", _ => 0), Is.EqualTo(10));
                Assert.That(Cost("target", id => id == "root" ? 1 : 0), Is.EqualTo(8));
                Assert.That(Cost("root", _ => 1), Is.EqualTo(2));
                tree.FindNode("target").anyParent = true;
                Assert.That(Cost("target", _ => 0), Is.EqualTo(7));
                Assert.That(Cost("target", id => id is "root" or "right" ? 1 : 0), Is.EqualTo(4));
                // 구버전에서 오른쪽만 남은 경우 새 경로의 누락된 공통 선행도 필요하다.
                Assert.That(Cost("target", id => id == "right" ? 1 : 0), Is.EqualTo(6));
                tree.FindNode("target").additionalRequiredNodeIds.Add("right");
                Assert.That(Cost("target", _ => 0), Is.EqualTo(9));
            }
            finally { UnityEngine.Object.DestroyImmediate(tree); }
        }

        [Test]
        public void 모든_성장경로는_실제_연결에_따라_위에서_아래로_이어진다()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:CharacterSkillTreeSO", new[] { "Assets/10.Datas/Party/SkillTree" }))
            {
                var tree = AssetDatabase.LoadAssetAtPath<CharacterSkillTreeSO>(AssetDatabase.GUIDToAssetPath(guid));
                var paid = tree.nodes.Where(n => !n.IsGrantedByDefault).ToArray();
                var positions = paid.ToDictionary(n => n.NormalizedId, n => n.layoutPosition);
                Assert.That(paid.Count(n => n.requiredNodeIds.Count == 0), Is.EqualTo(2), tree.name);
                Assert.That(paid.Any(n => n.anyParent && n.requiredNodeIds.Count > 1), Is.True, tree.name);
                foreach (SkillNodeDefinition node in paid)
                {
                    Assert.That(node.categoryName, Is.Not.Null.And.Not.Empty, tree.name);
                    Vector2 position = positions[node.NormalizedId];
                    Assert.That(Mathf.Abs(position.x) + 72f, Is.LessThan(526f), node.NormalizedId);
                    Assert.That(position.y, Is.GreaterThan(128), node.NormalizedId);
                    foreach (string required in node.requiredNodeIds)
                    {
                        var parent = tree.FindNode(required);
                        Assert.That(parent, Is.Not.Null, required);
                        if (parent.IsGrantedByDefault) continue;
                        Assert.That(position.y - positions[required].y, Is.GreaterThan(128f), node.NormalizedId);
                    }
                    foreach (SkillNodeDefinition other in paid)
                    {
                        if (other == node) continue;
                        Vector2 delta = position - positions[other.NormalizedId];
                        Assert.That(Mathf.Abs(delta.x) >= 144f || Mathf.Abs(delta.y) >= 128f,
                            Is.True, $"{tree.name}: {node.NormalizedId} / {other.NormalizedId}");
                    }
                }
            }
        }

        [Test]
        public void Canvas그래프와_프리팹의_표시리소스가_연결된다()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/06.Shaders/UI/SkillTreeFlowCanvas.shadergraph");
            Assert.That(shader, Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/10.Datas/UI/SkillTreeFlow.mat");
            Assert.That(material.shader, Is.SameAs(shader));
            Assert.That(material.HasProperty("_UnscaledTime"), Is.True);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/03.Prefabs/UI/Scene/Growth/UI_Scene_SkillTree.prefab");
            var serialized = new SerializedObject(prefab.GetComponent<UI_Scene_SkillTree>());
            Assert.That(serialized.FindProperty("_flowMaterial").objectReferenceValue, Is.SameAs(material));
            Assert.That(serialized.FindProperty("_fallbackNodeIcon").objectReferenceValue, Is.Not.Null);
            SerializedProperty art = serialized.FindProperty("_growthArt");
            Assert.That(art.arraySize, Is.EqualTo(13));
            for (int i = 0; i < art.arraySize; i++)
                Assert.That(art.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null, $"그림 {i}");
        }

        [Test]
        public void 모든_성장노드에_실제_스프라이트가_있다()
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/04.Images/UI/SkillIcon/SkillTreeCelIcons.png")
                .OfType<Sprite>().ToArray();
            Assert.That(sprites.Length, Is.EqualTo(12));
            foreach (string guid in AssetDatabase.FindAssets("t:CharacterSkillTreeSO"))
            {
                var tree = AssetDatabase.LoadAssetAtPath<CharacterSkillTreeSO>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (SkillNodeDefinition node in tree.nodes)
                    Assert.That(node.icon, Is.Not.Null, tree.name + ": " + node.NormalizedId);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void 곡선의_양끝과_이동방향은_노드좌표를_따른다(bool canFlow)
        {
            var go = new GameObject("곡선 검증", typeof(RectTransform));
            ((RectTransform)go.transform).sizeDelta = new Vector2(800f, 600f);
            using var vertices = new VertexHelper();
            try
            {
                var curve = go.AddComponent<UISkillTreeCurve>();
                Vector2 start = new(-100f, -120f);
                Vector2 end = new(130f, 180f);
                curve.Configure(start, end, 12f, 0.5f, 40, canFlow, Vector2.right);
                typeof(UISkillTreeCurve).GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic,
                        null, new[] { typeof(VertexHelper) }, null)
                    .Invoke(curve, new object[] { vertices });
                Assert.That(vertices.currentVertCount, Is.EqualTo(82));
                UIVertex left = default, right = default;
                float previousDistance = -1f;
                for (int i = 0; i < vertices.currentVertCount; i += 2)
                {
                    vertices.PopulateUIVertex(ref left, i);
                    vertices.PopulateUIVertex(ref right, i + 1);
                    Assert.That(left.uv0.x, Is.GreaterThanOrEqualTo(previousDistance));
                    Assert.That(left.uv0.z, Is.EqualTo(canFlow ? 1f : 0f));
                    Assert.That(Vector3.Distance(left.position, right.position), Is.EqualTo(12f).Within(0.001f));
                    Vector2 center = (left.position + right.position) * 0.5f;
                    if (i == 0) Assert.That(Vector2.Distance(center, start), Is.LessThan(0.001f));
                    if (i == vertices.currentVertCount - 2)
                        Assert.That(Vector2.Distance(center, end), Is.LessThan(0.001f));
                    previousDistance = left.uv0.x;
                }
                Assert.That(previousDistance, Is.GreaterThan(Vector2.Distance(start, end)));
                Assert.That(curve.raycastTarget, Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }

    /// <summary>저장 데이터를 변경하지 않고 실제 UI의 표시 상태를 제공한다.</summary>
    public class SkillTreePreviewParty : DispatchProxy
    {
        private sealed class ModelLease : IAssetLease<GameObject>
        {
            public GameObject Asset => AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Arin.prefab");
            public void Dispose() { }
        }

        public CharacterSkillTreeSO Tree;
        public CharacterSkillTreeSO[] RosterTrees;
        public int Changes;
        public int Points = 2;
        public SkillPurchasePlan RequestedPath;

        protected override object Invoke(MethodInfo targetMethod, object[] args)
        {
            switch (targetMethod.Name)
            {
                case "GetGrowthData": return AssetDatabase.LoadAssetAtPath<PartyMemberGrowthSO>(
                    $"Assets/10.Datas/Party/Growth/PartyMemberGrowth_{args[0]}.asset");
                case "GetCharacterDefinition": return AssetDatabase.LoadAssetAtPath<PlayerCharacterDefinitionSO>(
                    $"Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_{args[0]}.asset");
                case "GetGrowthChallenge": return (int)args[1] switch
                {
                    0 => new GrowthChallenge("정밀 회피 후 2초 내 강공격", 2, 3, 2),
                    1 => new GrowthChallenge("브레이크로 공격 끊기", 1, 2, 2),
                    _ => new GrowthChallenge("브레이크 중 궁극기 적중", 1, 1, 2)
                };
                case "GetSkillPreviewKey":
                {
                    // 실제 캐릭터의 상속된 기술과 실행 모션을 조회해 기술 교체 뒤에도 같은 화면을 검사한다.
                    var character = AssetDatabase.LoadAssetAtPath<PlayerCharacterDefinitionSO>(
                        $"Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_{args[0]}.asset");
                    var abilities = character?.abilitySet?.GetRuntimeAbilities();
                    if (abilities != null)
                        foreach (var ability in abilities)
                            if (ability != null && ability.abilityId == (string)args[1] && ability.variants != null)
                                foreach (var variant in ability.variants)
                                    if (global::UPlayGround.Ability.UPlayGround.UPlayGroundAbilityPayloadResolver.TryResolve(
                                            variant, out var key, out var attack) && !attack.isMotionContentPending)
                                        return key;
                    return default(global::UPlayGround.Data.Actor.Animation.MotionKey);
                }
                case "AcquireCharacterPreviewModelAsync":
                    return Activator.CreateInstance(targetMethod.ReturnType, new ModelLease());
                case "GetSkillTree": return RosterTrees != null
                    ? RosterTrees.FirstOrDefault(t => t.characterType == (CharacterActorType)args[0])
                    : (CharacterActorType)args[0] == Tree.characterType ? Tree : null;
                case "get_PartyMemberDataSO": return AssetDatabase.LoadAssetAtPath<PartyMemberDataSO>(
                    "Assets/10.Datas/Party/PartyMemberData.asset");
                case "get_Roster": return RosterTrees?.Select(t => t.characterType).ToArray()
                    ?? new[] { CharacterActorType.H09, Tree.characterType };
                case "get_ActiveCharacterType": return Tree.characterType;
                case "GetLevel": return Tree.characterType == CharacterActorType.Arin ? 5 : 18;
                case "GetAvailableSkillPoints": return Tree.characterType == CharacterActorType.Arin ? Points : 7;
                case "PlanSkillPurchase": return SkillPurchasePlan.Build(Tree, Tree.FindNode((string)args[1]), 5, Rank);
                case "TryTakeSkillPath":
                    RequestedPath = (SkillPurchasePlan)args[2];
                    return false;
                case "GetSkillNodeRank": return Rank((string)args[1]);
                case "HasSpentSkillNodes": return true;
                case "GetPoolSkillName":
                {
                    if ((string)args[1] == "preview") return "시험 기술";
                    var character = AssetDatabase.LoadAssetAtPath<PlayerCharacterDefinitionSO>(
                        $"Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_{args[0]}.asset");
                    return character?.abilitySet?.GetSkillPool()
                        .FirstOrDefault(a => a && a.abilityId == (string)args[1])?.presentation.displayName;
                }
                case "GetEquippedSkillName": return "비어 있음";
                case "TryEquipSkill":
                case "CycleEquippedSkill":
                case "TryRespecSkillTree":
                case "TryTakeSkillNode":
                    Changes++;
                    return false;
                case "CanTakeSkillNode":
                    var node = Tree.FindNode((string)args[1]);
                    bool available = (node.anyParent ? node.requiredNodeIds.Any(id => Rank(id) > 0) : node.requiredNodeIds.All(id => Rank(id) > 0)) && node.additionalRequiredNodeIds.All(id => Rank(id) > 0);
                    args[2] = available ? SkillNodeBlockReason.None : SkillNodeBlockReason.MissingPrerequisite;
                    return available;
            }
            Type result = targetMethod.ReturnType;
            return result == typeof(void) || !result.IsValueType ? null : Activator.CreateInstance(result);
        }

        private int Rank(string id) => Tree.characterType == CharacterActorType.Arin
            ? (id is "Arin.Attack.SharpenedEdge" or "Arin.Attack.KeenEye" ? 1 : 0)
            : Tree.FindNode(id)?.requiredNodeIds.Count == 0 ? 1 : 0;
    }
}
