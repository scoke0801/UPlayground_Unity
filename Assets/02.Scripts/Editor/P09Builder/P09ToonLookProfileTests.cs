#if UNITY_INCLUDE_TESTS
using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace UPlayGround.Editor.P09Builder.Tests
{
    /// <summary>얼굴 분리와 반복 적용, 잘못된 프로파일의 부분 적용 방지를 검사한다.</summary>
    public sealed class P09ToonLookProfileTests
    {
        private const string ProfilePath = "Assets/10.Datas/Actor/ScenarioResidents/ToonLook/P09_Daon_ToonLook.asset";

        [TestCase(BuilderSex.Female)]
        [TestCase(BuilderSex.Male)]
        public void 기본_외형은_성별을_바꿔도_얼굴과_몸의_세_피부색을_유지한다(BuilderSex sex)
        {
            var catalog = new P09AssetCatalog();
            catalog.Refresh();
            var config = new CharacterBuildConfig { Sex = sex };
            var other = sex == BuilderSex.Male ? BuilderSex.Female : BuilderSex.Male;
            var root = new GameObject("피부 확인");
            try
            {
                var body = root.AddComponent<MeshRenderer>();
                var face = new GameObject("얼굴").AddComponent<MeshRenderer>();
                face.transform.SetParent(root.transform);
                face.sharedMaterial = body.sharedMaterial = catalog.FindSkin(sex, 1).Material;
                foreach (var (id, suffix) in new[] { (2, "_Bright"), (1, ""), (3, "_Dark") })
                {
                    config.SkinColorSo = catalog.FindSkin(other, id);
                    Assert.That(config.SkinColorSo, Is.Not.Null);
                    AppearanceApplier.Apply(root, config, catalog);
                    Assert.That(body.sharedMaterial.name, Is.EqualTo($"P09_{sex}_Skin{suffix}_SilkFace"));
                    Assert.That(body.sharedMaterial.mainTexture.name, Is.EqualTo($"P09_{sex}_Body{suffix}_Diff"));
                    Assert.That(face.sharedMaterial, Is.SameAs(body.sharedMaterial));
                }
                config.ToonLookProfile = AssetDatabase.LoadAssetAtPath<P09ToonLookProfileSO>(ProfilePath);
                Assert.That(config.ResolveToonLook(), Is.SameAs(config.ToonLookProfile));
                config.ExternalModelPrefab = root;
                Assert.That(config.ResolveToonLook(), Is.SameAs(P09ToonLookProfileSO.LoadDefault()));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void 외부_모델과_전용_프로파일은_공용_슬롯만_기본값으로_보완한다(bool external)
        {
            var root = new GameObject("Female_Face_02");
            try
            {
                var profile = AssetDatabase.LoadAssetAtPath<P09ToonLookProfileSO>(ProfilePath);
                var standard = P09ToonLookProfileSO.LoadDefault();
                var eye = standard.bindings.Single(b => b.source.name == "P09_Eye_Cyan");
                var skin = profile.bindings[0].source;
                var unique = profile.Resolve(root.name, skin);
                var renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = new[] { external ? unique : skin, eye.source };
                var config = new CharacterBuildConfig { Sex = BuilderSex.Female, ToonLookProfile = profile,
                    ExternalModelPrefab = external ? root : null };
                var catalog = new P09AssetCatalog();
                for (int i = 0; i < 2; i++)
                {
                    AppearanceApplier.Apply(root, config, catalog);
                    Assert.That(renderer.sharedMaterials[0], Is.SameAs(unique));
                    Assert.That(renderer.sharedMaterials[1], Is.SameAs(eye.replacement));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void 얼굴_조건은_공용_피부보다_우선하고_전용_눈은_지정한_얼굴에만_적용한다()
        {
            var profile = AssetDatabase.LoadAssetAtPath<P09ToonLookProfileSO>(ProfilePath);
            Assert.That(profile, Is.Not.Null);
            profile.ValidateBindings();
            Material source = profile.bindings[0].source;
            Assert.That(profile.Resolve("Female_Face_01", source), Is.SameAs(profile.bindings[1].replacement));
            Assert.That(profile.Resolve("Female_Face_02", source).name, Is.EqualTo("Daon_Face_Skin"));
            Assert.That(profile.Resolve("Fem_Armor_005_Chest", source), Is.SameAs(profile.bindings[0].replacement));
            var eye = AssetDatabase.LoadAssetAtPath<Material>("Assets/ExternalAssets/Character/P09_Modular_Humanoid/Model_DATA/Materials/Common/Eye/P09_Eye_Yellow.mat");
            Assert.That(eye, Is.Not.Null);
            Assert.That(profile.Resolve("Female_Face_01", eye), Is.SameAs(eye));
            Assert.That(profile.Resolve("Female_Face_02", eye).mainTexture.name, Is.EqualTo("Daon_Eye_Hazel"));
        }

        [Test]
        public void 반복_적용은_슬롯과_텍스처를_바꾸지_않는다()
        {
            var profile = AssetDatabase.LoadAssetAtPath<P09ToonLookProfileSO>(ProfilePath);
            var root = new GameObject("Female_Face_02");
            try
            {
                var renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = new[] { profile.bindings[0].source, null };
                // 전용 몸과 눈은 독립적인 텍스처를 쓴다. 적용 중 원본과 교체본 모두 변하지 않아야 한다.
                var materials = profile.bindings.SelectMany(b => new[] { b.source, b.replacement }).Distinct();
                // 셰이더 이식 전의 저장 슬롯이 남아 있어도 현재 셰이더에서 유효한 속성만 읽는다.
                var textures = materials.ToDictionary(m => m, m => m.GetTexturePropertyNames()
                    .Where(k => m.HasProperty(k)).Distinct().ToDictionary(k => k, k => m.GetTexture(k)));
                Assert.That(profile.Apply(root), Is.EqualTo(1));
                Assert.That(profile.Apply(root), Is.Zero);
                Assert.That(renderer.sharedMaterials.Length, Is.EqualTo(2));
                Assert.That(renderer.sharedMaterials[1], Is.Null);
                foreach (var pair in textures)
                    foreach (var entry in pair.Value)
                        Assert.That(pair.Key.GetTexture(entry.Key), Is.SameAs(entry.Value), entry.Key);

                var faces = profile.bindings.Where(b => b.source == profile.bindings[0].source &&
                    !string.IsNullOrEmpty(b.rendererPrefix)).ToArray();
                Assert.That(faces, Is.Not.Empty);
                foreach (var binding in faces)
                {
                    var standard = P09ToonLookProfileSO.LoadDefault().Resolve("Female_Face_02", binding.source);
                    Assert.That(standard, Is.Not.SameAs(binding.source));
                    Assert.That(binding.replacement.mainTexture, Is.Not.SameAs(binding.source.mainTexture));
                    foreach (string property in binding.source.GetTexturePropertyNames())
                    {
                        if (!binding.source.HasProperty(property)) continue;
                        var original = binding.source.GetTexture(property);
                        var replacement = binding.replacement.GetTexture(property);
                        if (replacement == original) continue;
                        StringAssert.StartsWith("Female_Face_", binding.rendererPrefix);
                        if (property == "_ShadowStrengthMask" || property == "_RimShadeMask")
                        {
                            Assert.That(replacement, Is.SameAs(standard.GetTexture(property)));
                            continue;
                        }
                        Assert.That(original, Is.SameAs(binding.source.GetTexture("_MainTex")), property);
                        string path = AssetDatabase.GetAssetPath(replacement);
                        StringAssert.StartsWith("Assets/10.Datas/Actor/ScenarioResidents/ToonLook/Textures/", path);
                        using (var hash = System.Security.Cryptography.SHA256.Create())
                            CollectionAssert.AreEqual(hash.ComputeHash(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(standard.mainTexture))), hash.ComputeHash(System.IO.File.ReadAllBytes(path)));
                        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                        Assert.That(importer.GetPlatformTextureSettings("Standalone").maxTextureSize, Is.EqualTo(4096));
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void 이미_교체된_공용_피부도_얼굴_조건을_다시_평가한다()
        {
            var profile = AssetDatabase.LoadAssetAtPath<P09ToonLookProfileSO>(ProfilePath);
            var body = profile.bindings[0].replacement;
            var face = profile.bindings.Single(b => b.source == profile.bindings[0].source &&
                b.rendererPrefix == "Female_Face_02").replacement;
            Assert.That(profile.Resolve("Female_Face_01", body), Is.SameAs(profile.bindings[1].replacement));
            Assert.That(profile.Resolve("Female_Face_02", body), Is.SameAs(face));
            Assert.That(profile.Resolve("Body", face), Is.SameAs(body));
            Assert.That(profile.Resolve("Female_Face_02", face), Is.SameAs(face));
        }

        [Test]
        public void 교체_재질의_원본이_모호하면_적용을_거부한다()
        {
            var saved = AssetDatabase.LoadAssetAtPath<P09ToonLookProfileSO>(ProfilePath);
            var profile = ScriptableObject.CreateInstance<P09ToonLookProfileSO>();
            try
            {
                profile.bindings = new[] { saved.bindings[0], new P09ToonLookProfileSO.MaterialBinding
                {
                    source = saved.bindings[2].source,
                    replacement = saved.bindings[0].replacement
                } };
                Assert.Throws<InvalidOperationException>(() => profile.ValidateBindings());
            }
            finally { UnityEngine.Object.DestroyImmediate(profile); }
        }

        [Test]
        public void 잘못된_후속_연결이_있으면_먼저_전체_적용을_거부한다()
        {
            var saved = AssetDatabase.LoadAssetAtPath<P09ToonLookProfileSO>(ProfilePath);
            var profile = ScriptableObject.CreateInstance<P09ToonLookProfileSO>();
            var root = new GameObject("Body");
            try
            {
                profile.bindings = new[] { saved.bindings[0], new P09ToonLookProfileSO.MaterialBinding() };
                var config = new CharacterBuildConfig { ToonLookProfile = profile };
                StringAssert.Contains("머티리얼이 누락", new System.Collections.Generic.List<string>(config.Validate())[0]);
                var renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = saved.bindings[0].source;
                Assert.Throws<InvalidOperationException>(() => profile.Apply(root));
                Assert.That(renderer.sharedMaterial, Is.SameAs(saved.bindings[0].source));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(profile);
            }
        }
    }
}
#endif
