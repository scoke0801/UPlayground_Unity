using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UPlayGround.Ability.UPlayGround;
using UPlayGround.Data;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Event;
using UPlayGround.Data.Projectile;
using UPlayGround.Data.EnumType;
using UPlayGround.Gameplay.Ability;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;

namespace UPlayGround.Ability.Tests
{
    public sealed class PlayerCombatAbilityDataViewTests
    {
        private readonly List<Object> _objects = new();

        [TestCase(0, 1.15f)]
        [TestCase(1, .95f)]
        [TestCase(2, .75f)]
        [TestCase(3, .5f)]
        public void 활은_연사로_단축된_시간에_완벽_회피의_당김_비율을_적용한다(int depth, float fill)
        {
            var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<global::UPlayGround.Data.Party.PlayerCharacterDefinitionSO>(
                "Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Eunseol.asset");
            var draw = PlayerCombatAbilityDataView.Build(definition.abilitySet).drawSettings;
            var rules = definition.guardRules;
            Assert.AreEqual(fill, rules.RemainingDrawTime(depth, false), .0001f);
            float remaining = rules.RemainingDrawTime(depth, true);
            Assert.AreEqual(fill * .55f, remaining, .0001f);
            float offset = draw.readySeconds - remaining;
            Assert.AreEqual(0, draw.SelectStage(offset + remaining - .08f, out bool weak));
            Assert.IsFalse(weak);
            Assert.AreEqual(1, draw.SelectStage(offset + remaining - .06f, out bool early));
            Assert.IsTrue(early);
            Assert.AreEqual(1, draw.SelectStage(offset + remaining + .21f, out bool late));
            Assert.IsFalse(late);
            Assert.AreEqual(.725f, draw.PartialDamage(.5f), .0001f);
            Assert.AreEqual(2.6f, draw.fullHoldSeconds);
            Assert.AreEqual(1.9f, draw.drawWalkSpeed);
        }

        [Test]
        public void 난월은_회차에_따라_넓어지고_비행_중_감속하는_관통탄을_쓴다()
        {
            var ability = UnityEditor.AssetDatabase.LoadAssetAtPath<GameplayAbilitySO>(
                "Assets/10.Datas/Ability/Player/Signature/GA_Spear_Moons.asset");
            var payload = (UPlayGroundMotionAbilityPayloadSO)ability.variants[0].executionPayload;
            var phase = payload.attackInfo.baseInfo.hitPhases[5];
            var shot = phase.projectileDefinition;
            var errors = new List<string>();
            shot.CollectValidationErrors(errors);
            Assert.IsEmpty(errors);
            Assert.IsTrue(phase.weaponHit.pierce);
            Assert.AreEqual(.62f, shot.lifetime);
            Assert.AreEqual(.7f, shot.collisionRadius);
            var motion = (LinearProjectileMotion)shot.motion;
            var wave = shot.GetBehavior<ExpandingWaveProjectileBehavior>();
            Assert.AreEqual(.6f, wave.initialAdvance);
            Assert.AreEqual(15f, motion.speed);
            Assert.AreEqual(.775f, motion.speedCurve.Evaluate(.5f), .0001f);
            Assert.AreEqual(.55f, motion.speedCurve.Evaluate(1f), .0001f);
            Assert.AreEqual(.72f, wave.Size(0, 0) * wave.halfWidthPerSize, .0001f);
            Assert.AreEqual(2.8416f, wave.Size(1, 3) * wave.halfWidthPerSize, .0001f);
        }

