#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Ability.UPlayGround;
using UPlayGround.Animation;
using UPlayGround.Components;
using UPlayGround.Combat;
using UPlayGround.Data;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Editor.Party;
using UPlayGround.Data.Event;
using UPlayGround.Data.Party;
using UPlayGround.Data.Projectile;
using UPlayGround.Data.Stat;
using UPlayGround.Gameplay.Tag;
using Motion = UPlayGround.Animation.Motion;

namespace UPlayGround.Ability.Tests
{
    /// <summary>실제 플레이어 정의·모델의 궁극기 연결과 공유 원본 보존을 검사한다.</summary>
    public sealed class SignatureAbilityDataTests
    {
        [Test]
        public void 은설_오의는_당김_중_시위와_손을_맞추고_발사와_중단_시_복구한다()
        {
            var model = Load<GameObject>("Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Eunseol.prefab");
            var root = UnityEngine.Object.Instantiate(model);
            try
            {
                var pose = root.GetComponentInChildren<BowEquipmentPose>(true);
                var set = Load<MotionSetAsset>(MotionRoot + "Bow_FinalArt.asset").motionSet;
                float release = EventStart(set, AllEvents(set).OfType<SpawnProjectileEvent>().Single());
                var bones = root.GetComponentsInChildren<Transform>(true);
                var center = bones.Single(b => b.name == "StringCenter");
                var pin = bones.Single(b => b.name == "NockPin");
                var index = bones.Single(b => b.name == "Bind_RightIndexIntermediate");
                var middle = bones.Single(b => b.name == "Bind_RightMiddleIntermediate");
                var arrow = bones.Single(b => b.name == "Slot00");
                var arrowRest = bones.Single(b => b.name == "ArrowRest");
                var scale = arrow.localScale;
                var skin = bones.Single(b => b.name == "arrow.00").GetComponent<SkinnedMeshRenderer>();
                var mesh = skin.sharedMesh;
                var bind = mesh.bindposes[System.Array.IndexOf(skin.bones, arrow)];
                // 실제 스킨 메시의 뒤끝을 구해, 시위만 손에 맞고 화살이 남는 경우도 검출한다.
                var nock = Vector3.up * mesh.vertices.Max(v => bind.MultiplyPoint3x4(v).y);
                var rest = center.localPosition;
                var original = index.localPosition;
                pose.SetEquipped(true);
                pose.EvaluatePose(set, 40f / 30f);
                Assert.Less(Vector3.Distance(center.position, pin.position), .0001f);
                Assert.Less(Vector3.Distance((index.position + middle.position) * .5f, pin.position), .005f);
                Assert.Less(Vector3.Distance(arrow.TransformPoint(nock), center.position), .001f);
                var start = arrow.position;
                var pull = (center.position - arrowRest.position).normalized * .2f;
                pin.parent.position += pull;
                pose.EvaluatePose(set, release - .1f);
                Assert.Less(Vector3.Distance(center.position, pin.position), .0001f);
                Assert.Less(Vector3.Distance(arrow.TransformPoint(nock), center.position), .001f);
                Assert.Less(Vector3.Distance(arrow.position, start + pull), .001f);
                pose.EvaluatePose(set, release);
                Assert.AreEqual(scale, arrow.localScale);
                Assert.AreEqual(rest, center.localPosition);
                Assert.AreEqual(original, index.localPosition);
                pose.EvaluatePose(set, release - .1f);
                pose.SetEquipped(false);
                Assert.AreEqual(scale, arrow.localScale);
                Assert.AreEqual(rest, center.localPosition);
                Assert.AreEqual(original, index.localPosition);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void 은설_오의는_화살촉에_모인_빛을_발사와_동시에_투사체로_이어준다()
        {
            var set = Load<MotionSetAsset>(MotionRoot + "Bow_FinalArt.asset").motionSet;
            var shot = AllEvents(set).OfType<SpawnProjectileEvent>().Single();
            var lights = AllEvents(set).OfType<BeginParticleEvent>().Where(e => e.attachToTarget);
            var charge = lights.Single(e => e.spawnPointName == "Slot00");
            var release = lights.Single(e => e.spawnPointName == shot.spawnPointName);
            Assert.AreEqual("ArrowRest", shot.spawnPointName);
            Assert.That(charge.endTime, Is.EqualTo(shot.startTime).Within(.0001f));
            Assert.That(release.startTime, Is.EqualTo(shot.startTime).Within(.0001f));
            Assert.IsTrue(charge.destroyOnFinish && !charge.detachAfterSpawn && release.detachAfterSpawn);
            foreach (var fx in new[] { charge.particlePrefab, release.particlePrefab, shot.projectileDefinition.visualPrefab })
            {
                Assert.IsNotNull(fx);
                Assert.IsTrue(fx.GetComponent<ParticleSystem>());
                Assert.IsFalse(fx.GetComponentsInChildren<ParticleSystem>(true).Any(p => p.main.loop));
            }
        }

        [TestCase("Spear_Hurl", 0, "Contact_Bash")]
        [TestCase("Spear_Hurl", 1, "Contact_Bash")]
        [TestCase("Spear_Hurl", 2, "Contact_Bash")]
        [TestCase("Spear_Moons", 5, "Contact_Chop")]
        public void 창_투척과_검기는_각자_전용_충격음을_쓴다(string skill, int index, string sound)
        {
            var payload = AssetDatabase.LoadAllAssetsAtPath(AbilityRoot + "GA_" + skill + ".asset")
                .OfType<UPlayGroundMotionAbilityPayloadSO>().Single();
            var contact = payload.attackInfo.baseInfo.hitPhases[index].contactFeedback;
            Assert.AreEqual(sound, contact.SoundAt(0, false));
        }

        [Test]
        public void 청운은_양손_재설정_뒤에도_내장_검을_잡고_납도할_수_있다()
        {
            const string path = "Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab";
            var model = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var equipment = model.GetComponent<PlayerEquipment>();
                equipment.SetWeaponType(global::UPlayGround.Data.EnumType.WeaponType.Katana);
                Assert.IsTrue(equipment.CanToggleMainWeapon());
                var binding = model.GetComponentInChildren<WeaponSocketBinding>(true);
                var constraint = binding.Constraint;
                equipment.SetMainWeaponDrawn(true);
                Assert.AreEqual(1f, constraint.GetSource(0).weight);
                equipment.SetMainWeaponDrawn(false);
                Assert.AreEqual(1f, constraint.GetSource(1).weight);
                var serialized = new SerializedObject(equipment);
                var motion = (MotionSetAsset)serialized.FindProperty("_sheatheMotion").objectReferenceValue;
                Assert.IsNotNull(motion);
                Assert.IsEmpty(AllEvents(motion.motionSet));
                var weight = motion.motionSet.curves.Single(t => t.channel == MotionCurveChannel.SheatheWeight);
                var travel = motion.motionSet.curves.Single(t => t.channel == MotionCurveChannel.SheathTravel);
                Assert.AreEqual(0f, weight.Evaluate(0, 0));
                Assert.AreEqual(1f, weight.Evaluate(1, 0));
                Assert.AreEqual(0f, travel.Evaluate(1, 0));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(model);
            }
        }

        [Test]
        public void 일반_무기_기술은_청운_오의의_절선과_섬광을_공유하지_않는다()
        {
            const string root = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/";
            var ultimate = Load<MotionSetAsset>(root + "Cheongun/Cheongun_LightDraw.asset");
            var reserved = AllEvents(ultimate.motionSet).OfType<BeginParticleEvent>()
                .Select(e => e.particlePrefab).ToArray();
            Assert.That(reserved.Length, Is.GreaterThanOrEqualTo(4));
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:MotionSetAsset", new[] { root + "Signature" }))
            {
                var asset = Load<MotionSetAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (!asset.name.Contains(".Art.") && !asset.name.StartsWith("DoubleAxe.") &&
                    asset.name != "Hwarin.Inferno") continue;
                foreach (var cue in AllEvents(asset.motionSet).OfType<BeginParticleEvent>())
                {
                    Assert.IsNotNull(cue.particlePrefab, asset.name);
                    CollectionAssert.DoesNotContain(reserved, cue.particlePrefab, asset.name);
                    count++;
                }
            }
            Assert.That(count, Is.GreaterThan(100));
        }

        [Test]
        public void 발도_일섬의_주검광은_타격이_시작될_때_이미_재생된다()
        {
            var motion = Load<MotionSetAsset>(MotionRoot + "Katana_Iai.asset");
            var events = AllEvents(motion.motionSet).ToArray();
            var hit = events.OfType<BeginCollisionEvent>().Single();
            var cut = events.OfType<BeginParticleEvent>().Single(e => e.replacesWeaponTrail);
            // 풀에서 꺼낸 검광은 다음 입자 갱신부터 보인다.
            Assert.Less(cut.startTime, hit.startTime, "발도 후 복귀 동작에 검광이 뒤늦게 생기면 안 된다.");
        }

        [Test]
        public void 플레이어_모션에는_무기_추적_띠가_없고_오의의_교차광과_낙하_강조는_남는다()
        {
            var roots = new[] { "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player", "Assets/10.Datas/Ability/Player/Raon" };
            var ids = AssetDatabase.FindAssets("t:MotionSetAsset", roots);
            Assert.IsNotEmpty(ids);
            foreach (var guid in ids)
            {
                var asset = Load<MotionSetAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset.motionSet == null) continue;
                foreach (var e in AllEvents(asset.motionSet))
                {
                    Assert.AreNotEqual("BladeSweepEvent", e?.GetType().Name, asset.name);
                    if (e is not BeginParticleEvent { attachToTarget: true, detachAfterSpawn: false } fx ||
                        !fx.particlePrefab || string.IsNullOrEmpty(fx.spawnPointName)) continue;
                    Assert.IsEmpty(fx.particlePrefab.GetComponentsInChildren<TrailRenderer>(true), asset.name);
                }
            }

            var draw = Load<MotionSetAsset>(roots[0] + "/Cheongun/Cheongun_LightDraw.asset");
            CollectionAssert.IsSubsetOf(new[] { "Raon_DrawStar", "Raon_LightWeave", "Raon_Daybreak" },
                AllEvents(draw.motionSet).OfType<BeginParticleEvent>().Select(e => e.particlePrefab.name));
            foreach (string name in new[] { "Lili", "Sera" })
            {
                var motion = Load<MotionSetAsset>(RedesignedMotionRoot + name + "_Ultimate.asset");
                var cues = AllEvents(motion.motionSet).OfType<BeginParticleEvent>()
                    .Where(e => e.replacesWeaponTrail).ToArray();
                Assert.AreEqual(3, cues.Length);
                foreach (var hit in AllEvents(motion.motionSet).OfType<BeginCollisionEvent>())
                    Assert.AreEqual(1, cues.Count(cue => Mathf.Abs(hit.startTime - cue.startTime) < .05f));
            }
        }

