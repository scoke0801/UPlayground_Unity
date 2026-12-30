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