        [TestCase("Moons", 2.3f, 2.10f, 4, 0)]
        [TestCase("Star", 13f, 1.14f, 0, 3)]
        public void 내려찍기는_도약_뒤에_한번만_발동하고_후속타는_별도_페이즈를_쓴다(
            string key, float height, float contact, int swings, int waves)
        {
            const string dir = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/Spear_";
            var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<MotionSetAsset>(dir + key + ".asset").motionSet.motions[0];
            var hop = (WeaponTechniqueEvent)clip.events.Find(e => e is WeaponTechniqueEvent { technique: WeaponTechniqueEvent.Kind.Leap });
            var slam = (WeaponTechniqueEvent)clip.events.Find(e => e is WeaponTechniqueEvent { technique: WeaponTechniqueEvent.Kind.Landing });
            Assert.AreEqual(waves > 0, hop.frameLanding);
            Assert.AreEqual(0, hop.LeapHeight(hop.startTime));
            Assert.AreEqual(height, hop.LeapHeight(hop.peakAt));
            Assert.AreEqual(height, hop.LeapHeight(hop.descendAt), .001f);
            Assert.AreEqual(0, hop.LeapHeight(hop.endTime));
            Assert.Less(hop.endTime, slam.startTime);
            Assert.AreEqual(contact, clip.ClipStartTime + slam.startTime * clip.playbackSpeed, .0001f);
            Assert.AreEqual(swings, clip.events.FindAll(e => e is BeginCollisionEvent).Count);
            Assert.AreEqual(swings, slam.firstPhase);
            Assert.AreEqual(waves, slam.aftershocks?.Length ?? 0);
            var shots = new List<ProjectilePatternShot>();
            foreach (var evt in clip.events)
            {
                if (evt is not SpawnProjectileEvent cast) continue;
                Assert.AreEqual(slam.firstPhase + 1, cast.hitPhaseIndex);
                Assert.AreEqual(shots.Count / 3, cast.volleyIndex);
                Assert.IsFalse(cast.overrideDefinitionSpeed || cast.overrideDefinitionDuration);
                Assert.IsNull(cast.projectilePrefab);
                cast.spawnPattern.Build(Vector3.forward, shots);
            }
            Assert.AreEqual(swings * 3, shots.Count);
            for (int i = 0; i < shots.Count; i += 3)
            {
                Assert.AreEqual(120, Vector3.Angle(shots[i].Direction, shots[i+1].Direction), .001f);
                if (i > 0) Assert.AreEqual(.52f * Mathf.Rad2Deg, Vector3.Angle(shots[i].Direction, shots[i-3].Direction), .001f);
            }
        }

        [Test]
        public void 휘몰이는_세_바퀴_감아올린_뒤_한_번만_찍는다()
        {
            const string dir = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/Spear_Whirl.asset";
            var set = UnityEditor.AssetDatabase.LoadAssetAtPath<MotionSetAsset>(dir).motionSet;
            Assert.AreEqual(4, set.motions.Count);
            var stages = new List<WeaponTechniqueEvent.Kind>();
            foreach (var clip in set.motions)
            {
                Assert.IsNotNull(clip.motionClip);
                foreach (var evt in clip.events)
                {
                    Assert.IsFalse(evt is BeginCollisionEvent);
                    if (evt is WeaponTechniqueEvent e) stages.Add(e.technique);
                }
            }
            CollectionAssert.AreEqual(new[] { WeaponTechniqueEvent.Kind.Brace, WeaponTechniqueEvent.Kind.Orbit,
                WeaponTechniqueEvent.Kind.Gather, WeaponTechniqueEvent.Kind.Smash }, stages);
        }

        [Test]
        public void 섬광관통은_교차하는_여덟_구간과_마지막_자국의_별도_페이즈를_쓴다()
        {
            const string key = "Spear_Flash.asset";
            const string motionDir = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/";
            const string dir = "Assets/10.Datas/Ability/Player/Signature/GA_";
            var set = UnityEditor.AssetDatabase.LoadAssetAtPath<MotionSetAsset>(motionDir + key).motionSet;
            var skill = UnityEditor.AssetDatabase.LoadAssetAtPath<GameplayAbilitySO>(dir + key);
            var attacks = ((UPlayGroundMotionAbilityPayloadSO)skill.variants[0].executionPayload).attackInfo;
            Assert.AreEqual(8, set.motions.Count);
            Assert.AreEqual(9, attacks.baseInfo.hitPhases.Count);
            for (int i = 0; i < set.motions.Count; i++)
            {
                var events = set.motions[i].events;
                var hit = (global::UPlayGround.Data.Event.BeginCollisionEvent)events.Find(e =>
                    e is global::UPlayGround.Data.Event.BeginCollisionEvent);
                Assert.AreEqual(i, hit.hitPhaseIndex);
                Assert.IsTrue(hit.passThroughEnemyBodies);
                Assert.AreEqual(i < 7 ? 17 : 36, attacks.baseInfo.hitPhases[i].damage);
                Assert.IsTrue(attacks.baseInfo.hitPhases[i].weaponHit.wound);
            }
            Assert.AreEqual(76, attacks.baseInfo.hitPhases[8].damage);
            Assert.IsFalse(attacks.baseInfo.hitPhases[8].weaponHit.wound);
        }

