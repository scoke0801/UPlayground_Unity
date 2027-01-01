using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;

namespace UPlayGround.Combat.Tests
{
    public sealed class WeaponCueTests
    {
        private const string Cues = "Assets/03.Prefabs/Effects/Signature/WeaponCues";
        private const string Motion = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/";
        private const string Sets = "Assets/10.Datas/Ability/Player/Signature/AbilitySet_";

        [Test]
        public void 수레바퀴_세_회전은_앞으로_서고_내려찍기_전에_사라진다()
        {
            var set = AssetDatabase.LoadAssetAtPath<MotionSetAsset>(Motion + "Axe_Hwarin.Inferno.asset").motionSet;
            var scale = AssetDatabase.LoadAssetAtPath<AbilitySetSO>(Sets + "AxeArts.asset").weaponTrailDurationScale;
            var events = set.motions.SelectMany(m => m.events).ToArray();
            var strikes = events.OfType<BeginCollisionEvent>().OrderBy(e => e.startTime).ToArray();
            var arcs = events.OfType<BeginParticleEvent>().Where(e => e.replacesWeaponTrail).OrderBy(e => e.startTime).ToArray();
            Assert.AreEqual(4, strikes.Length);
            Assert.AreEqual(4, arcs.Length);
            for (int i = 0; i < 3; i++)
            {
                var arc = arcs[i];
                Assert.AreEqual("QuickScarletWheel", arc.particlePrefab.name);
                Assert.IsTrue(arc.useSpawnRotation);
                var normal = Quaternion.Euler(arc.rotationOffset) * Vector3.up;
                // 같은 수직면이라도 법선이 반대면 붉은 선이 도끼와 거꾸로 돈다.
                Assert.Greater(normal.x, .96f);
                Assert.Less(arc.startTime, strikes[i].startTime);
                var layers = arc.particlePrefab.GetComponentsInChildren<ParticleSystem>();
                Assert.IsNotEmpty(layers);
                foreach (var layer in layers)
                {
                    var main = layer.main;
                    Assert.IsFalse(main.loop);
                    float life = (main.startDelay.constantMax + main.startLifetime.constantMax) * scale / main.simulationSpeed;
                    Assert.Less(arc.startTime + life, arcs[i + 1].startTime);
                }
            }
            Assert.AreEqual("FallingAmber", arcs[3].particlePrefab.name);
        }

        [Test]
        public void 쌍아는_각_판정_위치에_상승과_하강만_한번씩_재생한다()
        {
            var set = AssetDatabase.LoadAssetAtPath<MotionSetAsset>(Motion + "Axe_DoubleAxe.TwinFang.asset").motionSet;
            var events = set.motions.SelectMany(m => m.events).Concat(set.globalEvents).ToArray();
            var bites = events.OfType<WeaponTechniqueEvent>().Where(e => e.technique == WeaponTechniqueEvent.Kind.Bite)
                .OrderBy(e => e.startTime).ToArray();
            Assert.AreEqual(2, bites.Length);
            Assert.IsEmpty(events.OfType<BeginParticleEvent>(), "시전자 앞에 효과가 중복된다.");
            for (int i = 0; i < bites.Length; i++)
            {
                var bite = bites[i];
                Assert.AreEqual(i, bite.firstPhase);
                Assert.Positive(bite.radius);
                var fx = bite.landingParticles;
                Assert.IsTrue(fx && fx.GetComponent<ParticleSystem>());
                Assert.AreEqual(i == 0 ? "TwinFangRise" : "TwinFangFall", fx.name);
                Assert.IsFalse(fx.GetComponentsInChildren<ParticleSystem>(true).Any(p => p.main.loop || p.main.playOnAwake));
                Assert.IsTrue(fx.GetComponentsInChildren<ParticleSystemRenderer>()
                    .Any(r => r.renderMode == ParticleSystemRenderMode.Mesh && r.mesh && r.sharedMaterial));
            }
        }

