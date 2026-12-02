using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.World;

namespace UPlayGround.Content.Tests
{
    public sealed class RiverBasinMimicRescueTests
    {
        [Test]
        public void 시작_도로의_구조_프리팹에_회복까지의_연출과_합류_대화가_연결된다()
        {
            const string path = "Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_OpeningEncounter.asset";
            var placement = AssetDatabase.LoadAssetAtPath<WorldPlacementDataSO>(path);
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
    }
}