        private const string AbilityRoot = "Assets/10.Datas/Ability/Player/Signature/";
        private const string MotionRoot = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/";
        private const string RedesignedMotionRoot = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/";
        private const string DefaultSetPath = "Assets/10.Datas/Ability/Migrated/PlayerDefaultAttackData/AbilitySet_PlayerDefaultAttackData.asset";
        private const string DefaultAbilityPath = "Assets/10.Datas/Ability/Migrated/PlayerDefaultAttackData/GA_PlayerDefaultAttackData_Ultimate.asset";
        private static readonly string[] Characters =
            { "Raon", "Arin", "Hwarin", "Reine", "Lian", "SeolA", "Sera", "Lili", "YeonHoa", "Myomyo", "Yura", "MyoRyeong" };
        private static readonly string[] Weapons =
            { "Katana", "Bow", "Spear", "DoubleAxe", "DualBlade", "Staff", "GreatSword", "Whip", "SwordShield" };

        [TestCase("Cheongun", "Katana", 2, 1565.5f, 400f)]
        [TestCase("Raon", "Katana", 2, 1565.5f, 400f)]
        [TestCase("Arin", "Katana", 2, 1565.5f, 400f)]
        [TestCase("Eunseol", "Bow", 1, 583.8f, 25f)]
        [TestCase("SeolA", "Bow", 1, 583.8f, 25f)]
        [TestCase("Woryeong", "DualBlade", 12, 420f, 263f)]
        [TestCase("Yura", "DualBlade", 12, 420f, 263f)]
        [TestCase("Geumhwi", "SwordShield", 1, 520f, 95f)]
        [TestCase("MyoRyeong", "SwordShield", 1, 520f, 95f)]
        [TestCase("Seolhwa", "GreatSword", 3, 1833f, 82f)]
        [TestCase("Lili", "GreatSword", 3, 1833f, 82f)]
        [TestCase("Danhong", "Spear", 5, 423f, 122f)]
        [TestCase("Reine", "Spear", 5, 423f, 122f)]
        [TestCase("Bom", "Staff", 8, 1349.9775f, 170.001f)]
        [TestCase("Myomyo", "Staff", 8, 1349.9775f, 170.001f)]
        public void 출전_오의는_전용_페이즈를_정해진_횟수만큼_발동한다(string member, string weapon, int hits, float damage, float stagger)
        {
            var ability = Definition(member).abilitySet.GetPlayerAbility(PlayerSkillSlot.Ultimate);
            Assert.That(ability.abilityId, Is.EqualTo("Player." + weapon + ".FinalArt"));
            var payload = (UPlayGroundMotionAbilityPayloadSO)ability.variants.Single().executionPayload;
            var phases = payload.attackInfo.baseInfo.hitPhases;
            var motion = LiveMotion(member).motionSet;
            AssertTimeline(motion.motions, motion.globalEvents, motion.TotalDuration, member);
            Assert.AreEqual(1, motion.globalEvents.OfType<UltimateFaceStripMotionEvent>().Count());
            Assert.NotNull(Definition(member).ultimateFaceSprite);
            var events = AllEvents(motion).ToArray();
            if (weapon is "GreatSword" or "SwordShield" or "DualBlade" or "Staff")
            {
                var camera = events.OfType<CameraSnapshotSequenceEvent>().Single();
                Assert.IsTrue(camera.followMotionTime);
                Assert.AreEqual(motion.motions[0].ClipStartTime, camera.sourceOffset, .001f);
            }
            int[] counts = new int[phases.Count];
            foreach (var evt in events.OfType<BeginCollisionEvent>())
            {
                Assert.AreEqual(CollisionEvaluationType.OnceOnBegin, evt.explicitShape.evaluation);
                counts[evt.hitPhaseIndex]++;
            }
            foreach (var shot in events.OfType<SpawnProjectileEvent>())
            {
                Assert.That(weapon, Is.EqualTo("Bow"));
                Assert.IsTrue(shot.projectTargetToGround);
                Assert.AreSame(shot.projectileDefinition, phases[shot.hitPhaseIndex].projectileDefinition);
                Assert.AreSame(Projectile("Projectile_SeolA_Dive"), shot.projectileDefinition);
                Assert.IsInstanceOf<SingleShotPattern>(shot.spawnPattern);
                Assert.IsInstanceOf<ArcProjectileMotion>(shot.projectileDefinition.motion);
                Assert.IsTrue(shot.projectileDefinition.ignoreFlightContacts);
                var impact = shot.projectileDefinition.GetBehavior<DetonateProjectileBehavior>();
                Assert.IsTrue(impact.onExpire);
                Assert.IsFalse(impact.onHit);
                Assert.AreEqual(4f, impact.radius);
                counts[shot.hitPhaseIndex]++;
            }
            if (weapon == "Staff")
                Assert.That(events.OfType<WeaponTechniqueEvent>().Single(e => e.technique == WeaponTechniqueEvent.Kind.Rain).ratio,
                    Is.EqualTo(.3f));
            Assert.That(counts, Has.All.GreaterThan(0));
            Assert.AreEqual(hits, counts.Sum());
            Assert.AreEqual(damage, counts.Select((n, i) => n * phases[i].damage).Sum(), .005f);
            Assert.AreEqual(stagger, counts.Select((n, i) => n * phases[i].breakDamage).Sum(), .005f);
        }

