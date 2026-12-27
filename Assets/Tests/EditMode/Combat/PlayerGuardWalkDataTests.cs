using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Gameplay.Tag;

namespace UPlayGround.Combat.Tests
{
    /// <summary>방어할 수 있는 플레이어 무기는 모두 방어한 채 여덟 방향으로 걸을 수 있어야 한다.</summary>
    public sealed class PlayerGuardWalkDataTests
    {
        private static readonly GameplayTag[] Slots =
        {
            MotionTags.Guard_Walk, MotionTags.Guard_Walk_F_L45, MotionTags.Guard_Walk_F_R45, MotionTags.Guard_Walk_F_L90,
            MotionTags.Guard_Walk_F_R90, MotionTags.Guard_Walk_B, MotionTags.Guard_Walk_B_L45, MotionTags.Guard_Walk_B_R45,
        };

        /// <summary>플레이어 모델 프리팹이 실제로 쓰는 세트만 모은다. 연결이 끊긴 예전 세트는 검사하지 않는다.</summary>
        private static IEnumerable<string> PlayerModels()
            => AssetDatabase.FindAssets("PlayerModel_ t:Prefab", new[] { "Assets/03.Prefabs/Actor/Player/Models" })
                .Select(AssetDatabase.GUIDToAssetPath);

        [TestCaseSource(nameof(PlayerModels))]
        public void 방어_모션이_있는_무기는_방어한_채_걷는다(string path)
        {
            PlayerActorAnimationMotionSet player = null;
            foreach (MonoBehaviour component in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component == null) continue;
                using var data = new SerializedObject(component);
                if (data.FindProperty("_playerActorAnimationMotionSet")?.objectReferenceValue is not PlayerActorAnimationMotionSet set) continue;
                player = set;
                break;
            }
            if (player == null) Assert.Ignore("모션 세트를 직접 들고 있지 않은 모델이다");
            foreach (ActorAnimationMotionSet weapon in WeaponSets(player))
            {
                if (weapon.GetMotionSet(MotionTags.Guard)?.motions is not { Count: > 0 }) continue;
                foreach (GameplayTag slot in Slots)
                {
                    MotionSet motion = weapon.GetMotionSet(slot);
                    string label = $"{weapon.name} {slot}";
                    Assert.That(motion?.motions, Has.Count.EqualTo(1), label);
                    AnimationClip clip = motion.motions[0].motionClip;
                    Assert.That(clip != null && clip.isLooping && clip.isHumanMotion, Is.True, label);
                    float speed = weapon.GetStride(slot).speed;
                    if (speed <= 0f) speed = weapon.GetInheritedStride(slot, out _).speed;
                    Assert.That(speed, Is.InRange(0.6f, 3f), label + " 보폭 속도");
                }
            }
        }

        private static IEnumerable<ActorAnimationMotionSet> WeaponSets(PlayerActorAnimationMotionSet player)
        {
            var seen = new HashSet<ActorAnimationMotionSet>();
            using var data = new SerializedObject(player);
            SerializedProperty property = data.GetIterator();
            while (property.Next(true))
                if (property.propertyType == SerializedPropertyType.ObjectReference
                    && property.name != nameof(ActorAnimationMotionSet.fallbackMotionSet)
                    && property.objectReferenceValue is ActorAnimationMotionSet set && seen.Add(set))
                    yield return set;
        }
    }
}