        [Test]
        public void 쌍아는_중립에서_밀리지_않고_입력하면_두번째_타격_전에_멈춘다()
        {
            var set = AssetDatabase.LoadAssetAtPath<MotionSetAsset>(Motion + "Axe_DoubleAxe.TwinFang.asset").motionSet;
            var events = set.motions.SelectMany(m => m.events).OfType<WeaponTechniqueEvent>().ToArray();
            var step = events.Single(e => e.technique == WeaponTechniqueEvent.Kind.Retreat);
            var slam = events.Single(e => e.technique == WeaponTechniqueEvent.Kind.Bite && e.firstPhase == 1);
            Assert.Less(step.startTime + step.duration, slam.startTime);
            Assert.AreEqual(Vector3.zero, step.RetreatVelocity(Vector3.zero, step.duration * .5f));
            Assert.AreEqual(Vector3.zero, step.RetreatVelocity(Vector3.back * .1f, step.duration * .5f));
            Assert.AreEqual(Vector3.zero, step.RetreatVelocity(Vector3.right, step.duration));
            Assert.Greater(step.RetreatVelocity(Vector3.right, step.duration * .5f).x,
                step.RetreatVelocity(Vector3.right, step.duration * .9f).x);
            foreach (int fps in new[] { 30, 60, 120 })
            {
                var displacement = Vector3.zero;
                for (int frame = 0; frame < step.duration * fps; frame++)
                    displacement += step.RetreatVelocity(Vector3.back, frame / (float)fps) / fps;
                Assert.Less(Vector3.Distance(Vector3.back * step.freeTravel, displacement), .03f);
            }
        }

        [Test]
        public void 대검만_모으는_동안_방향을_고정하고_활은_조준_보행을_유지한다()
        {
            var sword = AssetDatabase.LoadAssetAtPath<AbilitySetSO>(Sets + "GreatSwordArts.asset").GetEffectiveCharge();
            var bow = AssetDatabase.LoadAssetAtPath<AbilitySetSO>(Sets + "BowArts.asset").GetEffectiveCharge();
            Assert.IsTrue(sword.holdFacing);
            Assert.IsFalse(bow.holdFacing);
            Assert.Positive(bow.drawWalkSpeed);
        }

        [TestCase("Signature/Staff_Rain")]
        [TestCase("Staff/Bom_Art_Rain")]
        public void 회복은_초마다_한번만_지급하고_종료_후_늘지_않는다(string motion)
        {
            const string root = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/";
            var set = AssetDatabase.LoadAssetAtPath<MotionSetAsset>(root + motion + ".asset").motionSet;
            var rain = set.motions.SelectMany(m => m.events).Concat(set.globalEvents)
                .OfType<WeaponTechniqueEvent>().Single(e => e.technique == WeaponTechniqueEvent.Kind.Rain);
            Assert.AreEqual(0, rain.RegenerationSeconds(.99f));
            Assert.AreEqual(1, rain.RegenerationSeconds(1f));
            Assert.AreEqual(1, rain.RegenerationSeconds(1.99f));
            Assert.AreEqual(9, rain.RegenerationSeconds(9.95f));
            Assert.AreEqual(10, rain.RegenerationSeconds(10f));
            Assert.AreEqual(.53f, rain.ratio + rain.regen * rain.RegenerationSeconds(60f), .00001f);
        }

        [Test]
        public void 도끼는_날에_빛을_붙이고_파열은_지면에_한번씩_재생한다()
        {
            var set = AssetDatabase.LoadAssetAtPath<MotionSetAsset>(Motion + "Axe_DoubleAxe.Sundering.asset").motionSet;
            var events = set.motions.SelectMany(m => m.events).Concat(set.globalEvents).ToArray();
            var light = events.OfType<BeginParticleEvent>().Single(e => e.attachToTarget);
            var hit = events.OfType<BeginCollisionEvent>().Single();
            Assert.AreEqual("[HitBox] MainWeapon", light.spawnPointName);
            Assert.IsFalse(light.detachAfterSpawn);
            Assert.IsTrue(light.destroyOnFinish && light.startTime < hit.startTime && light.endTime >= hit.startTime);
            var glow = light.particlePrefab.GetComponentsInChildren<ParticleSystem>();
            Assert.IsTrue(glow.Any(p => p.main.playOnAwake && p.main.simulationSpace == ParticleSystemSimulationSpace.Local));
            Assert.IsTrue(glow.Any(p => p.main.simulationSpace == ParticleSystemSimulationSpace.World
                && p.emission.rateOverDistance.constant > 0f));
            var crack = events.OfType<WeaponTechniqueEvent>().Single(e => e.technique == WeaponTechniqueEvent.Kind.Fissure);
            Assert.IsTrue(crack.landingParticles && crack.landingParticles.GetComponent<ParticleSystem>());
            Assert.IsFalse(crack.landingParticles.GetComponentsInChildren<ParticleSystem>(true).Any(p => p.main.loop));
            Assert.IsTrue(crack.landingParticles.GetComponentsInChildren<ParticleSystemRenderer>()
                .Any(r => r.renderMode == ParticleSystemRenderMode.Mesh && r.mesh));
        }