        [Test]
        public void 한_프레임에_돌진을_건너뛰지_않고_보통_속도와_다른_이동을_유지한다()
        {
            var travel = new global::UPlayGround.Data.Event.AttackExcursionEvent
            {
                startTime = .1f, endTime = .25f, minimumSteps = 3
            };
            Assert.AreEqual(.15f, travel.LimitAdvance(0, .38f), .00001f);
            Assert.AreEqual(.05f, travel.LimitAdvance(.12f, .3f), .00001f);
            Assert.AreEqual(.01f, travel.LimitAdvance(.12f, .01f));
            Assert.AreEqual(.3f, travel.LimitAdvance(.25f, .3f));
            travel.minimumSteps = 0;
            Assert.AreEqual(.38f, travel.LimitAdvance(0, .38f));
        }

        [TestCase(3, 1.7f, 24, 20, .46f)]
        [TestCase(4, 1.7f, 31, 46, .46f)]
        [TestCase(5, 2.2f, 44, 82, .13f)]
        public void 관통은_이동과_같은_구간에만_적_몸을_통과하고_자국은_따로_터진다(
            int index, float past, int direct, int burst, float delay)
        {
            const string motionDir = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/";
            const string skillDir = "Assets/10.Datas/Ability/Player/Signature/GA_";
            string name = $"Spear_Move_Heavy{index}.asset";
            var motion = UnityEditor.AssetDatabase.LoadAssetAtPath<MotionSetAsset>(motionDir + name);
            var events = motion.motionSet.motions[0].events;
            var travel = (global::UPlayGround.Data.Event.AttackExcursionEvent)events.Find(e =>
                e is global::UPlayGround.Data.Event.AttackExcursionEvent);
            var hit = (global::UPlayGround.Data.Event.BeginCollisionEvent)events.Find(e =>
                e is global::UPlayGround.Data.Event.BeginCollisionEvent);
            Assert.IsTrue(hit.passThroughEnemyBodies);
            Assert.AreEqual(travel.startTime, hit.startTime);
            Assert.AreEqual(travel.endTime, hit.endTime);
            Assert.AreEqual(past, travel.pastTarget);
            var skill = UnityEditor.AssetDatabase.LoadAssetAtPath<GameplayAbilitySO>(skillDir + name);
            var payload = (UPlayGroundMotionAbilityPayloadSO)skill.variants[0].executionPayload;
            var phases = payload.attackInfo.baseInfo.hitPhases;
            Assert.AreEqual(2, phases.Count);
            Assert.IsTrue(phases[0].weaponHit.wound);
            Assert.IsFalse(phases[1].weaponHit.wound);
            Assert.AreEqual(delay, phases[0].weaponHit.ruptureDelay);
            Assert.AreEqual(direct, phases[0].damage);
            Assert.AreEqual(burst, phases[1].damage);
        }

        [Test]
        public void 유성시_조준선과_낙하체는_지팡이와_분리하고_월드_좌표를_사용한다()
        {
            var database = UnityEditor.AssetDatabase.LoadAssetAtPath<global::UPlayGround.Data.Path.FXPrefabDatabase>(
                "Assets/10.Datas/Path/FXPrefabDatabase.asset");
            database.Initialize();
            var sight = database.GetPrefab("Volley_Aim");
            Assert.IsNotNull(sight);
            Assert.AreNotSame(database.GetPrefab("Staff_Seed"), sight);
            var ring = sight.GetComponent<LineRenderer>();
            Assert.IsTrue(ring && ring.loop && ring.useWorldSpace);
            var shower = database.GetPrefab("Volley_Rain").GetComponent<global::UPlayGround.ArrowShowerView>();
            Assert.IsNotNull(shower);
            foreach (var system in new[] { shower.shaft, shower.glow, shower.splash })
            {
                Assert.IsNotNull(system);
                Assert.AreEqual(ParticleSystemSimulationSpace.World, system.main.simulationSpace);
                Assert.IsFalse(system.emission.enabled);
            }
        }

