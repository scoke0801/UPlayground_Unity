using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UPlayGround.Ability.UPlayGround;
using UPlayGround.Data;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Gameplay.Ability;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;

namespace UPlayGround.Ability.Tests
{
    public sealed class PlayerCombatAbilityDataViewTests
    {
        private readonly List<Object> _objects = new();

        [Test]
        public void 카타나_난무는_입력기록이_비어도_반복하고_위치별로_마무리한다()
        {
            var set = UnityEditor.AssetDatabase.LoadAssetAtPath<AbilitySetSO>(
                "Assets/10.Datas/Ability/Migrated/PlayerKatanaAttackData/AbilitySet_PlayerKatanaAttackData.asset");
            var view = PlayerCombatAbilityDataView.Build(set);
            Assert.AreEqual(6, view.liteComboAbilities.Count);
            Assert.AreEqual(3, view.heavyComboAbilities.Count);
            Assert.AreEqual(4, view.jumpAttackAbilities.Count);
            Assert.IsTrue(view.reserveJumpFinisher);
            Assert.AreEqual("Player.Katana.Jump.06", view.jumpAttackAbilities[3].abilityId);
            var expected = new[] { "Rising", "Light.07", "Heavy.05", "Heavy.03", "Heavy.03", "Heavy.03" };
            for (int i = 0; i < 6; i++)
            {
                var context = new ComboRouteContext(view.liteComboAttackList[i].motionKey);
                var finish = ComboRouteResolver.Resolve(new[] { ComboInputToken.HeavyAttack },
                    view.comboRoutes, null, true, null, context);
                Assert.AreEqual("Player.Katana." + expected[i], finish?.ability?.abilityId);
                Assert.AreEqual("Player.Katana.Light.08", finish.perfectUnlockAbility.abilityId);
                var loop = ComboRouteResolver.Resolve(new[] { ComboInputToken.LightAttack },
                    view.comboRoutes, null, true, null, context);
                if (i == 5) Assert.AreSame(view.liteComboAbilities[3], loop?.ability);
                else Assert.IsNull(loop);
            }
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _objects.Count - 1; i >= 0; i--)
                Object.DestroyImmediate(_objects[i]);
            _objects.Clear();
        }

        [Test]
        public void AbilitySet의_일반공격_차지_연계라우트를_전투뷰로_해석한다()
        {
            AbilitySetSO set = Create<AbilitySetSO>();
            GameplayAbilitySO light0 = CreateAttack("Light0", 10f);
            GameplayAbilitySO light1 = CreateAttack("Light1", 20f);
            GameplayAbilitySO heavy = CreateAttack("Heavy", 25f);
            GameplayAbilitySO jumpFinish = CreateAttack("JumpFinish", 27f);
            GameplayAbilitySO counter = CreateAttack("Counter", 30f);
            GameplayAbilitySO charge = CreateAttack("Charge", 40f);
            GameplayAbilitySO route = CreateAttack("Route", 50f);

            set.combatBindings.Add(new PlayerCombatAbilityBinding
            {
                slot = PlayerCombatAbilitySlot.LightCombo,
                abilities = new List<GameplayAbilitySO> { light0, light1 },
            });
            set.combatBindings.Add(new PlayerCombatAbilityBinding
            {
                slot = PlayerCombatAbilitySlot.HeavyCombo,
                abilities = new List<GameplayAbilitySO> { heavy },
            });
            set.combatBindings.Add(new PlayerCombatAbilityBinding
            {
                slot = PlayerCombatAbilitySlot.JumpCombo,
                abilities = new List<GameplayAbilitySO> { jumpFinish },
            });
            set.combatBindings.Add(new PlayerCombatAbilityBinding
            {
                slot = PlayerCombatAbilitySlot.CounterAttack,
                abilities = new List<GameplayAbilitySO> { counter },
            });
            set.charge.stages.Add(charge);
            set.charge.stageThresholds.Clear();
            set.comboRoutes.Add(new AbilityComboRouteDefinition
            {
                routeId = "LightRoute",
                ability = route,
            });

            PlayerCombatAbilityDataView view =
                PlayerCombatAbilityDataView.Build(set);

            Assert.That(view.liteComboAttackList, Has.Count.EqualTo(2));
            Assert.That(
                view.liteComboAttackList[1].baseInfo.hitPhases[0].damage,
                Is.EqualTo(20f));
            Assert.That(view.counterAttack.motionKey.IsValid, Is.True);
            Assert.That(view.heavyComboAbilities[0], Is.SameAs(heavy));
            Assert.That(view.jumpAttackAbilities[0], Is.SameAs(jumpFinish));
            Assert.That(view.chargeStages, Has.Count.EqualTo(1));
            Assert.That(view.chargeStageAbilities[0], Is.SameAs(charge));
            Assert.That(view.chargeMotionKey, Is.EqualTo(charge.variants[0]
                    .executionPayload is UPlayGroundMotionAbilityPayloadSO payload
                        ? payload.attackInfo.motionKey
                        : default));
            Assert.That(view.comboRoutes, Has.Count.EqualTo(1));
            Assert.That(
                view.comboRoutes[0].attackInfo.baseInfo.hitPhases[0].damage,
                Is.EqualTo(50f));
            Assert.That(view.comboRoutes[0].ability, Is.SameAs(route));
        }

