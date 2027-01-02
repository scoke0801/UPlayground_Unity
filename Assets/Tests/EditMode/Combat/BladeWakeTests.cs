using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Event;
using UPlayGround.Particle;

namespace UPlayGround.Combat.Tests
{
    /// <summary>일반·시련 모션 재저작 및 입자 스트림 변경으로 검흔이 사라지는 회귀를 검사한다.</summary>
    public class BladeWakeTests
    {
        private const string Root = "Assets/10.Datas/Actor/Boss/";

        [TestCase("DK_Sweep", 1)]
        [TestCase("DK_Uppercut", 1)]
        [TestCase("DK_Slam", 2)]
        [TestCase("Motion_sweep", 1)]
        [TestCase("Motion_upper", 1)]
        [TestCase("Motion_dash", 1)]
        [TestCase("Motion_blast", 1)]
        [TestCase("Motion_fury", 2)]
        [TestCase("Motion_judge", 1)]
        [TestCase("Motion_rift", 1)]
        [TestCase("Motion_eclipse", 1)]
        public void SwipeWindowsFollowTheClip(string name, int count)
        {
            string folder = name.StartsWith("DK_") ? "DarkKnight/" : "Trial/DarkKnight/";
            var asset = AssetDatabase.LoadAssetAtPath<MotionSetAsset>(Root + folder + name + ".asset");
            var profile = AssetDatabase.LoadAssetAtPath<BladeWakeProfile>(Root + "DarkKnight/BladeWake.asset");
            Assert.IsNotNull(profile);
            var events = asset.motionSet.globalEvents;
            float last = 0;
            int actual = 0;
            foreach (var evt in events)
            {
                Assert.IsNotNull(evt);
                if (evt is BeginParticleEvent legacy)
                    Assert.AreNotEqual(profile.prefab, legacy.particlePrefab);
                if (evt is not BladeWakeEvent wake) continue;
                Assert.AreEqual(profile, wake.profile);
                Assert.IsTrue(wake.RequiresPostEvaluation);
                Assert.GreaterOrEqual(wake.startTime, last);
                Assert.Greater(wake.endTime, wake.startTime);
                Assert.LessOrEqual(wake.endTime, asset.motionSet.TotalDuration);
                last = wake.endTime;
                actual++;
            }
            Assert.AreEqual(count, actual);
        }

        [Test]
        public void InkUsesWorldParticlesAndPackedAge()
        {
            var profile = AssetDatabase.LoadAssetAtPath<BladeWakeProfile>(Root + "DarkKnight/BladeWake.asset");
            var root = profile.prefab;
            var ps = root.GetComponent<ParticleSystem>();
            Assert.AreEqual(ParticleSystemSimulationSpace.World, ps.main.simulationSpace);
            Assert.IsFalse(ps.emission.enabled);
            var wake = new SerializedObject(root.GetComponent<BladeWake>());
            Assert.IsNotNull(wake.FindProperty("ribbon").objectReferenceValue);
            var renderer = root.GetComponent<ParticleSystemRenderer>();
            var streams = new List<ParticleSystemVertexStream>();
            renderer.GetActiveVertexStreams(streams);
            CollectionAssert.AreEqual(new[] { ParticleSystemVertexStream.Position,
                ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
                ParticleSystemVertexStream.AgePercent, ParticleSystemVertexStream.StableRandomX }, streams);
            Assert.AreEqual(root.GetComponentInChildren<MeshRenderer>().sharedMaterial, renderer.sharedMaterial);
            Assert.IsNotNull(renderer.sharedMaterial.GetTexture("_Noise"));
            Assert.Greater(renderer.sharedMaterial.GetFloat("_Bend"), 0);
        }
    }
}
