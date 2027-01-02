using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Components;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;

namespace UPlayGround.Ability.Tests
{
    public sealed class RangedBreakTests
    {
        private const string Root = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/";

        [TestCase("Eunseol", "StringCenter", "Bind_RightIndexIntermediate", "Bind_RightMiddleIntermediate")]
        [TestCase("SeolA", "String", "Index_Intermediate_R", "Middle_Intermediate_R")]
        public void 활_브레이크는_손가락에_시위를_걸고_발사와_중단에_복원한다(
            string model, string stringBone, string indexBone, string middleBone)
        {
            var root = PrefabUtility.LoadPrefabContents($"Assets/03.Prefabs/Actor/Player/Models/PlayerModel_{model}.prefab");
            try
            {
                var pose = root.GetComponentInChildren<BowEquipmentPose>(true);
                var set = AssetDatabase.LoadAssetAtPath<MotionSetAsset>(Root + "Signature/Bow_BreakAttack.asset").motionSet;
                var shot = set.motions[0].events.OfType<SpecialBreakAttackEvent>().Single();
                Assert.IsTrue(MotionTimelineResolver.TryGetEventGlobalRange(set, shot, out float release, out _));
                var bones = root.GetComponentsInChildren<Transform>(true);
                var center = bones.Single(b => b.name == stringBone);
                var index = bones.Single(b => b.name == indexBone);
                var middle = bones.Single(b => b.name == middleBone);
                var data = new SerializedObject(pose);
                var arrow = (Transform)data.FindProperty("_arrow").objectReferenceValue;
                var wrist = (Transform)data.FindProperty("_hand").objectReferenceValue;
                // 발사 직후 손가락 보정이 풀려도 손목과 같은 관절 아래에서 움직여야 한다.
                Assert.IsTrue(index.IsChildOf(wrist) && middle.IsChildOf(wrist));
                Assert.IsTrue(wrist.IsChildOf((Transform)data.FindProperty("_forearm").objectReferenceValue));
                var originalWrist = wrist.localRotation;
                var nock = Vector3.up * data.FindProperty("_shaftLength").floatValue;
                var rest = center.localPosition;
                var scale = arrow.localScale;
                var finger = index.localRotation;
                pose.SetEquipped(true);

                foreach (float time in new[] { release * .25f, release * .6f, release - .01f })
                {
                    pose.EvaluatePose(set, time);
                    Assert.Greater(Vector3.Dot((index.position - middle.position).normalized, Vector3.up), .9f);
                    Assert.Less(Vector3.Distance(center.position, (index.position + middle.position) * .5f), .005f);
                    Assert.Less(Vector3.Distance(center.position, arrow.TransformPoint(nock)), .001f);
                    Assert.Greater(Vector3.Distance(rest, center.localPosition), .05f);
                }
                pose.EvaluatePose(set, release);
                Assert.AreEqual(rest, center.localPosition);
                Assert.AreEqual(scale, arrow.localScale);
                Assert.Less(Quaternion.Angle(finger, index.localRotation), .1f);
                pose.EvaluatePose(set, release - .1f);
                pose.EvaluatePose(null, 0f);
                Assert.AreEqual(rest, center.localPosition);
                Assert.AreEqual(scale, arrow.localScale);
                Assert.Less(Quaternion.Angle(finger, index.localRotation), .1f);
                Assert.Less(Quaternion.Angle(originalWrist, wrist.localRotation), .1f);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [TestCase(WeaponType.Bow, "UltimateRedesign/Bindings/Eunseol_PlayerMotions")]
        [TestCase(WeaponType.Bow, "UltimateRedesign/Bindings/SeolA_PlayerMotions")]
        [TestCase(WeaponType.Staff, "Staff/Bom_PlayerMotions")]
        [TestCase(WeaponType.Staff, "UltimateRedesign/Bindings/Myomyo_PlayerMotions")]
        [TestCase(WeaponType.Staff, "UltimateRedesign/Bindings/YeonHoa_PlayerMotions")]
        public void 원거리_브레이크는_접근과_일반_판정_없이_한번만_발사한다(WeaponType weapon, string path)
        {
            var data = AssetDatabase.LoadAssetAtPath<SpecialBreakAttackAsset>(
                "Assets/10.Datas/Actor/Player/SpecialBreakAttack.asset");
            var shot = data.GetShot(weapon);
            Assert.NotNull(shot);
            Assert.IsNull(data.GetShot(WeaponType.GreatSword));
            Assert.Greater(shot.range, data.searchRange);
            Assert.IsTrue(shot.focus.GetComponent<ParticleSystem>());
            Assert.IsTrue(shot.flight.GetComponent<ParticleSystem>());
            Assert.IsTrue(shot.contact.particles.GetComponent<ParticleSystem>());

            var player = AssetDatabase.LoadAssetAtPath<PlayerActorAnimationMotionSet>(Root + path + ".asset");
            var set = player.GetMotionSet(weapon, data.motionSlot);
            Assert.IsTrue(set.IsValid());
            Assert.AreEqual(1, set.motions.Count);
            Assert.IsEmpty(set.globalEvents);
            var events = set.motions[0].events;
            var releases = events.FindAll(e => e is SpecialBreakAttackEvent);
            Assert.AreEqual(1, releases.Count);
            Assert.IsFalse(events.Exists(e => e is MotionEvent_MotionWarp or SpawnProjectileEvent or BeginCollisionEvent));
            float release = releases[0].startTime;
            Assert.That(release, Is.InRange(.1f, data.fallbackHitTime));
            Assert.LessOrEqual(release + shot.range / shot.speed, Mathf.Min(data.duration, set.TotalDuration));
        }
    }
}
