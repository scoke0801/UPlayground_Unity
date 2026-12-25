using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Enemy;
using UPlayGround.Dialogue;

namespace UPlayGround.Editor.P09Builder
{
    /// <summary>
    /// P09 캐릭터 프리팹 빌더. 폼과 탐색 UI는 retained-mode UI Toolkit으로 구성하고,
    /// PreviewRenderUtility 렌더 영역만 IMGUIContainer로 격리한다.
    /// </summary>
    public sealed partial class P09CharacterPrefabBuilderWindow : EditorWindow
    {
        private const string MenuPath = "UPlayGround/캐릭터/P09/캐릭터 프리팹 빌더";
        private const string PresetFolder = "Assets/10.Datas/Generated/BuildPresets";
        private const double PreviewDebounceSeconds = 0.2d;
        private static readonly Regex FacialHairNamePattern =
            new(@"^(?:Male|Female|Fem)_FacialHair_(\d+)$", RegexOptions.Compiled);

        [SerializeField] private CharacterBuildConfig _config = new();
        [SerializeField] private int _activeTabIndex;
        [SerializeField] private bool _showPreview = true;

        private readonly List<string> _buildLogs = new();
        private readonly List<VisualElement> _tabPanels = new();
        private readonly List<Button> _tabButtons = new();
        private P09AssetCatalog _catalog;
        private IconResolver _iconResolver;
        private PreviewSceneController _preview;
        private PrefabBuildPipeline _pipeline;
        private NameSequenceRegistry _registry;
        private SerializedObject _serializedWindow;
        private VisualElement _previewPane;
        private IMGUIContainer _previewCanvas;
        private Label _previewNameLabel;
        private Label _resolvedPathLabel;
        private Label _statusLabel;
        private Label _catalogLabel;
        private ScrollView _validationList;
        private ScrollView _logList;
        private Button _buildButton;
        private VisualElement _enemyStatsPanel;
        private VisualElement _playerStatsPanel;
        private VisualElement _npcStatsPanel;
        private VisualElement _npcNewDataPanel;
        private VisualElement _npcExistingDataPanel;
        private string _previewName = string.Empty;
        private string _statusMessage = "준비 완료";
        private bool _isBuilding;
        private bool _previewDirty = true;
        private double _nextPreviewRebuildTime;

        public string PreviewName => _previewName;

        [UPlayGround.EditorTools.UPlaygroundTool(MenuPath, priority = 1100)]
        public static void Open()
        {
            var window = GetWindow<P09CharacterPrefabBuilderWindow>("P09 Builder");
            window.minSize = new Vector2(980f, 620f);
            window.Show();
        }

        private void OnEnable()
        {
            minSize = new Vector2(980f, 620f);
            _config ??= new CharacterBuildConfig();
            _config.Stats ??= new StatsAssignment();

            _catalog = new P09AssetCatalog();
            _catalog.Refresh();
            _iconResolver = new IconResolver();
            _iconResolver.Warmup();
            _preview = new PreviewSceneController();
            _pipeline = new PrefabBuildPipeline();
            _registry = new NameSequenceRegistry();
            _registry.Load();

            P09AssetCatalogPostprocessor.CatalogRootChanged -= OnCatalogRootChanged;
            P09AssetCatalogPostprocessor.CatalogRootChanged += OnCatalogRootChanged;
            EditorApplication.update -= HandlePreviewDebounce;
            EditorApplication.update += HandlePreviewDebounce;
            Undo.undoRedoPerformed -= OnUndoRedoPerformed;
            Undo.undoRedoPerformed += OnUndoRedoPerformed;
            RegeneratePreviewName();
            MarkPreviewDirty();
        }

        private void OnDisable()
        {
            P09AssetCatalogPostprocessor.CatalogRootChanged -= OnCatalogRootChanged;
            EditorApplication.update -= HandlePreviewDebounce;
            Undo.undoRedoPerformed -= OnUndoRedoPerformed;
            _preview?.Dispose();
            _preview = null;
            FinishThumbnailBake("창을 닫아 썸네일 베이크 중지");
            _thumbnails.Dispose();
        }

        public void CreateGUI()
        {
            rootVisualElement.UnregisterCallback<SerializedPropertyChangeEvent>(OnSerializedPropertyChanged);
            rootVisualElement.Clear();
            _tabPanels.Clear();
            _tabButtons.Clear();
            _assetFieldRefreshers.Clear();
            _p09OnlyPanels.Clear();
            _thumbnailSources.Clear();
            rootVisualElement.style.flexGrow = 1f;
            rootVisualElement.style.backgroundColor = new Color(0.12f, 0.13f, 0.15f);

            _serializedWindow = new SerializedObject(this);
            rootVisualElement.Add(BuildToolbar());
            rootVisualElement.Add(BuildWorkspace());
            rootVisualElement.Add(BuildStatusBar());
            rootVisualElement.Bind(_serializedWindow);
            rootVisualElement.RegisterCallback<SerializedPropertyChangeEvent>(OnSerializedPropertyChanged);

            SelectTab(Mathf.Clamp(_activeTabIndex, 0, _tabPanels.Count - 1));
            RefreshDerivedUi();
        }

