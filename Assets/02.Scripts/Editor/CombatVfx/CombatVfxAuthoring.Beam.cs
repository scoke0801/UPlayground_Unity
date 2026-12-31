using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data;
using UPlayGround.Data.Event;
using static UnityEngine.Mathf;
using static UnityEngine.ParticleSystem;

namespace UPlayGround.Editor
{
    public sealed partial class CombatVfxAuthoring
    {
        // 발사 직전까지는 기존 배속을 유지하고 버티는 구간만 늘린다.
        private const float BeamStart = 103f / 30;
        private const float BeamBrace = 3.50f;
        private const float BeamLast = 140f / 30;
        private const float BeamEnd = 4.8f;
        private const float BeamRate = .61f;
        private const float BaseRate = 1.25f;
        private const float BeamSeconds = (BeamBrace - BeamStart) / BaseRate + (BeamEnd - BeamBrace) / BeamRate;
        private const float Reach = 10.15f;
        private static readonly Color River = new(.14f, .69f, 1f);
        private static readonly Color Dawn = new(1, .58f, .16f);

        private Material BeamInk(string name, int layer, float glow, float drift)
        {
            string path = Bloom + name + ".mat";
            Track(path);
            var shader = Shader.Find("UPlayGround/VFX/StaffBloomBeam");
            if (!shader || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("지팡이 광선 셰이더를 확인하세요.");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) AssetDatabase.CreateAsset(mat = new Material(shader), path);
            mat.SetTexture("_Weave", Read<Texture2D>(Bloom + "Weave.png"));
            mat.SetFloat("_Layer", layer);
            mat.SetFloat("_Intensity", glow);
            mat.SetFloat("_Drift", drift);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        private static Vector3 BeamRadial(float angle) => new(Cos(angle), Sin(angle), 0);

        private Mesh Sheet(string name, int count, float width, float twist)
        {
            return Bake(name, r =>
            {
                for (int i = 0; i < count; i++)
                {
                    float a = PI * i / count;
                    r.Add(112, u => new Vector3(.041f * Sin(16 * u + a), .065f * Sin(13 * u - a), u * Reach),
                        u => BeamRadial(a + twist * u + .14f * Sin(u * 18)) *
                            (width * (1 + .8f * Exp(-10 * u) + .16f * Sin(23 * u + a))));
                }
            });
        }

        private Mesh Spiral(string name, bool electric)
        {
            return Bake(name, r =>
            {
                int n = electric ? 6 : 4;
                for (int i = 0; i < n; i++)
                {
                    float a = 2 * PI * i / n;
                    float twist = (electric ? -9 : 16) + 3.4f * Cos(a);
                    Vector3 Dir(float u) => BeamRadial(a + twist * u + .41f * Sin(14 * u + a));
                    float Jitter(float u) => electric ?
                        .065f * Sin(139 * u + a) + .031f * Cos(234 * u - 2 * a) : .042f * Sin(37 * u - a);
                    float RadiusAt(float u) => .18f + (.26f + .18f * Cos(15 * u + a)) * Taper(u) +
                        .26f * Exp(-11 * u) + Jitter(u);
                    r.Add(electric ? 88 : 128,
                        u => Vector3.forward * (Reach * u) + Dir(u) * RadiusAt(u),
                        u => (Dir(u) + .73f * BeamRadial(a + twist * u + 1.57f)) *
                            ((electric ? .063f : i == 0 ? .37f : .16f) *
                            (.58f + .39f * Cos(27 * u - a)) * (.73f + .34f * Taper(u))));
                }
            });
        }

        // 정면에서 보이는 소용돌이가 진행 축을 따라 접혀 들어가도록 곡선을 굽는다.
        private Mesh Vortex()
        {
            return Bake("RayIntake", r =>
            {
                for (int i = 0; i < 17; ++i)
                {
                    float a = i * 2.4f;
                    Vector3 Dir(float u) => BeamRadial(a + (2.95f + .53f * Sin(a)) * u);
                    r.Add(55, u => Dir(u) * ((.79f + .092f * Cos(a)) * Pow(1 - u, .91f) + .08f)
                            + Vector3.forward * (.27f - .48f * Taper(u) + 1.71f * u * u),
                        u => (Dir(u) + .77f * Vector3.forward) * (i % 3 == 0 ? .49f : .16f) * Taper(u));
                }
            });
        }

        private static void Shaft(Transform parent, string name, Mesh mesh, Material mat, float spin,
            float size = 1, float lift = 0)
        {
            var ps = Layer(parent, name, mat, Color.white, BeamSeconds, size, 1);
            ps.transform.localPosition = Vector3.up * lift;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.enableGPUInstancing = false;
            renderer.alignment = ParticleSystemRenderSpace.Local;
            renderer.mesh = mesh;
            Spin(ps, spin);
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.cyan, 0),
                new GradientColorKey(Color.cyan, .19f), new GradientColorKey(Color.white, .77f) },
                new[] { new GradientAlphaKey(.9f, 0), new GradientAlphaKey(1, .07f),
                    new GradientAlphaKey(.88f, .62f), new GradientAlphaKey(1, .9f), new GradientAlphaKey(0, 1) });
            var fade = ps.colorOverLifetime;
            fade.color = gradient;
            // 광축은 첫 판정부터 전장에 걸친다. 반경만 팽창시켜 공격과 발광을 일치시킨다.
            var s = ps.sizeOverLifetime;
            s.enabled = s.separateAxes = true;
            s.x = s.y = new MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .28f, 0, 22),
                new Keyframe(.071f, 1.07f), new Keyframe(.22f, .81f), new Keyframe(.56f, 1.06f),
                new Keyframe(.77f, .94f), new Keyframe(.901f, 1.26f), new Keyframe(1, .12f)));
            s.z = new MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 1));
        }

        private GameObject BeamBody()
        {
            var spine = Sheet("RaySpine", 2, .5f, 1.17f);
            var gas = Sheet("RayMantle", 3, 1.22f, -3.76f);
            var ribbons = Spiral("RaySilk", false);
            var current = Spiral("RayCurrent", true);
            var intake = Vortex();
            var reflection = Bake("RayReflection", r => r.Add(18,
                u => Vector3.forward * (Reach * u), u => Vector3.right * (1.61f + .43f * Cos(9 * u))));
            var pearl = BeamInk("RayPearl", 0, 1.24f, 1.23f);
            var haze = BeamInk("RayHaze", 1, .77f, .97f);
            var silk = BeamInk("RayGlaze", 2, 1.67f, .86f);
            var bolt = BeamInk("RayVoltage", 3, 2.43f, 1.17f);
            var floor = BeamInk("RayFloor", 4, .41f, .94f);
            return Flowers("BloomRay", t =>
            {
                Shaft(t, "백색 광심", spine, pearl, -.62f);
                Shaft(t, "바깥 기류", gas, haze, 1.56f);
                Shaft(t, "감기는 나선", ribbons, silk, -5.91f);
                Shaft(t, "갈라지는 전류", current, bolt, 3.87f);
                Shaft(t, "전방으로 모이는 기류", intake, silk, -4.92f, .91f);
                Shaft(t, "땅에 비친 빛", reflection, floor, 0, lift: -.949f);
                Flash(t, River, .83f);
                Light(t, "방출광", _mist, River, 2.26f, .38f, loop: true);
                Light(t, "꽃술 속빛", _gem, Color.white, .64f, .29f, loop: true);
                var ion = Scatter(t, "빛살", _gem, Ice, 132, .069f, .69f, .79f, 0, .37f, .15f,
                    stream: BeamSeconds - .28f, thickness: .41f);
                var shape = ion.shape;
                shape.rotation = Vector3.zero;
                var vel = ion.velocityOverLifetime;
                vel.z = new MinMaxCurve(6, 14);
                var trail = ion.GetComponent<ParticleSystemRenderer>();
                trail.renderMode = ParticleSystemRenderMode.Stretch;
                trail.lengthScale = 1.77f;
                trail.velocityScale = .036f;
                var flakes = Scatter(t, "흩어지는 꽃잎", _petal, Color.white, 52, .128f, 1.18f, .68f, -.64f,
                    1.7f, 2.26f, .37f, stream: 1.48f);
                var wind = flakes.velocityOverLifetime;
                wind.z = new MinMaxCurve(2, 6);
            }, true);
        }

        private GameObject BeamPrayer()
        {
            return Flowers("BloomWellspring", t =>
            {
                Ribbon(t, "물결", _corona, _silk, River, 2.12f, 2.47f, 1.83f);
                Ribbon(t, "안쪽 파동", _corona, _tide, Ice, 1.62f, 1.82f, -2.2f, delay: .18f);
                Ribbon(t, "꽃을 감싸는 바람", _fountain, _tide, Ice, 1.22f, 2.1f, -2.7f, height: 1.78f);
                Light(t, "발밑", _mist, River, 3.68f, 1.98f, .062f, floor: true);
                Scatter(t, "오르는 꽃잎", _petal, Color.white, 65, .107f, 1.32f, 1.05f, .06f, .41f, 1.88f,
                    .08f, stream: 1.1f);
                Scatter(t, "피어나는 이슬", _gem, Ice, 99, .083f, 1.21f, 1.51f, .08f, .12f, 2.14f,
                    stream: 1.14f);
            }, true);
        }

        private GameObject BeamSeed()
        {
            return Flowers("BloomPearl", t =>
            {
                Light(t, "응축되는 빛", _mist, River, 1.79f, .42f, loop: true);
                Light(t, "빛의 핵", _gem, Color.white, .41f, .33f, loop: true);
                Light(t, "광망", _star, Ice, 1.76f, .58f, turn: .47f, loop: true);
                Ribbon(t, "꽃봉오리", _curl, _silk, Ice, .46f, .71f, 4.6f, loop: true);
                Ribbon(t, "감겨드는 물결", _curl, _tide, Lilac, .65f, .89f, -3.3f, loop: true, axial: true);
                var dew = Scatter(t, "모이는 이슬", _gem, Ice, 49, .075f, .47f, .86f, 0, 0, 0,
                    stream: .51f, loop: true, thickness: .24f);
                var shape = dew.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                var main = dew.main;
                main.startSpeed = new MinMaxCurve(-2.35f, -1.79f);
            }, true);
        }

        private GameObject Strike(bool finish)
        {
            return Flowers(finish ? "BloomFlare" : "BloomContact", t =>
            {
                Color color = finish ? Dawn : Ice;
                float scale = finish ? 1.63f : .93f;
                Flash(t, color, scale, 1.03f);
                Ribbon(t, "터지는 빛", _spray, _jet, color, scale * 1.46f, .34f, .18f, .86f);
                Sparks(t, color, (short)(finish ? 76 : 39), .092f, .71f, 4.35f, 2.52f, .19f, .96f, .76f);
                if (!finish) return;
                Ribbon(t, "마지막 파동", _corona, _silk, Dawn, 2.17f, .76f, 2.1f, .035f);
                Ribbon(t, "흩어지는 빛", _burst, _silk, Lilac, 1.85f, .57f, -3.35f, .18f);
                Scatter(t, "남은 빛가루", _gem, Sun, 74, .094f, 1.14f, .49f, .65f, 2.16f, 3.4f, .47f);
                Scatter(t, "꽃비", _petal, Color.white, 38, .148f, 1.18f, .54f, .2f, 2.8f, 3.25f, .55f);
            });
        }

        // 가벼운 돌조각의 불규칙한 단면은 한 번 굽고 비행과 회전은 입자 모듈이 담당한다.
        private Mesh Chip()
        {
            const string path = Bloom + "RayChip.asset";
            Track(path);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) AssetDatabase.CreateAsset(mesh = new Mesh { name = "RayChip" }, path);
            mesh.Clear();
            mesh.vertices = new[] { new Vector3(-.54f, 0, -.18f), new Vector3(.26f, .08f, -.37f),
                new Vector3(.49f, .01f, .32f), new Vector3(-.31f, -.1f, .4f), new Vector3(.08f, .21f, .07f),
                new Vector3(-.1f, -.19f, -.03f) };
            var warm = new Color(.47f, .37f, .33f);
            var dark = new Color(.19f, .19f, .29f);
            mesh.colors = new[] { warm, dark, dark, warm, new Color(.86f, .67f, .54f), dark };
            mesh.triangles = new[] { 1,0,4, 2,1,4, 3,2,4, 0,3,4, 0,1,5, 1,2,5, 2,3,5, 3,0,5 };
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;
        }

        private GameObject Gust()
        {
            var stone = Chip();
            return Flowers("BloomGust", t =>
            {
                Light(t, "충격의 반사광", _mist, Ice, 3.21f, .45f, .05f, floor: true);
                Ribbon(t, "바람의 발자국", _corona, _tide, Ice, 1.73f, .46f, 1.84f);
                var chips = Scatter(t, "흙과 돌", _petal, Color.white, 17, .177f, .84f, .65f, .03f, 2.3f, 3.9f, 1.06f);
                var main = chips.main;
                main.startColor = new MinMaxGradient(new Color(.37f,.38f,.49f), Color.white);
                chips.GetComponent<ParticleSystemRenderer>().mesh = stone;
                var gust = chips.velocityOverLifetime;
                gust.z = new MinMaxCurve(.98f, 2.14f);
                var winds = Scatter(t, "지면을 스치는 바람", _mist, new Color(.64f,.79f,1,.34f),
                    46, .41f, .66f, .92f, .083f, .92f, .29f, stream: .39f);
                var vel = winds.velocityOverLifetime;
                vel.z = new MinMaxCurve(3, 7);
                var streak = winds.GetComponent<ParticleSystemRenderer>();
                streak.renderMode = ParticleSystemRenderMode.Stretch;
                streak.velocityScale = .18f;
                streak.lengthScale = 2.8f;
            });
        }

        private CameraSnapshotProfile BeamCamera()
        {
            const string folder = Data + "Combat/WeaponPresentation/CameraSnapshots/";
            const string path = folder + "CameraSnapshot_Bom_Beam.asset";
            Track(path);
            if (!File.Exists(path) && !AssetDatabase.CopyAsset(folder + "CameraSnapshot_Ultimate_Staff.asset", path))
                throw new InvalidOperationException(path);
            var camera = Edit<CameraSnapshotProfile>(path);
            camera.sequenceName = "Ultimate.BloomBeam";
            void Set(string name, Vector3 eye, Vector3 target, float fov, float roll)
            {
                var shot = camera.shots.Single(s => s.shotName == name);
                shot.position = eye;
                shot.rotationEuler = (Quaternion.LookRotation(target - eye) * Quaternion.Euler(0,0,roll)).eulerAngles;
                shot.fieldOfView = fov;
            }
            Set("Lift", new Vector3(.71f, .94f, 3.19f), new Vector3(0, 1.36f, .03f), 49, -6);
            Set("Gather", new Vector3(1.61f, .97f, 2.71f), new Vector3(.12f, 1.67f, .06f), 48, -8);
            Set("Aim", new Vector3(3.1f, 1.21f, .68f), new Vector3(.12f, 1.38f, .21f), 46, -6);
            Set("Release", new Vector3(3.49f, 1.67f, -2.92f), new Vector3(0, 1.04f, 1.85f), 48, 2);
            Set("Beam", new Vector3(6.02f, 1.89f, 1.92f), new Vector3(0, 1.08f, 3.36f), 45, 4);
            Set("Recover", new Vector3(1.48f, 1.86f, -3.78f), new Vector3(0, 1, 1.42f), 47, 0);
            return camera;
        }

        private void AuthorStaffBeam()
        {
            // 승인된 스킬의 공용 재질과 메시는 읽기 전용으로 사용한다.
            if (!_petal)
            {
                _petal = Read<Material>(Bloom + "Sakura.mat");
                _petalMesh = Read<Mesh>(Bloom + "Petal.asset");
                _gem = Read<Material>(Bloom + "Bud.mat");
                _mist = Read<Material>(Bloom + "Halo.mat");
                _star = Read<Material>(Bloom + "Gleam.mat");
                _jet = Read<Material>(Bloom + "Jet.mat");
                _silk = Read<Material>(Bloom + "Silk.mat");
                _tide = Read<Material>(Bloom + "Surf.mat");
                _curl = Read<Mesh>(Bloom + "Eddy.asset");
                _spray = Read<Mesh>(Bloom + "Ejecta.asset");
                _corona = Read<Mesh>(Bloom + "Ripples.asset");
                _burst = Read<Mesh>(Bloom + "Corona.asset");
                _fountain = Read<Mesh>(Bloom + "Spring.asset");
            }

            const string path = Player + "Signature/Staff_FinalArt.asset";
            var asset = _edited.OfType<MotionSetAsset>().FirstOrDefault(x => AssetDatabase.GetAssetPath(x) == path)
                ?? Edit<MotionSetAsset>(path);
            var motion = asset.motionSet;
            var track = motion.globalEvents;
            var hits = track.OfType<BeginCollisionEvent>().OrderBy(e => e.startTime).ToArray();
            if (hits.Length != 8 || Abs(hits[0].startTime - BeamStart) > .001f || Abs(hits[7].startTime - BeamLast) > .001f)
                throw new InvalidOperationException("광선 타격 시각이 달라졌습니다.");
            var speed = motion.curves.Single(c => c.channel == MotionCurveChannel.PlaybackRate);
            speed.steppedRate = true;
            float duration = motion.motions[0].clipEndTime;
            Keyframe Rate(float time, float value) => new(time / duration, value, Infinity, Infinity);
            speed.curve = new AnimationCurve(Rate(0, BaseRate), Rate(BeamBrace, BeamRate), Rate(4.82f, BaseRate));
            track.OfType<CameraSnapshotSequenceEvent>().Single().profile = BeamCamera();
            track.RemoveAll(e => e is BeginParticleEvent fx && fx.particlePrefab &&
                (fx.particlePrefab.name.StartsWith("YeonHoa_Impulse", StringComparison.Ordinal)
                    || AssetDatabase.GetAssetPath(fx.particlePrefab).StartsWith(Bloom + "Bloom", StringComparison.Ordinal)));
            track.Add(new BeginParticleEvent
            {
                particlePrefab = BeamPrayer(), startTime = .29f, endTime = BeamStart,
                offset = Vector3.up * .042f, attachToTarget = true, destroyOnFinish = true
            });
            track.Add(new BeginParticleEvent
            {
                particlePrefab = BeamSeed(), startTime = 1.31f, endTime = BeamStart + .04f,
                spawnPointName = "Staff", offset = Vector3.up * .73f, attachToTarget = true, destroyOnFinish = true
            });
            // 파지한 상태에서 측정한 꽃술의 중앙. 강한 반동에도 진행 방향은 판정의 전방축으로 유지한다.
            track.Add(new BeginParticleEvent
            {
                particlePrefab = BeamBody(), startTime = BeamStart, endTime = BeamEnd,
                offset = new Vector3(.074f, 1.034f, .727f), attachToTarget = true, destroyOnFinish = true
            });
            void Pulse(GameObject effect, float time, float distance, bool contact)
            {
                track.Add(new BeginParticleEvent
                {
                    particlePrefab = effect, startTime = time, endTime = time + .01f,
                    offset = Vector3.forward * distance, useCurrentHitTarget = contact,
                    projectToGround = !contact, groundProbeDistance = 3, groundLayers = 9,
                    attachToTarget = false, destroyOnFinish = false, particleLifeTime = 1.65f, poolCapacity = 4
                });
            }
            var gust = Gust();
            Pulse(gust, BeamStart, 1.12f, false);
            Pulse(gust, BeamStart + .127f, 3.31f, false);
            Pulse(gust, BeamLast - .071f, 1.74f, false);
            var contact = Strike(false);
            foreach (var index in new[] { 0, 3, 5 })
                Pulse(contact, hits[index].startTime + .022f, 10.83f, true);
            Pulse(Strike(true), BeamLast + .024f, 10.83f, true);
        }
    }
}