        [Test]
        public void 정규12명은_자기정의와_실제모델의_일반형궁극기와_컷인으로_연결된다()
        {
            foreach (string name in Characters)
            {
                PlayerCharacterDefinitionSO definition = Definition(name);
                var model = Load<GameObject>(PlayerModelAssets.PathFor(name));
                Assert.That(model.GetComponent<CharacterModelData>()?.Definition, Is.SameAs(definition), name);
                var animator = model.GetComponentInChildren<PlayerActorAnimator>(true);
                Assert.That(animator, Is.Not.Null, name);
                var ability = definition.abilitySet.GetPlayerAbility(PlayerSkillSlot.Ultimate);
                Assert.That(ability, Is.Not.Null, name);
                var payload = ability.variants.Single().executionPayload;
                if (name == "Hwarin")
                {
                    AssertSolar(name);
                    continue;
                }
                Assert.That(payload, Is.TypeOf<UPlayGroundMotionAbilityPayloadSO>(), name);
                var attack = ((UPlayGroundMotionAbilityPayloadSO)payload).attackInfo;
                MotionSetAsset motion = animator.PlayerMotionSet.GetAbilityMotionAsset(definition.defaultWeaponType, attack.motionKey);
                Assert.That(motion, Is.Not.Null, name);

                string expected = name switch
                {
                    "Raon" or "Arin" => RedesignedMotionRoot + name + "_LightDraw.asset",
                    "SeolA" => MotionRoot + "Bow_FinalArt.asset",
                    "Yura" => MotionRoot + "DualBlade_FinalArt.asset",
                    _ => RedesignedMotionRoot + name + "_Ultimate.asset"
                };
                Assert.That(AssetDatabase.GetAssetPath(motion), Is.EqualTo(expected), name);
                Assert.That(motion.motionSet.globalEvents.OfType<UltimateFaceStripMotionEvent>().Count(), Is.EqualTo(1), name);
                Assert.That(definition.ultimateFaceSprite, Is.Not.Null, name + " 얼굴 Sprite 누락");
            }
        }

        [Test]
        public void 같은무기라도_명단_밖의_오의와_모션과_컷인은_분리한다()
        {
            foreach (string[] pair in new[] { new[] { "Sera", "Lili" }, new[] { "YeonHoa", "Myomyo" } })
            {
                PlayerCharacterDefinitionSO first = Definition(pair[0]), second = Definition(pair[1]);
                Assert.That(first.abilitySet.GetPlayerAbility(PlayerSkillSlot.Ultimate),
                    Is.Not.SameAs(second.abilitySet.GetPlayerAbility(PlayerSkillSlot.Ultimate)), string.Join("/", pair));
                Assert.That(LiveMotion(pair[0]), Is.Not.SameAs(LiveMotion(pair[1])));
                Assert.That(first.ultimateFaceSprite, Is.Not.Null);
                Assert.That(second.ultimateFaceSprite, Is.Not.Null);
                Assert.That(second.ultimateFaceSprite, Is.Not.SameAs(first.ultimateFaceSprite));
            }
        }

        [Test]
        public void 기존궁극기9개의_GUID와_새모션11개의_독립성을_보존한다()
        {
            foreach (string weapon in Weapons)
            {
                string path = weapon == "Spear" ? DefaultAbilityPath : SourceAbilityPath(weapon);
                AssertBaselineHash(path + ".meta");
            }
            MotionSetAsset[] motions = AssetDatabase.FindAssets("t:MotionSetAsset", new[] { MotionRoot.TrimEnd('/') })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith("_Signature.asset", StringComparison.Ordinal))
                .Select(Load<MotionSetAsset>).ToArray();
            Assert.That(motions, Has.Length.EqualTo(11));
            Assert.That(motions.Select(AssetDatabase.GetAssetPath).Select(AssetDatabase.AssetPathToGUID).Distinct().Count(), Is.EqualTo(11));
            foreach (MotionSetAsset motion in motions)
                Assert.That(motion.motionSet.motions.All(m => m.motionClip != null && m.Duration > 0f), Is.True, motion.name);
        }

