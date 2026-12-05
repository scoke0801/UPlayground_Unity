using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UPlayGround.Data.World;

namespace UPlayGround.Content.Tests
{
    public sealed class RiverBasinMimicRescueTests
    {
        private const string PlacementPath =
            "Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_OpeningEncounter.asset";
        private const string WorldScenePath =
            "Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity";

        private Scene _scene;
        private bool _ownsPreview;

        [OneTimeSetUp]
        public void 씬을_연다()
        {
            _scene = SceneManager.GetSceneByPath(WorldScenePath);
            _ownsPreview = !_scene.isLoaded;
            if (_ownsPreview) _scene = EditorSceneManager.OpenPreviewScene(WorldScenePath);
        }

        [OneTimeTearDown]
        public void 검사에서_연_씬을_닫는다()
        {
            if (_ownsPreview && _scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
        }

        private Transform GetCave() => _scene.GetRootGameObjects().Single(g => g.name == "RiverBasinStarterCave").transform;

        [Test]
        public void 시작_동굴은_씬에_한_번만_배치되고_기존_식별자를_유지한다()
        {
            var cave = GetCave();
            Assert.That(cave.gameObject.activeSelf, Is.True);
            Assert.That(Vector3.Distance(cave.position, new Vector3(2144f, 42.01992f, 1133f)), Is.LessThan(.001f));
            Assert.That(Quaternion.Angle(cave.rotation, Quaternion.Euler(0f, -70f, 0f)), Is.LessThan(.01f));
            var metadata = new SerializedObject(cave.GetComponent("WorldPlacementMetadata"));
            Assert.That(metadata.FindProperty("_placementGuid").stringValue, Is.EqualTo("5410bc8ba5afb3d8be8ebcf2dbc8f1d2"));
            var entity = new SerializedObject(cave.GetComponent("SceneEntityId"));
            Assert.That(entity.FindProperty("_guid").stringValue, Is.EqualTo("e5da3ec93886194f3a0907a923e10b7e"));

            var placement = AssetDatabase.LoadAssetAtPath<WorldPlacementDataSO>(PlacementPath);
            Assert.That(placement.Records.Any(r => r.prefabId == cave.name || r.prefab == PrefabUtility.GetCorrespondingObjectFromSource(cave.gameObject)), Is.False);
            var expected = Enumerable.Range(0, placement.Records.Count).Where(i => placement.Records[i].spawnWhenNearby);
            Assert.That(placement.MonsterSpawnAreas.SelectMany(area => area.recordIndices), Is.EquivalentTo(expected));
        }

        [Test]
        public void 시작_동굴의_구조_프리팹에_회복까지의_연출과_합류_대화가_연결된다()
        {
            var placement = AssetDatabase.LoadAssetAtPath<WorldPlacementDataSO>(PlacementPath);
            Assert.That(placement, Is.Not.Null);
            var rescues = placement.Records.Where(r => r.prefab != null
                && r.prefab.GetComponent("MimicRescueEncounter") != null).ToArray();
            Assert.That(rescues, Has.Length.EqualTo(1));
            var record = rescues[0];
            Assert.That(record.sourceKind, Is.EqualTo(WorldPlacementSourceKind.DirectPrefab));
            Assert.That(record.actorId, Is.Null.Or.Empty);
            Assert.That(record.initiallyActive, Is.True);
            Assert.That(record.spawnWhenNearby, Is.False);
            var encounter = new SerializedObject(record.prefab.GetComponent("MimicRescueEncounter"));
            foreach (var (field, name) in new[] {
                ("_struggle", "StruggleLoop"), ("_spit", "SpitOut"),
                ("_stunned", "StunnedLoop"), ("_recover", "Recover") })
            {
                var clip = encounter.FindProperty(field).objectReferenceValue as AnimationClip;
                Assert.That(clip, Is.Not.Null, field);
                Assert.That(clip.name, Is.EqualTo(name));
                Assert.That(clip.isLooping, Is.EqualTo(name.EndsWith("Loop")));
            }
            Assert.That(encounter.FindProperty("_captiveMimic").objectReferenceValue, Is.InstanceOf<Renderer>());
            Assert.That(encounter.FindProperty("_helpBubble").objectReferenceValue, Is.InstanceOf<GameObject>());
            Assert.That(encounter.FindProperty("_recruitDialogue").objectReferenceValue, Is.Not.Null);
            var recruitTrigger = encounter.FindProperty("_recruitInteraction").objectReferenceValue as Collider;
            Assert.That(recruitTrigger, Is.Not.Null);
            Assert.That(recruitTrigger.isTrigger, Is.True);
            Assert.That(recruitTrigger.transform.parent, Is.EqualTo(record.prefab.transform));
            Assert.That(recruitTrigger.GetComponent("RescueDialoguePartner"), Is.Not.Null);
            var interaction = encounter.FindProperty("_talkInteractionData").objectReferenceValue as
                UPlayGround.Data.Actor.InteractableActorSO;
            Assert.That(interaction, Is.Not.Null);
            Assert.That(interaction.interactionObjectType, Is.EqualTo(UPlayGround.Data.EnumType.InteractionObjectType.NPC));
            Assert.That(record.prefab.GetComponents<Collider>().Any(c => c.enabled && c.isTrigger), Is.True);
        }

        [Test]
        public void 보물상자와_별도_미믹의_플래그가_철창의_두_조건이다()
        {
            var placement = AssetDatabase.LoadAssetAtPath<WorldPlacementDataSO>(PlacementPath);
            var cave = GetCave();
            var rescue = placement.Records.Single(r => r.prefabId == "Story_RiverBasin_LiliMimicRescue");
            var mimic = placement.Records.Single(r => r.actorId == "Mimic");

            var gate = new SerializedObject(cave.Find("TwoSealPortcullis").GetComponent("DungeonPortcullis"));
            var chest = new SerializedObject(cave.Find("TreasureChest").GetComponent("DungeonTreasureChest"));
            var barrier = (BoxCollider)gate.FindProperty("_barrier").objectReferenceValue;
            Assert.That(barrier.enabled && !barrier.isTrigger, Is.True);
            Assert.That(barrier.size.x, Is.GreaterThanOrEqualTo(5f));
            var obstacle = (UnityEngine.AI.NavMeshObstacle)gate.FindProperty("_obstacle").objectReferenceValue;
            Assert.That(obstacle.enabled && obstacle.carving, Is.True);
            Assert.That(obstacle.shape, Is.EqualTo(UnityEngine.AI.NavMeshObstacleShape.Box));
            Assert.That(gate.FindProperty("_chestOpenedFlag").stringValue,
                Is.EqualTo(chest.FindProperty("_openedFlag").stringValue).And.Not.Empty);
            Assert.That(gate.FindProperty("_mimicDefeatedFlag").stringValue,
                Is.EqualTo(mimic.monsterDefeatedFlag).And.Not.Empty);
            Assert.That(gate.FindProperty("_chestOpenedFlag").stringValue, Is.Not.EqualTo(mimic.monsterDefeatedFlag));
            Assert.That(mimic.spawnWhenNearby, Is.True);

            var inv = Quaternion.Inverse(cave.rotation);
            Assert.That((inv * (mimic.position - cave.position)).z, Is.LessThan(barrier.transform.localPosition.z));
            Assert.That((inv * (rescue.position - cave.position)).z, Is.GreaterThan(barrier.transform.localPosition.z));
        }

        [Test]
        public void 입구_경사로가_동굴_바닥과_겹쳐_틈이_없다()
        {
            var cave = GetCave();
            var ramp = cave.Find("Walkable/EntranceRamp");
            var floor = cave.Find("Walkable/Floor_0_0");
            var rampEnd = cave.InverseTransformPoint(ramp.TransformPoint(new Vector3(0f, 0.5f, 0.5f)));
            var floorStart = cave.InverseTransformPoint(floor.TransformPoint(new Vector3(0f, 0.5f, -0.5f)));

            Assert.That(rampEnd.z, Is.GreaterThan(floorStart.z));
            Assert.That(Mathf.Abs(rampEnd.y - floorStart.y), Is.LessThan(0.12f));
        }

        [Test]
        public void 시작_동굴은_언덕으로_덮이고_상자에는_보상_물약이_연결된다()
        {
            var cave = GetCave();
            var burial = cave.Find("StarterCaveBurial");
            Assert.That(burial, Is.Not.Null);
            var hillside = burial.GetComponentsInChildren<MeshCollider>().Single();
            Assert.That(hillside.enabled, Is.True);
            Assert.That(hillside.sharedMesh, Is.Not.Null);
            Assert.That(cave.InverseTransformPoint(hillside.bounds.center).z, Is.GreaterThan(0f));
            Assert.That(cave.Find("StarterDungeonFacade") == null, Is.True);
            var interior = cave.Find("StarterCaveInteriorR2");
            Assert.That(interior, Is.Not.Null);
            Assert.That(interior.GetComponentsInChildren<MeshCollider>().All(c => c.enabled && c.sharedMesh != null), Is.True);
            Assert.That(interior.GetComponentsInChildren<MeshCollider>(), Has.Length.EqualTo(4));

            var chest = new SerializedObject(cave.Find("TreasureChest").GetComponent("DungeonTreasureChest"));
            var display = (GameObject)chest.FindProperty("_rewardDisplay").objectReferenceValue;
            Assert.That(display, Is.Not.Null);
            var items = chest.FindProperty("_reward").FindPropertyRelative("items");
            Assert.That(items.arraySize, Is.EqualTo(1));
            var count = items.GetArrayElementAtIndex(0).FindPropertyRelative("count").intValue;
            Assert.That(display.activeSelf, Is.False);
            Assert.That(display.GetComponentsInChildren<MeshRenderer>(true), Has.Length.EqualTo(count));
        }

        [Test]
        public void 석조_미궁_보물상자는_시작_동굴과_별도로_저장된다()
        {
            var maze = _scene.GetRootGameObjects().Single(g => g.name == "RiverBasinStoneMaze");
            var starterChest = GetCave().Find("TreasureChest");
            var mazeChest = maze.transform.Find("제단과 길 표식/미궁 보물상자");
            Assert.That(Vector3.Distance(maze.transform.position, GetCave().position), Is.GreaterThan(100f));
            var starter = new SerializedObject(starterChest.GetComponent("DungeonTreasureChest"));
            var expanded = new SerializedObject(mazeChest.GetComponent("DungeonTreasureChest"));
            foreach (var field in new[] { "_openedFlag", "_rewardClaimedFlag" })
                Assert.That(expanded.FindProperty(field).stringValue,
                    Is.Not.Empty.And.Not.EqualTo(starter.FindProperty(field).stringValue));
        }
    }
}
