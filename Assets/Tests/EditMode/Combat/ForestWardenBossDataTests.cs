using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Combat;
using UPlayGround.Data.Event;

namespace UPlayGround.Combat.Tests
{
    /// <summary>장판 기믹은 보이는 범위·시점과 실제 판정이 같아야 파훼할 수 있다.</summary>
    public class ForestWardenBossDataTests
    {
        private const string DataRoot = "Assets/10.Datas/Actor/Boss/ForestWarden";
        private const string AbilityRoot = "Assets/10.Datas/Ability/Actor/Boss/ForestWarden";

        [TestCase("Eruption", 3)]
        [TestCase("GrandBlast", 1)]
        public void ZoneWarningMatchesCollision(string name, int zoneCount)
        {
            SerializedObject payload = LoadPayload(name);
            var motion = AssetDatabase.LoadAssetAtPath<MotionSetAsset>($"{DataRoot}/ForestWarden_{name}.asset");
            Assert.That(motion, Is.Not.Null, "보스 데이터가 없습니다. Combat.AuthorForestWardenBoss를 먼저 실행하세요.");

            TelegraphEvent[] warnings = motion.motionSet.globalEvents.OfType<TelegraphEvent>().ToArray();
            BeginCollisionEvent[] hits = motion.motionSet.globalEvents.OfType<BeginCollisionEvent>().ToArray();
            SerializedProperty phases = payload.FindProperty("attackInfo.baseInfo.hitPhases");
            float scale = payload.FindProperty("attackInfo.telegraphRadiusScale").floatValue;

            Assert.That(phases.arraySize, Is.EqualTo(zoneCount));
            Assert.That(warnings.Length, Is.EqualTo(zoneCount));
            Assert.That(hits.Length, Is.EqualTo(zoneCount));
            Assert.That(payload.FindProperty("attackInfo.useTelegraph").boolValue, Is.True);
            Assert.That(payload.FindProperty("attackInfo.useTelegraphPositionForHit").boolValue, Is.True);

            for (int i = 0; i < zoneCount; i++)
            {
                TelegraphEvent warning = warnings.Single(e => e.hitPhaseIndex == i);
                BeginCollisionEvent hit = hits.Single(e => e.hitPhaseIndex == i);
                float shown = phases.GetArrayElementAtIndex(i).FindPropertyRelative("targetingRange").floatValue * scale;

                Assert.That(hit.collisionSource, Is.EqualTo(CollisionSourceType.ExplicitShape));
                Assert.That(hit.explicitShape.anchor, Is.EqualTo(CollisionAnchorType.WorldPosition));
                Assert.That(hit.explicitShape.localOffset, Is.EqualTo(Vector3.zero));
                Assert.That(hit.explicitShape.radius, Is.EqualTo(shown).Within(0.01f), $"장판 {i} 반경 불일치");
                Assert.That(warning.lockPositionOnStart, Is.True, $"장판 {i}가 대상을 따라갑니다.");
                Assert.That(warning.endTime, Is.EqualTo(hit.startTime).Within(0.01f), $"장판 {i} 시점 불일치");
                Assert.That(warning.endTime - warning.startTime, Is.GreaterThanOrEqualTo(0.85f), $"장판 {i} 예고가 짧습니다.");
            }
        }

        [Test]
        public void TelegraphZonePrefabHasUnitRadius()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{DataRoot}/ForestWarden_TelegraphZone.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponent<GroundTelegraphZoneView>(), Is.Not.Null);
            foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
                Assert.That(filter.sharedMesh.bounds.extents.x, Is.EqualTo(1f).Within(0.01f), filter.name);
        }

        [Test]
        public void RegrowthCanOnlyBeStoppedByBreak()
        {
            SerializedObject payload = LoadPayload("Regrowth");
            Assert.That(payload.FindProperty("attackInfo.interruptibleByBreak").boolValue, Is.True);
            Assert.That(payload.FindProperty("attackInfo.interruptStunSeconds").floatValue, Is.GreaterThan(0f));
            Assert.That(payload.FindProperty("attackInfo.conditionGroup.conditions").arraySize, Is.Zero);
        }

        private static SerializedObject LoadPayload(string name)
        {
            Object payload = AssetDatabase.LoadAllAssetsAtPath($"{AbilityRoot}/GA_ForestWarden_{name}.asset")
                .FirstOrDefault(asset => asset != null && asset.name == $"Payload_ForestWarden_{name}");
            Assert.That(payload, Is.Not.Null, $"Payload를 찾지 못했습니다: {name}");
            return new SerializedObject(payload);
        }
    }
}
