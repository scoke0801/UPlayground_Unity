using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UPlayGround.Editor.P09Builder
{
    /// <summary>프리셋·부품·데이터 에셋을 Project 창이나 파일 창 없이 빌더 안에서 고르는 화면.</summary>
    public sealed partial class P09CharacterPrefabBuilderWindow
    {
        private const string EquipmentToolId = "UPlayGround/캐릭터/P09/외부 모델 장비 빌더";
        private const int PresetTabIndex = 0;
        private const int BasicTabIndex = 1;
        private const int EquipmentTabIndex = 5;
        private const float RowLabelWidth = 150f;

        [SerializeField] private bool _isPresetHeadFocused;
        [SerializeField] private ExternalCharacterProfile _equipmentProfile;

        private readonly List<Action> _assetFieldRefreshers = new();
        private readonly List<(VisualElement banner, VisualElement body)> _p09OnlyPanels = new();
        private AssetGallery _presetGallery;
        private Label _presetDescription;
        private VisualElement _pickerOverlay;
        private Label _pickerTitle;
        private ObjectField _pickerDirectField;
        private AssetGallery _pickerGallery;
        private Action<UnityEngine.Object> _onPicked;
        private ExternalEquipmentPanel _equipmentPanel;

        private enum PickerView { List, Body, Head }

        private bool IsShowingEquipment => _activeTabIndex == EquipmentTabIndex;

        /// <summary>통합 툴 런처에서 외부 모델 장비 탭을 바로 연다.</summary>
        [UPlayGround.EditorTools.UPlaygroundTool(EquipmentToolId)]
        public static void OpenEquipment()
        {
            Open();
            var window = GetWindow<P09CharacterPrefabBuilderWindow>();
            // 새로 연 창은 화면 구성 전이라 SelectTab이 무시되므로 구성 때 읽을 탭 번호도 지정한다.
            if (window._tabPanels.Count == 0) window._activeTabIndex = EquipmentTabIndex;
            else window.SelectTab(EquipmentTabIndex);
        }

        // ---------- 프리셋 ----------

        private VisualElement BuildPresetPanel()
        {
            var panel = new VisualElement { style = { paddingLeft = 8f, paddingRight = 8f, paddingTop = 6f } };
            var header = new VisualElement { style = { flexDirection = FlexDirection.Row, flexShrink = 0f, marginBottom = 4f } };
            header.Add(new Label("누르면 바로 적용됩니다. 최근에 저장한 순서이며 Ctrl+Z로 되돌립니다.")
            {
                style = { flexGrow = 1f, flexShrink = 1f, whiteSpace = WhiteSpace.Normal }
            });
            var headFocus = new Toggle("얼굴 확대") { value = _isPresetHeadFocused };
            headFocus.labelElement.style.minWidth = 0f;
            headFocus.RegisterValueChangedCallback(evt =>
            {
                _isPresetHeadFocused = evt.newValue;
                _presetGallery.ReloadThumbnails();
            });
            header.Add(headFocus);
            panel.Add(header);
            panel.Add(BuildIrisPicker());

            _presetGallery = new AssetGallery();
            _presetGallery.Chosen += choice => ApplyPreset(choice.Load() as BuildPreset);
            panel.Add(_presetGallery);
            _presetDescription = new Label { style = { whiteSpace = WhiteSpace.Normal, flexShrink = 0f, marginTop = 4f, marginBottom = 4f } };
            panel.Add(_presetDescription);
            _thumbnailSources.Add(CreatePresetJobs);
            RefreshPresetGallery();
            return panel;
        }

        private void RefreshPresetGallery()
        {
            _presetGallery?.Show(AssetChoice.NewestFirst(AssetChoice.FromProject(typeof(BuildPreset))), null,
                choice => _thumbnails.Load(GetThumbnailKey(choice, _isPresetHeadFocused, null)));
        }

        private void ApplyPreset(BuildPreset preset)
        {
            if (preset == null || preset.config == null)
            {
                _statusMessage = "프리셋을 불러올 수 없습니다.";
                RefreshDerivedUi();
                return;
            }
            _statusMessage = $"프리셋 적용: {preset.name}";
            ReplaceConfig("P09 프리셋 적용", CharacterBuildConfigEditing.Clone(preset.config));
            _presetGallery.SetCurrent(preset);
            _presetDescription.text = string.IsNullOrWhiteSpace(preset.description) ? preset.name : preset.description;
        }

        // ---------- 설정 변경 ----------

        private void ChangeConfig(string undoName, Action<CharacterBuildConfig> change)
        {
            Undo.RecordObject(this, undoName);
            change(_config);
            SyncAfterConfigChange();
        }

        private void ReplaceConfig(string undoName, CharacterBuildConfig config)
        {
            Undo.RecordObject(this, undoName);
            _config = config;
            SyncAfterConfigChange();
        }

        private void SyncAfterConfigChange()
        {
            EditorUtility.SetDirty(this);
            _serializedWindow?.Update();
            MarkPreviewDirty();
            RegeneratePreviewName();
        }

        private void OnUndoRedoPerformed()
        {
            if (_serializedWindow == null) return;
            SyncAfterConfigChange();
        }

        // ---------- 항목 한 줄 ----------

        private VisualElement CatalogRow(string label, Func<CharacterBuildConfig, ScriptableObject> get,
            Action<CharacterBuildConfig, ScriptableObject> set, Func<BuilderSex, List<ScriptableObject>> assets, PickerView view) =>
            BuildSelectionRow(label, typeof(ScriptableObject), get, (config, value) => set(config, value as ScriptableObject),
                sex => AssetChoice.FromCatalog(label, assets(sex)), view, true);

        private VisualElement WeaponRow(string label, Func<CharacterBuildConfig, ScriptableObject> get,
            Action<CharacterBuildConfig, ScriptableObject> set, Func<BuilderSex, List<ScriptableObject>> assets) =>
            CatalogRow(label, get, (config, value) =>
            {
                CharacterBuildConfigEditing.PrepareIndividualWeapon(config, value);
                set(config, value);
            }, assets, PickerView.Body);

        private VisualElement AssetRow(string label, Type assetType, Func<CharacterBuildConfig, UnityEngine.Object> get,
            Action<CharacterBuildConfig, UnityEngine.Object> set, Func<List<AssetChoice>> findChoices = null,
            PickerView view = PickerView.List)
        {
            findChoices ??= () => AssetChoice.FromProject(assetType);
            return BuildSelectionRow(label, assetType, get, set, _ => findChoices(), view, false);
        }

        /// <summary>현재 값, 이전·다음 넘기기, 비우기를 한 줄에 두고 이름을 누르면 선택 화면을 연다.</summary>
        private VisualElement BuildSelectionRow(string label, Type assetType, Func<CharacterBuildConfig, UnityEngine.Object> get,
            Action<CharacterBuildConfig, UnityEngine.Object> set, Func<BuilderSex, List<AssetChoice>> findChoices,
            PickerView view, bool isSexSpecific)
        {
            void Apply(UnityEngine.Object value) => ChangeConfig($"P09 {label} 변경", config => set(config, value));
            List<AssetChoice> FindCurrentChoices() => findChoices(_config.Sex);

            Func<AssetChoice, Texture2D> thumbnail = null;
            if (view != PickerView.List)
            {
                bool isHeadFocused = view == PickerView.Head;
                _thumbnailSources.Add(() => CreatePartJobs(findChoices, set, isHeadFocused, isSexSpecific));
                thumbnail = choice => _thumbnails.Load(GetThumbnailKey(choice, isHeadFocused, isSexSpecific ? _config.Sex : null));
            }

            return BuildAssetRow(label, () => get(_config), Apply, FindCurrentChoices,
                () => OpenPicker(label, assetType, FindCurrentChoices(), get(_config), thumbnail, Apply), _assetFieldRefreshers);
        }

        private static VisualElement BuildAssetRow(string label, Func<UnityEngine.Object> getCurrent,
            Action<UnityEngine.Object> apply, Func<List<AssetChoice>> findChoices, Action openPicker, List<Action> refreshers)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, marginBottom = 2f } };
            row.Add(new Label(label) { style = { width = RowLabelWidth, flexShrink = 0f, marginLeft = 3f } });
            var open = new Button(openPicker)
            {
                style = { flexGrow = 1f, flexShrink = 1f, flexBasis = 0f, unityTextAlign = TextAnchor.MiddleLeft, overflow = Overflow.Hidden }
            };
            row.Add(open);
            row.Add(new Button(() => Step(-1)) { text = "◀", tooltip = "이전 항목" });
            row.Add(new Button(() => Step(1)) { text = "▶", tooltip = "다음 항목" });
            row.Add(new Button(() => apply(null)) { text = "✕", tooltip = "비우기" });

            void Step(int direction)
            {
                var choices = findChoices();
                if (choices.Count == 0) return;
                int index = choices.FindIndex(choice => choice.Represents(getCurrent()));
                int next = index < 0 ? (direction > 0 ? 0 : choices.Count - 1) : (index + direction + choices.Count) % choices.Count;
                apply(choices[next].Load());
            }

            void Refresh()
            {
                var current = getCurrent();
                open.text = AssetChoice.Describe(label, current);
                open.tooltip = current != null ? AssetDatabase.GetAssetPath(current) : "눌러서 고르기";
            }

            refreshers.Add(Refresh);
            Refresh();
            return row;
        }

        // ---------- 선택 화면 ----------

        private VisualElement BuildPickerOverlay()
        {
            _pickerOverlay = new VisualElement
            {
                style =
                {
                    position = Position.Absolute, left = 0f, right = 0f, top = 0f, bottom = 0f, display = DisplayStyle.None,
                    backgroundColor = new Color(0.12f, 0.13f, 0.15f), paddingLeft = 8f, paddingRight = 8f, paddingTop = 6f
                }
            };
            var header = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, flexShrink = 0f, marginBottom = 4f } };
            header.Add(new Button(ClosePicker) { text = "← 돌아가기" });
            _pickerTitle = new Label { style = { unityFontStyleAndWeight = FontStyle.Bold, flexGrow = 1f, marginLeft = 6f } };
            header.Add(_pickerTitle);
            _pickerDirectField = new ObjectField
            {
                allowSceneObjects = false, tooltip = "목록에 없는 에셋은 Project 창에서 여기로 끌어 놓으세요.", style = { width = 170f }
            };
            _pickerDirectField.RegisterValueChangedCallback(evt => { if (evt.newValue != null) Pick(evt.newValue); });
            header.Add(_pickerDirectField);
            _pickerOverlay.Add(header);

            _pickerGallery = new AssetGallery();
            _pickerGallery.Chosen += choice => Pick(choice.Load());
            _pickerOverlay.Add(_pickerGallery);
            return _pickerOverlay;
        }

        private void OpenPicker(string title, Type assetType, List<AssetChoice> choices, UnityEngine.Object current,
            Func<AssetChoice, Texture2D> thumbnail, Action<UnityEngine.Object> onPicked)
        {
            bool isVisual = thumbnail != null;
            _pickerTitle.text = isVisual ? $"{title} · 누르면 오른쪽 미리보기에 적용" : title;
            _pickerDirectField.objectType = assetType;
            _pickerDirectField.SetValueWithoutNotify(current);
            // 외형은 여러 후보를 눌러 비교하므로 열어 두고, 데이터는 고르는 즉시 닫는다.
            _onPicked = value =>
            {
                onPicked(value);
                if (!isVisual) ClosePicker();
            };
            _pickerGallery.ClearFilter();
            _pickerGallery.Show(choices, current, thumbnail);
            _pickerGallery.IsShown = true;
            _pickerOverlay.style.display = DisplayStyle.Flex;
        }

        private void Pick(UnityEngine.Object value)
        {
            if (value == null) return;
            _pickerDirectField.SetValueWithoutNotify(value);
            _pickerGallery.SetCurrent(value);
            _onPicked?.Invoke(value);
        }

        private void ClosePicker()
        {
            if (_pickerOverlay == null) return;
            _pickerOverlay.style.display = DisplayStyle.None;
            _pickerGallery.IsShown = false;
            _onPicked = null;
        }

        // ---------- 외부 모델 ----------

        private VisualElement LockWhileExternalModelIsUsed(VisualElement body)
        {
            var root = new VisualElement();
            var banner = new VisualElement { style = { flexShrink = 0f, paddingLeft = 8f, paddingRight = 8f, paddingTop = 6f } };
            banner.Add(new HelpBox("외부 모델은 자체 외형을 사용하므로 이 탭의 설정이 적용되지 않습니다.", HelpBoxMessageType.Info));
            banner.Add(new Button(() => ChangeConfig("P09 외부 모델 해제",
                config => CharacterBuildConfigEditing.SelectExternalModel(config, null))) { text = "외부 모델 해제하고 P09 외형 편집" });
            body.style.flexGrow = 1f;
            root.Add(banner);
            root.Add(body);
            _p09OnlyPanels.Add((banner, body));
            return root;
        }

        private VisualElement BuildEquipmentPanel()
        {
            _equipmentPanel = new ExternalEquipmentPanel(_equipmentProfile);
            _equipmentPanel.ProfileChanged += profile => _equipmentProfile = profile;
            _equipmentPanel.PreviewChanged += MarkPreviewDirty;
            _equipmentPanel.ModelCreated += UseCreatedModel;
            List<AssetChoice> FindProfiles() => AssetChoice.FromProject(typeof(ExternalCharacterProfile));
            Texture2D LoadThumbnail(AssetChoice choice) => _thumbnails.Load(GetThumbnailKey(choice, false, null));
            _thumbnailSources.Add(CreateEquipmentProfileJobs);
            void Select(UnityEngine.Object value) => _equipmentPanel.SelectProfile(value as ExternalCharacterProfile);

            const string label = "모델 / 장비 프로필";
            _equipmentPanel.InsertProfileRow(BuildAssetRow(label, () => _equipmentProfile, Select, FindProfiles,
                () => OpenPicker(label, typeof(ExternalCharacterProfile), FindProfiles(), _equipmentProfile, LoadThumbnail, Select),
                _equipmentPanel.ProfileRowRefreshers));
            return _equipmentPanel;
        }

        private void UseCreatedModel(GameObject prefab)
        {
            var config = new CharacterBuildConfig { UseManualName = true, ManualName = prefab.name + "_Npc", UseMagicaCloth = false };
            CharacterBuildConfigEditing.SelectExternalModel(config, prefab);
            _statusMessage = $"새 모델 생성: {AssetDatabase.GetAssetPath(prefab)}";
            ReplaceConfig("외부 모델로 NPC 구성", config);
            SelectTab(BasicTabIndex);
        }
    }
}