        private VisualElement BuildToolbar()
        {
            var bar = new Toolbar { style = { minHeight = 30f } };
            var title = new Label("P09 CHARACTER BUILDER")
            {
                style = { unityFontStyleAndWeight = FontStyle.Bold, marginLeft = 8f, marginRight = 12f }
            };
            bar.Add(title);
            _catalogLabel = new Label();
            _catalogLabel.style.color = new Color(0.55f, 0.72f, 0.86f);
            bar.Add(_catalogLabel);
            bar.Add(new ToolbarSpacer { flex = true });
            bar.Add(new ToolbarButton(SavePreset) { text = "프리셋 저장" });
            _bakeButton = new ToolbarButton(ToggleThumbnailBake)
            {
                text = BakeButtonText, tooltip = "프리셋과 부품 썸네일을 한꺼번에 굽습니다. 바뀌지 않은 항목은 건너뜁니다."
            };
            bar.Add(_bakeButton);
            bar.Add(new ToolbarButton(RefreshCatalog) { text = "카탈로그 갱신" });
            bar.Add(new ToolbarButton(RandomizeAppearance) { text = "외형 랜덤" });

            var previewToggle = new ToolbarToggle { text = "미리보기", value = _showPreview };
            previewToggle.RegisterValueChangedCallback(evt =>
            {
                _showPreview = evt.newValue;
                if (_previewPane != null)
                    _previewPane.style.display = _showPreview ? DisplayStyle.Flex : DisplayStyle.None;
                if (_showPreview) MarkPreviewDirty();
                EditorUtility.SetDirty(this);
            });
            bar.Add(previewToggle);

            _buildButton = new ToolbarButton(OnBuildClicked) { text = "▶ 빌드" };
            _buildButton.style.unityFontStyleAndWeight = FontStyle.Bold;
            _buildButton.style.color = new Color(0.55f, 1f, 0.62f);
            bar.Add(_buildButton);
            return bar;
        }

        private VisualElement BuildWorkspace()
        {
            var split = new TwoPaneSplitView(1, 470f, TwoPaneSplitViewOrientation.Horizontal);
            split.style.flexGrow = 1f;

            var left = new VisualElement { style = { flexGrow = 1f, minWidth = 440f } };
            var tabs = new VisualElement
            {
                style = { flexDirection = FlexDirection.Row, height = 32f, paddingLeft = 6f, paddingTop = 3f }
            };
            left.Add(tabs);

            var content = new VisualElement { style = { flexGrow = 1f } };
            left.Add(content);
            AddTab(tabs, content, "프리셋", BuildPresetPanel());
            AddTab(tabs, content, "기본", BuildBasicPanel());
            AddTab(tabs, content, "외형", LockWhileExternalModelIsUsed(BuildAppearancePanel()));
            AddTab(tabs, content, "무기", LockWhileExternalModelIsUsed(BuildWeaponPanel()));
            AddTab(tabs, content, "데이터/스탯", BuildStatsPanel());
            AddTab(tabs, content, "외부 모델 장비", BuildEquipmentPanel());
            content.Add(BuildPickerOverlay());

            _previewPane = BuildPreviewPane();
            _previewPane.style.display = _showPreview ? DisplayStyle.Flex : DisplayStyle.None;
            split.Add(left);
            split.Add(_previewPane);
            return split;
        }

        private void AddTab(VisualElement header, VisualElement content, string title, VisualElement panel)
        {
            int index = _tabPanels.Count;
            var button = new Button(() => SelectTab(index)) { text = title };
            button.style.minWidth = 62f;
            button.style.height = 26f;
            header.Add(button);
            _tabButtons.Add(button);

            panel.style.flexGrow = 1f;
            panel.style.display = DisplayStyle.None;
            content.Add(panel);
            _tabPanels.Add(panel);
        }

        private void SelectTab(int index)
        {
            if (_tabPanels.Count == 0) return;
            ClosePicker();
            bool wasShowingEquipment = IsShowingEquipment;
            _activeTabIndex = Mathf.Clamp(index, 0, _tabPanels.Count - 1);
            _presetGallery.IsShown = _activeTabIndex == PresetTabIndex;
            if (wasShowingEquipment != IsShowingEquipment) MarkPreviewDirty();
            for (int i = 0; i < _tabPanels.Count; i++)
            {
                bool selected = i == _activeTabIndex;
                _tabPanels[i].style.display = selected ? DisplayStyle.Flex : DisplayStyle.None;
                _tabButtons[i].style.backgroundColor = selected
                    ? new Color(0.18f, 0.43f, 0.62f)
                    : StyleKeyword.Null;
            }
            EditorUtility.SetDirty(this);
        }

        private VisualElement BuildIrisPicker()
        {
            var picker = new DropdownField("홍채 색상");
            var options = new List<(ScriptableObject eye, Material material)>();
            picker.RegisterValueChangedCallback(evt =>
            {
                int index = picker.choices.IndexOf(evt.newValue);
                if (index < 0) return;
                var option = options[index];
                ChangeConfig("P09 홍채 색상 변경", config =>
                {
                    if (config.ExternalModelPrefab) config.ExternalIrisMaterial = option.material;
                    else config.EyeColorSo = option.eye;
                });
            });
            _assetFieldRefreshers.Add(() =>
            {
                var profile = _catalog.FindIrisProfile(_config);
                bool available = profile && profile.irisVariants is { Length: > 0 }
                    && profile.materials is { Length: > 0 } && profile.materials[0];
                SetVisible(picker, available);
                if (!available) return;

                options.Clear();
                var labels = new List<string>();
                bool external = _config.ExternalModelPrefab != null;
                if (external)
                {
                    options.Add((null, null));
                    labels.Add("프리팹 원본");
                }
                options.Add((null, profile.materials[0]));
                labels.Add("원색 (Natural)");
                foreach (var variant in profile.irisVariants)
                {
                    if (variant == null || !variant.eyeColor || !variant.faceMaterial) continue;
                    options.Add((variant.eyeColor, variant.faceMaterial));
                    string name = variant.faceMaterial.name;
                    string color = name.Substring(name.LastIndexOf('_') + 1);
                    labels.Add(color switch
                    {
                        "Bright" => "밝은색 (Bright)",
                        "Cyan" => "청록 (Cyan)",
                        "Purple" => "보라 (Purple)",
                        "Red" => "빨강 (Red)",
                        "Yellow" => "호박색 (Yellow)",
                        _ => variant.eyeColor.name
                    });
                }
                int selected = options.FindIndex(option => external
                    ? option.material == _config.ExternalIrisMaterial : option.eye == _config.EyeColorSo);
                picker.choices = labels;
                picker.SetValueWithoutNotify(selected < 0 ? "색상 재선택" : labels[selected]);
            });
            return picker;
        }

