using System;
using UnityEngine;
using UnityEditor;
using Object = UnityEngine.Object;
using static UnityEngine.ParticleSystem;

namespace UPlayGround.Editor
{
    public sealed partial class CombatVfxAuthoring
    {
        private static readonly Color Peach = new(1f, .32f, .68f);
        private static readonly Color Mint = new(.09f, .92f, .85f);
        private static readonly Color Lilac = new(.45f, .29f, 1f);
        private static readonly Color Sun = new(1f, .73f, .27f);

        private GameObject Flowers(string key, Action<Transform> create, bool auto = false, GameObject model = null)
        {
            var root = model ? Object.Instantiate(model) : new GameObject(key);
            root.name = key;
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            try
            {
                if (model)
                {
                    if (root.transform.childCount != 1 || root.transform.GetChild(0).name != "FX_Fireball")
                        throw new InvalidOperationException("기존 파동탄의 시각 자식 구성이 변경됨");
                    Object.DestroyImmediate(root.transform.GetChild(0).gameObject);
                }
                var ps = root.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.duration = .05f;
                main.startLifetime = .05f;
                main.loop = false;
                var emission = ps.emission;
                emission.enabled = false;
                ps.GetComponent<ParticleSystemRenderer>().enabled = false;
                create(root.transform);
                foreach (var child in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var m = child.main;
                    m.playOnAwake = auto;
                    child.gameObject.layer = root.layer;
                }
                string path = Bloom + key + ".prefab";
                Track(path);
                var saved = PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
                if (!ok || !saved) throw new InvalidOperationException(path);
                _prefabs.Add(key, saved);
                return saved;
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void Spin(ParticleSystem ps, float rate)
        {
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = rate;
        }

        private static ParticleSystem Light(Transform t, string name, Material mat, Color color,
            float size, float seconds, float y = 0, float wait = 0, bool floor = false, float turn = 0, bool loop = false)
        {
            var ps = Layer(t, name, mat, color, seconds, size, 1, loop);
            ps.transform.localPosition = Vector3.up * y;
            var main = ps.main;
            main.startDelay = wait;
            if (loop) main.duration = seconds * .76f;
            if (floor) ps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            var grow = ps.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new MinMaxCurve(1, floor ?
                new AnimationCurve(new Keyframe(0, loop ? .87f : .16f, 0, loop ? .16f : 3.6f),
                    new Keyframe(.48f, .94f, .24f, .24f), new Keyframe(1, 1)) :
                new AnimationCurve(new Keyframe(0, .6f, 0, 6), new Keyframe(.18f, 1), new Keyframe(1, loop ? .68f : 0)));
            var col = ps.colorOverLifetime;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] {new GradientAlphaKey(loop ? 0 : .7f, 0), new GradientAlphaKey(1, .13f),
                       new GradientAlphaKey(.88f, .53f), new GradientAlphaKey(0, 1)});
            col.enabled = true;
            col.color = gradient;
            if (turn != 0) Spin(ps, turn);
            return ps;
        }

