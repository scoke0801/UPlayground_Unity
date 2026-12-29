using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;

namespace UPlayGround.Combat.Tests
{
    /// <summary>활의 보행 레이어와 실제 사격 모션이 같은 무기 세트에서 연결되는지 검사한다.</summary>
    public sealed class ActionWalkLayerTests
    {
        [TestCase(-22.5f, 7, 0, .5f)]
        [TestCase(0f, 0, 1, 0f)]
        [TestCase(90f, 2, 3, 0f)]
        [TestCase(-90f, 6, 7, 0f)]
        [TestCase(180f, 4, 5, 0f)]
        [TestCase(-180f, 4, 5, 0f)]
        [TestCase(360f, 0, 1, 0f)]
        public void 방향을_가로질러도_인접한_발걸음만_섞는다(float yaw, int a, int b, float weight)
        {
            ActorAnimationMotionSet.ActionWalkLayer.Blend(yaw, out int first, out int second, out float blend);
            Assert.That(first, Is.EqualTo(a));
            Assert.That(second, Is.EqualTo(b));
            Assert.That(blend, Is.EqualTo(weight).Within(.0001f));
        }

        [TestCase("Eunseol")]
        [TestCase("SeolA")]
        public void 활_모델의_보행은_사격과_분리되고_발사_시점을_포함한다(string model)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"Assets/03.Prefabs/Actor/Player/Models/PlayerModel_{model}.prefab");
            var map = prefab.GetComponentInChildren<PlayerActorAnimator>(true).PlayerMotionSet;
            var weapon = map.GetActorAnimationMotionSet(WeaponType.Bow);
            var source = weapon.GetActionWalkSource();
            Assert.That(source, Is.Not.Null);
            var walk = source.actionWalk;
            Assert.That(walk.steps.Select(step => step.clip).Distinct().Count(), Is.EqualTo(8));
            foreach (var step in walk.steps)
            {
                Assert.That(step.clip && step.clip.isHumanMotion && step.clip.isLooping, Is.True);
                Assert.That(step.stride.speed, Is.GreaterThan(0));
                Assert.That(step.stride.stance.y, Is.InRange(.1f, .75f));
                Assert.That(step.stride.leftStance.y, Is.InRange(.1f, .75f));
                Assert.That(step.Distance, Is.GreaterThan(0f));
                Assert.That(step.loop.x, Is.GreaterThanOrEqualTo(0f));
                Assert.That(step.loop.y, Is.LessThanOrEqualTo(1f));
                Assert.That(step.SampleTime(0f), Is.EqualTo(step.SampleTime(1f)).Within(.0001f));
                Assert.That(step.SampleTime(.5f),
                    Is.EqualTo(Mathf.Lerp(step.loop.x, step.loop.y, step.stride.Left.x)).Within(.0001f));
            }

            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
            {
                bool legs = part is AvatarMaskBodyPart.LeftLeg or AvatarMaskBodyPart.RightLeg
                    or AvatarMaskBodyPart.LeftFootIK or AvatarMaskBodyPart.RightFootIK;
                Assert.That(walk.mask.GetHumanoidBodyPartActive(part), Is.EqualTo(legs), part.ToString());
            }

            foreach (string key in new[] { "Bow.Move.Light0", "Bow.Move.Light1", "Bow.Move.Light2",
                         "Bow.Art.Snap", "Bow.Art.Volley" })
            {
                var attack = weapon.GetAbilityMotionAsset(new MotionKey(key)).motionSet;
                var events = attack.motions[0].events;
                var movement = events.OfType<AttackInputMovementEvent>().Single();
                Assert.That(movement.walkSpeed, Is.Positive, key);
                var shots = events.OfType<SpawnProjectileEvent>().ToArray();
                Assert.That(shots, Is.Not.Empty, key);
                foreach (var shot in shots)
                    Assert.That(shot.startTime, Is.InRange(movement.startTime, movement.endTime), key);
            }
        }
    }
}