        private VisualElement BuildBasicPanel()
        {
            var scroll = NewScroll();
            scroll.Add(BuildIrisPicker());
            scroll.Add(Section("외부 모델", "외부 모델 지정 시 원본 얼굴·의상·장비를 유지합니다. 외부 모델을 고르면 NPC로 바뀌고 P09 무기와 교체 얼굴은 해제됩니다.",
                AssetRow("외부 모델 프리팹", typeof(GameObject), c => c.ExternalModelPrefab,
                    (c, v) => CharacterBuildConfigEditing.SelectExternalModel(c, v as GameObject),
                    () => AssetChoice.FromProject(typeof(GameObject), ExternalCharacterAssembler.OutputFolder), PickerView.Body),
                AssetRow("NPC 모션 세트", typeof(ActorAnimationMotionSet), c => c.ExternalMotionSet,
                    (c, v) => c.ExternalMotionSet = v as ActorAnimationMotionSet)));
            scroll.Add(Section("Actor", "생성할 런타임 Actor 계층을 선택합니다.",
                Field("_config.ActorKind", "Actor 타입"),
                Field("_config.PlayerCharacterType", "플레이어 캐릭터 슬롯")));
            scroll.Add(Section("신체", null,
                Field("_config.Sex", "성별"),
                CatalogRow("체형 (Bust)", c => c.BustSizeSo, (c, v) => c.BustSizeSo = v, _ => _catalog.BustSizes, PickerView.Body),
                Field("_config.UseMagicaCloth", "MagicaCloth 사용"),
                Field("_config.IsRandomAppearance", "랜덤 외형 태그")));

            _previewNameLabel = new Label();
            _previewNameLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            _resolvedPathLabel = new Label { style = { whiteSpace = WhiteSpace.Normal, color = new Color(0.55f, 0.72f, 0.86f) } };
            scroll.Add(Section("명명 및 저장", null,
                _previewNameLabel,
                Field("_config.UseManualName", "수동 이름 사용"),
                Field("_config.ManualName", "수동 이름"),
                Field("_config.SaveBaseFolder", "저장 루트"),
                _resolvedPathLabel));
            return scroll;
        }

        private VisualElement BuildAppearancePanel()
        {
            var scroll = NewScroll();
            scroll.Add(Info("이름을 누르면 기본 캐릭터에 입힌 모습을 보며 고를 수 있습니다. ◀ ▶로 하나씩 넘기고 ✕로 비웁니다."));
            var armor = new List<VisualElement>();
            string[] labels = { "머리", "상의", "팔", "허리", "다리" };
            for (int i = 0; i < labels.Length; i++)
            {
                var slot = (BuilderArmorSlot)i;
                armor.Add(CatalogRow(labels[i], c => c.ArmorSelections.Get(slot),
                    (c, v) => c.ArmorSelections.Set(slot, v), _ => GetArmorCatalog(slot),
                    slot == BuilderArmorSlot.Head ? PickerView.Head : PickerView.Body));
            }
            scroll.Add(Section("방어구", null, armor.ToArray()));
            scroll.Add(Section("헤어 / 얼굴", null,
                CatalogRow("헤어 스타일", c => c.HairStyleSo, (c, v) => c.HairStyleSo = v, _ => _catalog.HairStyles, PickerView.Head),
                CatalogRow("헤어 색상", c => c.HairColorSo, (c, v) => c.HairColorSo = v, _ => _catalog.HairColors, PickerView.Head),
                CatalogRow("얼굴", c => c.FaceTypeSo, (c, v) => c.FaceTypeSo = v, _ => _catalog.FaceTypes, PickerView.Head),
                AssetRow("교체 얼굴 메시", typeof(P09FaceMeshProfileSO), c => c.FaceMeshProfile,
                    (c, v) => CharacterBuildConfigEditing.SelectFaceMesh(c, v as P09FaceMeshProfileSO),
                    () => AssetChoice.NewestFirst(AssetChoice.FromProject(typeof(P09FaceMeshProfileSO))), PickerView.Head),
                CatalogRow("표정", c => c.EmotionSo, (c, v) => c.EmotionSo = v, _ => _catalog.Emotions, PickerView.List),
                CatalogRow("수염 자산", c => c.FacialHairSo, (c, v) => c.FacialHairSo = v, _ => _catalog.FacialHairs, PickerView.Head),
                Field("_config.FacialHairId", "부착 수염 ID")));
            scroll.Add(Section("색상", null,
                CatalogRow("눈 색상", c => c.EyeColorSo, (c, v) => c.EyeColorSo = v, _ => _catalog.EyeColors, PickerView.Head),
                BuildSkinChoices(),
                CatalogRow("피부 색상 자산", c => c.SkinColorSo, (c, v) => c.SkinColorSo = v,
                    sex => sex == BuilderSex.Male ? _catalog.SkinColorsMale : _catalog.SkinColorsFemale, PickerView.Body)));
            scroll.Add(Section("셰이딩", "P09 공용 피부·헤어·눈은 Silk Face를 사용합니다. 전용 프로파일에서 교체한 재질은 유지합니다.",
                AssetRow("톤 프로파일", typeof(P09ToonLookProfileSO), c => c.ToonLookProfile,
                    (c, v) => c.ToonLookProfile = v as P09ToonLookProfileSO, null, PickerView.Head)));
            return scroll;
        }