        [TestCase("Katana_Iai", "Sword Slash ")]
        [TestCase("Katana_Shatter", "Sword Slash ")]
        [TestCase("Axe_DoubleAxe.Counter", "Sword Slash ")]
        [TestCase("Axe_DoubleAxe.ParryCounter", "Slash_A")]
        [TestCase("Axe_DoubleAxe.Entry", "Slash_A")]
        [TestCase("Axe_DoubleAxe.Dodge", "Sword Slash ")]
        [TestCase("Axe_DoubleAxe.Link", "Sword Slash ")]
        [TestCase("DualBlade_Cross", "Sword Slash ")]
        [TestCase("DualBlade_Fang", "Prick ")]
        [TestCase("Spear_Whirl", "Sword Slash ")]
        [TestCase("Spear_Flash", "Prick ")]
        [TestCase("DualBlade_Move_Light0", "Sword Slash ")]
        [TestCase("Spear_Move_Light0", "Prick ")]
        [TestCase("Spear_Move_Sweep0", "Sword Slash ")]
        [TestCase("GreatSword_Move_Light0", "Sword Slash ")]
        [TestCase("Axe_DoubleAxe.Light.00", "Slash_A")]
        [TestCase("SwordShield_Move_Light0", "Slash_")]
        [TestCase("Katana_Move_Release1", "Sword Slash ")]
        [TestCase("Bow_Move_Light0", "Flash ")]
        [TestCase("Staff_Move_Light0", "Flash ")]
        public void 무기_주효과는_외부_원본을_상속하고_풀에서_한번만_재생한다(string key, string family)
        {
            const string dir = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/";
            var motion = UnityEditor.AssetDatabase.LoadAssetAtPath<MotionSetAsset>(dir + key + ".asset");
            int count = 0;
            foreach (var part in motion.motionSet.motions)
            foreach (var evt in part.events)
            {
                if (evt is not BeginParticleEvent { replacesWeaponTrail: true } fx) continue;
                var prefab = fx.particlePrefab;
                Assert.IsNotNull(prefab);
                var source = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(prefab);
                StringAssert.StartsWith("Assets/ExternalAssets/FX/", UnityEditor.AssetDatabase.GetAssetPath(source));
                StringAssert.StartsWith(family, source.name);
                Assert.IsFalse(fx.attachToTarget || fx.destroyOnFinish);
                Assert.Positive(fx.poolCapacity);
                Assert.IsNotNull(prefab.GetComponent<ParticleSystem>());
                Assert.IsEmpty(prefab.GetComponentsInChildren<AudioSource>(true));
                Assert.IsEmpty(prefab.GetComponentsInChildren<Light>(true));
                foreach (var ps in prefab.GetComponentsInChildren<ParticleSystem>())
                {
                    Assert.IsFalse(ps.main.loop || ps.collision.enabled);
                    Assert.AreEqual(ParticleSystemStopAction.None, ps.main.stopAction);
                }
                count++;
            }
            Assert.Positive(count);
        }

        [Test]
        public void 창_차지_해제는_전진_찌르기와_회전_베기_순으로_주효과를_바꾼다()
        {
            for (int i = 0; i < 4; i++)
            {
                var motion = UnityEditor.AssetDatabase.LoadAssetAtPath<MotionSetAsset>(
                    $"Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/Spear_Move_Release{i}.asset");
                var cues = new List<BeginParticleEvent>();
                foreach (var part in motion.motionSet.motions)
                foreach (var e in part.events)
                    if (e is BeginParticleEvent { replacesWeaponTrail: true } cue) cues.Add(cue);
                cues.Sort((a, b) => a.startTime.CompareTo(b.startTime));
                Assert.AreEqual(2, cues.Count, motion.name);
                StringAssert.StartsWith("Prick ", UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(cues[0].particlePrefab).name);
                StringAssert.StartsWith("Sword Slash ", UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(cues[1].particlePrefab).name);
            }
        }

