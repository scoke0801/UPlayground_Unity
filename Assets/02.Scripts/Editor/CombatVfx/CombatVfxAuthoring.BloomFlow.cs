using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static UnityEngine.ParticleSystem;

namespace UPlayGround.Editor
{
    public sealed partial class CombatVfxAuthoring
    {
        private Material _silk, _jet, _fire, _tide;
        private Mesh _curl, _corona, _burst, _coil, _wake, _flames, _fountain, _spray;

        // 각 띠를 하나의 메시로 굽는다. 플레이 중에는 메시 생성과 정점 갱신이 없다.
        private sealed class Ribbons
        {
            private readonly List<Vector3> _points = new();
            private readonly List<Vector2> _uv = new();
            private readonly List<Color32> _colors = new();
            private readonly List<int> _faces = new();

            public void Add(int steps, Func<float, Vector3> center, Func<float, Vector3> span,
                float alpha = 1, Gradient tint = null)
            {
                for (int i = 0; i <= steps; i++)
                {
                    float u = (float)i / steps;
                    var pos = center(u);
                    var width = span(u) * .5f;
                    int k = _points.Count;
                    _points.Add(pos - width);
                    _points.Add(pos + width);
                    _uv.Add(new Vector2(u, 0));
                    _uv.Add(new Vector2(u, 1));
                    Color32 c = tint == null ? new Color(1, 1, 1, alpha) : tint.Evaluate(u);
                    _colors.Add(c);
                    _colors.Add(c);
                    if (i == 0) continue;
                    _faces.Add(k - 2); _faces.Add(k); _faces.Add(k - 1);
                    _faces.Add(k); _faces.Add(k + 1); _faces.Add(k - 1);
                }
            }

            public void Write(Mesh mesh)
            {
                mesh.Clear();
                mesh.SetVertices(_points);
                mesh.SetUVs(0, _uv);
                mesh.SetColors(_colors);
                mesh.SetTriangles(_faces, 0);
                mesh.RecalculateBounds();
            }
        }

        private Mesh Bake(string name, Action<Ribbons> draw)
        {
            string path = Bloom + name + ".asset";
            Track(path);
            var strips = new Ribbons();
            draw(strips);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) AssetDatabase.CreateAsset(mesh = new Mesh { name = name }, path);
            strips.Write(mesh);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;
        }