        private VisualElement BuildWeaponPanel()
        {
            var scroll = NewScroll();
            scroll.Add(Section("무기 그룹", "그룹을 사용하면 개별 슬롯보다 우선합니다.",
                Field("_config.UseWeaponGroup", "무기 그룹 사용"),
                CatalogRow("무기 그룹", c => c.WeaponGroupSo, (c, v) =>
                {
                    c.WeaponGroupSo = v;
                    c.UseWeaponGroup = v != null;
                }, _ => _catalog.WeaponGroups, PickerView.Body)));
            scroll.Add(Section("개별 무기", null,
                WeaponRow("Sword", c => c.SwordSo, (c, v) => c.SwordSo = v, _ => _catalog.Swords),
                WeaponRow("Sub Sword", c => c.SubSwordSo, (c, v) => c.SubSwordSo = v, _ => _catalog.SubSwords),
                WeaponRow("Great Sword", c => c.GreatSwordSo, (c, v) => c.GreatSwordSo = v, _ => _catalog.GreatSwords),
                WeaponRow("Shield", c => c.ShieldSo, (c, v) => c.ShieldSo = v, _ => _catalog.Shields),
                WeaponRow("Bow", c => c.BowSo, (c, v) => c.BowSo = v, _ => _catalog.Bows),
                CatalogRow("Staff", c => c.StaffSo, CharacterBuildConfigEditing.SelectStaff, _ => _catalog.Staves, PickerView.Body),
                WeaponRow("Spear", c => c.SpearSo, (c, v) => c.SpearSo = v, _ => _catalog.Spears),
                WeaponRow("Dual Axe", c => c.DualAxeSo, (c, v) => c.DualAxeSo = v, _ => _catalog.DualAxes),
                WeaponRow("Whip", c => c.WhipSo, (c, v) => c.WhipSo = v, _ => _catalog.Whips),
                Field("_config.ShowArrows", "화살 표시")));
            scroll.Add(Section("스태프 손맞춤", "손 소스 기준 보정입니다. 등 장착과 다른 무기의 손 타깃은 유지합니다.",
                Field("_config.OverrideStaffGrip", "손 보정 적용"),
                Field("_config.StaffGripPosition", "손 위치 보정 (m)"),
                Field("_config.StaffGripRotation", "손 회전 보정 (도)")));
            return scroll;
        }

