using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Event;

namespace UPlayGround.Editor
{
    public sealed partial class CombatVfxAuthoring
    {
        // 다른 섹션으로 넘어간 모션은 첫 클립 시간이 아닌 해당 이벤트의 로컬 시간으로 저작한다.
        private MotionSetAsset Motion(string key)
        {
            string path = key.StartsWith("Katana/") ? key : "Signature/" + key;
            var motion = Edit<MotionSetAsset>(Player + path + ".asset");
            foreach (var list in Tracks(motion))
                list.RemoveAll(e => e is BeginParticleEvent p && !p.replacesWeaponTrail &&
                    AssetDatabase.GetAssetPath(p.particlePrefab).StartsWith(Output, StringComparison.Ordinal));
            return motion;
        }

        private static IEnumerable<List<MotionEventBase>> Tracks(MotionSetAsset asset)
        {
            foreach (var part in asset.motionSet.motions)
                if (part.events != null) yield return part.events;
            if (asset.motionSet.globalEvents != null) yield return asset.motionSet.globalEvents;
        }

        private static string Original(BeginParticleEvent p)
        {
            var key = p.particlePrefab.name;
            return key.StartsWith("Quick") ? key.Substring(5) : key;
        }

        private static BeginParticleEvent[] Primary(MotionSetAsset motion)
        {
            var fx = Tracks(motion).SelectMany(x => x).OfType<BeginParticleEvent>()
                .Where(p => p.replacesWeaponTrail).ToArray();
            if (fx.Length == 0) throw new InvalidOperationException("주효과 누락 " + motion.name);
            return fx;
        }

        private void Quick(MotionSetAsset motion, int leaveLast = 0)
        {
            var fx = Primary(motion);
            for (int i = 0; i < fx.Length - leaveLast; i++)
                if (_prefabs.TryGetValue("Quick" + Original(fx[i]), out var variant))
                    fx[i].particlePrefab = variant;
        }

        private void Accent(MotionSetAsset motion, string anchor, string key, float scale, float z, float y = 0,
            int index = 0, float tilt = 0, float pitch = 0)
        {
            var matches = Tracks(motion).SelectMany(list => list.Where(e => anchor == "Hit" ? e is BeginCollisionEvent :
                e is BeginParticleEvent p && Original(p) == anchor).OrderBy(e => e.startTime)
                .Select(e => (list, e))).ToArray();
            if (matches.Length == 0) throw new InvalidOperationException("기준 이벤트 누락 " + motion.name + " " + anchor);
            var (track, reference) = matches[index < 0 ? matches.Length - 1 : index];
            float time = reference.startTime;
            track.Add(new BeginParticleEvent
            {
                startTime = time, endTime = time + .01f,
                particlePrefab = _prefabs[key], poolCapacity = 8, scale = scale,
                offset = new Vector3(0, y > 0 ? y : .95f, z), rotationOffset = new Vector3(pitch, 0, tilt),
                attachToTarget = false, useSpawnRotation = true, destroyOnFinish = false, particleLifeTime = 1f,
                projectToGround = y == 0, groundLayers = 9, groundProbeDistance = 4
            });
        }

        private static void Ground(MotionSetAsset m, string key, float z)
        {
            foreach (var p in Tracks(m).SelectMany(t => t).OfType<BeginParticleEvent>().Where(p => Original(p) == key))
            {
                p.offset = new Vector3(p.offset.x, .95f, z);
                p.projectToGround = true;
                p.groundLayers = 9;
                p.groundProbeDistance = 4;
            }
        }

        private void SetLanding(MotionSetAsset m, string key)
        {
            var field = Tracks(m).SelectMany(t => t).OfType<WeaponTechniqueEvent>()
                .Single(e => e.technique == WeaponTechniqueEvent.Kind.Field);
            field.landingParticles = _prefabs[key];
        }

        private void Shield(MotionSetAsset m, float weight)
        {
            var plates = Tracks(m).SelectMany(t => t).OfType<BeginParticleEvent>().Where(p => Original(p) == "HaloGuard");
            foreach (var p in plates) p.scale = .29f * weight;
            Accent(m, "HaloGuard", "Guard", weight, .83f, 1.05f, -1);
        }