        [Test]
        public void 창_분리는_공유Default와_지팡이기반과_공통모션을_변경하지않는다()
        {
            var original = Load<AbilitySetSO>(DefaultSetPath);
            var derived = Load<AbilitySetSO>(AbilityRoot + "AbilitySet_PlayerSpear.asset");
            Assert.That(derived.baseSet, Is.SameAs(original));
            var thrust = Load<AbilitySetSO>(AbilityRoot + "AbilitySet_SpearArts.asset");
            Assert.That(thrust.baseSet, Is.SameAs(derived));
            foreach (string member in new[] { "Reine", "Danhong" })
            {
                Assert.That(Definition(member).abilitySet, Is.SameAs(thrust));
                Assert.That(thrust.GetPlayerAbility(PlayerSkillSlot.Ultimate),
                    Is.SameAs(Load<GameplayAbilitySO>(AbilityRoot + "GA_Spear_FinalArt.asset")));
            }
            Assert.That(derived.GetPlayerAbility(PlayerSkillSlot.Ultimate), Is.Not.SameAs(original.GetPlayerAbility(PlayerSkillSlot.Ultimate)));
            Assert.That(Load<AbilitySetSO>("Assets/10.Datas/Ability/Player/Staff/AbilitySet_PlayerStaff.asset").baseSet, Is.SameAs(original));
            const string commonPath = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Humanoid_Player_CommonAnimationSet.asset";
            var common = Load<ActorAnimationMotionSet>(commonPath);
            Assert.That(common.attackAbilitySet, Is.SameAs(original));
            Assert.That(AssetDatabase.GetAssetPath(common.GetAbilityMotionAsset(new MotionKey("Default.Ultimate"))),
                Is.EqualTo("Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Hwarin/DoubleAxe/DoubleAxe_Skill_WhirlWind.asset"));
            AssertBaselineHash(DefaultSetPath);
            AssertBaselineHash(DefaultAbilityPath);
            AssertBaselineHash(commonPath);
        }

        [Test]
        public void 창_진입과_급강하_다섯타의_합계는_대검기준을_유지한다()
        {
            var original = Load<UPlayGroundMotionAbilityPayloadSO>(AbilityRoot + "SourcePayload_Spear.asset");
            Assert.That(original.attackInfo.baseInfo.hitPhases, Is.Empty, "기존 Default 궁극기의 빈 페이즈를 보존해야 합니다.");
            var reference = Load<UPlayGroundMotionAbilityPayloadSO>(AbilityRoot + "SourcePayload_GreatSword.asset");
            var spear = Payload("Spear");
            var phases = spear.attackInfo.baseInfo.hitPhases;
            Assert.That(phases, Has.Count.EqualTo(5));
            Assert.That(phases.Sum(phase => phase.damage), Is.EqualTo(141f).Within(.001f));
            Assert.That(phases.All(phase => phase.projectileDefinition == null), Is.True);
            AssertVector(Totals(spear.attackInfo.baseInfo.hitPhases), Totals(reference.attackInfo.baseInfo.hitPhases), "Spear");
            Assert.That(spear.attackInfo.motionKey, Is.EqualTo(new MotionKey("Spear.Ultimate")));
        }

        [Test]
        public void 보존한_화살비원본과_토네이도는_지면장판의_최대틱수와_사망회수를_가진다()
        {
            foreach (var expected in new[]
            {
                (weapon: "Bow", file: "Projectile_BowSignatureRain", ticks: 6, radius: 4f, interval: .3f, delay: .6f, lifetime: 2.4f),
                (weapon: "DualBlade", file: "Projectile_DualBladeSignatureTornado", ticks: 12, radius: 3.5f, interval: .25f, delay: 0f, lifetime: 3f)
            })
            {
                var definition = Projectile(expected.file);
                Assert.That(definition.motion, Is.TypeOf<StationaryProjectileMotion>(), expected.weapon);
                Assert.That(((StationaryProjectileMotion)definition.motion).attachToGround, Is.True);
                Assert.That(((StationaryProjectileMotion)definition.motion).groundLayers.value, Is.EqualTo((1 << 0) | (1 << 3)), "적 캡슐을 지면으로 다시 선택하면 안 된다");
                AreaTickProjectileBehavior tick = definition.GetBehavior<AreaTickProjectileBehavior>();
                Assert.That(tick, Is.Not.Null);
                Assert.That(tick.maxHitsPerTarget, Is.EqualTo(expected.ticks));
                Assert.That(tick.radius, Is.EqualTo(expected.radius).Within(.001f));
                Assert.That(tick.interval, Is.EqualTo(expected.interval).Within(.001f));
                Assert.That(tick.activationDelay, Is.EqualTo(expected.delay).Within(.001f));
                Assert.That(definition.lifetime, Is.EqualTo(expected.lifetime).Within(.001f));
                Assert.That(definition.returnOnOwnerDeath, Is.True);
                Assert.That(definition.inheritOwnerTimeScale, Is.False);
                Assert.That(definition.destroyOnHit, Is.False);
                Assert.That(definition.visualPrefab, Is.Not.Null);
            }
        }

        [Test]
        public void 보관한_창과_방패_투사체는_지정시간에_한번폭발한다()
        {
            foreach (var expected in new[] { (weapon: "Spear", duration: .3f, distance: 8f), (weapon: "SwordShield", duration: .9f, distance: 6f) })
            {
                var definition = Projectile("Projectile_" + expected.weapon + "SignatureFall");
                Assert.That(definition.motion, Is.TypeOf<ArcProjectileMotion>());
                var arc = (ArcProjectileMotion)definition.motion;
                Assert.That(arc.flightTimeMode, Is.EqualTo(ProjectileArcFlightTimeMode.Fixed));
                Assert.That(arc.fixedFlightTime, Is.EqualTo(expected.duration).Within(.001f));
                Assert.That(definition.ignoreFlightContacts, Is.True);
                Assert.That(definition.returnOnOwnerDeath, Is.True);
                var detonate = definition.GetBehavior<DetonateProjectileBehavior>();
                Assert.That(detonate, Is.Not.Null);
                Assert.That(detonate.onHit, Is.False);
                Assert.That(detonate.onExpire, Is.True);
                if (expected.weapon == "Spear") continue;
                Assert.That(definition.landingTelegraphPrefab, Is.Not.Null);
                var spawn = AllEvents(Motion("SwordShield").motionSet).OfType<SpawnProjectileEvent>().Single();
                Assert.That(spawn.projectileDefinition, Is.SameAs(definition));
                Assert.That(spawn.projectTargetToGround, Is.True);
                Assert.That(spawn.playerTargetFallbackDistance, Is.EqualTo(expected.distance));
                Assert.That(spawn.targetMode, Is.EqualTo(ProjectileTargetMode.TargetPosition));
            }
        }

        [Test]
        public void 이식_범위_밖은_실제타격횟수와_장판틱을합산하면_기준수치를_보존한다()
        {
            foreach (string character in new[] { "Lian", "Sera", "YeonHoa" })
            {
                var definition = Definition(character);
                string weapon = definition.defaultWeaponType.ToString();
                var payload = (UPlayGroundMotionAbilityPayloadSO)definition.abilitySet.GetPlayerAbility(PlayerSkillSlot.Ultimate).variants.Single().executionPayload;
                MotionEventBase[] events = AllEvents(LiveMotion(character).motionSet).ToArray();
                var source = Load<UPlayGroundMotionAbilityPayloadSO>(AbilityRoot + "SourcePayload_" + (weapon == "Spear" ? "GreatSword" : weapon) + ".asset");
                var counts = new int[payload.attackInfo.baseInfo.hitPhases.Count];
                foreach (BeginCollisionEvent collision in events.OfType<BeginCollisionEvent>()) counts[collision.hitPhaseIndex]++;
                foreach (SpawnProjectileEvent spawn in events.OfType<SpawnProjectileEvent>())
                    counts[spawn.hitPhaseIndex] += spawn.projectileDefinition.GetBehavior<AreaTickProjectileBehavior>()?.maxHitsPerTarget ?? 1;
                Vector3 actual = Vector3.zero;
                for (int i = 0; i < counts.Length; i++)
                {
                    Assert.That(counts[i], Is.GreaterThan(0), weapon + " 실행되지 않는 페이즈 " + i);
                    HitPhaseData phase = payload.attackInfo.baseInfo.hitPhases[i];
                    actual += new Vector3(phase.damage, phase.poiseDamage, phase.breakDamage) * counts[i];
                }
                AssertVector(actual, Totals(source.attackInfo.baseInfo.hitPhases), weapon);
            }
        }

