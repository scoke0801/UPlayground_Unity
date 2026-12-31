using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using static UnityEngine.Mathf;

namespace UPlayGround.Editor
{
    public sealed partial class CombatVfxAuthoring
    {
        private const string Bloom = Effects + "StaffBloom/";
        private Material _petal, _gem, _star, _mist, _ray;

        // 투명 영역도 흰색으로 채워 밉 단계에서 가는 선에 검은 테두리가 생기지 않게 한다.
        private Material Mask(string name, int size, Func<float, float, float> coverage)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            try
            {
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; ++y)
                for (int x = 0; x < size; ++x)
                {
                    float a = coverage((2 * x + 1f) / size - 1f, (2 * y + 1f) / size - 1f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)RoundToInt(Clamp01(a) * 255));
                }
                texture.SetPixels32(pixels);
                texture.Apply();
                string path = Bloom + name + ".png";
                Track(path);
                byte[] png = texture.EncodeToPNG();
                if (!File.Exists(path) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path), png))
                {
                    File.WriteAllBytes(path, png);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.mipmapEnabled = true;
                    importer.anisoLevel = 4;
                    importer.SaveAndReimport();
                }
                return BloomMaterial(name, Read<Texture2D>(path), true);
            }
            finally { Object.DestroyImmediate(texture); }
        }

        private Material BloomMaterial(string name, Texture2D texture, bool add)
        {
            string path = Bloom + name + ".mat";
            Track(path);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (!shader) throw new InvalidOperationException("URP 입자 셰이더 누락");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) AssetDatabase.CreateAsset(mat = new Material(shader), path);
            mat.SetTexture("_BaseMap", texture);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1);
            mat.SetFloat("_Blend", add ? 2 : 0);
            mat.SetInt("_Cull", (int)CullMode.Off);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.SetInt("_SrcBlendAlpha", (int)BlendMode.One);
            mat.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetShaderPassEnabled("ShadowCaster", false);
            mat.renderQueue = add ? 3002 : 3000;
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        private static float Radius(float x, float y) => Sqrt(x * x + y * y);

        private void BloomPalette()
        {

            FlowPalette();
            _petal = BloomMaterial("Sakura", Texture2D.whiteTexture, false);
            var blush = new Gradient();
            blush.SetKeys(new[] { new GradientColorKey(new Color(.96f, .12f, .32f), 0),
                new GradientColorKey(new Color(1, .6f, .81f), .39f), new GradientColorKey(Color.white, .92f) },
                new[] { new GradientAlphaKey(.64f, 0), new GradientAlphaKey(1, .44f), new GradientAlphaKey(.85f, 1) });
            _petalMesh = Bake("Petal", r =>
                r.Add(9, u => new Vector3(.12f * u * u, u - .5f, .28f * u * u - .11f * u),
                    u => new Vector3(.62f, 0, .48f * (u - .6f)) * Taper(u) * (.45f + u), tint: blush));
            _mist = Mask("Halo", 128, (x, y) => Pow(Clamp01(1 - Radius(x, y)), 2.6f));
            _gem = Mask("Bud", 128, (x, y) =>
            {
                float r = Radius(x, y);
                return Clamp01((.36f - r) * 5) + .68f * Pow(1 - Clamp01(r), 2);
            });
            _star = Mask("Gleam", 256, (x, y) =>
            {
                float r = Radius(x, y);
                return Pow(Clamp01(1 - Abs(y)), 69) * Pow(1 - Abs(x), 1.6f)
                    + .35f * Pow(Clamp01(1 - Abs(x)), 55) * Pow(1 - Abs(y), 3.6f)
                    + 2.4f * Pow(1 - Clamp01(r), 11) + .5f * Pow(1 - Clamp01(r), 3);
            });
            _ray = Mask("LightShaft", 128, (x, y) =>
                Pow(1 - Abs(x), 4) * Pow(1 - Abs(y), .8f));
        }
    }
}
