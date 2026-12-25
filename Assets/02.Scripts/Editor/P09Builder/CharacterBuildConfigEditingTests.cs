#if UNITY_INCLUDE_TESTS
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace UPlayGround.Editor.P09Builder.Tests
{
    /// <summary>빌더 안에서 한 번 고른 값이 원본 프리셋을 바꾸거나 검증 오류를 남기지 않는지 검사한다.</summary>
    public sealed class CharacterBuildConfigEditingTests
    {
        private const string FacePresetPath = "Assets/10.Datas/Actor/P09Silk/Female01_R03/P09_Female01_R03_BuildPreset.asset";
        private const string ExternalPresetPath = "Assets/10.Datas/Actor/P09Atelier/P09_BuildPreset_Archer_A.asset";

        [TestCase("V25")]
        [TestCase("V26")]
        [TestCase("V27")]
        public void 외부_홍채_변경은_얼굴_첫_슬롯만_바꾼다(string id)
        {
            var preset = AssetDatabase.LoadAssetAtPath<BuildPreset>(
                $"Assets/10.Datas/Actor/P09VillageOutfits/P09_BuildPreset_{id}.asset");
            var config = CharacterBuildConfigEditing.Clone(preset.config);
            var catalog = new P09AssetCatalog();
            var profile = catalog.FindIrisProfile(config);
            Assert.That(profile, Is.Not.Null);
            var source = config.ExternalModelPrefab.transform.Find(profile.rendererPaths[0]).GetComponent<SkinnedMeshRenderer>();
            var original = source.sharedMaterials;
            var root = Object.Instantiate(config.ExternalModelPrefab);
            try
            {
                var face = root.transform.Find(profile.rendererPaths[0]).GetComponent<SkinnedMeshRenderer>();
                AppearanceApplier.Apply(root, config, catalog);
                Assert.That(face.sharedMaterials, Is.EqualTo(original));
                var colors = profile.irisVariants.Select(v => v.faceMaterial).Prepend(profile.materials[0]).ToArray();
                Assert.That(colors.Distinct().Count(), Is.EqualTo(6));
                foreach (var color in colors)
                {
                    config.ExternalIrisMaterial = color;
                    AppearanceApplier.Apply(root, CharacterBuildConfigEditing.Clone(config), catalog);
                    Assert.That(face.sharedMaterial, Is.EqualTo(color));
                    Assert.That(face.sharedMaterials.Skip(1), Is.EqualTo(original.Skip(1)));
                    Assert.That(source.sharedMaterials, Is.EqualTo(original));
                }
                CharacterBuildConfigEditing.SelectExternalModel(config, null);
                Assert.That(config.ExternalIrisMaterial, Is.Null);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void 복제한_설정을_편집해도_원본_프리셋은_바뀌지_않는다()
        {
            var preset = AssetDatabase.LoadAssetAtPath<BuildPreset>(FacePresetPath);
            string before = JsonUtility.ToJson(preset.config);
            var clone = CharacterBuildConfigEditing.Clone(preset.config);
            Assert.That(JsonUtility.ToJson(clone), Is.EqualTo(before));

            clone.FaceMeshProfile = null;
            clone.ArmorSelections.Set(BuilderArmorSlot.Chest, null);
            clone.Stats.level = 99;
            Assert.That(JsonUtility.ToJson(preset.config), Is.EqualTo(before));
        }

        [Test]
        public void 교체_얼굴을_고르면_성별까지_맞아_검증을_통과한다()
        {
            var face = AssetDatabase.LoadAssetAtPath<BuildPreset>(FacePresetPath).config.FaceMeshProfile;
            var config = new CharacterBuildConfig { Sex = BuilderSex.Male };
            CharacterBuildConfigEditing.SelectFaceMesh(config, face);
            Assert.That(config.Sex, Is.EqualTo(face.sex));
            Assert.That(config.Validate(), Is.Empty);
        }

        [Test]
        public void 외부_모델을_고르면_NPC_구성으로_검증을_통과한다()
        {
            var source = AssetDatabase.LoadAssetAtPath<BuildPreset>(FacePresetPath).config;
            var model = AssetDatabase.LoadAssetAtPath<BuildPreset>(ExternalPresetPath).config.ExternalModelPrefab;
            var config = CharacterBuildConfigEditing.Clone(source);
            Assert.That(config.StaffSo, Is.Not.Null);
            CharacterBuildConfigEditing.SelectExternalModel(config, model);
            Assert.That(config.ExternalMotionSet, Is.Not.Null);
            Assert.That(config.Validate(), Is.Empty);
        }

        [Test]
        public void 스태프와_다른_무기는_나중에_고른_것만_남는다()
        {
            var catalog = new P09AssetCatalog();
            catalog.Refresh();
            var config = new CharacterBuildConfig { SwordSo = catalog.Swords[0], UseWeaponGroup = true };
            CharacterBuildConfigEditing.SelectStaff(config, catalog.Staves[0]);
            Assert.That(config.SwordSo, Is.Null);
            Assert.That(config.UseWeaponGroup, Is.False);

            CharacterBuildConfigEditing.PrepareIndividualWeapon(config, catalog.Swords[0]);
            config.SwordSo = catalog.Swords[0];
            Assert.That(config.StaffSo, Is.Null);
            Assert.That(config.Validate(), Is.Empty);
        }

        [Test]
        public void 여러_폴더의_프리셋과_얼굴을_이름으로_찾는다()
        {
            var words = new[] { "female01", "r03" };
            Assert.That(AssetChoice.FromProject(typeof(BuildPreset)).Single(choice => choice.MatchesSearch(words)).AssetPath,
                Is.EqualTo(FacePresetPath));
            Assert.That(AssetChoice.FromProject(typeof(P09FaceMeshProfileSO)).Count(choice => choice.MatchesSearch(words)), Is.EqualTo(1));
        }
    }
}
#endif