        [Test]
        public void 방패없는_궁극기동안은_반격을막고_피해감소를_한번적용한다()
        {
            var set = Definition("MyoRyeong").abilitySet;
            var ultimate = set.GetPlayerAbility(PlayerSkillSlot.Ultimate);
            GameplayTag absent = GameplayTagRegistry.GetRequired("State.Combat.SignatureShieldAbsent");
            Assert.That(ultimate.activation.executionGrantedTagIds.Count(tag => tag == absent), Is.EqualTo(1));
            foreach (var slot in new[] { PlayerCombatAbilitySlot.CounterAttack, PlayerCombatAbilitySlot.ParryCounterAttack })
                Assert.That(set.GetCombatAbility(slot).activation.blockedTagIds, Does.Contain(absent), slot.ToString());
            var effect = ultimate.variants.Single().ownerEffects.Single(value => value.effectId == "Effect.SwordShield.SignatureProtection");
            var reduction = effect.modifiers.Single(modifier => modifier.attributeId == Attributes.Combat.DamageTakenMultiplier.Value);
            Assert.That(reduction.modifierType, Is.EqualTo(ModifierType.Multiply));
            Assert.That(reduction.value, Is.EqualTo(.5f));
            Assert.That(effect.durationType, Is.EqualTo(GameplayEffectDurationType.Duration));
            Assert.That(effect.durationSeconds, Is.EqualTo(55f / 30f).Within(.001f));
        }

        [Test]
        public void 거대검은_본타시각에_지면에닿고_채찍은_몸과무기의_재생길이를_맞춘다()
        {
            foreach (string character in new[] { "Sera", "Lili" })
            {
                MotionSet greatSword = LiveMotion(character).motionSet;
                var prop = AllEvents(greatSword).OfType<TimedPropEvent>().Single();
                var collision = AllEvents(greatSword).OfType<BeginCollisionEvent>().Single(value => value.hitPhaseIndex == 0);
                float time = Mathf.InverseLerp(EventStart(greatSword, prop), EventStart(greatSword, prop) + prop.endTime - prop.startTime, EventStart(greatSword, collision));
                Assert.That(prop.positionProgress.Evaluate(time), Is.EqualTo(1f).Within(.001f));
                Assert.That(prop.endOffset.y, Is.EqualTo(0f));
                Assert.That(prop.endOffset.z, Is.EqualTo(7f));
                Assert.That(prop.dissolveAmount, Is.Not.Null);
                Assert.That(prop.dissolveAmount.Evaluate(0), Is.EqualTo(1).Within(.001f));
                Assert.That(prop.dissolveAmount.Evaluate(time), Is.EqualTo(0).Within(.001f));
                Assert.That(prop.dissolveAmount.Evaluate(1), Is.EqualTo(1).Within(.001f));
                var material = prop.prefab.GetComponentInChildren<Renderer>().sharedMaterial;
                Assert.That(material.HasProperty(prop.dissolveProperty), Is.True);
                Assert.That(material.GetColor("_EdgeColor").maxColorComponent, Is.GreaterThan(1f));
            }
            var weaponSet = Load<ActorAnimationMotionSet>("Assets/10.Datas/Actor/Animation/WeaponMotion/Whip/WhipMotionSet.asset");
            var weaponMotion = weaponSet.GetAbilityMotionAsset(new MotionKey("Whip.Ultimate"));
            Assert.That(weaponMotion, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(weaponMotion), Is.EqualTo(RedesignedMotionRoot + "Lian_Weapon_Ultimate.asset"));
            Assert.That(LiveMotion("Lian").motionSet.TotalDuration,
                Is.EqualTo(weaponMotion.motionSet.TotalDuration).Within(.001f));
        }

        [Test]
        public void 새궁극기12개는_독립된모션과_유효한전체타임라인을_가진다()
        {
            var assets = Characters.Select(LiveMotion).ToArray();
            Assert.That(assets.Distinct().Count(), Is.EqualTo(Characters.Length));
            Assert.That(assets.Select(AssetDatabase.GetAssetPath).Select(AssetDatabase.AssetPathToGUID).Distinct().Count(), Is.EqualTo(Characters.Length));
            foreach (MotionSetAsset asset in assets.Append(Load<MotionSetAsset>(RedesignedMotionRoot + "Lian_Weapon_Ultimate.asset")))
            {
                MotionSet set = asset.motionSet;
                AssertFinite(set.TotalDuration, asset.name);
                Assert.That(set.TotalDuration, Is.GreaterThan(0f), asset.name);
                AssertTimeline(set.motions, set.globalEvents, set.TotalDuration, asset.name);
                foreach (MotionLayer layer in set.layers)
                {
                    Assert.That(layer, Is.Not.Null, asset.name);
                    AssertTimeline(layer.motions, layer.globalEvents, set.TotalDuration, asset.name + "/" + layer.layerName);
                }
            }
        }

        [Test]
        public void 보관한_활_궁극기는_지면에_멈춘_뒤_폭발할때만_범위피해를_준다()
        {
            var ability = Load<GameplayAbilitySO>(SourceAbilityPath("Bow"));
            var payload = (UPlayGroundMotionAbilityPayloadSO)ability.variants.Single().executionPayload;
            var phase = payload.attackInfo.baseInfo.hitPhases.Single();
            var spawn = AllEvents(Load<MotionSetAsset>(RedesignedMotionRoot + "SeolA_Ultimate.asset").motionSet).OfType<SpawnProjectileEvent>().Single();
            var definition = Projectile("Projectile_SeolA_Dive");
            Assert.That(spawn.projectileDefinition, Is.SameAs(definition));
            Assert.That(phase.projectileDefinition, Is.SameAs(definition));
            Assert.That(spawn.spawnPattern, Is.TypeOf<SingleShotPattern>());
            Assert.That(spawn.projectTargetToGround, Is.True);
            Assert.That(spawn.targetMode, Is.EqualTo(ProjectileTargetMode.TargetPosition));
            Assert.That(definition.motion, Is.TypeOf<ArcProjectileMotion>());
            var arc = (ArcProjectileMotion)definition.motion;
            Assert.That(arc.flightTimeMode, Is.EqualTo(ProjectileArcFlightTimeMode.Fixed));
            Assert.That(arc.arcHeight, Is.Zero);
            Assert.That(definition.lifetime, Is.GreaterThan(arc.fixedFlightTime));
            // 화살이 박힌 뒤 마지막 0.1초 동안 착탄점에 머물고 만료 시 폭발한다.
            Assert.That(arc.progressCurve.Evaluate(.5f), Is.InRange(0.01f, .99f));
            Assert.That(arc.progressCurve.Evaluate(1f - .1f / arc.fixedFlightTime), Is.EqualTo(1f).Within(.001f));
            Assert.That(arc.progressCurve.Evaluate(1f), Is.EqualTo(1f).Within(.001f));
            Assert.That(definition.ignoreFlightContacts, Is.True);
            Assert.That(definition.behaviors.Single(), Is.TypeOf<DetonateProjectileBehavior>());
            var impact = definition.GetBehavior<DetonateProjectileBehavior>();
            Assert.That(impact.onHit, Is.False);
            Assert.That(impact.onExpire, Is.True);
            Assert.That(impact.radius, Is.EqualTo(4f));
            Assert.That(definition.detonationEffectKey, Is.Not.Empty);
        }

