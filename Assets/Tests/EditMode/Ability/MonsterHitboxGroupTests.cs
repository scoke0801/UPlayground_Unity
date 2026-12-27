using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UPlayGround.Ability.UPlayGround;
using UPlayGround.Animation;
using UPlayGround.Combat;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Event;

namespace UPlayGround.Ability.Tests
{
    /// <summary>몬스터 공격이 프리팹에 없는 히트박스 그룹을 가리켜 허공만 치지 않는지 데이터 전체를 훑는다.</summary>
    public sealed class MonsterHitboxGroupTests
    {
        // 아직 고치지 않은 항목. 고치면 여기에서 지워야 검사가 통과한다.
        // 앞의 셋은 히트박스가 하나도 없는 미배치 정의이고, 마지막은 발차기 한 동작의 RightFoot 그룹이 없다.
        private static readonly string[] KnownMissing =
        {
            "MonsterMyomyo", "MonsterYeonHoa", "MonsterReien", "MonsterBossAlternateSelfNenmir",
        };

        [Test]
        public void 몬스터_공격의_히트박스_그룹은_프리팹에_있다()
        {
            var issues = new List<string>();
            var missingDefinitions = new HashSet<string>();
            int checkedWindows = 0;
            foreach (ActorDefinitionSO definition in AssetDatabase.FindAssets($"t:{nameof(ActorDefinitionSO)}")
                         .Select(AssetDatabase.GUIDToAssetPath)
                         .Select(AssetDatabase.LoadAssetAtPath<ActorDefinitionSO>)
                         .Where(x => x != null && x.monsterProfile != null && x.prefab != null && x.EffectiveAbilitySet != null))
            {
                ActorAnimator animator = definition.prefab.GetComponentInChildren<ActorAnimator>(true);
                if (animator == null || animator.MotionSet == null) continue;
                var groups = new HashSet<string>(definition.prefab.GetComponentsInChildren<CombatHitbox>(true)
                    .Where(x => x.IsSupported).Select(x => x.GroupId), StringComparer.OrdinalIgnoreCase);

                foreach (GameplayAbilitySO ability in definition.EffectiveAbilitySet.EnumerateAll().Where(x => x?.variants != null).Distinct())
                foreach (var attack in ability.variants
                             .Select(x => (x.executionPayload as UPlayGroundMotionAbilityPayloadSO)?.attackInfo)
                             .Where(x => x != null && x.motionKey.IsValid))
                {
                    MotionSetAsset motion = animator.MotionSet.GetAbilityMotionAsset(attack.motionKey);
                    if (motion?.motionSet?.motions == null) continue;
                    foreach (BeginCollisionEvent window in motion.motionSet.motions.Where(x => x?.events != null)
                                 .SelectMany(x => x.events).Concat(motion.motionSet.globalEvents ?? new List<MotionEventBase>())
                                 .OfType<BeginCollisionEvent>())
                    {
                        if (window.collisionSource != CollisionSourceType.AttachedHitboxGroup) continue;
                        checkedWindows++;
                        string primary = string.IsNullOrWhiteSpace(window.hitboxGroupId)
                            ? attack.baseInfo?.GetHitPhase(window.hitPhaseIndex)?.hitboxGroupId
                            : window.hitboxGroupId;
                        List<string> wanted = HitboxGroupIds.Normalize(primary, window.additionalHitboxGroupIds)
                                              ?? new List<string> { string.IsNullOrWhiteSpace(primary) ? CombatHitbox.DefaultGroupId : primary.Trim() };
                        if (wanted.Any(groups.Contains)) continue;
                        missingDefinitions.Add(definition.name);
                        if (!KnownMissing.Contains(definition.name))
                            issues.Add($"{definition.name}: {ability.name} / {motion.name} → {string.Join(", ", wanted)} (프리팹: {string.Join(", ", groups)})");
                    }
                }
            }

            Assert.That(checkedWindows, Is.GreaterThan(500), "몬스터 공격 판정을 찾지 못했다");
            Assert.That(issues, Is.Empty, string.Join("\n", issues));
            Assert.That(KnownMissing.Except(missingDefinitions), Is.Empty, "이미 고친 항목은 KnownMissing에서 지운다");
        }

        [Test]
        public void 직접_정한_판정_범위는_모두_시작할_수_있다()
        {
            // 형상 설정이 규칙에 어긋나면 실행 중에 판정만 조용히 빠지고 동작은 그대로 재생된다.
            var issues = new List<string>();
            int count = 0;
            foreach (MotionSetAsset motion in AssetDatabase.FindAssets($"t:{nameof(MotionSetAsset)}")
                         .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<MotionSetAsset>)
                         .Where(x => x?.motionSet?.motions != null))
            foreach (BeginCollisionEvent window in motion.motionSet.motions.Where(x => x?.events != null)
                         .SelectMany(x => x.events).Concat(motion.motionSet.globalEvents ?? new List<MotionEventBase>())
                         .OfType<BeginCollisionEvent>().Where(x => x.collisionSource == CollisionSourceType.ExplicitShape))
            {
                count++;
                if (window.explicitShape == null) issues.Add($"{motion.name}: 범위 없음");
                else if (!window.explicitShape.Validate(out string error)) issues.Add($"{motion.name}: {error}");
            }

            Assert.That(count, Is.GreaterThan(20), "직접 정한 판정 범위를 찾지 못했다");
            Assert.That(issues, Is.Empty, string.Join("\n", issues));
        }

        [TestCase("Griffin_Attack_Head", "Head")]
        [TestCase("Griffin_Attack_Hand", "RightFoot")]
        [TestCase("Griffin_Attack_Wing", "RightHand,LeftHand")]
        public void 그리핀의_판정은_실제로_휘두르는_부위에서_나온다(string motionName, string expected)
        {
            // 이 리그에서 LeftHand·RightHand는 날개, LeftFoot·RightFoot은 앞발에 붙어 있다.
            var motion = AssetDatabase.LoadAssetAtPath<MotionSetAsset>(
                $"Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Griffin/{motionName}.asset");
            BeginCollisionEvent window = motion.motionSet.motions.SelectMany(x => x.events).OfType<BeginCollisionEvent>().Single();
            string actual = string.Join(",", new[] { window.hitboxGroupId }.Concat(window.additionalHitboxGroupIds ?? new List<string>()));
            Assert.That(actual, Is.EqualTo(expected));
        }
    }
}
