using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UPlayGround.Editor.P09Builder
{
    /// <summary>외부 모델의 장비를 조합해 새 프리팹을 만드는 빌더 탭. 미리보기는 빌더 창의 화면을 함께 쓴다.</summary>
    internal sealed class ExternalEquipmentPanel : ScrollView
    {
        private readonly VisualElement _profileRow = new();
        private readonly VisualElement _slotPanel = new();
        private readonly VisualElement _inspectorPanel = new();
        private readonly TextField _outputName = new("새 프리팹 이름");
        private readonly Button _export;
        private readonly Label _status = new() { style = { whiteSpace = WhiteSpace.Normal, marginTop = 6f } };
        private ExternalCharacterProfile _profile;
        private int[] _selections = Array.Empty<int>();

        public event Action<ExternalCharacterProfile> ProfileChanged;
        public event Action PreviewChanged;
        public event Action<GameObject> ModelCreated;

        public List<Action> ProfileRowRefreshers { get; } = new();

        public ExternalEquipmentPanel(ExternalCharacterProfile profile)
        {
            style.paddingLeft = 8f;
            style.paddingRight = 8f;
            style.paddingTop = 6f;
            _profile = profile;
            Add(new HelpBox("원본 얼굴·재질·스킨을 유지한 채 같은 모델의 의상과 장신구를 조합합니다. 만든 모델은 기본 탭의 외부 모델로 바로 연결됩니다.", HelpBoxMessageType.Info));
            Add(_profileRow);
            Add(_slotPanel);
            Add(_outputName);
            _export = new Button(Export) { text = "새 모델 프리팹 만들고 NPC로 구성" };
            Add(_export);
            Add(_status);

            var edit = new Foldout { text = "프로필 세부 편집", value = false };
            edit.Add(new Button(() => ReloadProfile(false)) { text = "변경 내용을 미리보기에 반영" });
            edit.Add(_inspectorPanel);
            Add(edit);
            Add(BuildCreationSection());
            ReloadProfile(true);
        }

        public void InsertProfileRow(VisualElement row) => _profileRow.Add(row);

        public void SelectProfile(ExternalCharacterProfile profile)
        {
            _profile = profile;
            ProfileChanged?.Invoke(profile);
            foreach (Action refresh in ProfileRowRefreshers) refresh();
            ReloadProfile(true);
        }

        /// <summary>현재 조합을 빌더의 미리보기에 표시하고 연결 오류를 이 탭에도 남긴다.</summary>
        public void ShowIn(PreviewSceneController preview)
        {
            try
            {
                preview.ShowEquipment(_profile, _selections);
                _status.text = _profile != null ? "모델·장비 연결 검사 통과" : string.Empty;
            }
            catch (InvalidOperationException exception)
            {
                _status.text = exception.Message;
                throw;
            }
        }

        private void ReloadProfile(bool resetsInspector)
        {
            _slotPanel.Clear();
            var slots = _profile != null && _profile.slots != null
                ? _profile.slots : Array.Empty<ExternalCharacterProfile.EquipmentSlot>();
            _selections = slots.Select(slot => slot?.defaultIndex ?? 0).ToArray();
            for (int i = 0; i < slots.Length; i++)
                if (slots[i]?.variants != null) _slotPanel.Add(CreateSlotField(slots[i], i));
            _export.SetEnabled(_profile != null);

            if (resetsInspector)
            {
                _outputName.value = _profile != null ? _profile.name : string.Empty;
                _inspectorPanel.Clear();
                if (_profile != null) _inspectorPanel.Add(new InspectorElement(_profile));
            }
            PreviewChanged?.Invoke();
        }

        private DropdownField CreateSlotField(ExternalCharacterProfile.EquipmentSlot slot, int slotIndex)
        {
            var names = slot.variants.Select(variant => variant?.id ?? "(이름 없음)").ToList();
            int selected = slot.defaultIndex >= 0 && slot.defaultIndex < names.Count ? slot.defaultIndex : -1;
            var field = new DropdownField(slot.id, names, selected);
            field.RegisterValueChangedCallback(_ =>
            {
                _selections[slotIndex] = field.index;
                PreviewChanged?.Invoke();
            });
            return field;
        }

        private void Export()
        {
            try
            {
                string name = _outputName.value.Trim();
                if (name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    throw new InvalidOperationException("프리팹 이름을 올바르게 입력하세요.");
                string path = ExternalCharacterAssembler.OutputFolder + "/" + name + ".prefab";
                ModelCreated?.Invoke(ExternalCharacterAssembler.Build(_profile, path, _selections));
            }
            catch (InvalidOperationException exception) { _status.text = exception.Message; }
        }

        private VisualElement BuildCreationSection()
        {
            var section = new Foldout { text = "새 모델로 프로필 만들기", value = false };
            var source = new ObjectField("원본 모델 프리팹") { objectType = typeof(GameObject), allowSceneObjects = false };
            section.Add(source);
            section.Add(new Button(() => CreateProfile(source.value as GameObject)) { text = "프로필 만들기" });
            return section;
        }

        private void CreateProfile(GameObject source)
        {
            try
            {
                ExternalCharacterAssembler.ValidateSource(source);
                string path = EditorUtility.SaveFilePanelInProject("장비 프로필 저장", source.name + "_Equipment", "asset", "새 프로필 경로");
                if (string.IsNullOrEmpty(path)) return;
                if (File.Exists(path)) throw new InvalidOperationException("기존 프로필은 덮어쓰지 않습니다.");
                var profile = ScriptableObject.CreateInstance<ExternalCharacterProfile>();
                profile.sourcePrefab = source;
                profile.authoringNotes = "rendererPaths는 원본 루트 기준입니다. 의상에 맞는 몸 가림 메시를 같은 슬롯 외형에 포함하세요. 다른 체형의 의상은 Blender에서 별도로 피팅해야 합니다.\n\n사용 가능한 경로:\n" +
                    string.Join("\n", source.GetComponentsInChildren<Renderer>(true).Select(r => AnimationUtility.CalculateTransformPath(r.transform, source.transform)));
                AssetDatabase.CreateAsset(profile, path);
                SelectProfile(profile);
            }
            catch (InvalidOperationException exception) { _status.text = exception.Message; }
        }
    }
}