        [Test]
        public void 새궁극기는_원본의_타격페이즈별횟수와_지정한_투사체정의를_사용한다()
        {
            var rain = Projectile("Projectile_BowSignatureRain");
            var dive = Projectile("Projectile_SeolA_Dive");
            foreach (string character in Characters)
            {
                string weapon = Definition(character).defaultWeaponType.ToString();
                MotionSet source = Motion(character == "Raon" ? "Katana_Raon" : weapon).motionSet;
                MotionEventBase[] before = AllEvents(source).ToArray();
                MotionEventBase[] after = AllEvents(LiveMotion(character).motionSet).ToArray();
                if (character == "Hwarin")
                {
                    AssertSolar(character);
                    continue;
                }
                if (character is "SeolA" or "MyoRyeong" or "Yura")
                {
                    Assert.AreEqual(character == "SeolA" ? 1 : 0, after.OfType<SpawnProjectileEvent>().Count());
                    Assert.AreEqual(character == "Yura" ? 12 : character == "MyoRyeong" ? 1 : 0,
                        after.OfType<BeginCollisionEvent>().Count());
                    continue;
                }
                if (character == "Reine")
                {
                    Assert.That(after.OfType<SpawnProjectileEvent>(), Is.Empty);
                    Assert.That(after.OfType<WeaponSlotVisibilityEvent>(), Is.Empty);
                    var set = LiveMotion(character).motionSet;
                    var hits = after.OfType<BeginCollisionEvent>().OrderBy(e => EventStart(set, e)).ToArray();
                    CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, hits.Select(e => e.hitPhaseIndex));
                    CollectionAssert.AreEqual(new[] { 26, 129, 136, 143, 154 },
                        hits.Select(e => Mathf.RoundToInt(EventStart(set, e) * 30f)));
                    var clip = set.motions.Single().motionClip;
                    Assert.That(clip, Is.Not.Null);
                    Assert.That(clip.humanMotion, Is.True);
                    Assert.That(AssetDatabase.GetAssetPath(clip), Does.EndWith("/Reine_Breaker.fbx"));
                    continue;
                }
                CollectionAssert.AreEquivalent(before.OfType<BeginCollisionEvent>().Select(e => e.hitPhaseIndex),
                    after.OfType<BeginCollisionEvent>().Select(e => e.hitPhaseIndex), character + " 충돌 페이즈/횟수");
                CollectionAssert.AreEquivalent(before.OfType<SpawnProjectileEvent>().Select(e =>
                        (e.hitPhaseIndex, e.projectileDefinition == rain ? dive : e.projectileDefinition)),
                    after.OfType<SpawnProjectileEvent>().Select(e => (e.hitPhaseIndex, e.projectileDefinition)), character + " 투사체 페이즈/횟수/정의");
            }
        }

        [Test]
        public void 캔슬은_마지막타격또는발사후에열리고_중력구간은_겹치지않는다()
        {
            foreach (string character in Characters)
            {
                MotionSet set = LiveMotion(character).motionSet;
                MotionEventBase[] events = AllEvents(set).ToArray();
                var impacts = events.Where(e => e is BeginCollisionEvent || e is SpawnProjectileEvent).ToArray();
                Assert.That(impacts, Is.Not.Empty, character);
                float lastImpact = impacts.Max(e => EventStart(set, e));
                var cancels = events.OfType<CancelWindowEvent>().ToArray();
                Assert.That(cancels, Is.Not.Empty, character);
                foreach (var cancel in cancels)
                    Assert.That(EventStart(set, cancel), Is.GreaterThanOrEqualTo(lastImpact - .001f), character + " 타격 전 캔슬");
                var gravity = events.OfType<AttackGravityEvent>().OrderBy(e => EventStart(set, e)).ToArray();
                for (int i = 1; i < gravity.Length; i++)
                {
                    float previousEnd = EventStart(set, gravity[i - 1]) + gravity[i - 1].endTime - gravity[i - 1].startTime;
                    Assert.That(EventStart(set, gravity[i]), Is.GreaterThanOrEqualTo(previousEnd - .001f), character + " 중력 구간 중첩");
                }
            }
        }

        [TestCase("Hwarin"), TestCase("Yawol")]
        public void 낙일은_오의_잠금과_네번의_회전_한번의_충격을_보존한다(string member) => AssertSolar(member);

        private static void AssertSolar(string member)
        {
            var def = Definition(member);
            var ability = def.abilitySet.GetPlayerAbility(PlayerSkillSlot.Ultimate);
            Assert.AreEqual("Player.DoubleAxe.Ultimate", ability.abilityId);
            var payload = (global::UPlayGround.Gameplay.Ability.UPlayGroundUltimateAbilityPayloadSO)
                ability.variants.Single().executionPayload;
            Assert.IsTrue(payload.sequence.AllowsCaster(def.characterType));
            Assert.AreEqual(member == "Hwarin", payload.sequence.UseStage(def.characterType));
            var model = Load<GameObject>(PlayerModelAssets.PathFor(member));
            Assert.IsTrue(model.GetComponent<CharacterModelData>().TryGetSocket(global::UPlayGround.Data.EnumType.ActorSocketType.Weapon, out var socket));
            Assert.NotNull(socket.GetComponentInChildren<MeshRenderer>(true));
            Assert.IsTrue(payload.sequence.lockSettings.ignoreCasterDamage);
            Assert.IsTrue(payload.sequence.lockSettings.lockPlayerInput);
            Assert.IsNotNull(def.ultimateFaceSprite);
            var motion = LiveMotion(member).motionSet;
            Assert.IsTrue(AllEvents(motion).OfType<CameraSnapshotSequenceEvent>().Any());
            CollectionAssert.AreEqual(new[] {0, 1, 2, 3, 4}, AllEvents(motion).OfType<BeginCollisionEvent>()
                .OrderBy(e => EventStart(motion, e)).Select(e => e.hitPhaseIndex));
            CollectionAssert.AreEqual(new[] {7f, 7f, 8f, 9f, 118f}, payload.attackInfo.baseInfo.hitPhases.Select(p => p.damage));
        }

        [TestCase("Woryeong")]
        [TestCase("Seolhwa")]
        [TestCase("Danhong")]
        [TestCase("Cheongun")]
        [TestCase("Geumhwi")]
        [TestCase("Hwarin")]
        [TestCase("Eunseol")]
        [TestCase("Bom")]
        [TestCase("Yawol")]
        [TestCase("Mukhwa")]
        public void 실제_출전_무기의_타격별_접점과_발사음이_연결된다(string character)
        {
            var def = Definition(character);
            var model = Load<GameObject>(PlayerModelAssets.PathFor(character));
            var animator = model.GetComponentInChildren<PlayerActorAnimator>(true);
            var sounds = Load<Data.Sound.SoundDatabaseSO>("Assets/10.Datas/Sound/SoundDatabase.asset");
            var keys = new HashSet<string>(sounds.Entries.Where(e => e && e.clip).Select(e => e.key));
            int checkedPhases = 0;
            foreach (var ability in def.abilitySet.EnumerateAll())
            foreach (var variant in ability.variants)
            {
                if (variant.executionPayload is not UPlayGroundMotionAbilityPayloadSO payload) continue;
                var attack = payload.attackInfo;
                var phases = attack?.baseInfo?.hitPhases;
                if (phases == null || phases.Count == 0) continue;
                if (!phases.Any(p => p.contactFeedback != null)
                    && !AssetDatabase.GetAssetPath(ability).StartsWith(AbilityRoot)) continue;
                var motion = animator.PlayerMotionSet.GetAbilityMotionAsset(def.defaultWeaponType, attack.motionKey);
                Assert.IsNotNull(motion, ability.name);
                foreach (var e in AllEvents(motion.motionSet))
                {
                    Assert.IsNotNull(e, motion.name);
                    if (e is BeginCollisionEvent collision)
                        Assert.That(collision.hitPhaseIndex, Is.InRange(0, phases.Count - 1), motion.name);
                    if (e is PlaySoundEvent audio && audio.soundKey?.StartsWith("Contact_") == true)
                        Assert.IsTrue(keys.Contains(audio.soundKey), motion.name + " " + audio.soundKey);
                }
                foreach (var phase in phases)
                {
                    var contact = phase.contactFeedback;
                    Assert.IsNotNull(contact, ability.name);
                    Assert.AreNotEqual(PlayerImpactRole.Default, phase.impactRole, ability.name);
                    Assert.IsTrue(contact.particles && contact.particles.TryGetComponent<ParticleSystem>(out _), ability.name);
                    Assert.IsTrue(keys.Contains(contact.sound), contact.sound);
                    Assert.Greater(contact.particleScale, 0f);
                    if (contact.accentVolume > 0f)
                    {
                        Assert.IsTrue(keys.Contains(contact.accentSound), contact.accentSound);
                        Assert.AreNotEqual(contact.sound, contact.accentSound);
                    }
                    if (!string.IsNullOrEmpty(contact.haftSound)) Assert.IsTrue(keys.Contains(contact.haftSound));
                    if (contact.risingSounds != null)
                        foreach (var key in contact.risingSounds) Assert.IsTrue(keys.Contains(key), key);
                    checkedPhases++;
                }
            }
            Assert.Greater(checkedPhases, 0, character);
            TestContext.WriteLine($"{character} 접촉 효과 {checkedPhases}단계 확인");
        }

        [TestCase("DualBlade_Move_Flurry0", 0, PlayerImpactRole.Flurry, 0.01f)]
        [TestCase("DualBlade_Move_Flurry0", 1, PlayerImpactRole.Flurry, 0.01f)]
        [TestCase("DualBlade_Move_Cross3", 0, PlayerImpactRole.Heavy, 0.09f)]
        [TestCase("Bow_Move_Light0", 0, PlayerImpactRole.Light, 0f)]
        [TestCase("GreatSword_Move_Release1", 0, PlayerImpactRole.Heavy, 0.09f)]
        [TestCase("GreatSword_Move_Release2", 0, PlayerImpactRole.Heavy, 0.12f)]
        [TestCase("GreatSword_Move_Release3", 0, PlayerImpactRole.Heavy, 0.15f)]
        [TestCase("Katana_Move_Release2", 0, PlayerImpactRole.Heavy, 0.13f)]
        [TestCase("SwordShield_Move_Release2", 0, PlayerImpactRole.Heavy, 0.099f)]
        [TestCase("Spear_Move_Heavy0", 0, PlayerImpactRole.Heavy, 0.10f)]
        [TestCase("Axe_DoubleAxe.Release.02", 0, PlayerImpactRole.Heavy, 0.11f)]
        public void 지연_복사에서도_타격_단계와_정지값을_보존한다(string id, int index, PlayerImpactRole role, float seconds)
        {
            var policy = Load<PlayerExecutionPolicySO>("Assets/10.Datas/Combat/Policy/PlayerExecutionPolicy.asset");
            var ga = Load<GameplayAbilitySO>(AbilityRoot + "GA_" + id + ".asset");
            var payload = (UPlayGroundMotionAbilityPayloadSO)ga.variants.Single().executionPayload;
            var attack = new AttackData { spentCells = 2 };
            PlayerAttackController.ApplyHitPhase(attack, payload.attackInfo.baseInfo.hitPhases[index], index);
            var copy = PlayerAttackController.Copy(attack);
            var hit = HitRequest.FromAttackData(copy);
            Assert.AreEqual(role, hit.ImpactRole);
            Assert.AreSame(attack.contactFeedback, hit.ContactFeedback);
            Assert.AreEqual(2, hit.SpentCells);
            var tier = policy.ResolveContact(copy.attackKind, false, hit.ImpactRole, false);
            Assert.AreEqual(seconds, tier.StopDuration(copy.HasExplicitHitStop, copy.HasMotionImpact,
                copy.ResolveReactionData()?.hitStopDuration ?? 0f), 0.0001f);
            if (role == PlayerImpactRole.Flurry)
            {
                Assert.IsTrue(tier.skipCamera);
                Assert.AreEqual("Contact_Flurry2", hit.ContactFeedback.SoundAt(hit.SpentCells, false));
            }
        }

        [TestCase("GreatSword_Move_Release1")]
        [TestCase("GreatSword_Move_Release2")]
        [TestCase("GreatSword_Move_Release3")]
        [TestCase("GreatSword_Fracture")]
        [TestCase("GreatSword_Ruin")]
        [TestCase("Spear_Move_Sweep3")]
        public void 직격과_이어지는_범위만_대상_목록을_공유한다(string id)
        {
            var ga = Load<GameplayAbilitySO>(AbilityRoot + "GA_" + id + ".asset");
            var attack = ((UPlayGroundMotionAbilityPayloadSO)ga.variants.Single().executionPayload).attackInfo;
            var phases = attack.baseInfo.hitPhases;
            Assert.That(phases.Count, Is.EqualTo(2));
            Assert.IsFalse(phases[0].continuesPreviousContact);
            Assert.IsTrue(phases[1].continuesPreviousContact);

            var flurry = Load<GameplayAbilitySO>(AbilityRoot + "GA_DualBlade_Move_Flurry0.asset");
            var combo = ((UPlayGroundMotionAbilityPayloadSO)flurry.variants.Single().executionPayload).attackInfo;
            Assert.IsFalse(combo.baseInfo.hitPhases.Any(p => p.continuesPreviousContact));
        }

        [Test]
        public void 채찍의_각_접촉_단계가_무기_모션에_연결된다()
        {
            var set = Load<AbilitySetSO>("Assets/10.Datas/Ability/Migrated/PlayerWhipAttackData/AbilitySet_PlayerWhipAttackData.asset");
            var motions = Load<ActorAnimationMotionSet>(
                "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Humanoid_Player_WhipAnimationSet.asset");
            int count = 0;
            foreach (var ability in set.EnumerateAll())
            foreach (var variant in ability.variants)
            {
                if (variant.executionPayload is not UPlayGroundMotionAbilityPayloadSO payload) continue;
                var attack = payload.attackInfo;
                if (attack.baseInfo?.HasHitPhases != true) continue;
                var motion = motions.GetAbilityMotionAsset(attack.motionKey);
                Assert.IsNotNull(motion, ability.name);
                var phases = attack.baseInfo.hitPhases;
                foreach (var evt in AllEvents(motion.motionSet).OfType<BeginCollisionEvent>())
                    Assert.That(evt.hitPhaseIndex, Is.InRange(0, phases.Count - 1), ability.name);
                foreach (var phase in phases)
                {
                    Assert.AreNotEqual(PlayerImpactRole.Default, phase.impactRole);
                    Assert.IsTrue(phase.contactFeedback && phase.contactFeedback.particles, ability.name);
                    count++;
                }
            }
            Assert.Greater(count, 0);
        }

        private static MotionSetAsset LiveMotion(string character)
        {
            var definition = Definition(character);
            var model = Load<GameObject>(PlayerModelAssets.PathFor(character));
            var animator = model.GetComponentInChildren<PlayerActorAnimator>(true);
            Assert.That(animator, Is.Not.Null, character);
            var payload = (UPlayGroundMotionAbilityPayloadSO)definition.abilitySet.GetPlayerAbility(PlayerSkillSlot.Ultimate).variants.Single().executionPayload;
            var motion = animator.PlayerMotionSet.GetAbilityMotionAsset(definition.defaultWeaponType, payload.attackInfo.motionKey);
            Assert.That(motion, Is.Not.Null, character);
            return motion;
        }

        private static IEnumerable<MotionEventBase> AllEvents(MotionSet set)
            => set.globalEvents.Concat(set.motions.SelectMany(m => m.events))
                .Concat(set.layers.Where(l => l.enabled).SelectMany(l => l.globalEvents.Concat(l.motions.SelectMany(m => m.events))));

        private static float EventStart(MotionSet set, MotionEventBase motionEvent)
        {
            Assert.That(set.TryGetEventGlobalStart(motionEvent, out float start), Is.True);
            return start;
        }

        private static void AssertTimeline(IEnumerable<Motion> motions, IEnumerable<MotionEventBase> events, float duration, string context)
        {
            foreach (Motion motion in motions)
            {
                Assert.That(motion, Is.Not.Null, context);
                Assert.That(motion.motionClip, Is.Not.Null, context);
                AssertFinite(motion.clipStartTime, context);
                AssertFinite(motion.clipEndTime, context);
                AssertFinite(motion.playbackSpeed, context);
                AssertFinite(motion.Duration, context);
                Assert.That(motion.playbackSpeed, Is.GreaterThan(0f), context);
                Assert.That(motion.Duration, Is.GreaterThan(0f), context);
                AssertEvents(motion.events, motion.Duration, context);
            }
            AssertEvents(events, duration, context);
        }

        private static void AssertEvents(IEnumerable<MotionEventBase> events, float duration, string context)
        {
            foreach (MotionEventBase motionEvent in events)
            {
                Assert.That(motionEvent, Is.Not.Null, context + " 이벤트 역직렬화 누락");
                AssertFinite(motionEvent.startTime, context);
                AssertFinite(motionEvent.endTime, context);
                Assert.That(motionEvent.startTime, Is.GreaterThanOrEqualTo(0f), context);
                Assert.That(motionEvent.endTime, Is.GreaterThanOrEqualTo(motionEvent.startTime), context);
                Assert.That(motionEvent.endTime, Is.LessThanOrEqualTo(duration + .001f), context + "/" + motionEvent.GetType().Name);
            }
        }

        private static void AssertFinite(float value, string context)
            => Assert.That(float.IsNaN(value) || float.IsInfinity(value), Is.False, context);

        private static PlayerCharacterDefinitionSO Definition(string character)
            => Load<PlayerCharacterDefinitionSO>("Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_" + character + ".asset");
        private static MotionSetAsset Motion(string weapon) => Load<MotionSetAsset>(MotionRoot + weapon + "_Signature.asset");
        private static ProjectileDefinitionSO Projectile(string file) => Load<ProjectileDefinitionSO>("Assets/10.Datas/Projectile/Signature/" + file + ".asset");
        private static UPlayGroundMotionAbilityPayloadSO Payload(string weapon)
            => (UPlayGroundMotionAbilityPayloadSO)Load<GameplayAbilitySO>(weapon == "Spear" ? AbilityRoot + "GA_PlayerSpear_Ultimate.asset" : SourceAbilityPath(weapon)).variants.Single().executionPayload;
        private static string SourceAbilityPath(string weapon) => weapon == "Staff"
            ? "Assets/10.Datas/Ability/Player/Staff/GA_PlayerStaff_Ultimate.asset"
            : "Assets/10.Datas/Ability/Migrated/Player" + weapon + "AttackData/GA_Player" + weapon + "AttackData_Ultimate.asset";

        private static T Load<T>(string path) where T : UnityEngine.Object
        { T value = AssetDatabase.LoadAssetAtPath<T>(path); Assert.That(value, Is.Not.Null, path); return value; }
        private static Vector3 Totals(IEnumerable<HitPhaseData> phases)
        { Vector3 result = Vector3.zero; foreach (HitPhaseData phase in phases) result += new Vector3(phase.damage, phase.poiseDamage, phase.breakDamage); return result; }
        private static void AssertVector(Vector3 actual, Vector3 expected, string context)
        { Assert.That(Vector3.Distance(actual, expected), Is.LessThan(.01f), context + ": " + actual + " / " + expected); }

        [Serializable] private sealed class Baseline { public Entry[] entries; }
        [Serializable] private sealed class Entry { public string path; public string hash; }
        private static void AssertBaselineHash(string path)
        {
            string json = File.ReadAllText("docs/work-status/weapon-signature/BASELINE_HASHES.json");
            Entry expected = JsonUtility.FromJson<Baseline>("{\"entries\":" + json + "}").entries.Single(value => value.path == path);
            using SHA256 hash = SHA256.Create();
            using FileStream input = File.OpenRead(path);
            string actual = BitConverter.ToString(hash.ComputeHash(input)).Replace("-", "");
            Assert.That(actual, Is.EqualTo(expected.hash).IgnoreCase, path + " 원본 변경");
        }
    }
}
#endif
