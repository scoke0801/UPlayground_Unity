using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace UPlayGround.Editor
{
    public sealed partial class CombatVfxAuthoring
    {
        private static readonly Color Jade = new(.3f, 1f, .67f);
        private static readonly Color Gold = new(1f, .8f, .28f);
        private static readonly Color Amber = new(1f, .52f, .12f);
        private static readonly Color Vermilion = new(1f, .18f, .07f);
        private static readonly Color Ice = new(.34f, .82f, 1f);
        private static readonly Color Violet = new(.79f, .42f, 1f);

        private void CreatePalette()
        {
            var flash = Read<GameObject>(Source + "Hovl Studio/AAA Projectiles Vol 1/Prefabs/Flash and hits/Flash 10 blue laser.prefab");
            var ground = Read<GameObject>(Source + "Cartoon FX Remaster/CFXR Prefabs/Impacts/CFXR2 Ground Hit.prefab");
            _glow = flash.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            _spark = flash.transform.Find("Sparks").GetComponent<ParticleSystemRenderer>().sharedMaterial;
            _smoke = flash.transform.Find("Smoke").GetComponent<ParticleSystemRenderer>().sharedMaterial;
            _flake = ground.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            const string path = Output + "BladeLight.mat";
            if (!File.Exists(path))
            {
                Track(path);
                AssetDatabase.CreateAsset(new Material(Read<Shader>("Assets/06.Shaders/CombatBladeLight.shader")), path);
            }
            _edge = Read<Material>(path);
            // 무기 진행 방향은 +Z. 중심이 뚫린 호와 두께가 사라지는 양끝으로 조준점을 비워 둔다.
            Ribbon("Bash", 2, .105f, (i,t) =>
            {
                float a = Mathf.Lerp(-1.27f, 1.27f, t);
                return new Vector3(Mathf.Sin(a) * .87f, (i == 0 ? 1 : -1) * (.13f + .13f * Mathf.Cos(a)), .6f * Mathf.Cos(a));
            });
            Ribbon("Tunnel", 3, .058f, (i,t) =>
            {
                float a = 2.0944f * i + 2.05f * t;
                return new Vector3(Mathf.Cos(a) * (.51f - t * .33f), Mathf.Sin(a) * (.51f - t * .33f), t * 1.55f);
            });
            Ribbon("Cross", 2, .082f, (i,t) => new Vector3(t - .5f, (t - .5f) * (i == 0 ? 1.18f : -1.18f), 0));
            Ribbon("Glint", 4, .068f, (i,t) =>
                Quaternion.Euler(0, 0, i * 90 + 17) * new Vector3((i % 2 == 0 ? .53f : .31f) * t, 0, 0));
            Ribbon("TwinPoints", 2, .105f, (i,t) =>
                new Vector3((i == 0 ? 1 : -1) * (.47f - .31f * t), .18f - .26f * t, t * 1.26f));
            Ribbon("Shear", 1, .06f, (i,t) => new Vector3((t - .5f) * 2.35f, .1f * t, .24f * Mathf.Sin(Mathf.PI * t)));
            Ribbon("Burst", 7, .068f, (i,t) =>
                Quaternion.Euler(0, 0, i * 360f / 7) * new Vector3(.11f + .53f * t, t * t * .11f, 0));
            Ribbon("Ripple", 3, .105f, (i,t) =>
                Quaternion.Euler(0, i * 120 + 103 * t, 0) * new Vector3(0, .065f, 1));
            Ribbon("Petals", 6, .078f, (i,t) =>
                Quaternion.Euler(0, i * 60f, 0) * new Vector3(.18f * Mathf.Sin(2 * t * Mathf.PI), .1f + .47f * t, Mathf.Sin(t * Mathf.PI)));
            FastVariant("AzureCut", 2.35f, .52f);
            FastVariant("FrostEdge", 2.35f, .52f);
            FastVariant("SilkCut", 1.75f, .6f);
            FastVariant("LanceThrust", 1.48f, .7f);
            FastVariant("LeafLoose", 1.55f, .7f);
            FastVariant("SunLoose", 1.64f, .78f);
            FastVariant("ScarletWheel", 3.9f, .84f);
            CreateAccents();
        }

        private void Ribbon(string key, int arms, float width, Func<int, float, Vector3> point)
        {
            string path = Output + key + ".asset";
            if (File.Exists(path))
            {
                _meshes.Add(key, Read<Mesh>(path));
                return;
            }
            var verts = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            const int steps = 28;
            for (int arm = 0; arm < arms; arm++)
            for (int j = 0; j <= steps; j++)
            {
                float t = (float)j / steps;
                var axis = key == "Ripple" || key == "Petals" ? Vector3.up : Vector3.forward;
                var tangent = point(arm, Mathf.Min(1f, t + .01f)) - point(arm, Mathf.Max(0f, t - .01f));
                var normal = Vector3.Cross(axis, tangent).normalized;
                var offset = normal * (.5f * width * Mathf.Pow(Mathf.Clamp01(Mathf.Sin(Mathf.PI * t)), .66f));
                int n = verts.Count;
                verts.Add(point(arm, t) + offset);
                verts.Add(point(arm, t) - offset);
                uv.Add(new Vector2(t, 0));
                uv.Add(new Vector2(t, 1));
                if (j > 0) triangles.AddRange(new[] { n - 2, n, n + 1, n - 2, n + 1, n - 1 });
            }
            var mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            Track(path);
            AssetDatabase.CreateAsset(mesh, path);
            _meshes.Add(key, mesh);
        }

        private static ParticleSystem Layer(Transform parent, string name, Material mat, Color color, float life, float size,
            short count, bool loop = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.playOnAwake = false;
            m.loop = loop;
            m.duration = loop ? 1f : .05f;
            m.startSpeed = 0;
            m.startLifetime = life;
            m.startSize = size;
            m.startColor = color;
            m.maxParticles = Mathf.Max(10, count * 2);
            m.scalingMode = ParticleSystemScalingMode.Hierarchy;
            m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var e = ps.emission;
            e.rateOverTime = 0;
            e.SetBursts(new[] { new ParticleSystem.Burst(0, count) });
            var shape = ps.shape;
            shape.enabled = false;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(.84f, 0), new GradientAlphaKey(1, .14f), new GradientAlphaKey(.42f, .57f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        private void Trace(Transform t, string key, Color color, float size, float seconds = .19f, float initial = .36f)
        {
            var ps = Layer(t, key, _edge, color, seconds, size, 1);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.alignment = ParticleSystemRenderSpace.Local;
            r.mesh = _meshes[key];
            var grow = ps.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, initial, 0, (1-initial)*3),
                new Keyframe(.61f, .97f), new Keyframe(1, 1)));
        }

        // 개별 입자가 발동점을 벗어나면서 감속한다. 한 덩어리로 늘어나는 리본과 달리
        // 파편마다 도달 거리와 사라지는 시간이 다르다.
        private static void PrismBurst(Transform root, string name, Material material, Color color, short count,
            float lifetime, float size, float speed, float angle, float elevation)
        {
            var ps = Layer(root, name, material, color, lifetime, size, count);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.58f * lifetime, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.45f * speed, speed);
            main.startRotation = new ParticleSystem.MinMaxCurve(-.85f, .85f);
            main.startSize = new ParticleSystem.MinMaxCurve(.45f * size, size);
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.rotation = new Vector3(-elevation, 0, 0);
            shape.radius = .18f;
            shape.angle = angle;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.speedModifier = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1, 1, .18f));
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-3.1f, 3.1f);
            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0, .32f), new Keyframe(.17f, 1), new Keyframe(1, 0)));
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV, ParticleSystemVertexStream.AgePercent
            });
        }

        private void CreatePrismAccents()
        {
            var shard = Read<Material>(Effects + "Brush/PrismShard.mat");
            var star = Read<Material>(Effects + "Brush/RayStar.mat");
            var mist = Read<Material>(Effects + "Brush/TwilightMist.mat");
            Make("Veil", t =>
            {
                PrismBurst(t, "그림자 안개", mist, new Color(.32f, .14f, .77f, .77f), 5, .48f, 1.03f, 2.2f, 64, 90);
                PrismBurst(t, "자수정 꽃잎", shard, Violet, 12, .52f, .28f, 5.9f, 48, 90);
                PrismBurst(t, "달빛 파편", shard, Ice, 8, .38f, .16f, 6.5f, 70, 90);
                PrismBurst(t, "금빛 잔광", star, Gold, 17, .63f, .17f, 5.1f, 65, 90);
            });
            Make("Wheel", t =>
            {
                PrismBurst(t, "불꽃 파편", shard, Vermilion, 9, .29f, .24f, 6.3f, 65, 16);
                Spray(t, Amber, 7, 4f, .22f, 55);
            });
            Make("Plume", t => PrismBurst(t, "비취 깃털", shard, Jade, 8, .32f, .19f, 5.4f, 25, 5));
        }

        private void Shine(Transform t, Color color, float size)
        {
            var ps = Layer(t, "반사광", _glow, Color.Lerp(color, Color.white, .32f), .135f, size, 1);
            var shrink = ps.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, .12f));
        }

        private void Spray(Transform t, Color color, short count, float speed, float life, float angle = 180f)
        {
            var ps = Layer(t, "날 끝의 파편", _flake, color, life, .047f, count);
            var m = ps.main;
            m.startSpeed = new ParticleSystem.MinMaxCurve(speed * .48f, speed);
            m.startLifetime = new ParticleSystem.MinMaxCurve(life * .56f, life);
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = angle >= 180 ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Cone;
            shape.radius = .095f;
            if (angle < 180) shape.angle = angle;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 2f;
            r.velocityScale = .04f;
        }

        private void Motes(Transform t, Color color, float radius, float life, bool loop = false)
        {
            var ps = Layer(t, "안으로 모이는 빛", _spark, color, life, .11f, 9, loop);
            var m = ps.main;
            m.startSpeed = -radius / life;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            shape.radiusThickness = 0;
            if (loop)
            {
                var e = ps.emission;
                e.rateOverTime = 13;
            }
        }

        private void Dust(Transform t, Color color, bool fan)
        {
            var ps = Layer(t, "낮은 먼지", _smoke, new Color(.85f, .69f, .48f, .68f), .4f, .82f, 11);
            var m = ps.main;
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.3f, 3.5f);
            m.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = .23f;
            shape.radiusThickness = .25f;
            shape.arc = fan ? 145 : 360;
            shape.rotation = new Vector3(90, fan ? -18 : 0, 0);
            var v = ps.velocityOverLifetime;
            v.enabled = true;
            v.y = .48f;
            var grow = ps.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .4f, 1, 1.6f));
            Spray(t, color, 13, 5.4f, .29f, 75);
            t.GetChild(t.childCount-1).localRotation = Quaternion.Euler(-52, 0, 0);
            var grit = Layer(t, "들리는 흙 알갱이", _spark, color, .38f, .1f, 11);
            var main = grit.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.6f);
            main.gravityModifier = 1.55f;
            var fanShape = grit.shape;
            fanShape.enabled = true;
            fanShape.shapeType = ParticleSystemShapeType.Cone;
            fanShape.angle = 56;
            fanShape.radius = .27f;
            fanShape.rotation = new Vector3(-74, 0, 0);
        }

        private void CreateAccents()
        {
            Make("Slam", t => Dust(t, Amber, true));
            Make("Quake", t => { Dust(t, Amber, false); Trace(t, "Ripple", Amber, 1.45f, .27f); });
            Make("Roar", t => Trace(t, "Ripple", Gold, 2.6f, .36f, .17f));
            Make("Rise", t => { Spray(t, Amber, 11, 5, .29f, 26); t.GetChild(0).localRotation = Quaternion.Euler(-66, 0, 0); });
            CreatePrismAccents();
            Make("Fork", t => { Trace(t, "Cross", Ice, 1.04f, .19f, .78f); Shine(t, Ice, .86f); });
            Make("Fangs", t => Trace(t, "TwinPoints", Ice, 1f, .165f, .58f));
            Make("Draw", t => { Trace(t, "Shear", Ice, 1.2f, .16f); Spray(t, Ice, 6, 4, .16f, 46); });
            Make("Frost", t => { Trace(t, "Ripple", Ice, 1.55f); Spray(t, Ice, 10, 4, .21f); });
            Make("Thrust", t => { Trace(t, "Tunnel", Vermilion, 1.44f, .2f, .72f); Spray(t, Amber, 8, 6f, .19f, 27); });
            Make("Lotus", t => Trace(t, "Petals", Vermilion, 1.8f, .34f));
            Make("Guard", t => { Trace(t, "Bash", Gold, 1.22f, .2f, .63f); Spray(t, Gold, 8, 4.6f, .19f, 47); });
            Make("Ward", t => { Trace(t, "Petals", Gold, 1.25f, .37f); Motes(t, Gold, 1.2f, .28f); });
            Make("Nock", t => Motes(t, Jade, .48f, .18f));
            Make("Volley", t => Spray(t, Jade, 9, 6, .19f, 23));
            Make("Star", t => { Trace(t, "Ripple", Violet, 1.35f, .22f); Trace(t, "Petals", Ice, .78f, .23f); });
            Make("StarFall", t =>
            {
                Trace(t, "Ripple", Violet, 1, .32f);
                Trace(t, "Petals", Ice, .54f, .27f);
                Shine(t, Ice, .92f);
                Spray(t, Violet, 14, 2.15f, .38f, 54);
                t.GetChild(3).localRotation = Quaternion.Euler(-90, 0, 0);
            });
            Make("Embers", t => { Trace(t, "Ripple", Amber, 1, .31f); Trace(t, "Petals", Vermilion, .65f, .4f); });
            Make("Heal", t => { Trace(t, "Petals", Jade, 1.45f, .42f); Spray(t, Jade, 14, 3.7f, .45f, 50); t.GetChild(1).localRotation = Quaternion.Euler(-90,0,0); });
            Make("Orbit", t => { Motes(t, Violet, 1.05f, .3f); Trace(t, "Burst", Ice, .8f, .24f); });
            Make("Flare", t => { Motes(t, Amber, .73f, .22f); Spray(t, Vermilion, 7, 3.6f, .25f, 39); });
        }
    }
}