        [TestCase("DualBlade_Cross", "DualBlade_Fang")]
        [TestCase("Spear_Whirl", "Spear_Flash")]
        public void 베기와_찌르기는_준비를_제외한_공격_주효과를_공유하지_않는다(string slash, string stab)
        {
            static List<GameObject> Effects(string key)
            {
                const string dir = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/";
                var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<MotionSetAsset>(dir + key + ".asset");
                var result = new List<GameObject>();
                foreach (var e in asset.motionSet.motions[0].events)
                {
                    if (e is not BeginParticleEvent particle) continue;
                    Assert.IsNotNull(particle.particlePrefab);
                    if (particle.particlePrefab.name != "MoonVeil") result.Add(particle.particlePrefab);
                }
                Assert.IsNotEmpty(result);
                return result;
            }

            var cuts = Effects(slash);
            foreach (var point in Effects(stab)) CollectionAssert.DoesNotContain(cuts, point);
        }

        [TestCase("Bow_Meteor", .67f, 0f)]
        [TestCase("Staff_Comet", .76f, 3f)]
        public void 낙하_기술은_발사_직전_등록한_버튼의_해제를_기다린다(string key, float pose, float max)
        {
            const string motionDir = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/";
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<MotionSetAsset>(motionDir + key + ".asset");
            var clip = asset.motionSet.motions[0];
            var hold = (global::UPlayGround.Data.Event.LoopEvent)clip.events.Find(e => e is global::UPlayGround.Data.Event.LoopEvent);
            var field = (global::UPlayGround.Data.Event.WeaponTechniqueEvent)clip.events.Find(e => e is global::UPlayGround.Data.Event.WeaponTechniqueEvent);
            Assert.IsTrue(hold.waitForSkillRelease);
            Assert.AreEqual(pose, clip.ClipStartTime + hold.startTime * clip.playbackSpeed, .001f);
            Assert.Less(hold.startTime, field.startTime);
            Assert.AreEqual(max, field.aimSeconds);
            Assert.AreEqual(key == "Bow_Meteor", field.holdUntilRelease);
            Assert.IsTrue(field.KeepAiming(true, 2.7f));
            Assert.AreEqual(key == "Bow_Meteor", field.KeepAiming(true, 30));
            Assert.IsFalse(field.KeepAiming(false, .01f));
            Assert.AreEqual(11f, field.aimSpeed);
            const string dir = "Assets/10.Datas/Ability/Player/Signature/GA_";
            var skill = UnityEditor.AssetDatabase.LoadAssetAtPath<GameplayAbilitySO>(dir + key + ".asset");
            var payload = (UPlayGroundMotionAbilityPayloadSO)skill.variants[0].executionPayload;
            var phases = payload.attackInfo.baseInfo.hitPhases;
            if (key == "Staff_Comet")
            {
                Assert.AreEqual(4, phases.Count);
                for (int n = 0; n < 4; n++)
                {
                    Assert.AreEqual(165 + n * 105, phases[n].damage);
                    Assert.AreEqual(22 + n * 11, phases[n].breakDamage);
                    Assert.AreEqual(2.7f + n * .75f, field.radius + n * field.radiusPerCell, .001f);
                }
                return;
            }
            Assert.AreEqual("Volley_Aim", field.markerKey);
            Assert.AreEqual("Volley_Rain", field.showerKey);
            Assert.AreEqual(4.2f, field.radius);
            Assert.AreEqual(22f, field.range);
            Assert.AreEqual(26, field.arrows);
            Assert.AreEqual(1.15f, field.fieldRadius);
            Assert.Less(field.fieldRadius, field.radius);
            Assert.AreEqual(.85f, field.delay);
            Assert.AreEqual(92, phases[0].damage);
            Assert.AreEqual(24, phases[1].damage);
        }