        private void AuthorBasics()
        {
            // 가벼운 첫 동작과 세 번째 동작의 폭을 분리한다.
            for (int i = 0; i < 3; i++)
            {
                Primary(Motion("Axe_DoubleAxe.Light.0" + i))[0].scale = new[] { 1.16f, .72f, .87f }[i];
                var axe = Motion("Axe_DoubleAxe.Release.0" + i);
                Accent(axe, "Hit", "Slam", .78f + .22f * i, 1.54f);
                Primary(Motion("GreatSword_Move_Light" + i))[0].scale = .65f + i * .07f;
                var sword = Motion("GreatSword_Move_Release" + (i + 1));
                Ground(sword, "Earth", 1.7f);
                Accent(sword, "Hit", "Quake", .85f + i * .38f, 1.7f, index: -1);
                var draw = Motion("Katana_Move_Release" + i);
                Accent(draw, "Hit", "Draw", .67f + i * .13f, .85f, 1.05f, tilt: i == 2 ? 19 : -5);
                Shield(Motion("SwordShield_Move_Release" + i), .93f + i * .15f);
                var arrow = Motion("Bow_Move_Light" + i);
                Quick(arrow);
                Primary(arrow)[0].scale = 1.28f + .08f * i;
                var staff = Motion("Staff_Move_Light" + i);
                Primary(staff)[0].scale = 1f + i * .1f;
                SetLanding(Motion("Staff_Move_Release" + (i + 1)), "StarFall");
                for (int j = 1; j <= 3; j++)
                {
                    var katana = Motion($"Katana/Katana_Combo_Attack_{i + 1}_{j}_PlayerGrounded");
                    var cuts = Primary(katana);
                    if (cuts.Length > 1) Quick(katana, 1);
                    cuts[^1].scale = .57f + .055f * j;
                }
            }
            for (int i = 0; i < 4; i++)
            {
                var twin = Motion("DualBlade_Move_Cross" + i);
                Accent(twin, "Hit", "Fork", .86f + .24f * i, .83f, 1.11f);
                if (i > 1)
                    foreach (var p in Primary(twin)) p.scale = i == 2 ? .58f : .66f;
                Primary(Motion("DualBlade_Move_Light" + i))[0].scale = .425f + .024f * i;
                Quick(Motion("DualBlade_Move_Heavy" + i));
                Primary(Motion("SwordShield_Move_Light" + i))[0].scale = .94f + .065f * i;
                var lance = Motion("Spear_Move_Release" + i);
                Accent(lance, "LanceSpiral", "Thrust", 1f + i * .09f, .58f, 1.1f);
            }
            for (int i = 0; i < 12; i++) Quick(Motion("DualBlade_Move_Momentum" + i));
            Quick(Motion("DualBlade_Move_Flurry0"));
            for (int i = 0; i < 2; i++)
            {
                Shield(Motion("SwordShield_Move_Heavy" + i), .92f + .08f * i);
                var bow = Motion("Bow_Move_Release" + i);
                Quick(bow);
                Primary(bow)[0].scale = 1.2f;
                Accent(bow, "SunLoose", "Plume", .64f + .22f * i, .85f, 1.28f);
            }
            foreach (var key in new[] { "Heavy0", "Release0" })
            {
                var staff = Motion("Staff_Move_" + key);
                var flash = Primary(staff)[0];
                flash.offset = new Vector3(0, .92f, 1.25f);
                flash.scale = 1;
                Accent(staff, "Hit", "Star", 1, 1.25f);
            }
            foreach (var key in new[] { "Light0", "Light1", "Light3", "Heavy0", "Heavy1", "Heavy2", "Heavy3", "Heavy4", "Heavy5" })
            {
                var spear = Motion("Spear_Move_" + key);
                Accent(spear, "Hit", "Thrust", key.StartsWith("Light") ? .79f : 1.03f, .66f, 1.1f);
            }
        }