        // 세 채널에 파장이 다른 주기적 노이즈를 저장한다. UV 경계에서 밝기가 튀지 않게 한다.
        private Texture2D Weave()
        {
            const int size = 256;
            const string path = Bloom + "Weave.png";
            Track(path);
            float Tile(float x, float y, float scale)
            {
                float u = x * scale + 7.13f, v = y * scale + 9.71f;
                float a = Lerp(PerlinNoise(u, v), PerlinNoise(u - scale, v), x);
                float b = Lerp(PerlinNoise(u, v - scale), PerlinNoise(u - scale, v - scale), x);
                return Clamp01(.5f + 1.35f * (Lerp(a, b, y) - .5f));
            }
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false, true);
            try
            {
                var pixels = new Color32[size * size];
                for (int i = 0; i < pixels.Length; i++)
                {
                    float u = (i % size) / (float)size, v = (i / size) / (float)size;
                    pixels[i] = new Color(Tile(u, v, 4), Tile(u, v, 13), Tile(u, v, 38));
                }
                tex.SetPixels32(pixels);
                tex.Apply();
                byte[] png = tex.EncodeToPNG();
                if (!File.Exists(path) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path), png))
                {
                    File.WriteAllBytes(path, png);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.sRGBTexture = false;
                    importer.mipmapEnabled = true;
                    importer.SaveAndReimport();
                }
                return Read<Texture2D>(path);
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
        }

        private static Vector3 Radial(float angle) => new(Cos(angle), 0, Sin(angle));
        private static float Taper(float u) => Pow(Max(0, Sin(PI * u)), .65f);

        private void FlowPalette()
        {
            var noise = Weave();
            var shader = Shader.Find("UPlayGround/VFX/StaffBloomFlow");
            if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("흐름 셰이더 누락 또는 오류");
            Material Flow(string name, float speed, float grain, float heat, float warp, float edge)
            {
                string path = Bloom + name + ".mat";
                Track(path);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat) AssetDatabase.CreateAsset(mat = new Material(shader), path);
                mat.SetTexture("_Flow", noise);
                mat.SetFloat("_Speed", speed);
                mat.SetFloat("_Grain", grain);
                mat.SetFloat("_Heat", heat);
                mat.SetFloat("_Warp", warp);
                mat.SetFloat("_Edge", edge);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
                return mat;
            }

            _silk = Flow("Silk", .64f, .57f, 1.65f, .36f, 1.82f);
            _tide = Flow("Surf", .23f, .65f, 1.17f, .67f, 1.37f);
            _fire = Flow("Ember", .56f, .52f, 1.86f, 1.84f, .34f);
            _jet = Flow("Jet", 1.57f, .29f, 2.37f, .21f, 2.49f);
            var up = Vector3.up;

            _curl = Bake("Eddy", r =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = 2.4f * i;
                    var tilt = Quaternion.Euler(-15 + i * 19, 0, i * 17);
                    Vector3 Dir(float u) => tilt * Radial(a + 5 * u);
                    r.Add(40, u => Dir(u) * (.15f + .9f * u),
                        u => (.22f - .035f * i) * Taper(u) * (Dir(u) + tilt * up));
                }
            });
            _corona = Bake("Ripples", r =>
            {
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 2.39f;
                    float radius = .94f - .055f * (i % 4);
                    Vector3 Dir(float u) => Radial(a + (2.6f + .87f * Sin(a)) * u);
                    r.Add(40, u => Dir(u) * (radius + .09f * u) + up * (.029f + .08f * u * u),
                        u => (Dir(u) + up * .29f) * (i % 3 == 0 ? .156f : .045f) * Taper(u), .68f + .28f * Cos(a));
                }
            });
            _burst = Bake("Corona", r =>
            {
                for (int i = 0; i < 11; i++)
                {
                    float a = 2.4f * i, h = .133f + .101f * Cos(7 * a);
                    Vector3 Dir(float u) => Radial(a + u * (1.05f + .62f * Sin(a)));
                    r.Add(26, u => Dir(u) * (.17f + u * (.75f + .12f * Cos(a * 11))) + up * (.08f + h * u * u),
                        u => (up + Dir(u) * .57f) * (i % 3 == 0 ? .207f : .073f) * Taper(u));
                }
            });
            // 투사 방향은 로컬 +Z, 낙하 시에는 같은 메시를 아래로 돌려 쓴다.
            _coil = Bake("Spindle", r =>
            {
                for (int i = 0; i < 4; i++)
                {
                    float phase = i * 2.4f;
                    Vector3 Dir(float u) => new(Cos(phase + u * 6), Sin(phase + u * 6), 0);
                    r.Add(48, u => Vector3.forward * (.15f - (1.65f + .27f * Cos(phase)) * u) +
                        Dir(u) * (.137f + .043f * Cos(phase)) * Taper(u) * (1.92f - 1.47f * u),
                        u => (Dir(u) + Dir(u + .24f) * .64f) * (i % 2 == 0 ? .132f : .046f) * Taper(u));
                }
            });
            _wake = Bake("Meteor", r =>
            {
                for (int i = 0; i < 11; ++i)
                {
                    var v = Radial(i * 2.4f);
                    float len = 2.54f + .91f * Cos(i * 2.4f);
                    r.Add(22, u => up * (u * len) + v * (.052f + .18f * u),
                        u => (v + Radial(i * 2.4f + 1.57f)) * (i % 3 == 0 ? .116f : .023f) * (1 - u));
                }
            });
            _flames = Bake("Flames", r =>
            {
                for (int i = 0; i < 37; i++)
                {
                    float a = 2.4f * i, b = .62f + .36f * Sin(i * 7.7f);
                    float h = .19f + .157f * Cos(i * 1.9f);
                    r.Add(12, u => Radial(a + .097f * Sin(5 * u + a)) * (b + .11f * u) + up * (.009f + h * u),
                        u => Radial(a + 1.57f) * .36f * Pow(1 - u, .82f));
                }
            });
            _fountain = Bake("Spring", r =>
            {
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 2.39f, h = .61f + .35f * Cos(5 * a);
                    Vector3 Dir(float u) => Radial(a + u * 3.42f);
                    r.Add(42, u => Dir(u) * (.31f + .52f * Taper(u) + .33f * u) + up * (h * u * u + .034f),
                        u => (up + Dir(u) * .68f) * (i % 3 == 0 ? .15f : .035f) * Taper(u));
                }
            });
            _spray = Bake("Ejecta", r =>
            {
                for (int i = 0; i < 29; i++)
                {
                    float a = 2.3999f * i;
                    var dir = Radial(a) * (.65f + .36f * Sin(a * 17)) + up * (.5f + .47f * Cos(a * 4));
                    float width = i % 5 == 0 ? .056f : .019f;
                    r.Add(7, u => dir * (u + .04f), u => (Radial(a + 1.57f) + up * .45f) * width * Taper(u) * (1.27f - u));
                }
            });
        }

        private void Ribbon(Transform t, string name, Mesh mesh, Material mat, Color tint, float size,
            float life, float spin, float y = 0, float delay = 0, bool loop = false, bool axial = false,
            float height = 1, float from = .09f)
        {
            var ps = Layer(t, name, mat, tint, life, size, 1, loop);
            ps.transform.localPosition = Vector3.up * y;
            var main = ps.main;
            main.startDelay = delay;
            main.startSize3D = true;
            main.startSizeX = main.startSizeZ = size;
            main.startSizeY = size * height;
            main.startRotation3D = true;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.alignment = ParticleSystemRenderSpace.Local;
            r.mesh = mesh;
            r.enableGPUInstancing = false;
            var rot = ps.rotationOverLifetime;
            rot.enabled = rot.separateAxes = true;
            rot.y = axial ? 0 : spin;
            rot.z = axial ? spin : 0;
            var grow = ps.sizeOverLifetime;
            grow.enabled = true;
            if (loop)
            {
                main.duration = life * .75f;
                grow.size = new MinMaxCurve(1, AnimationCurve.Linear(0, .93f, 1, 1.07f));
                if (mat != _fire) return;
                // 불씨가 교대할 때 두 층의 밝기가 합쳐져 과하게 튀지 않도록 교차시킨다.
                var opacity = new Gradient();
                opacity.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.77f, .25f),
                        new GradientAlphaKey(.77f, .75f), new GradientAlphaKey(0, 1) });
                var fade = ps.colorOverLifetime;
                fade.color = opacity;
            }
            else
            {
                grow.size = new MinMaxCurve(1, new AnimationCurve(new Keyframe(0, from, 0, (1 - from) * 4),
                    new Keyframe(.53f, .93f, .33f, .33f), new Keyframe(1, 1)));
            }
        }
    }
}