        [TestCase("Woryeong"), TestCase("Yura")]
        public void 송곳니_매달리기_세_번과_뛰어내리기는_연속_타격으로_분리한다(string member)
        {
            var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<global::UPlayGround.Data.Party.PlayerCharacterDefinitionSO>(
                $"Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_{member}.asset");
            var steps = PlayerCombatAbilityDataView.Build(definition.abilitySet).fangFollowUp;
            Assert.AreEqual(2, steps.Count);
            Assert.AreEqual(3, steps[0].baseInfo.hitPhases.Count);
            Assert.AreEqual(1, steps[1].baseInfo.hitPhases.Count);
            Assert.AreNotEqual(steps[0].motionKey, steps[1].motionKey);
            foreach (var stab in steps[0].baseInfo.hitPhases)
            {
                Assert.AreEqual(25, stab.damage);
                Assert.AreEqual(1, stab.weaponHit.momentum);
            }
            Assert.AreEqual(40, steps[1].baseInfo.hitPhases[0].damage);
        }

        [TestCase("Bom", true), TestCase("Myomyo", true)]
        [TestCase("YeonHoa", false), TestCase("H09", false)]
        public void 지팡이_모은_탄은_전용_슬롯에서_완성과_조기_해제를_나눈다(string member, bool enabled)
        {
            var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<global::UPlayGround.Data.Party.PlayerCharacterDefinitionSO>(
                $"Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_{member}.asset");
            var view = PlayerCombatAbilityDataView.Build(definition.abilitySet);
            Assert.AreEqual(enabled, view.heldLight != null);
            if (!enabled) return;
            Assert.AreEqual(.2f, view.drawSettings.lightHoldSeconds);
            Assert.AreEqual(.7f, view.drawSettings.lightFullSeconds);
            var phases = view.heldLight.baseInfo.hitPhases;
            Assert.AreEqual(2, phases.Count);
            Assert.AreEqual(1, phases[0].weaponHit.stars);
            Assert.AreEqual(0, phases[0].weaponHit.tally);
            Assert.AreEqual(0, phases[1].weaponHit.stars);
            Assert.AreEqual(1, phases[1].weaponHit.tally);
        }

        [Test]
        public void 양날도끼_사슬과_투척의_상한과_단별_균열과_쌍아_이어돌기()
        {
            WeaponTechniqueEvent Find(string key, WeaponTechniqueEvent.Kind kind)
            {
                const string dir = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/Axe_DoubleAxe.";
                var set = UnityEditor.AssetDatabase.LoadAssetAtPath<MotionSetAsset>(dir + key + ".asset").motionSet;
                foreach (var segment in set.motions)
                    foreach (var evt in segment.events)
                        if (evt is WeaponTechniqueEvent e && e.technique == kind) return e;
                Assert.Fail(key);
                return null;
            }
            var hook = Find("Ability", WeaponTechniqueEvent.Kind.Hook);
            Assert.AreEqual(6, hook.limit);
            Assert.AreEqual(8, hook.range);
            Assert.AreEqual(4, Find("Cleave", WeaponTechniqueEvent.Kind.Crescent).limit);
            var fissure = Find("Sundering", WeaponTechniqueEvent.Kind.Fissure);
            Assert.AreEqual(.72f, fissure.delay);
            CollectionAssert.AreEqual(new[] { 7f, 8.5f, 10f, 12f }, fissure.damageByPower);
            Assert.IsTrue(Find("TwinFang", WeaponTechniqueEvent.Kind.LoadRotation).returnHit);
            Assert.AreEqual(4.5f, Find("TwinFang", WeaponTechniqueEvent.Kind.Retreat).range);
        }