        private void AuthorSkills()
        {
            // 끌기와 내려찍기, 투척, 지면을 가르는 타격의 높이를 구별한다.
            Accent(Motion("Axe_DoubleAxe.Ability"), "Fault", "Slam", .91f, 1.2f);
            var wheel = Motion("Axe_Hwarin.Inferno");
            var turns = Primary(wheel);
            for (int i = 0; i < turns.Length; i++) turns[i].scale = .57f + i * .1f;
            Accent(wheel, "Hit", "Quake", 1.04f, 1, index: -1);
            Accent(Motion("Axe_DoubleAxe.Cleave"), "CinderArc", "Wheel", 1.14f, .85f, 1.08f, tilt: -24);
            Accent(Motion("Axe_DoubleAxe.TwinFang"), "FallingAmber", "Slam", 1.21f, 1.48f);
            Accent(Motion("Axe_DoubleAxe.Crush"), "Chips", "Rise", .82f, 1.09f, .72f);
            var split = Motion("Axe_DoubleAxe.Sundering");
            Ground(split, "Fault", 1f);
            Accent(split, "Hit", "Quake", 1.15f, 1.35f);

            var volley = Motion("Bow_Volley");
            Quick(volley);
            Accent(volley, "Falcon", "Nock", 1, .74f, 1.25f);
            var snap = Motion("Bow_Snap");
            Quick(snap);
            Accent(snap, "LeafLoose", "Volley", .76f, .73f, 1.29f, -1);
            var falcon = Motion("Bow_Falcon");
            Quick(falcon);
            Accent(falcon, "SunLoose", "Plume", 1.08f, .77f, 1.27f);
            var spread = Motion("Bow_Split");
            Quick(spread);
            foreach (var p in Primary(spread)) p.scale = 1.04f;
            Accent(Motion("Bow_Meteor"), "Loft", "Volley", 1.12f, .45f, 1.54f, pitch: -72);
            Accent(Motion("Bow_Hawk"), "Falcon", "Plume", 1.32f, .04f, 1.44f);

            var swift = Motion("DualBlade_Swift");
            Quick(swift, 1);
            Accent(Motion("DualBlade_Husk"), "MoonWave", "Veil", 1, 0, .91f);
            Accent(Motion("DualBlade_Cross"), "Hit", "Fork", 1.48f, 1.23f, 1.04f, -1);
            Accent(Motion("DualBlade_Fang"), "MoonThrust", "Fangs", .92f, .48f, 1.06f, tilt: 12);
            Accent(Motion("DualBlade_Dance"), "MoonCross", "Frost", .79f, .55f);
            Accent(Motion("DualBlade_Twin"), "MoonVeil", "Veil", .83f, .1f, .83f);

            Accent(Motion("GreatSword_Plough"), "Amber", "Slam", .73f, .7f);
            Accent(Motion("GreatSword_Cross"), "Hit", "Rise", 1.06f, 1.23f, .32f);
            var fracture = Motion("GreatSword_Fracture");
            Ground(fracture, "Earth", 1.7f);
            Accent(fracture, "Hit", "Slam", 1.17f, 1.7f, index: -1);
            Accent(Motion("GreatSword_Moon"), "EmberCleave", "Wheel", 1.35f, .98f, 1.13f, tilt: 53);
            var ruin = Motion("GreatSword_Ruin");
            Ground(ruin, "Earth", 2.2f);
            Accent(ruin, "Hit", "Quake", 1.75f, 2.2f, index: -1);
            Accent(Motion("GreatSword_Roar"), "Earth", "Roar", 1.24f, 0);

            Accent(Motion("Katana_Iai"), "Hit", "Draw", 1.14f, .87f, 1.02f);
            Accent(Motion("Katana_Rush"), "Hit", "Draw", .86f, .73f, .96f, -1, -29);
            Accent(Motion("Katana_Shatter"), "Earth", "Frost", 1.28f, 1.56f);
            var flurry = Motion("Katana_Flurry");
            Quick(flurry, 1);
            Accent(flurry, "Hit", "Draw", 1.1f, .91f, 1.06f, -1);
            var storm = Motion("Katana_Storm");
            foreach (var p in Primary(storm)) p.offset = new Vector3(0, 1.04f, p.offset.z);
            Accent(storm, "Hit", "Frost", 1.51f, 0, index: -1);
            Accent(Motion("Katana_Ascend"), "WaveLift", "Draw", 1.02f, .83f, 1.2f, tilt: 78);

            Accent(Motion("Spear_Hurl"), "LanceSpiral", "Thrust", 1.34f, .6f, 1.09f);
            var dash = Motion("Spear_Flash");
            Quick(dash);
            Accent(dash, "Hit", "Thrust", 1.13f, .6f, 1.05f, -1);
            Accent(Motion("Spear_Whirl"), "Earth", "Slam", .94f, 1.19f);
            Accent(Motion("Spear_Moons"), "LanceThrust", "Lotus", .95f, .5f);
            Accent(Motion("Spear_Star"), "Surf", "Lotus", 1.65f, 0);
            var blaze = Motion("Spear_Blaze");
            Quick(blaze);
            Accent(blaze, "Lotus", "Lotus", 1.32f, 0);

            Shield(Motion("SwordShield_Reversal"), .83f);
            Accent(Motion("SwordShield_Echo"), "Ward", "Roar", .91f, 0);
            Shield(Motion("SwordShield_Discus"), .78f);
            Shield(Motion("SwordShield_Breach"), 1.19f);
            Accent(Motion("SwordShield_Judgment"), "Hit", "Quake", 1.44f, 1.12f);
            Accent(Motion("SwordShield_Cover"), "Ward", "Ward", 1.27f, 0);

            var spark = Motion("Staff_Spark");
            SetLanding(spark, "Embers");
            Accent(spark, "RoseGem", "Flare", .81f, .68f, 1.48f);
            Accent(Motion("Staff_Haven"), "Haven", "Star", 1.65f, 0);
            Accent(Motion("Staff_Pulse"), "Astral", "Orbit", .67f, .87f, 1.13f);
            var comet = Motion("Staff_Comet");
            SetLanding(comet, "StarFall");
            Accent(comet, "Comet", "Orbit", 1f, .25f, 1.6f);
            Accent(Motion("Staff_Nova"), "Hit", "Star", 2.12f, 0);
            Accent(Motion("Staff_Rain"), "IceGem", "Heal", 1.25f, 0);
        }
    }
}
