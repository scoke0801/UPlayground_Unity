using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.World;

namespace UPlayGround.Content.Tests
{
    public sealed class RiverBasinMimicRescueTests
    {
        private const string PlacementPath =
            "Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_OpeningEncounter.asset";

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
            var cave = placement.Records.Single(r => r.prefabId == "RiverBasinStarterCave");
            var rescue = placement.Records.Single(r => r.prefabId == "Story_RiverBasin_LiliMimicRescue");
            var mimic = placement.Records.Single(r => r.actorId == "Mimic");

            var gate = new SerializedObject(cave.prefab.transform.Find("TwoSealPortcullis").GetComponent("DungeonPortcullis"));
            var chest = new SerializedObject(cave.prefab.transform.Find("TreasureChest").GetComponent("DungeonTreasureChest"));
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
            var placement = AssetDatabase.LoadAssetAtPath<WorldPlacementDataSO>(PlacementPath);
            var cave = placement.Records.Single(r => r.prefabId == "RiverBasinStarterCave").prefab.transform;
            var ramp = cave.Find("Walkable/EntranceRamp");
            var floor = cave.Find("Walkable/Floor_0_0");
            var rampEnd = cave.InverseTransformPoint(ramp.TransformPoint(new Vector3(0f, 0.5f, 0.5f)));
            var floorStart = cave.InverseTransformPoint(floor.TransformPoint(new Vector3(0f, 0.5f, -0.5f)));

            Assert.That(rampEnd.z, Is.GreaterThan(floorStart.z));
            Assert.That(Mathf.Abs(rampEnd.y - floorStart.y), Is.LessThan(0.12f));
        }
    }
}
