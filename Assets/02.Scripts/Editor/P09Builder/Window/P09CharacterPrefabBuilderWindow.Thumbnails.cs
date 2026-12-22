using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UPlayGround.Editor.P09Builder
{
    /// <summary>선택 화면의 썸네일을 버튼으로 한꺼번에 굽는다. 목록을 여는 동안에는 새로 그리지 않는다.</summary>
    public sealed partial class P09CharacterPrefabBuilderWindow
    {
        private const string BakeButtonText = "썸네일 베이크";
        private const int JobsPerGalleryRefresh = 25;

        private readonly P09ThumbnailCache _thumbnails = new();
        private readonly List<Func<IEnumerable<ThumbnailJob>>> _thumbnailSources = new();
        private P09ThumbnailBaker _baker;
        private UnityEditor.UIElements.ToolbarButton _bakeButton;

        private void ToggleThumbnailBake()
        {
            if (_baker != null) FinishThumbnailBake("썸네일 베이크 중지");
            else StartThumbnailBake();
        }

        private void StartThumbnailBake()
        {
            var jobs = new List<ThumbnailJob>();
            foreach (var source in _thumbnailSources) jobs.AddRange(source());
            _baker = new P09ThumbnailBaker(_thumbnails, _catalog, jobs);
            EditorApplication.update += UpdateThumbnailBake;
        }

        private void UpdateThumbnailBake()
        {
            _baker.Step();
            _bakeButton.text = $"베이크 중지 ({_baker.CompletedCount}/{_baker.TotalCount})";
            if (_baker.IsFinished) FinishThumbnailBake("썸네일 베이크 완료");
            else if (_baker.CompletedCount % JobsPerGalleryRefresh == 0) RetryMissingThumbnails();
        }

        private void FinishThumbnailBake(string message)
        {
            if (_baker == null) return;
            EditorApplication.update -= UpdateThumbnailBake;
            foreach (string failure in _baker.Failures) Debug.LogWarning($"[P09Builder] 썸네일 베이크 실패 - {failure}");
            _statusMessage = $"{message}: 새로 구움 {_baker.RenderedCount}, 실패 {_baker.Failures.Count}, 확인 {_baker.CompletedCount}/{_baker.TotalCount}";
            _baker.Dispose();
            _baker = null;
            if (_bakeButton != null) _bakeButton.text = BakeButtonText;
            RetryMissingThumbnails();
            RefreshDerivedUi();
        }

        private void RetryMissingThumbnails()
        {
            _presetGallery?.RetryMissingThumbnails();
            _pickerGallery?.RetryMissingThumbnails();
        }

        private IEnumerable<ThumbnailJob> CreatePresetJobs()
        {
            foreach (var choice in AssetChoice.FromProject(typeof(BuildPreset)))
                foreach (bool isHeadFocused in new[] { false, true })
                    yield return new ThumbnailJob
                    {
                        Key = GetThumbnailKey(choice, isHeadFocused, null), SourcePath = choice.AssetPath, IsHeadFocused = isHeadFocused,
                        CreateConfig = () => ((BuildPreset)choice.Load()).config
                    };
        }

        private IEnumerable<ThumbnailJob> CreateEquipmentProfileJobs()
        {
            foreach (var choice in AssetChoice.FromProject(typeof(ExternalCharacterProfile)))
                yield return new ThumbnailJob
                {
                    Key = GetThumbnailKey(choice, false, null), SourcePath = choice.AssetPath,
                    CreateConfig = () => new CharacterBuildConfig
                    {
                        ExternalModelPrefab = ((ExternalCharacterProfile)choice.Load()).sourcePrefab
                    }
                };
        }

        /// <summary>부품은 의상 조합마다 모습이 달라 미리 구울 수 없으므로 기본 캐릭터에 입힌 모습으로 통일한다.</summary>
        private IEnumerable<ThumbnailJob> CreatePartJobs(Func<BuilderSex, List<AssetChoice>> findChoices,
            Action<CharacterBuildConfig, UnityEngine.Object> set, bool isHeadFocused, bool isSexSpecific)
        {
            var sexes = isSexSpecific ? new[] { BuilderSex.Male, BuilderSex.Female } : new[] { BuilderSex.Female };
            foreach (var sex in sexes)
                foreach (var choice in findChoices(sex))
                    yield return new ThumbnailJob
                    {
                        Key = GetThumbnailKey(choice, isHeadFocused, isSexSpecific ? sex : null),
                        SourcePath = choice.AssetPath, IsHeadFocused = isHeadFocused,
                        CreateConfig = () =>
                        {
                            var config = CreateSampleCharacter(sex);
                            set(config, choice.Load());
                            return config;
                        }
                    };
        }

        private CharacterBuildConfig CreateSampleCharacter(BuilderSex sex) => new()
        {
            Sex = sex,
            UseMagicaCloth = false,
            HairStyleSo = PickFirst(_catalog.HairStyles),
            HairColorSo = PickFirst(_catalog.HairColors),
            FaceTypeSo = PickFirst(_catalog.FaceTypes),
            EyeColorSo = PickFirst(_catalog.EyeColors),
            SkinColorSo = PickFirst(sex == BuilderSex.Male ? _catalog.SkinColorsMale : _catalog.SkinColorsFemale)
        };

        private static ScriptableObject PickFirst(List<ScriptableObject> assets) => assets.Count > 0 ? assets[0] : null;

        private static string GetThumbnailKey(AssetChoice choice, bool isHeadFocused, BuilderSex? sex) =>
            $"{choice.Id}_{(isHeadFocused ? "Head" : "Body")}_{(sex.HasValue ? sex.Value.ToString() : "Any")}";
    }
}