        private ParticleSystem Scatter(Transform t, string name, Material mat, Color color, short count,
            float size, float seconds, float radius, float y, float speed, float rise, float gravity = 0,
            float wait = 0, float stream = 0, bool loop = false, float thickness = 1)
        {
            var ps = Layer(t, name, mat, color, seconds, size, count, loop);
            ps.transform.localPosition = Vector3.up * y;
            var main = ps.main;
            main.maxParticles = count * 3;
            main.startDelay = wait;
            main.startLifetime = new MinMaxCurve(seconds * .68f, seconds);
            main.startSize = new MinMaxCurve(size * .44f, size);
            main.startSpeed = new MinMaxCurve(.48f * speed, speed);
            main.gravityModifier = gravity;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.rotation = new Vector3(-90, 0, 0);
            shape.radius = radius;
            shape.radiusThickness = thickness;
            var motion = ps.velocityOverLifetime;
            motion.enabled = true;
            motion.space = ParticleSystemSimulationSpace.Local;
            motion.x = motion.z = new MinMaxCurve(0, 0);
            motion.y = new MinMaxCurve(Mathf.Min(rise * .51f, rise), Mathf.Max(rise * .51f, rise));
            if (mat == _petal)
            {

                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.alignment = ParticleSystemRenderSpace.Local;
                renderer.mesh = _petalMesh;
                renderer.enableGPUInstancing = false;
                main.startColor = new MinMaxGradient(new Color(1, .56f, .7f), new Color(1, .98f, .92f));
                main.startRotation3D = true;
                main.startRotationX = main.startRotationY = main.startRotationZ = new MinMaxCurve(0, 6.28f);
                var spin = ps.rotationOverLifetime;
                spin.enabled = spin.separateAxes = true;
                spin.x = spin.y = spin.z = new MinMaxCurve(-6, 6);
                var wind = ps.noise;
                wind.enabled = true;
                wind.strength = size * 1.5f;
                wind.frequency = .8f;
                wind.quality = ParticleSystemNoiseQuality.Low;
            }
            if (stream > 0)
            {
                main.duration = stream;
                var em = ps.emission;
                em.rateOverTime = count / stream;
                em.burstCount = 0;
            }
            var grow = ps.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .28f, 0, 9),
                new Keyframe(.18f, 1), new Keyframe(.64f, .85f), new Keyframe(1, 0)));
            return ps;
        }

        private Mesh _petalMesh;

        private void Flash(Transform t, Color color, float scale, float y = 0, bool loop = false, bool impact = false)
        {
            // 바닥에 닿는 큰 후광은 눕혀서 지형에 잘리는 직선 경계를 없앤다.
            if (impact)
            {
                Light(t, "지면 반사광", _mist, color, scale * 2.85f, .44f, .044f, floor: true);
                Light(t, "충돌 섬광", _mist, color, scale * 1.32f, .29f, y + scale * .23f);
            }
            else Light(t, "번지는 빛", _mist, color, scale * 2.9f, .35f, y, loop: loop);
            Light(t, "빛의 핵", _gem, Color.Lerp(color, Color.white, .5f), scale * .43f, .21f, y, loop: loop);
            Light(t, "섬광", _star, Color.white, scale * 2.76f, .28f, y, turn: .65f, loop: loop);
        }

        private void Sparks(Transform t, Color color, short count, float scale, float seconds, float speed,
            float lift, float radius, float y, float gravity = .32f, float delay = 0)
        {
            var ps = Scatter(t, "빛의 파편", _gem, color, count, scale, seconds, radius, y, speed, lift, gravity, delay);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 1.69f;
            r.velocityScale = .054f;
            var main = ps.main;
            main.startColor = new MinMaxGradient(color, Color.Lerp(color, Color.white, .75f));
        }

        private GameObject Blossom(Color color, string name, bool hold = false)
        {
            return Flowers(name, t =>
            {
                Flash(t, color, .68f, loop: hold);
                Ribbon(t, "꽃술을 감싸는 결", _curl, _silk, color, hold ? .65f : .55f, hold ? .47f : .31f,
                    7f, loop: hold, from: .21f);
                var dust = Scatter(t, "꽃술의 빛가루", _gem, color, 28, .091f, .39f, .053f, 0, 2.4f, .23f, loop: hold);
                var shape = dust.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                if (hold)
                {
                    var main = dust.main;
                    main.duration = .24f;
                    Ribbon(t, "모이는 빛", _curl, _jet, Lilac, .53f, .44f, -6.9f, loop: true, axial: true);
                }
            }, true);
        }

        private GameObject Fall(bool fire)
        {
            return Flowers(fire ? "SunDrop" : "FallingStar", t =>
            {
                Flash(t, fire ? Sun : Ice, .82f, loop: true);
                Ribbon(t, "낙하 궤적", _wake, _jet, fire ? Sun : Ice, 1.3f, .35f, 3.7f, loop: true);
                Ribbon(t, "대기와의 마찰", _curl, _silk, fire ? Amber : Lilac, .4f, .31f, 5.1f, loop: true, height: 1.64f);
                var tail = Light(t, "낙하 꼬리", _ray, fire ? Amber : Ice, 1, .31f, 1.29f, loop: true);
                var m = tail.main;
                m.startSize3D = true;
                m.startSizeX = 1.39f;
                m.startSizeY = 4.5f;
                tail.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.VerticalBillboard;
                var sparks = Scatter(t, "흩어진 빛", _gem, fire ? Sun : Ice, 40, .083f, .24f, .31f, .08f, 1.2f, 1.3f,
                    stream: .19f, loop: true);
                var sm = sparks.main;
                sm.simulationSpace = ParticleSystemSimulationSpace.World;
            }, true);
        }

        private GameObject Ignition() => Flowers("Ignition", t =>
        {
            Flash(t, Sun, .97f, .19f, impact: true);
            Ribbon(t, "불의 파편", _spray, _jet, Sun, .95f, .32f, .1f, height: .69f);
            Ribbon(t, "터지는 화염", _burst, _fire, Amber, .87f, .45f, -1.9f, height: 1.09f);
            Ribbon(t, "점화", _corona, _silk, Sun, 1, .6f, 1.67f);
            Sparks(t, Sun, 76, .048f, .69f, 1.9f, 1.78f, .08f, .054f, .47f);
        });

        private GameObject Cinders() => Flowers("Cinders", t =>
        {
            Ribbon(t, "꽃불 경계", _corona, _fire, new Color(1, .43f, .073f), .94f, 1.83f, .45f, loop: true);
            Ribbon(t, "불길", _flames, _fire, new Color(1, .32f, .048f), .96f, 1.46f, -.27f, loop: true);
            Ribbon(t, "불길 속빛", _flames, _fire, Sun, .84f, .82f, .39f, loop: true, height: .6f);
            Light(t, "열기", _mist, new Color(1, .17f, .04f, .78f), 2.61f, .91f, .04f, floor: true, loop: true);
            Scatter(t, "날리는 불티", _gem, Sun, 93, .059f, .81f, .78f, .09f, .04f, .93f, stream: .86f, loop: true);
        });

        private GameObject StarCrash() => Flowers("StarCrash", t =>
        {
            Flash(t, Ice, .71f, .18f, impact: true);
            Ribbon(t, "충돌 광축", _wake, _jet, Ice, .36f, .22f, 1.25f, height: 1.18f, from: .95f);
            Ribbon(t, "혜성 파편", _spray, _jet, Ice, .79f, .27f, .15f, height: .66f);
            Ribbon(t, "위로 솟는 충격", _burst, _silk, Lilac, .68f, .46f, -2.4f, height: .95f);
            Ribbon(t, "바깥 파동", _corona, _silk, Ice, .91f, .57f, 2.3f, delay: .04f);
            Sparks(t, Ice, 67, .051f, .58f, 1.48f, 1.64f, .08f, .06f, .53f);
            Scatter(t, "흩어진 성운", _gem, Sun, 51, .057f, .94f, .36f, .13f, .72f, 1.41f, .29f, .07f);
        });

        private GameObject Supernova() => Flowers("Supernova", t =>
        {
            Light(t, "폭발 속빛", _mist, Peach, 3.17f, .34f, .98f);
            Light(t, "발밑 반사광", _mist, Peach, 4.16f, .49f, .07f, floor: true);
            Ribbon(t, "폭발 광선", _spray, _jet, Sun, 2.88f, .27f, .13f, .59f, height: .45f);
            Ribbon(t, "빛의 폭풍", _burst, _silk, Peach, 2.45f, .47f, -2.45f, .08f);
            Ribbon(t, "바깥 파동", _corona, _silk, new Color(1, .77f, .42f), 3.07f, .49f, 2.7f, delay: .02f);
            Ribbon(t, "안쪽 파동", _burst, _tide, Lilac, 1.86f, .67f, -1.83f, delay: .09f);
            Sparks(t, Sun, 91, .114f, .49f, 8.6f, 1.89f, .26f, .56f);
            Scatter(t, "흩어지는 빛가루", _gem, Peach, 69, .116f, .74f, .67f, .38f, 4.25f, 2.77f, .61f);
            Scatter(t, "폭풍에 휩쓸린 꽃잎", _petal, Color.white, 43, .117f, .87f, .51f, .25f, 3.31f, 2.9f, .53f);
        });

        private GameObject Rain() => Flowers("PetalRain", t =>
        {
            Ribbon(t, "잎새의 물결", _corona, _tide, Mint, 1.46f, 1.65f, 1.42f);
            Ribbon(t, "피어오르는 샘", _fountain, _tide, Mint, 1.5f, 1.98f, -1.61f, height: 1.37f, from: .24f);
            Ribbon(t, "안쪽 꽃술", _fountain, _tide, new Color(1, .86f, .46f), .95f, 1.28f, -2.13f, delay: .16f);
            Light(t, "발밑 온기", _mist, Mint, 3.4f, 1.26f, .083f, floor: true);
            Light(t, "치유의 빛", _mist, new Color(.27f, .91f, .85f, .62f), 2.42f, 1.49f, .81f);
            Scatter(t, "피어나는 꽃잎", _petal, Color.white, 40, .127f, 1.34f, 1.03f, .05f, .48f, 2.34f, .26f);
            Scatter(t, "꽃비", _petal, Color.white, 75, .119f, 1.89f, 1.63f, 2.5f, .08f, -1.41f, .055f, stream: 1.05f);
            Scatter(t, "새순의 빛", _gem, Mint, 76, .12f, 1.37f, 1.54f, .09f, .05f, 1.9f, stream: 1.14f);
            Scatter(t, "꽃가루", _mist, Sun, 32, .18f, 1.43f, 1.37f, .32f, .09f, 1.82f);
        });
    }
}