        [Test]
        public void 창_투척은_전방_관통_효과를_쓰고_나선_잔상을_남기지_않는다()
        {
            var set = AssetDatabase.LoadAssetAtPath<MotionSetAsset>(Motion + "Spear_Hurl.asset").motionSet;
            var particles = set.motions.SelectMany(m => m.events).Concat(set.globalEvents).OfType<BeginParticleEvent>();
            var thrust = particles.Single(e => e.replacesWeaponTrail);
            Assert.AreEqual("EmberPierce", thrust.particlePrefab.name);
            Assert.IsFalse(thrust.attachToTarget);
            Assert.Positive(thrust.poolCapacity);
            foreach (var particle in particles)
                Assert.IsFalse(particle.particlePrefab.GetComponentsInChildren<ParticleSystem>().Any(p => p.name == "Tunnel"));
        }

        [TestCase("AxeArts"), TestCase("DualBladeArts"), TestCase("StaffArts"), TestCase("KatanaDraw")]
        [TestCase("SwordShieldArts"), TestCase("GreatSwordArts"), TestCase("SpearArts"), TestCase("BowArts")]
        public void 장착기술은_비부착_풀_효과나_실제_낙하지점을_쓴다(string family)
        {
            var skills = AssetDatabase.LoadAssetAtPath<AbilitySetSO>(Sets + family + ".asset").GetSkillPool();
            Assert.AreEqual(6, skills.Count);
            foreach (var ability in skills)
            {
                var file = Path.GetFileName(AssetDatabase.GetAssetPath(ability));
                StringAssert.StartsWith("GA_", file);
                var set = AssetDatabase.LoadAssetAtPath<MotionSetAsset>(Motion + file.Substring(3)).motionSet;
                var events = set.motions.SelectMany(p => p.events).Concat(set.globalEvents).ToList();
                var particles = events.OfType<BeginParticleEvent>()
                    .Where(p => AssetDatabase.GetAssetPath(p.particlePrefab).StartsWith(Cues)).ToList();
                Assert.IsTrue(particles.Count != 0 || events.OfType<WeaponTechniqueEvent>().Any(p => p.landingParticles), file);
                foreach (var p in particles)
                {
                    Assert.IsFalse(p.attachToTarget || p.destroyOnFinish, file);
                    Assert.Positive(p.scale, file);
                    Assert.Positive(p.poolCapacity, file);
                    if (p.projectToGround) Assert.AreNotEqual(0, p.groundLayers.value, file);
                }
            }
        }

        [Test]
        public void 모으기는_손에만_붙고_명중과_표식소모는_서로_다르다()
        {
            var prefabs = new HashSet<GameObject>();
            foreach (var family in new[] { "StaffArts", "KatanaDraw", "SwordShieldArts", "GreatSwordArts", "SpearArts", "BowArts" })
            {
                var charge = AssetDatabase.LoadAssetAtPath<AbilitySetSO>(Sets + family + ".asset").GetEffectiveCharge();
                Assert.IsTrue(charge.fullChargeVfxSocket is ActorSocketType.LeftHand or ActorSocketType.RightHand, family);
                Assert.IsTrue(string.IsNullOrEmpty(charge.fullChargeVfxKey), family);
                Assert.IsTrue(charge.chargeFocus && prefabs.Add(charge.chargeFocus), family);
                Assert.IsTrue(charge.chargeFocus.GetComponentsInChildren<ParticleSystem>().Any(p => p.main.loop));
            }
            const string contact = "Assets/10.Datas/Combat/Contact/";
            var mark = AssetDatabase.LoadAssetAtPath<ContactFeedbackSO>(contact + "Mark.asset");
            var arrow = AssetDatabase.LoadAssetAtPath<ContactFeedbackSO>(contact + "Arrow.asset");
            Assert.AreNotSame(mark.particles, arrow.particles);
        }

        [Test]
        public void 단발효과는_자동종료되고_렌더러에_유효한_재질이_있다()
        {
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { Cues });
            Assert.IsNotEmpty(guids);
            foreach (var guid in guids)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsTrue(go.GetComponent<ParticleSystem>(), go.name);
                foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (!go.name.StartsWith("Focus")) Assert.IsFalse(ps.main.loop, go.name);
                    Assert.AreEqual(ParticleSystemStopAction.None, ps.main.stopAction, go.name);
                    var renderer = ps.GetComponent<ParticleSystemRenderer>();
                    if (!renderer.enabled) continue;
                    Assert.IsTrue(renderer.sharedMaterial && renderer.sharedMaterial.shader, ps.name);
                    if (renderer.renderMode != ParticleSystemRenderMode.Mesh) continue;
                    Assert.IsTrue(renderer.mesh, ps.name);
                    Assert.LessOrEqual(renderer.sharedMaterials.Length, renderer.mesh.subMeshCount, go.name);
                }
            }
        }
    }
}