        [Test]
        public void 파생AbilitySet의_교체Ability를_전투뷰전체에적용한다()
        {
            AbilitySetSO common = Create<AbilitySetSO>();
            GameplayAbilitySO commonAttack = CreateAttack("Common", 10f);
            GameplayAbilitySO eliteAttack = CreateAttack("Elite", 99f);
            common.combatBindings.Add(new PlayerCombatAbilityBinding
            {
                slot = PlayerCombatAbilitySlot.LightCombo,
                abilities = new List<GameplayAbilitySO> { commonAttack },
            });
            common.combatBindings.Add(new PlayerCombatAbilityBinding
            {
                slot = PlayerCombatAbilitySlot.HeavyCombo,
                abilities = new List<GameplayAbilitySO> { commonAttack },
            });
            common.combatBindings.Add(new PlayerCombatAbilityBinding
            {
                slot = PlayerCombatAbilitySlot.JumpCombo,
                abilities = new List<GameplayAbilitySO> { commonAttack },
            });
            common.charge.stages.Add(commonAttack);
            common.comboRoutes.Add(new AbilityComboRouteDefinition
            {
                routeId = "Route",
                ability = commonAttack,
            });
            AbilitySetSO derived = Create<AbilitySetSO>();
            derived.baseSet = common;
            derived.abilityOverrides.Add(
                new AbilitySetSO.AbilityOverrideEntry
                {
                    sourceAbility = commonAttack,
                    operation = AbilitySetOverrideOperation.Replace,
                    replacementAbility = eliteAttack,
                });

            PlayerCombatAbilityDataView view =
                PlayerCombatAbilityDataView.Build(derived);

            Assert.That(
                view.liteComboAttackList[0].baseInfo.hitPhases[0].damage,
                Is.EqualTo(99f));
            Assert.That(view.heavyComboAbilities[0], Is.SameAs(eliteAttack));
            Assert.That(view.jumpAttackAbilities[0], Is.SameAs(eliteAttack));
            Assert.That(
                view.chargeStages[0].hitPhases[0].damage,
                Is.EqualTo(99f));
            Assert.That(view.chargeStageAbilities[0], Is.SameAs(eliteAttack));
            Assert.That(
                view.comboRoutes[0].attackInfo.baseInfo.hitPhases[0].damage,
                Is.EqualTo(99f));
            Assert.That(view.comboRoutes[0].ability, Is.SameAs(eliteAttack));
        }

        private GameplayAbilitySO CreateAttack(
            string id,
            float damage)
        {
            GameplayAbilitySO ability = Create<GameplayAbilitySO>();
            ability.abilityId = id;
            var attack = new AbilityAttackInfo
            {
                motionKey = new MotionKey($"Tests.{id}"),
                baseInfo = new AttackInfoBase(),
            };
            attack.baseInfo.hitPhases[0].damage = damage;
            UPlayGroundMotionAbilityPayloadSO payload =
                Create<UPlayGroundMotionAbilityPayloadSO>();
            payload.attackInfo = attack;
            ability.variants.Add(new AbilityVariantDefinition
            {
                variantId = "Default",
                executionPayload = payload,
            });
            return ability;
        }

        private T Create<T>() where T : ScriptableObject
        {
            T value = ScriptableObject.CreateInstance<T>();
            _objects.Add(value);
            return value;
        }
    }
}