        private VisualElement BuildSkinChoices()
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row } };
            // 기존 색상 ID는 기본색이 1, 밝은 색이 2다.
            foreach (var (id, label) in new[] { (2, "흰색"), (1, "덜 흰색"), (3, "갈색") })
            {
                var button = new Button(() =>
                {
                    var skin = _catalog.FindSkin(_config.Sex, id);
                    if (skin != null) SetSkin(skin);
                }) { text = label, style = { flexGrow = 1 } };
                row.Add(button);
            }
            return row;
        }

        private void SetSkin(ScriptableObject skin)
        {
            if (_config.SkinColorSo == skin) return;
            ChangeConfig("P09 피부 색상 변경", config => config.SkinColorSo = skin);
        }

        private VisualElement BuildStatsPanel()
        {
            var scroll = NewScroll();

            _enemyStatsPanel = new VisualElement();
            _enemyStatsPanel.Add(Info("ActorDefinitionSO와 MonsterActorProfileSO 최신 필드를 함께 동기화합니다. Profile 값이 있으면 런타임에서 Profile이 우선합니다."));
            _enemyStatsPanel.Add(Section("몬스터 메타", null,
                AssetRow("Monster Profile", typeof(MonsterActorProfileSO), c => c.Stats.monsterProfile, (c, v) => c.Stats.monsterProfile = v as MonsterActorProfileSO),
                Field("_config.Stats.grade", "등급"), Field("_config.Stats.level", "레벨"),
                AssetRow("Monster Scaling", typeof(MonsterScalingSO), c => c.Stats.monsterScaling, (c, v) => c.Stats.monsterScaling = v as MonsterScalingSO),
                AssetRow("Break Gauge", typeof(MonsterBreakGaugeSO), c => c.Stats.breakGaugeData, (c, v) => c.Stats.breakGaugeData = v as MonsterBreakGaugeSO)));
            _enemyStatsPanel.Add(Section("전투 정책", null,
                AssetRow("Ability Set", typeof(AbilitySetSO), c => c.Stats.abilitySet, (c, v) => c.Stats.abilitySet = v as AbilitySetSO),
                Field("_config.Stats.combatStyle", "AI 전투 스타일"),
                AssetRow("방어 정책", typeof(CombatDefensePolicySO), c => c.Stats.combatDefensePolicy, (c, v) => c.Stats.combatDefensePolicy = v as CombatDefensePolicySO),
                AssetRow("피격 정책", typeof(CombatReactionPolicySO), c => c.Stats.combatReactionPolicy, (c, v) => c.Stats.combatReactionPolicy = v as CombatReactionPolicySO),
                Field("_config.Stats.combatElement", "전투 속성"),
                Field("_config.Stats.elementAssignmentMode", "속성 결정 방식"),
                Field("_config.Stats.elementalAdvantageMultiplier", "속성 우위 배율")));
            _enemyStatsPanel.Add(Section("AI / Poise", null,
                Field("_config.Stats.createNewBehavior", "Behavior 새로 생성"),
                AssetRow("기존 Behavior", typeof(EnemyBehaviorSO), c => c.Stats.existingBehaviorSo, (c, v) =>
                {
                    c.Stats.existingBehaviorSo = v as EnemyBehaviorSO;
                    c.Stats.createNewBehavior = v == null;
                }),
                Field("_config.Stats.optimalCombatDistance", "최적 전투 거리"),
                Field("_config.Stats.createNewPoise", "Poise 새로 생성"),
                AssetRow("기존 Poise", typeof(PoiseSO), c => c.Stats.existingPoiseSo, (c, v) =>
                {
                    c.Stats.existingPoiseSo = v as PoiseSO;
                    c.Stats.createNewPoise = v == null;
                }),
                Field("_config.Stats.defaultMaxPoise", "최대 Poise"),
                Field("_config.Stats.defaultPoiseRecoveryDelay", "회복 지연"),
                Field("_config.Stats.defaultPoiseRecoveryRate", "초당 회복"),
                Field("_config.Stats.defaultHasHyperArmor", "Hyper Armor")));
            _enemyStatsPanel.Add(Section("보상 / 드롭", null,
                AssetRow("드롭 테이블", typeof(EnemyDropTableSO), c => c.Stats.dropTable, (c, v) => c.Stats.dropTable = v as EnemyDropTableSO),
                Field("_config.Stats.expReward", "경험치 보상"),
                Field("_config.Stats.goldReward", "골드 보상")));
            _enemyStatsPanel.Add(Section("공격 스탯 베이크", null,
                Field("_config.Stats.applyLevelScaling", "레벨 스케일링"),
                Field("_config.Stats.attackPerLevel", "레벨당 공격 증가율"),
                Field("_config.Stats.applyWeaponAttackBonus", "무기 티어 보너스"),
                Field("_config.Stats.weaponAttackPerTier", "티어당 증가율"),
                Field("_config.Stats.defaultAttackDamage", "기본 공격력"),
                Field("_config.Stats.randomizeStatsOnBuild", "랜덤 배율 적용"),
                Field("_config.Stats.randomStatMin", "랜덤 최소"),
                Field("_config.Stats.randomStatMax", "랜덤 최대")));
            _enemyStatsPanel.Add(Section("파티 캐릭터 해금", null,
                Field("_config.Stats.recruitableOnDefeat", "처치 시 플레이어블 해금"),
                Field("_config.Stats.recruitableAs", "해금 캐릭터")));
            scroll.Add(_enemyStatsPanel);

            _playerStatsPanel = new VisualElement();
            _playerStatsPanel.Add(Info("Player 빌드에는 선택한 AbilitySet을 PlayerCharacterDefinitionSO에 연결합니다."));
            _playerStatsPanel.Add(Section("Player 데이터", null,
                AssetRow("Player Ability Set", typeof(AbilitySetSO), c => c.Stats.playerAbilitySet, (c, v) => c.Stats.playerAbilitySet = v as AbilitySetSO)));
            scroll.Add(_playerStatsPanel);

            _npcStatsPanel = new VisualElement();
            _npcStatsPanel.Add(Info("NpcActorSO를 저작하고 NPC용 ActorDefinitionSO와 ActorDatabase 등록까지 한 번에 처리합니다."));
            _npcStatsPanel.Add(Section("NPC 데이터 소스", "새 데이터는 NPC 데이터 폴더에 생성됩니다. 기존 데이터 모드에서는 선택한 NpcActorSO를 수정하지 않고 그대로 연결합니다.",
                Field("_config.Stats.createNewNpcData", "새 NpcActorSO 생성")));

            _npcNewDataPanel = new VisualElement();
            _npcNewDataPanel.Add(Section("NPC 기본 데이터", null,
                Field("_config.Stats.npcDisplayName", "표시 이름"),
                Field("_config.Stats.npcDescription", "설명"),
                Field("_config.Stats.npcHp", "HP"),
                Field("_config.Stats.npcStoryEntries", "스토리 엔트리"),
                AssetRow("기본 대화", typeof(DialogueGraphSO), c => c.Stats.npcDialogueGraph, (c, v) => c.Stats.npcDialogueGraph = v as DialogueGraphSO)));
            _npcNewDataPanel.Add(Section("상호작용", null,
                Field("_config.Stats.npcInteractionCompleteDuration", "완료 유지 시간"),
                Field("_config.Stats.npcInteractionMotionSlot", "플레이어 모션")));
            _npcStatsPanel.Add(_npcNewDataPanel);

            _npcExistingDataPanel = Section("기존 NPC 데이터", null,
                AssetRow("NpcActorSO", typeof(NpcActorSO), c => c.Stats.existingNpcData, (c, v) => c.Stats.existingNpcData = v as NpcActorSO));
            _npcStatsPanel.Add(_npcExistingDataPanel);
            _npcStatsPanel.Add(Section("NPC 행동", null,
                Field("_config.Stats.npcEnableWander", "배회 사용"),
                Field("_config.Stats.wanderRadius", "배회 반경"),
                Field("_config.Stats.npcWanderWaitTime", "도착 후 대기 시간")));
            scroll.Add(_npcStatsPanel);
            return scroll;
        }

        private VisualElement BuildPreviewPane()
        {
            var pane = new VisualElement
            {
                style = { flexGrow = 1f, minWidth = 360f, paddingLeft = 8f, paddingRight = 8f, paddingTop = 6f }
            };
            var title = new Label("LIVE PREVIEW") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 4f } };
            pane.Add(title);

            _previewCanvas = new IMGUIContainer(() =>
            {
                Rect rect = GUILayoutUtility.GetRect(320f, 1000f, 320f, 1000f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                _preview?.Draw(rect);
                // 조작을 처리한 이벤트에서 바로 다시 그려야 드래그와 휠이 끊겨 보이지 않는다.
                if (Event.current.type == EventType.Used) _previewCanvas.MarkDirtyRepaint();
            });
            _previewCanvas.focusable = true;
            _previewCanvas.style.flexGrow = 1f;
            _previewCanvas.style.minHeight = 280f;
            pane.Add(_previewCanvas);
            pane.Add(new Label("드래그 회전 · 휠 확대 · 휠 버튼 또는 Shift+드래그 이동 · F 얼굴 · A 전신")
            {
                style = { whiteSpace = WhiteSpace.Normal, color = new Color(0.62f, 0.66f, 0.7f), marginTop = 2f, marginBottom = 2f }
            });

            var controls = new VisualElement { style = { flexDirection = FlexDirection.Row } };
            controls.Add(new Button(ForceRebuildPreviewNow) { text = "재빌드" });
            controls.Add(new Button(() => FocusPreview(false)) { text = "전신" });
            controls.Add(new Button(() => FocusPreview(true)) { text = "얼굴" });
            controls.Add(new Button(() => _preview?.OpenInSceneView(_config, _catalog)) { text = "SceneView" });
            pane.Add(controls);

            var staffPose = new PopupField<string>("스태프 자세",
                new List<string> { "Idle", "Attack_1", "Attack_2", "Attack_3", "HeavyAttack_1", "Guard", "Skill_1", "Skill_2", "Skill_3", "Skill_4" }, 0);
            staffPose.RegisterValueChangedCallback(evt =>
            {
                _preview?.SetStaffMotion(evt.newValue);
                _previewCanvas.MarkDirtyRepaint();
            });
            pane.Add(staffPose);
            var staffTime = new Slider("모션 진행", 0f, 1f);
            staffTime.RegisterValueChangedCallback(evt =>
            {
                if (_preview != null) _preview.StaffNormalizedTime = evt.newValue;
                _previewCanvas.MarkDirtyRepaint();
            });
            pane.Add(staffTime);

            var background = new ColorField("배경") { value = _preview?.BackgroundColor ?? Color.gray };
            background.RegisterValueChangedCallback(evt => { if (_preview != null) _preview.BackgroundColor = evt.newValue; _previewCanvas.MarkDirtyRepaint(); });
            pane.Add(background);

            pane.Add(new Label("검증") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 6f } });
            _validationList = new ScrollView { style = { maxHeight = 105f, minHeight = 42f } };
            pane.Add(_validationList);
            pane.Add(new Label("빌드 로그") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 6f } });
            _logList = new ScrollView { style = { maxHeight = 100f, minHeight = 50f } };
            pane.Add(_logList);
            return pane;
        }

        private void FocusPreview(bool isFace)
        {
            _preview?.Focus(isFace);
            _previewCanvas.MarkDirtyRepaint();
        }

        private VisualElement BuildStatusBar()
        {
            var bar = new VisualElement
            {
                style = { flexDirection = FlexDirection.Row, minHeight = 25f, paddingLeft = 8f, paddingRight = 8f, paddingTop = 3f }
            };
            _statusLabel = new Label();
            bar.Add(_statusLabel);
            return bar;
        }

        private PropertyField Field(string path, string label)
        {
            SerializedProperty property = _serializedWindow.FindProperty(path);
            var field = new PropertyField(property, label);
            field.style.marginBottom = 2f;
            return field;
        }

        private static ScrollView NewScroll() => new() { style = { flexGrow = 1f, paddingLeft = 8f, paddingRight = 8f } };

        private static VisualElement Section(string title, string help, params VisualElement[] children)
        {
            var foldout = new Foldout { text = title, value = true };
            foldout.style.marginTop = 5f;
            foldout.style.paddingLeft = 5f;
            foldout.style.paddingRight = 5f;
            if (!string.IsNullOrEmpty(help)) foldout.Add(Info(help));
            foreach (VisualElement child in children) foldout.Add(child);
            return foldout;
        }

        private static HelpBox Info(string text) => new(text, HelpBoxMessageType.Info);

        private void OnSerializedPropertyChanged(SerializedPropertyChangeEvent evt)
        {
            string path = evt.changedProperty?.propertyPath ?? string.Empty;
            if (path == "_config.Sex" && CharacterBuildConfigEditing.HasMismatchedFaceMesh(_config))
            {
                _statusMessage = "성별이 달라 교체 얼굴을 해제했습니다.";
                ChangeConfig("P09 교체 얼굴 해제", config => config.FaceMeshProfile = null);
            }
            if (path == "_config.Sex" && _config.SkinColorSo != null)
            {
                var skin = _catalog.ResolveSkin(_config.Sex, _config.SkinColorSo);
                if (skin != null) SetSkin(skin);
            }
            if (path.Contains("ActorKind") || path.Contains("ManualName") || path.Contains("UseManualName") ||
                path.Contains("SaveBaseFolder") || path.Contains("Sex") || path.Contains("IsRandomAppearance"))
                RegeneratePreviewName();

            if (path.StartsWith("_config.ArmorSelections", StringComparison.Ordinal) ||
                path.StartsWith("_config.Hair", StringComparison.Ordinal) ||
                path.StartsWith("_config.Face", StringComparison.Ordinal) ||
                path.StartsWith("_config.Emotion", StringComparison.Ordinal) ||
                path.StartsWith("_config.Eye", StringComparison.Ordinal) ||
                path.StartsWith("_config.Skin", StringComparison.Ordinal) ||
                path.StartsWith("_config.ToonLookProfile", StringComparison.Ordinal) ||
                path.StartsWith("_config.Bust", StringComparison.Ordinal) ||
                path.Contains("Weapon") || path.Contains("Sword") || path.Contains("Bow") ||
                path.Contains("Staff") || path.Contains("Spear") || path.Contains("Axe") || path.Contains("Whip") ||
                path.Contains("ShowArrows") || path.Contains("UseMagicaCloth") || path.Contains("Sex"))
                MarkPreviewDirty();

            RefreshDerivedUi();
        }

        public void RegeneratePreviewName()
        {
            if (_config == null || _registry == null) return;
            _previewName = CharacterNameGenerator.Preview(_config, _registry);
            RefreshDerivedUi();
        }

        public void MarkPreviewDirty()
        {
            _previewDirty = true;
            _nextPreviewRebuildTime = EditorApplication.timeSinceStartup + PreviewDebounceSeconds;
        }

        private void HandlePreviewDebounce()
        {
            if (!_showPreview || !_previewDirty || EditorApplication.timeSinceStartup < _nextPreviewRebuildTime)
                return;
            RebuildPreview(false);
        }

        private void ForceRebuildPreviewNow()
        {
            RebuildPreview(true);
        }

        private void RebuildPreview(bool isForced)
        {
            // 창을 여는 중에는 화면 구성 뒤 다시 시도하고, 닫힌 뒤 남은 갱신 호출은 무시한다.
            if (_preview == null || _equipmentPanel == null) return;
            _previewDirty = false;
            try
            {
                if (IsShowingEquipment) _equipmentPanel.ShowIn(_preview);
                else _preview.Rebuild(_config, _catalog, isForced);
            }
            catch (InvalidOperationException exception)
            {
                _preview.ShowError(exception.Message);
            }
            _previewCanvas?.MarkDirtyRepaint();
        }

        private void RefreshDerivedUi()
        {
            if (_config == null) return;
            bool isEnemy = _config.ActorKind == BuilderActorKind.Enemy;
            bool isPlayer = _config.ActorKind == BuilderActorKind.Player;
            bool isNpc = _config.ActorKind == BuilderActorKind.Npc;
            SetVisible(_enemyStatsPanel, isEnemy);
            SetVisible(_playerStatsPanel, isPlayer);
            SetVisible(_npcStatsPanel, isNpc);
            bool createNpcData = _config.Stats?.createNewNpcData != false;
            SetVisible(_npcNewDataPanel, isNpc && createNpcData);
            SetVisible(_npcExistingDataPanel, isNpc && !createNpcData);

            foreach (Action refresh in _assetFieldRefreshers) refresh();
            foreach (var (banner, body) in _p09OnlyPanels)
            {
                SetVisible(banner, _config.ExternalModelPrefab != null);
                body.SetEnabled(_config.ExternalModelPrefab == null);
            }

            if (_previewNameLabel != null) _previewNameLabel.text = $"생성 이름  {_previewName}";
            string kind = CharacterNameGenerator.GetKindFolderName(_config.ActorKind);
            string folder = PathConfig.GetPrefabFolder(_config.SaveBaseFolder, kind, _previewName);
            if (_resolvedPathLabel != null) _resolvedPathLabel.text = $"경로  {folder}";
            if (_catalogLabel != null)
                _catalogLabel.text = $"Armor {_catalog?.Heads?.Count ?? 0} · Hair {_catalog?.HairStyles?.Count ?? 0} · Weapon {_catalog?.WeaponGroups?.Count ?? 0}";

            List<string> errors = CollectValidationErrors();
            if (_validationList != null)
            {
                _validationList.Clear();
                if (errors.Count == 0)
                    _validationList.Add(new Label("✓ 검증 통과") { style = { color = new Color(0.48f, 0.9f, 0.55f) } });
                else
                    foreach (string error in errors)
                        _validationList.Add(new Label($"• {error}") { style = { whiteSpace = WhiteSpace.Normal, color = new Color(1f, 0.65f, 0.35f) } });
            }
            if (_statusLabel != null) _statusLabel.text = $"{_statusMessage}    |    {_previewName}    |    오류 {errors.Count}";
        }

        private static void SetVisible(VisualElement element, bool visible)
        {
            if (element != null)
                element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private List<string> CollectValidationErrors() => _config != null
            ? new List<string>(_config.Validate())
            : new List<string> { "Config가 null입니다." };

        private void RefreshBuildLogs()
        {
            if (_logList == null) return;
            _logList.Clear();
            if (_buildLogs.Count == 0) _logList.Add(new Label("로그 없음"));
            else foreach (string log in _buildLogs) _logList.Add(new Label(log));
        }

        private void OnBuildClicked()
        {
            if (_isBuilding) return;
            List<string> errors = CollectValidationErrors();
            if (errors.Count > 0)
            {
                EditorUtility.DisplayDialog("유효성 오류", string.Join("\n", errors), "확인");
                return;
            }

            string kind = CharacterNameGenerator.GetKindFolderName(_config.ActorKind);
            string folder = PathConfig.GetPrefabFolder(_config.SaveBaseFolder, kind, _previewName);
            if (!EditorUtility.DisplayDialog("프리팹 빌드", $"'{_previewName}'을 생성합니다.\n{folder}", "빌드", "취소"))
                return;

            _isBuilding = true;
            _buildButton?.SetEnabled(false);
            _statusMessage = "빌드 중...";
            RefreshDerivedUi();
            try
            {
                BuildResult result = _pipeline.Build(_config);
                _buildLogs.Clear();
                _buildLogs.AddRange(result.Logs);
                if (result.Success)
                {
                    _statusMessage = $"완료: {result.PrefabPath}";
                    Selection.activeObject = result.Prefab;
                    if (result.Prefab != null) EditorGUIUtility.PingObject(result.Prefab);
                    _registry.Load();
                    RegeneratePreviewName();
                }
                else
                {
                    _statusMessage = $"실패: {result.ErrorMessage}";
                    if (!string.IsNullOrEmpty(result.ErrorMessage)) _buildLogs.Add(result.ErrorMessage);
                    EditorUtility.DisplayDialog("빌드 실패", result.ErrorMessage ?? "알 수 없는 오류", "확인");
                }
            }
            finally
            {
                _isBuilding = false;
                _buildButton?.SetEnabled(true);
                RefreshBuildLogs();
                RefreshDerivedUi();
            }
        }

        private void RefreshCatalog()
        {
            _catalog?.Refresh();
            _iconResolver?.ClearCache();
            _iconResolver?.Warmup();
            _thumbnails.Dispose();
            RefreshPresetGallery();
            _statusMessage = "카탈로그 갱신 완료";
            MarkPreviewDirty();
            RefreshDerivedUi();
        }

        private void OnCatalogRootChanged()
        {
            RefreshCatalog();
            _statusMessage = "P09 카탈로그 변경 감지";
        }

        private void RandomizeAppearance()
        {
            Undo.RecordObject(this, "P09 외형 랜덤 생성");
            _config.ArmorSelections ??= new ArmorSelectionMap();
            _config.IsRandomAppearance = true;
            List<ArmorIndexPreset> presets = ArmorIndexPresetUtility.Build(_catalog);
            if (presets.Count > 0)
                ArmorIndexPresetUtility.Apply(_config.ArmorSelections, presets[UnityEngine.Random.Range(0, presets.Count)]);
            else
                foreach (BuilderArmorSlot slot in BuilderArmorSlotExtensions.All)
                    _config.ArmorSelections.Set(slot, PickOptional(GetArmorCatalog(slot)));

            _config.HairStyleSo = PickRequired(_catalog.HairStyles, _config.HairStyleSo);
            _config.HairColorSo = PickRequired(_catalog.HairColors, _config.HairColorSo);
            _config.FaceTypeSo = PickRequired(_catalog.FaceTypes, _config.FaceTypeSo);
            _config.EmotionSo = PickOptional(_catalog.Emotions);
            _config.EyeColorSo = PickRequired(_catalog.EyeColors, _config.EyeColorSo);
            _config.SkinColorSo = PickRequired(_config.Sex == BuilderSex.Male ? _catalog.SkinColorsMale : _catalog.SkinColorsFemale, _config.SkinColorSo);
            if (_config.Sex == BuilderSex.Female)
            {
                _config.BustSizeSo = PickRequired(_catalog.BustSizes, _config.BustSizeSo);
                _config.FacialHairId = 0;
                _config.FacialHairSo = null;
            }
            else
            {
                int max = GetAttachedFacialHairMaxId(_config);
                _config.FacialHairId = max > 0 ? UnityEngine.Random.Range(0, max + 1) : 0;
                _config.FacialHairSo = max > 0 ? null : PickOptional(_catalog.FacialHairs);
            }

            _serializedWindow?.Update();
            _statusMessage = "외형 랜덤 생성 완료";
            RegeneratePreviewName();
            MarkPreviewDirty();
            RefreshDerivedUi();
        }

        private List<ScriptableObject> GetArmorCatalog(BuilderArmorSlot slot) => slot switch
        {
            BuilderArmorSlot.Head => _catalog.Heads,
            BuilderArmorSlot.Chest => _catalog.Chests,
            BuilderArmorSlot.Arm => _catalog.Arms,
            BuilderArmorSlot.Waist => _catalog.Waists,
            BuilderArmorSlot.Leg => _catalog.Legs,
            _ => null,
        };

        private static ScriptableObject PickRequired(IReadOnlyList<ScriptableObject> values, ScriptableObject fallback) =>
            values == null || values.Count == 0 ? fallback : values[UnityEngine.Random.Range(0, values.Count)];

        private static ScriptableObject PickOptional(IReadOnlyList<ScriptableObject> values)
        {
            if (values == null || values.Count == 0) return null;
            int index = UnityEngine.Random.Range(0, values.Count + 1);
            return index == 0 ? null : values[index - 1];
        }

        private static int GetAttachedFacialHairMaxId(CharacterBuildConfig config)
        {
            string path = PathConfig.GetBasePrefabPath(BuilderSex.Male, config?.UseMagicaCloth == true);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return 0;
            int max = 0;
            foreach (Transform transform in prefab.GetComponentsInChildren<Transform>(true))
            {
                Match match = FacialHairNamePattern.Match(transform.name);
                if (match.Success && int.TryParse(match.Groups[1].Value, out int id)) max = Mathf.Max(max, id);
            }
            return max;
        }

        // 기존 PreviewTab과의 소스 호환용. 새 창에서는 Preview pane을 직접 사용한다.
        public void DrawPreviewControls()
        {
            Rect rect = GUILayoutUtility.GetRect(420f, 560f, GUILayout.ExpandWidth(true));
            _preview?.Draw(rect);
        }

        private void SavePreset()
        {
            PathConfig.EnsureFolderExists(PresetFolder);
            string defaultName = string.IsNullOrEmpty(_previewName) ? "P09_BuildPreset_New" : $"P09_BuildPreset_{_previewName}";
            string path = EditorUtility.SaveFilePanelInProject("프리셋 저장", defaultName, "asset", "저장 위치를 선택하세요", PresetFolder);
            if (string.IsNullOrEmpty(path)) return;
            string directory = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(directory)) PathConfig.EnsureFolderExists(directory);
            var preset = CreateInstance<BuildPreset>();
            preset.config = CharacterBuildConfigEditing.Clone(_config);
            preset.description = $"{_config.ActorKind} - {_previewName}";
            preset.CreatedAt = DateTime.Now;
            AssetDatabase.CreateAsset(preset, path);
            AssetDatabase.SaveAssets();
            _statusMessage = $"프리셋 저장: {path}";
            RefreshPresetGallery();
            _presetGallery.SetCurrent(preset);
            RefreshDerivedUi();
        }
    }
}