        [TestCase("Cheongun"), TestCase("Raon"), TestCase("Arin")]
        [TestCase("Eunseol"), TestCase("SeolA")]
        [TestCase("Woryeong"), TestCase("Yura")]
        [TestCase("Geumhwi"), TestCase("MyoRyeong")]
        [TestCase("Seolhwa"), TestCase("Lili")]
        [TestCase("Danhong"), TestCase("Reine")]
        [TestCase("Bom"), TestCase("Myomyo")]
        [TestCase("Hwarin"), TestCase("Yawol")]
        public void 출전_프리팹에서_상속한_동작과_기술_여섯_개의_키가_모두_열린다(string member)
        {
            var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<global::UPlayGround.Data.Party.PlayerCharacterDefinitionSO>(
                $"Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_{member}.asset");
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                $"Assets/03.Prefabs/Actor/Player/Models/PlayerModel_{member}.prefab");
            Assert.IsNotNull(prefab, member);
            var animator = prefab.GetComponentInChildren<PlayerActorAnimator>(true);
            Assert.IsNotNull(animator, member);
            var set = animator.PlayerMotionSet;
            Assert.IsNotNull(set, member);
            var view = PlayerCombatAbilityDataView.Build(definition.abilitySet);
            void Check(MotionKey key)
            {
                Assert.IsTrue(key.IsValid, member);
                var motion = set.GetAbilityMotionAsset(definition.defaultWeaponType, key);
                Assert.IsNotNull(motion, $"{member} · {set.name} · {key}");
                Assert.IsNotEmpty(motion.motionSet.motions, motion.name);
                foreach (var segment in motion.motionSet.motions)
                    Assert.IsNotNull(segment.motionClip, motion.name);
            }

            if (view.dodgeAttack != null) Check(view.dodgeAttack.motionKey);
            if (view.shadowReturn != null) Check(view.shadowReturn.motionKey);
            if (view.hurlFollowUp != null) Check(view.hurlFollowUp.motionKey);
            if (view.heldLight != null) Check(view.heldLight.motionKey);
            if (view.drawSettings?.stance != null) Check(view.chargeMotionKey);
            foreach (var sequence in new[] { view.liteComboAttackList, view.heavyComboAttackList,
                view.jumpAttackList, view.dashAttackList, view.empoweredLight, view.flurry, view.crossFinish, view.fangFollowUp, view.reversalFollowUp,
                view.releaseAttacks })
                foreach (var attack in sequence) Check(attack.motionKey);
            var cooldowns = new HashSet<string>();
            for (int i = 0; i < 6; i++)
            {
                var skill = definition.abilitySet.GetPoolSkill(i);
                Assert.IsNotNull(skill, member);
                if (definition.guardRules?.rotation?.enabled == true)
                    Assert.IsTrue(cooldowns.Add(skill.cooldown.cooldownGroupId), skill.abilityId);
                foreach (var variant in skill.variants)
                {
                    var payload = variant.executionPayload as UPlayGroundMotionAbilityPayloadSO;
                    Assert.IsNotNull(payload, skill.abilityId);
                    Check(payload.attackInfo.motionKey);
                }
            }
        }

        [TestCase("Cheongun")]
        [TestCase("Arin")]
        [TestCase("Raon")]
        [TestCase("Mukhwa")]
        public void 발도_입력_시간은_출전_정의에서_상속하며_묵화에_전파되지_않는다(string member)
        {
            var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<global::UPlayGround.Data.Party.PlayerCharacterDefinitionSO>(
                $"Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_{member}.asset");
            var view = PlayerCombatAbilityDataView.Build(definition.abilitySet);
            Assert.AreEqual(6, view.liteComboAbilities.Count);
            Assert.AreEqual(member == "Mukhwa" ? 1 : 3, view.chargeStages.Count);
            Assert.IsTrue(view.chargeMotionKey.IsValid);
            if (member == "Mukhwa")
            {
                Assert.IsNull(view.drawSettings);
                Assert.IsNull(definition.guardRules);
                return;
            }
            Assert.IsNotNull(definition.guardRules);
            Assert.NotNull(view.drawSettings.stance);
            Assert.AreEqual(3, view.releaseAttacks.Count);
            Assert.AreNotEqual(view.chargeMotionKey, view.releaseAttacks[0].motionKey);
            Assert.AreNotEqual(view.releaseAttacks[0].motionKey, view.releaseAttacks[1].motionKey);
            Assert.AreNotEqual(view.releaseAttacks[1].motionKey, view.releaseAttacks[2].motionKey);
            Assert.AreEqual(0.18f, view.drawSettings.stanceSeconds);
            Assert.AreEqual(0f, view.drawSettings.DrawProgress(0.17f));
            Assert.Less(view.drawSettings.DrawProgress(0.449f), 1f);
            Assert.AreEqual(1f, view.drawSettings.DrawProgress(0.45f));
            Assert.AreEqual(1f, view.drawSettings.DrawProgress(5f));
        }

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
