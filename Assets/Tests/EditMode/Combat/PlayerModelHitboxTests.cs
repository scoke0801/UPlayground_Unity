using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace UPlayGround.Combat.Tests
{
    /// <summary>출전 모델의 손발과 무기가 각각 올바른 본에서 독립적으로 공격 판정을 시작하는지 검사한다.</summary>
    public sealed class PlayerModelHitboxTests
    {
        /// <summary>개별 그룹과 주·보조 무기를 함께 쓰는 구간을 검증한다.</summary>
        [TestCase("Bom", "Staff", null)]
        [TestCase("Cheongun", "Armature/Hips/Grip", null)]
        [TestCase("Eunseol", "Weapon/BowGrip.L_Equipment", null)]
        [TestCase("Geumhwi", "Weapon/SwordSocket_Equipment", "Weapon/ShieldSocket_Equipment")]
        [TestCase("Mukhwa", "Weapon/Katana", null)]
        [TestCase("Seolhwa", "Weapon/GreatSword/Blade_Base", null)]
        [TestCase("Woryeong", "Weapon/Sword_R", "Weapon/Sword_L")]
        public void 출전_모델의_손발과_장착_무기_판정을_각각_열고_닫는다(string model, string main, string sub)
        {
            var root = PrefabUtility.LoadPrefabContents(
                $"Assets/03.Prefabs/Actor/Player/Models/PlayerModel_{model}.prefab");
            try
            {
                // 대기 상태로 저장되는 모델도 출전 시에는 루트가 활성화된다.
                root.SetActive(true);
                var animator = root.GetComponentInChildren<Animator>();
                var set = root.GetComponent<CombatHitboxSet>() ?? root.AddComponent<CombatHitboxSet>();
                set.Refresh();
                CheckLimb(set, animator, HumanBodyBones.RightFoot, HumanBodyBones.RightToes);
                CheckLimb(set, animator, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes);
                CheckLimb(set, animator, HumanBodyBones.RightHand, HumanBodyBones.RightMiddleDistal);
                CheckLimb(set, animator, HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleDistal);
                CheckGroup(set, "MainWeapon", root.transform.Find(main));
                if (sub != null)
                {
                    CheckGroup(set, "SubWeapon", root.transform.Find(sub));
                    // BeginGroups는 일부만 열려도 성공할 수 있어 두 판정을 모두 센다.
                    Assert.That(set.BeginGroups(new[] { "MainWeapon", "SubWeapon" }), Is.True);
                    Assert.That(set.ActiveHitboxes, Has.Count.EqualTo(2));
                    set.EndGroup();
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void CheckLimb(CombatHitboxSet set, Animator animator, HumanBodyBones bone, HumanBodyBones tip)
        {
            var anchor = animator.GetBoneTransform(bone);
            var collider = CheckGroup(set, bone.ToString(), anchor);
            var end = animator.GetBoneTransform(tip);
            Assert.That(end, Is.Not.Null, tip.ToString());
            // 다른 리그의 회전값을 그대로 옮기면 그룹이 열려도 손끝이나 발끝이 범위 밖에 남는다.
            var closest = Physics.ClosestPoint(end.position, collider, collider.transform.position, collider.transform.rotation);
            Assert.That(Vector3.Distance(closest, end.position), Is.LessThan(0.001f), tip.ToString());
        }

        private static Collider CheckGroup(CombatHitboxSet set, string group, Transform anchor)
        {
            Assert.That(anchor, Is.Not.Null, group);
            Assert.That(set.BeginGroup(group), Is.True, group);
            Assert.That(set.ActiveHitboxes, Has.Count.EqualTo(1), group);
            var hit = set.ActiveHitboxes[0];
            Assert.That(hit.ShapeCollider.transform.IsChildOf(anchor), Is.True, group);
            Assert.That(hit.ShapeCollider.isTrigger, Is.True, group);
            Assert.That(hit.ShapeCollider.enabled, Is.False, group);
            Assert.That(hit.UseSweep && hit.HasPreviousShape, Is.True, group);
            set.EndGroup();
            Assert.That(hit.HasPreviousShape, Is.False, group);
            return hit.ShapeCollider;
        }
    }
}
