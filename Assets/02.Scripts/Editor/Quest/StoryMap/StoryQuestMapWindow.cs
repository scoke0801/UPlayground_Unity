using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Quest.StoryMap;
using UPlayGround.EditorTools;

namespace UPlayGround.Editor.Quest
{
    /// <summary>
    /// 월드 미니맵 위에 스토리·퀘스트 진행 상태를 겹쳐 보는 창.
    /// 퀘스트·마커·보스 배치는 실제 데이터에서 읽고, 데이터나 씬이 바뀌면 자동으로 다시 계산한다.
    /// 계획과 수동 검증 기록은 StoryQuestMapProfileSO에서 편집한다. 이 창은 에셋을 수정하지 않는다.
    /// </summary>
    public sealed class StoryQuestMapWindow : EditorWindow
    {
        private const string ToolId = "UPlayGround/콘텐츠/퀘스트/스토리 진행 지도";
        private const string ProfilePrefsKey = "UPlayground.StoryQuestMap.Profile";
        private const long RefreshDelayMs = 400;

        private const int AllTiers = int.MinValue;

        /// <summary>스토리 보기는 퀘스트·보스 연결을, 배치 보기는 몬스터·NPC·상호작용 품목을 난이도 구간별로 보여 준다.</summary>
        private enum ViewMode
        {
            Story = 0,
            Placement = 1,
        }

        [SerializeField] private StoryQuestMapProfileSO _profile;
        [SerializeField] private int _segmentFilter;
        [SerializeField] private ViewMode _mode;
        [SerializeField] private int _tierFilter = AllTiers;
        [SerializeField] private bool _highlightOutsideBand = true;

        private readonly HashSet<StoryMapMarkerLayer> _hiddenLayers = new();
        // 배치 보기 필터 키: "grade:boss", "kind:npc", "cat:gathering" 형식.
        private readonly HashSet<string> _hiddenPlacementKeys = new();
        private VisualElement _modeRow;
        private VisualElement _filterPanel;
        private StoryQuestMapModel _model = new();
        private object _selected;
        private IVisualElementScheduledItem _pendingRefresh;

        private ObjectField _profileField;
        private ToolbarButton _openSceneButton;
        private Label _statusLabel;
        private VisualElement _segmentRow;
        private StoryQuestMapView _mapView;
        private VisualElement _detail;
        private VisualElement _list;
        private VisualElement _issues;
        private VisualElement _pending;

        [UPlaygroundTool(ToolId, priority = UPlayGround.Tool.Editor.UPlaygroundMenuPriority.GameplayQuest + 5)]
        public static void Open()
        {
            var window = GetWindow<StoryQuestMapWindow>();
            window.titleContent = new GUIContent("스토리 진행 지도");
            window.minSize = new Vector2(960f, 600f);
            window.Show();
        }

        private void OnEnable()
        {
            if (_profile == null)
                _profile = LoadRememberedProfile();

            StoryQuestMapChangeWatcher.Changed += RequestRefresh;
            // 저장 직후 에셋 인스턴스가 교체되면 임포트 신호만으로는 모델이 옛 인스턴스를 붙잡을 수 있어 프로젝트 변경도 받는다.
            EditorApplication.projectChanged += RequestRefresh;
            EditorSceneManager.sceneSaved += OnSceneSaved;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            ObjectChangeEvents.changesPublished += OnObjectChangesPublished;
        }

        private void OnDisable()
        {
            StoryQuestMapChangeWatcher.Changed -= RequestRefresh;
            EditorApplication.projectChanged -= RequestRefresh;
            EditorSceneManager.sceneSaved -= OnSceneSaved;
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            ObjectChangeEvents.changesPublished -= OnObjectChangesPublished;
        }

        public void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            root.Clear();
            UPlaygroundEditorUX.PrepareRoot(root, "up-story-quest-map");
            root.style.flexDirection = FlexDirection.Column;

            root.Add(UPlaygroundEditorUX.CreateHeader(
                "스토리 진행 지도",
                "퀘스트·마커·몬스터·NPC·상호작용 배치는 데이터와 월드 씬에서 자동 반영됩니다. 계획과 검증 기록은 프로필 에셋에서 편집합니다.",
                "d_SceneViewTools",
                badge: null));
            root.Add(BuildToolbar());

            _modeRow = new VisualElement();
            _modeRow.style.flexDirection = FlexDirection.Row;
            _modeRow.style.flexShrink = 0f;
            _modeRow.style.paddingLeft = 6f;
            _modeRow.style.paddingTop = 4f;
            root.Add(_modeRow);

            _segmentRow = new VisualElement();
            _segmentRow.style.flexDirection = FlexDirection.Row;
            _segmentRow.style.flexShrink = 0f;
            _segmentRow.style.paddingLeft = 6f;
            _segmentRow.style.paddingRight = 6f;
            _segmentRow.style.paddingTop = 4f;
            root.Add(_segmentRow);

            var body = new TwoPaneSplitView(1, 380f, TwoPaneSplitViewOrientation.Horizontal);
            body.style.flexGrow = 1f;

            _mapView = new StoryQuestMapView { Filter = IsMarkerVisible };
            _mapView.SelectionChanged += source => Select(source, focus: false);
            body.Add(_mapView);
            body.Add(BuildSidePanel());
            root.Add(body);

            Refresh();
        }

        private Toolbar BuildToolbar()
        {
            var toolbar = new Toolbar();
            _profileField = new ObjectField { objectType = typeof(StoryQuestMapProfileSO), value = _profile };
            _profileField.style.minWidth = 260f;
            _profileField.RegisterValueChangedCallback(evt =>
            {
                _profile = evt.newValue as StoryQuestMapProfileSO;
                EditorPrefs.SetString(ProfilePrefsKey, _profile != null ? AssetDatabase.GetAssetPath(_profile) : string.Empty);
                _selected = null;
                Refresh();
            });
            toolbar.Add(_profileField);
            toolbar.Add(new ToolbarButton(() => SelectAsset(_profile)) { text = "프로필 편집", tooltip = "계획 항목·구간·검증 기록을 인스펙터에서 편집합니다." });
            _openSceneButton = new ToolbarButton(OpenWorldScene)
            {
                text = "월드 씬 열기",
                tooltip = "목표 지점이 저장된 월드 씬을 추가로 엽니다. 현재 열린 씬은 닫지 않습니다.",
            };
            toolbar.Add(_openSceneButton);
            toolbar.Add(new ToolbarButton(Refresh) { text = "다시 계산" });
            toolbar.Add(new ToolbarButton(() => { _mapView?.ResetView(); }) { text = "전체 보기" });
            toolbar.Add(new ToolbarButton(ExportHtml) { text = "HTML 내보내기", tooltip = "공유용 단일 HTML을 프로필에 지정한 경로로 저장합니다." });

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1f;
            toolbar.Add(spacer);

            _statusLabel = new Label();
            _statusLabel.style.unityTextAlign = TextAnchor.MiddleRight;
            _statusLabel.style.marginRight = 6f;
            toolbar.Add(_statusLabel);
            return toolbar;
        }

        private VisualElement BuildSidePanel()
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.minWidth = 300f;

            scroll.Add(SectionTitle("표시"));
            _filterPanel = new VisualElement();
            scroll.Add(_filterPanel);

            scroll.Add(SectionTitle("선택한 항목"));
            _detail = new VisualElement();
            scroll.Add(_detail);

            scroll.Add(SectionTitle("항목"));
            _list = new VisualElement();
            scroll.Add(_list);

            scroll.Add(SectionTitle("데이터 경고"));
            _issues = new VisualElement();
            scroll.Add(_issues);

            scroll.Add(SectionTitle("결정 대기 (프로필)"));
            _pending = new VisualElement();
            scroll.Add(_pending);
            return scroll;
        }

        private void RebuildFilters()
        {
            if (_filterPanel == null)
                return;

            _filterPanel.Clear();
            if (_mode == ViewMode.Story)
            {
                foreach (StoryMapMarkerLayer layer in System.Enum.GetValues(typeof(StoryMapMarkerLayer)))
                    _filterPanel.Add(BuildLayerToggle(layer));
                return;
            }

            _filterPanel.Add(MutedLabel("몬스터 등급 (모양) · 색은 난이도 구간"));
            foreach (MonsterActorGrade grade in StoryQuestMapPresentation.GradeOrder)
            {
                var sample = new StoryMapPlacementPoint { Kind = StoryMapPlacementKind.Monster, Grade = grade, Tier = 1 };
                _filterPanel.Add(BuildFilterToggle(
                    "grade:" + StoryQuestMapPresentation.GradeKey(grade),
                    $"{StoryQuestMapPresentation.GradeLabel(grade)} ({CountPlacements(p => p.Kind == StoryMapPlacementKind.Monster && p.Grade == grade)})",
                    StoryQuestMapPresentation.ShapeOf(sample), StoryQuestMapPresentation.TierColor(1)));
            }

            _filterPanel.Add(MutedLabel("NPC · 상호작용 품목"));
            _filterPanel.Add(BuildFilterToggle("kind:npc",
                $"NPC ({CountPlacements(p => p.Kind == StoryMapPlacementKind.Npc)})",
                StoryMapMarkerShape.Circle, StoryQuestMapPresentation.NpcColor));
            foreach ((string category, string label, int count) in InteractionCategories())
            {
                _filterPanel.Add(BuildFilterToggle("cat:" + category, $"{label} ({count})",
                    StoryMapMarkerShape.Square, StoryQuestMapPresentation.InteractionColor));
            }

            var outside = new Toggle("목표 레벨 밖 몬스터를 빨간 테두리로 강조") { value = _highlightOutsideBand };
            outside.style.marginTop = 4f;
            outside.RegisterValueChangedCallback(evt =>
            {
                _highlightOutsideBand = evt.newValue;
                _mapView?.SetData(BuildMarkers(), BuildLinks());
            });
            _filterPanel.Add(outside);
        }

        private IEnumerable<(string Category, string Label, int Count)> InteractionCategories()
        {
            var counts = new SortedDictionary<string, (string Label, int Count)>(System.StringComparer.Ordinal);
            foreach (StoryMapPlacementPoint point in _model.Placements)
            {
                if (point.Kind != StoryMapPlacementKind.Interaction)
                    continue;
                string key = point.Category ?? string.Empty;
                counts[key] = counts.TryGetValue(key, out var entry) ? (entry.Label, entry.Count + 1) : (point.CategoryLabel, 1);
            }

            foreach (var pair in counts)
                yield return (pair.Key, pair.Value.Label, pair.Value.Count);
        }

        private int CountPlacements(System.Func<StoryMapPlacementPoint, bool> predicate)
        {
            int count = 0;
            foreach (StoryMapPlacementPoint point in _model.Placements)
            {
                if (predicate(point) && IsInTierFilter(point))
                    count++;
            }

            return count;
        }

        private VisualElement BuildFilterToggle(string key, string label, StoryMapMarkerShape shape, Color color)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.Add(new ShapeSwatch(shape, color));

            var toggle = new Toggle(label) { value = !_hiddenPlacementKeys.Contains(key) };
            toggle.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue)
                    _hiddenPlacementKeys.Remove(key);
                else
                    _hiddenPlacementKeys.Add(key);
                _mapView?.Redraw();
                RebuildList();
            });
            row.Add(toggle);
            return row;
        }

        private VisualElement BuildLayerToggle(StoryMapMarkerLayer layer)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;

            var swatch = new VisualElement();
            swatch.style.width = 10f;
            swatch.style.height = 10f;
            swatch.style.marginLeft = 6f;
            swatch.style.marginRight = 6f;
            swatch.style.backgroundColor = StoryQuestMapView.LayerColor(layer);
            row.Add(swatch);

            var toggle = new Toggle(StoryQuestMapPresentation.LayerLabel(layer)) { value = !_hiddenLayers.Contains(layer) };
            toggle.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue)
                    _hiddenLayers.Remove(layer);
                else
                    _hiddenLayers.Add(layer);
                _mapView?.Redraw();
                RebuildList();
            });
            row.Add(toggle);
            return row;
        }

        private void RebuildModeTabs()
        {
            if (_modeRow == null)
                return;

            _modeRow.Clear();
            _modeRow.Add(BuildModeTab(ViewMode.Story, "스토리 진행", "퀘스트 데이터·계획·보스 연결을 스토리 구간별로 봅니다."));
            _modeRow.Add(BuildModeTab(ViewMode.Placement, "배치 · 난이도 구간",
                "몬스터(등급별)·NPC·상호작용 품목 배치를 지역 진행 데이터의 난이도 구간별로 봅니다."));
        }

        private VisualElement BuildModeTab(ViewMode mode, string text, string tooltip)
        {
            bool isActive = _mode == mode;
            var tab = new Button(() =>
            {
                if (_mode == mode)
                    return;
                _mode = mode;
                _selected = null;
                ApplyModel();
            })
            {
                text = text,
                tooltip = tooltip,
            };
            tab.style.unityFontStyleAndWeight = isActive ? FontStyle.Bold : FontStyle.Normal;
            tab.style.backgroundColor = isActive ? new Color(0.24f, 0.34f, 0.48f) : new Color(0.17f, 0.19f, 0.22f);
            tab.style.paddingLeft = 12f;
            tab.style.paddingRight = 12f;
            return tab;
        }

        // ── 자동 갱신 ─────────────────────────────────────────────

        private void RequestRefresh()
        {
            if (rootVisualElement == null)
                return;

            if (_pendingRefresh == null)
                _pendingRefresh = rootVisualElement.schedule.Execute(RunPendingRefresh);
            _pendingRefresh.ExecuteLater(RefreshDelayMs);
        }

        private void RunPendingRefresh()
        {
            _pendingRefresh?.Pause();
            Refresh();
        }

        private void OnFocus()
        {
            if (HasStaleReference())
                RequestRefresh();
        }

        /// <summary>모델이 들고 있는 퀘스트 에셋이 다시 로드돼 사라졌는지. 사라졌으면 화면이 옛 데이터를 보여 주고 있다.</summary>
        private bool HasStaleReference()
        {
            foreach (StoryMapQuestPoint point in _model.Quests)
            {
                if ((object)point.Quest != null && point.Quest == null)
                    return true;
            }

            return false;
        }

        private void OnSceneSaved(Scene _) => RequestRefresh();
        private void OnSceneOpened(Scene _, OpenSceneMode __) => RequestRefresh();

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change is PlayModeStateChange.EnteredPlayMode or PlayModeStateChange.EnteredEditMode)
                RequestRefresh();
        }

        /// <summary>
        /// 저장 전 인스펙터 편집과 씬 오브젝트 이동도 반영한다. 어떤 에셋이 바뀌었는지 가리지 않고
        /// 지연 갱신 한 번으로 모은다. 재계산은 퀘스트 목록 조회와 씬 탐색뿐이고 액터 정의는 캐시를 쓴다.
        /// </summary>
        private void OnObjectChangesPublished(ref ObjectChangeEventStream stream)
        {
            for (int i = 0; i < stream.length; i++)
            {
                ObjectChangeKind kind = stream.GetEventType(i);
                if (kind is ObjectChangeKind.ChangeAssetObjectProperties
                    or ObjectChangeKind.ChangeGameObjectOrComponentProperties
                    or ObjectChangeKind.ChangeGameObjectStructure
                    or ObjectChangeKind.CreateGameObjectHierarchy
                    or ObjectChangeKind.DestroyGameObjectHierarchy
                    or ObjectChangeKind.ChangeGameObjectStructureHierarchy)
                {
                    RequestRefresh();
                    return;
                }
            }
        }

        // ── 계산과 표시 ───────────────────────────────────────────

        private void Refresh()
        {
            if (_mapView == null)
                return;

            _profileField?.SetValueWithoutNotify(_profile);
            _model = _profile != null
                ? StoryQuestMapBuilder.Build(StoryQuestMapDataLoader.Load(_profile))
                : new StoryQuestMapModel();

            _mapView.SetMap(_profile != null ? _profile.minimap : null);
            if (_selected != null && !ContainsSource(_selected))
                _selected = FindEquivalent(_selected);
            ApplyModel();
        }

        /// <summary>계산한 모델을 현재 보기 방식·필터로 다시 그린다. 재계산 없이 보기만 바꿀 때도 쓴다.</summary>
        private void ApplyModel()
        {
            _mapView.SetData(BuildMarkers(), BuildLinks());
            _mapView.SetSelection(_selected, _selected is StoryMapQuestPoint point ? StoryQuestMapPresentation.PathOf(point) : null, focus: false);
            RebuildModeTabs();
            RebuildFilters();
            RebuildSegments();
            RebuildList();
            RebuildIssues();
            RebuildPending();
            RebuildDetail();
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            if (_statusLabel == null)
                return;

            if (_profile == null)
            {
                _statusLabel.text = "프로필을 지정하세요";
                return;
            }

            int implemented = 0;
            foreach (StoryMapQuestPoint point in _model.Quests)
            {
                if (point.IsImplemented)
                    implemented++;
            }

            bool isSceneLoaded = StoryQuestMapDataLoader.IsWorldSceneLoaded(_profile);
            _openSceneButton?.SetEnabled(!isSceneLoaded && !EditorApplication.isPlaying);
            string source = EditorApplication.isPlaying ? "Play 중 마커" : isSceneLoaded ? "월드 씬" : "월드 씬 닫힘";
            int monsters = 0;
            foreach (StoryMapPlacementPoint point in _model.Placements)
            {
                if (point.Kind == StoryMapPlacementKind.Monster)
                    monsters++;
            }

            _statusLabel.text = $"퀘스트 데이터 {implemented} · 계획 {_model.Quests.Count - implemented} · 몬스터 {monsters}(보스 {_model.Bosses.Count}) · "
                                + $"NPC·상호작용 {_model.Placements.Count - monsters} · 경고 {_model.Issues.Count} · {source} 기준 · {System.DateTime.Now:HH:mm:ss} 갱신";
        }

        private IEnumerable<StoryQuestMapView.Marker> BuildMarkers()
            => _mode == ViewMode.Placement ? BuildPlacementMarkers() : BuildStoryMarkers();

        private IEnumerable<StoryQuestMapView.Marker> BuildPlacementMarkers()
        {
            var ordered = new List<StoryMapPlacementPoint>(_model.Placements);
            ordered.Sort((a, b) => StoryQuestMapPresentation.DrawOrder(a).CompareTo(StoryQuestMapPresentation.DrawOrder(b)));
            foreach (StoryMapPlacementPoint point in ordered)
            {
                Color ring = _highlightOutsideBand && point.IsOutsideTargetBand ? StoryQuestMapPresentation.OutsideBandColor : Color.clear;
                yield return new StoryQuestMapView.Marker(
                    point, new Vector2(point.Position.x, point.Position.z), StoryQuestMapPresentation.PlacementTitle(point),
                    StoryQuestMapPresentation.ShapeOf(point), StoryQuestMapPresentation.ColorOf(point), StoryQuestMapPresentation.SizeOf(point), ring);
            }
        }

        private IEnumerable<StoryQuestMapView.Marker> BuildStoryMarkers()
        {
            foreach (StoryMapQuestPoint point in _model.Quests)
            {
                if (point.TryGetRepresentativeXZ(out Vector2 xz))
                {
                    yield return new StoryQuestMapView.Marker(
                        point, StoryQuestMapPresentation.LayerOf(point), xz, point.Segment, StoryQuestMapPresentation.QuestTitle(point));
                }
            }

            foreach (StoryMapBossPoint boss in _model.Bosses)
            {
                yield return new StoryQuestMapView.Marker(
                    boss, StoryQuestMapPresentation.LayerOf(boss), new Vector2(boss.Position.x, boss.Position.z),
                    boss.Segment, StoryQuestMapPresentation.BossTitle(boss));
            }
        }

        /// <summary>계획 기준점과 그 계획이 지목한 실제 보스 배치를 잇는다. 선이 길면 기준점과 배치가 어긋났다는 뜻이다.</summary>
        private IEnumerable<(Vector2, Vector2, StoryMapMarkerLayer)> BuildLinks()
        {
            if (_mode != ViewMode.Story)
                yield break;

            foreach (StoryMapBossPoint boss in _model.Bosses)
            {
                foreach (StoryMapPlanEntry entry in boss.PlannedBy)
                {
                    if (entry.anchorXZ == Vector2.zero || (_segmentFilter != 0 && entry.segment != _segmentFilter))
                        continue;
                    yield return (entry.anchorXZ, new Vector2(boss.Position.x, boss.Position.z), StoryQuestMapPresentation.LayerOf(boss));
                }
            }
        }

        private bool IsMarkerVisible(StoryQuestMapView.Marker marker)
        {
            if (marker.Source is StoryMapPlacementPoint point)
                return IsPlacementVisible(point);
            return !_hiddenLayers.Contains(marker.Layer) && (_segmentFilter == 0 || marker.Segment == _segmentFilter);
        }

        private bool IsPlacementVisible(StoryMapPlacementPoint point)
        {
            if (!IsInTierFilter(point))
                return false;
            return point.Kind switch
            {
                StoryMapPlacementKind.Monster => !_hiddenPlacementKeys.Contains("grade:" + StoryQuestMapPresentation.GradeKey(point.Grade)),
                StoryMapPlacementKind.Npc => !_hiddenPlacementKeys.Contains("kind:npc"),
                _ => !_hiddenPlacementKeys.Contains("cat:" + point.Category),
            };
        }

        /// <summary>난이도 구간 필터는 몬스터에만 적용한다. NPC·상호작용 품목은 구간을 정하지 않는다.</summary>
        private bool IsInTierFilter(StoryMapPlacementPoint point)
            => point.Kind != StoryMapPlacementKind.Monster || _tierFilter == AllTiers || point.Tier == _tierFilter;

        private void RebuildSegments()
        {
            _segmentRow.Clear();
            if (_mode == ViewMode.Placement)
            {
                int maxLevel = MaxLevelOnScale();
                foreach (StoryMapTierSummary tier in _model.Tiers)
                    _segmentRow.Add(BuildTierCard(tier, maxLevel));
                return;
            }

            foreach (StoryMapSegmentSummary summary in _model.Segments)
                _segmentRow.Add(BuildSegmentCard(summary));
        }

        private int MaxLevelOnScale()
        {
            int max = 1;
            foreach (StoryMapTierSummary tier in _model.Tiers)
            {
                max = Mathf.Max(max, tier.TargetLevelMax);
                foreach (StoryMapRegionSummary region in tier.Regions)
                    max = Mathf.Max(max, region.PlacedLevelMax);
            }

            return max;
        }

        /// <summary>구간 카드: 목표 레벨, 등급별 수, 권역마다 목표 레벨 띠와 실제 배치 레벨 범위를 같은 눈금에 그린다.</summary>
        private VisualElement BuildTierCard(StoryMapTierSummary tier, int maxLevel)
        {
            bool isActive = _tierFilter == tier.Tier;
            Color tierColor = StoryQuestMapPresentation.TierColor(tier.Tier);
            var card = new VisualElement { tooltip = "누르면 이 구간만 표시합니다. 다시 누르면 전체를 표시합니다." };
            card.style.flexGrow = 1f;
            card.style.flexBasis = 0f;
            card.style.marginRight = 4f;
            card.style.marginBottom = 4f;
            card.style.paddingLeft = 6f;
            card.style.paddingRight = 6f;
            card.style.paddingTop = 4f;
            card.style.paddingBottom = 4f;
            SetBorder(card, isActive ? tierColor : new Color(0.25f, 0.29f, 0.34f), isActive ? 2f : 1f);

            var titleRow = new VisualElement();
            titleRow.style.flexDirection = FlexDirection.Row;
            titleRow.style.alignItems = Align.Center;
            titleRow.Add(new ShapeSwatch(StoryMapMarkerShape.Circle, tierColor));
            var title = new Label(StoryQuestMapPresentation.TierTitle(tier));
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            titleRow.Add(title);
            card.Add(titleRow);

            card.Add(WrappedLabel($"몬스터 {tier.MonsterTotal} — {StoryQuestMapPresentation.GradeCountLine(tier)}"));
            foreach (StoryMapRegionSummary region in tier.Regions)
                card.Add(new RegionLevelRow(region, tierColor, maxLevel));
            if (tier.LevelUnset > 0)
                card.Add(MutedLabel($"레벨 미지정 {tier.LevelUnset} (레코드 레벨 0 · 판정 제외)"));
            if (tier.OutsideBand > 0)
            {
                var outside = WrappedLabel($"목표 레벨 밖 몬스터 {tier.OutsideBand}");
                outside.style.color = StoryQuestMapPresentation.OutsideBandColor;
                card.Add(outside);
            }

            card.RegisterCallback<ClickEvent>(_ =>
            {
                _tierFilter = isActive ? AllTiers : tier.Tier;
                ApplyModel();
            });
            return card;
        }

        private VisualElement BuildSegmentCard(StoryMapSegmentSummary summary)
        {
            bool isActive = _segmentFilter == summary.Number;
            var card = new VisualElement { tooltip = "누르면 이 구간만 표시합니다. 다시 누르면 전체를 표시합니다." };
            card.style.flexGrow = 1f;
            card.style.flexBasis = 0f;
            card.style.marginRight = 4f;
            card.style.marginBottom = 4f;
            card.style.paddingLeft = 6f;
            card.style.paddingRight = 6f;
            card.style.paddingTop = 4f;
            card.style.paddingBottom = 4f;
            SetBorder(card, isActive ? new Color(0.98f, 0.75f, 0.14f) : new Color(0.25f, 0.29f, 0.34f), isActive ? 2f : 1f);

            var title = new Label($"{StoryQuestMapPresentation.SegmentLabel(summary.Number)} {summary.Title}");
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            card.Add(title);
            card.Add(MutedLabel(summary.Regions));

            var counts = new Label(StoryQuestMapPresentation.SegmentCountLine(summary)) { };
            counts.style.whiteSpace = WhiteSpace.Normal;
            counts.style.color = summary.ImplementedQuests > 0
                ? StoryQuestMapView.LayerColor(StoryMapMarkerLayer.ImplementedQuest)
                : StoryQuestMapView.LayerColor(StoryMapMarkerLayer.PlannedQuest);
            card.Add(counts);

            card.RegisterCallback<ClickEvent>(_ =>
            {
                _segmentFilter = isActive ? 0 : summary.Number;
                _mapView.SetData(BuildMarkers(), BuildLinks());
                RebuildSegments();
                RebuildList();
            });
            return card;
        }

        private void RebuildList()
        {
            if (_list == null)
                return;

            _list.Clear();
            if (_mode == ViewMode.Placement)
            {
                RebuildPlacementList();
                return;
            }

            var groups = new SortedDictionary<int, List<(object Source, string Title, string Sub, StoryMapMarkerLayer Layer)>>();
            foreach (StoryMapQuestPoint point in _model.Quests)
            {
                AddListItem(groups, point.Segment, point, StoryQuestMapPresentation.QuestTitle(point),
                    $"{StoryQuestMapPresentation.KindLabel(point)} · {point.QuestId}", StoryQuestMapPresentation.LayerOf(point));
            }

            foreach (StoryMapBossPoint boss in _model.Bosses)
            {
                AddListItem(groups, boss.Segment, boss, StoryQuestMapPresentation.BossTitle(boss),
                    boss.IsQuestWired ? $"보스 · {boss.WiredQuestId} 연결" : "보스 · 퀘스트 연결 없음", StoryQuestMapPresentation.LayerOf(boss));
            }

            foreach (var group in groups)
            {
                string title = group.Key == 0 ? "미분류" : SegmentTitle(group.Key);
                _list.Add(MutedLabel(title));
                foreach (var item in group.Value)
                    _list.Add(BuildListRow(item.Source, item.Title, item.Sub, StoryQuestMapView.LayerColor(item.Layer)));
            }
        }

        /// <summary>구간·권역별로 묶고, 권역 안에서는 위협이 큰 등급부터 보여 준다.</summary>
        private void RebuildPlacementList()
        {
            var groups = new SortedDictionary<string, List<StoryMapPlacementPoint>>(System.StringComparer.Ordinal);
            foreach (StoryMapPlacementPoint point in _model.Placements)
            {
                if (!IsPlacementVisible(point))
                    continue;
                string key = point.Kind == StoryMapPlacementKind.Monster
                    ? $"{(point.HasTier ? point.Tier : 98):00}|{point.RegionId}"
                    : $"99|{point.CategoryLabel}";
                if (!groups.TryGetValue(key, out var list))
                    groups.Add(key, list = new List<StoryMapPlacementPoint>());
                list.Add(point);
            }

            foreach (var group in groups)
            {
                StoryMapPlacementPoint first = group.Value[0];
                _list.Add(MutedLabel(first.Kind != StoryMapPlacementKind.Monster
                    ? $"{StoryQuestMapPresentation.KindLabel(first)} · {group.Value.Count}"
                    : first.HasTier
                        ? $"{StoryQuestMapPresentation.TierLabel(first.Tier)} · {first.RegionName}({first.RegionId}) · 목표 Lv.{first.TargetLevelMin}–{first.TargetLevelMax} · {group.Value.Count}"
                        : $"권역 없음 · {group.Value.Count}"));
                group.Value.Sort((a, b) =>
                {
                    int order = StoryQuestMapPresentation.DrawOrder(b).CompareTo(StoryQuestMapPresentation.DrawOrder(a));
                    return order != 0 ? order : b.Level.CompareTo(a.Level);
                });
                foreach (StoryMapPlacementPoint point in group.Value)
                {
                    string sub = StoryQuestMapPresentation.KindLabel(point)
                                 + (point.IsOutsideTargetBand ? " · 목표 레벨 밖" : string.Empty)
                                 + (point.Kind == StoryMapPlacementKind.Monster && point.IsLevelFallback ? " · 레벨 미지정" : string.Empty)
                                 + (point.IsStoryEncounter ? " · 퀘스트 조우" : string.Empty);
                    _list.Add(BuildListRow(point, StoryQuestMapPresentation.PlacementTitle(point), sub, StoryQuestMapPresentation.ColorOf(point)));
                }
            }
        }

        private void AddListItem(
            SortedDictionary<int, List<(object, string, string, StoryMapMarkerLayer)>> groups,
            int segment, object source, string title, string sub, StoryMapMarkerLayer layer)
        {
            if (_hiddenLayers.Contains(layer) || (_segmentFilter != 0 && segment != _segmentFilter))
                return;
            if (!groups.TryGetValue(segment, out var list))
                groups.Add(segment, list = new List<(object, string, string, StoryMapMarkerLayer)>());
            list.Add((source, title, sub, layer));
        }

        private VisualElement BuildListRow(object source, string title, string sub, Color color)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.paddingLeft = 4f;
            row.style.paddingTop = 2f;
            row.style.paddingBottom = 2f;
            if (ReferenceEquals(source, _selected))
                row.style.backgroundColor = new Color(0.20f, 0.32f, 0.48f);

            var dot = new VisualElement();
            dot.style.width = 8f;
            dot.style.height = 8f;
            dot.style.marginTop = 5f;
            dot.style.marginRight = 6f;
            dot.style.backgroundColor = color;
            row.Add(dot);

            var text = new VisualElement();
            text.Add(new Label(title));
            text.Add(MutedLabel(sub));
            row.Add(text);
            row.RegisterCallback<ClickEvent>(_ => Select(source, focus: true));
            return row;
        }

        private void Select(object source, bool focus)
        {
            _selected = source;
            IReadOnlyList<Vector2> path = source is StoryMapQuestPoint point ? StoryQuestMapPresentation.PathOf(point) : null;
            _mapView.SetSelection(source, path, focus);
            RebuildDetail();
            RebuildList();
        }

        private void RebuildDetail()
        {
            if (_detail == null)
                return;

            _detail.Clear();
            switch (_selected)
            {
                case StoryMapQuestPoint point:
                    BuildQuestDetail(point);
                    break;
                case StoryMapBossPoint boss:
                    BuildBossDetail(boss);
                    break;
                case StoryMapPlacementPoint placement:
                    BuildPlacementDetail(placement);
                    break;
                default:
                    _detail.Add(MutedLabel("지도 표식이나 목록을 누르면 상태와 근거가 나옵니다."));
                    break;
            }
        }

        private void BuildQuestDetail(StoryMapQuestPoint point)
        {
            _detail.Add(BoldLabel(StoryQuestMapPresentation.QuestTitle(point)));
            _detail.Add(MutedLabel($"{StoryQuestMapPresentation.KindLabel(point)} · 구간 {StoryQuestMapPresentation.SegmentLabel(point.Segment)} · {point.QuestId}"));
            _detail.Add(WrappedLabel(point.IsImplemented
                ? $"퀘스트 데이터 있음 · 목표 지점 {point.Locations.Count}곳" + (point.UnresolvedLocationIds.Count > 0 ? $", 위치 없음 {point.UnresolvedLocationIds.Count}곳" : string.Empty)
                : "퀘스트 데이터 없음 · 지역 기준점에 표시"));

            if (point.Quest != null && !string.IsNullOrWhiteSpace(point.Quest.questDescription))
                _detail.Add(WrappedLabel(point.Quest.questDescription));

            if (point.Plan != null)
            {
                _detail.Add(MutedLabel($"설계: {StoryQuestMapPresentation.DesignLabel(point.Plan.design)} · 검증(수동 기록): {StoryQuestMapPresentation.VerificationLabel(point.Plan.verification)}"));
                if (!string.IsNullOrWhiteSpace(point.Plan.note))
                    _detail.Add(WrappedLabel(point.Plan.note));
            }

            foreach (StoryMapObjectiveLocation location in point.Locations)
            {
                Vector3 position = location.Position;
                var button = new Button(() => FrameInSceneView(position))
                {
                    text = $"{location.ObjectiveId} · {location.LocationId} ({position.x:0}/{position.z:0})",
                    tooltip = "Scene 뷰에서 이 지점을 봅니다.",
                };
                button.style.unityTextAlign = TextAnchor.MiddleLeft;
                _detail.Add(button);
            }

            foreach (string locationId in point.UnresolvedLocationIds)
                _detail.Add(MutedLabel($"위치 없음: {locationId}"));

            var actions = new VisualElement();
            actions.style.flexDirection = FlexDirection.Row;
            if (point.Quest != null)
                actions.Add(new Button(() => SelectAsset(point.Quest)) { text = "퀘스트 에셋" });
            if (point.Plan != null && !string.IsNullOrWhiteSpace(point.Plan.docPath))
                actions.Add(new Button(() => OpenDocument(point.Plan.docPath)) { text = "근거 문서" });
            _detail.Add(actions);
        }

        private void BuildBossDetail(StoryMapBossPoint boss)
        {
            _detail.Add(BoldLabel(StoryQuestMapPresentation.BossTitle(boss)));
            _detail.Add(MutedLabel($"{boss.ActorId} · 구간 {StoryQuestMapPresentation.SegmentLabel(boss.Segment)} · {boss.Position.x:0}/{boss.Position.z:0}"));
            _detail.Add(WrappedLabel(boss.IsQuestWired
                ? $"처치가 '{boss.WiredQuestId}' 진행으로 이어집니다."
                : "배치만 있고 처치를 세는 퀘스트 목표가 없습니다."));

            foreach (StoryMapPlanEntry entry in boss.PlannedBy)
            {
                float distance = Vector2.Distance(entry.anchorXZ, new Vector2(boss.Position.x, boss.Position.z));
                _detail.Add(MutedLabel($"계획: {entry.title} · 기준점과 {distance:0}m"));
            }

            Vector3 position = boss.Position;
            _detail.Add(new Button(() => FrameInSceneView(position)) { text = "Scene 뷰에서 보기" });
        }

        private void BuildPlacementDetail(StoryMapPlacementPoint point)
        {
            _detail.Add(BoldLabel(StoryQuestMapPresentation.PlacementTitle(point)));
            _detail.Add(MutedLabel($"{StoryQuestMapPresentation.KindLabel(point)} · {point.Source} · {point.Position.x:0}/{point.Position.z:0}"));
            _detail.Add(WrappedLabel(StoryQuestMapPresentation.RegionLine(point)));

            if (point.Kind == StoryMapPlacementKind.Monster)
            {
                string levelSource = point.IsLevelFallback ? "레벨 미지정: 권역 기본값 또는 정의 레벨로 대신 표시, 목표 판정 제외" : "배치 레코드 레벨";
                _detail.Add(MutedLabel($"{point.ActorId} · Lv.{point.Level} ({levelSource})" + (string.IsNullOrEmpty(point.CellId) ? string.Empty : $" · {point.CellId}")));
                if (point.IsOutsideTargetBand)
                {
                    var outside = WrappedLabel($"목표 레벨 Lv.{point.TargetLevelMin}–{point.TargetLevelMax} 밖입니다.");
                    outside.style.color = StoryQuestMapPresentation.OutsideBandColor;
                    _detail.Add(outside);
                }
                if (point.IsStoryEncounter)
                    _detail.Add(MutedLabel("처치 플래그·스토리 이벤트가 걸린 퀘스트 조우입니다."));
            }

            Vector3 position = point.Position;
            _detail.Add(new Button(() => FrameInSceneView(position)) { text = "Scene 뷰에서 보기" });
        }

        private void RebuildIssues()
        {
            _issues.Clear();
            if (_model.Issues.Count == 0)
            {
                _issues.Add(MutedLabel("없음"));
                return;
            }

            foreach (StoryMapIssue issue in _model.Issues)
            {
                var label = WrappedLabel(issue.Message);
                label.style.color = issue.Severity switch
                {
                    StoryMapIssueSeverity.Error => new Color(1f, 0.55f, 0.5f),
                    StoryMapIssueSeverity.Warning => new Color(1f, 0.82f, 0.45f),
                    _ => new Color(0.7f, 0.74f, 0.8f),
                };
                label.style.marginBottom = 3f;
                _issues.Add(label);
            }
        }

        private void RebuildPending()
        {
            _pending.Clear();
            if (_profile == null || _profile.pendingDecisions.Count == 0)
            {
                _pending.Add(MutedLabel("없음"));
                return;
            }

            foreach (string decision in _profile.pendingDecisions)
                _pending.Add(WrappedLabel($"· {decision}"));
        }

        private string SegmentTitle(int number)
        {
            foreach (StoryMapSegmentSummary summary in _model.Segments)
            {
                if (summary.Number == number)
                    return $"{StoryQuestMapPresentation.SegmentLabel(number)} {summary.Title}";
            }

            return StoryQuestMapPresentation.SegmentLabel(number);
        }

        // 갱신 뒤에는 객체가 새로 만들어지므로 같은 퀘스트 ID·배치 지점을 찾아 선택을 유지한다.
        private object FindEquivalent(object previous)
        {
            switch (previous)
            {
                case StoryMapQuestPoint point:
                    foreach (StoryMapQuestPoint candidate in _model.Quests)
                    {
                        if (candidate.QuestId == point.QuestId)
                            return candidate;
                    }
                    break;
                case StoryMapBossPoint boss:
                    foreach (StoryMapBossPoint candidate in _model.Bosses)
                    {
                        if (candidate.ActorId == boss.ActorId && candidate.CellId == boss.CellId)
                            return candidate;
                    }
                    break;
                case StoryMapPlacementPoint placement:
                    foreach (StoryMapPlacementPoint candidate in _model.Placements)
                    {
                        if (candidate.Key == placement.Key)
                            return candidate;
                    }
                    break;
            }

            return null;
        }

        private bool ContainsSource(object source)
            => (source is StoryMapQuestPoint point && _model.Quests.Contains(point))
               || (source is StoryMapBossPoint boss && _model.Bosses.Contains(boss))
               || (source is StoryMapPlacementPoint placement && _model.Placements.Contains(placement));

        private void ExportHtml()
        {
            if (_profile == null)
                return;

            // 월드 씬이 닫혀 있으면 구현 퀘스트의 목표 위치를 찾지 못해 공유 HTML에서 통째로 빠진다.
            if (!EditorApplication.isPlaying
                && !StoryQuestMapDataLoader.IsWorldSceneLoaded(_profile)
                && !EditorUtility.DisplayDialog(
                    "HTML 내보내기",
                    "월드 씬이 열려 있지 않아 씬에 놓인 목표 지점이 빠진 지도가 저장됩니다.\n[월드 씬 열기] 후 내보내는 것을 권장합니다.",
                    "그대로 저장",
                    "취소"))
                return;

            if (StoryQuestMapHtmlExporter.TryExport(_profile, _model, out string path, out string error))
            {
                ShowNotification(new GUIContent("HTML을 저장했습니다."));
                Debug.Log($"[스토리 진행 지도] HTML 저장: {path}");
            }
            else
            {
                EditorUtility.DisplayDialog("HTML 내보내기", error, "확인");
            }
        }

        private void OpenWorldScene()
        {
            if (_profile == null || string.IsNullOrWhiteSpace(_profile.worldScenePath) || EditorApplication.isPlaying)
                return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(_profile.worldScenePath) == null)
            {
                EditorUtility.DisplayDialog("월드 씬 열기", $"씬을 찾지 못했습니다.\n{_profile.worldScenePath}", "확인");
                return;
            }

            EditorSceneManager.OpenScene(_profile.worldScenePath, OpenSceneMode.Additive);
            RequestRefresh();
        }

        private static StoryQuestMapProfileSO LoadRememberedProfile()
        {
            string path = EditorPrefs.GetString(ProfilePrefsKey, string.Empty);
            var remembered = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<StoryQuestMapProfileSO>(path);
            if (remembered != null)
                return remembered;

            List<StoryQuestMapProfileSO> profiles = StoryQuestMapDataLoader.FindProfiles();
            return profiles.Count > 0 ? profiles[0] : null;
        }

        private static void FrameInSceneView(Vector3 position)
        {
            SceneView view = SceneView.lastActiveSceneView;
            if (view == null)
                return;
            view.LookAt(position, view.rotation, 40f);
            view.Focus();
        }

        private static void SelectAsset(UnityEngine.Object asset)
        {
            if (asset == null)
                return;
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        private static void OpenDocument(string projectRelativePath)
        {
            string fullPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", projectRelativePath));
            if (System.IO.File.Exists(fullPath))
                EditorUtility.OpenWithDefaultApp(fullPath);
            else
                EditorUtility.DisplayDialog("근거 문서", $"문서를 찾지 못했습니다.\n{projectRelativePath}", "확인");
        }

        private static Label SectionTitle(string text)
        {
            var label = new Label(text);
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.marginTop = 10f;
            label.style.marginBottom = 4f;
            label.style.marginLeft = 4f;
            return label;
        }

        private static Label BoldLabel(string text)
        {
            var label = WrappedLabel(text);
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.fontSize = 13f;
            return label;
        }

        private static Label WrappedLabel(string text)
        {
            var label = new Label(text);
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.marginLeft = 4f;
            label.style.marginRight = 4f;
            return label;
        }

        private static Label MutedLabel(string text)
        {
            var label = WrappedLabel(text);
            label.style.fontSize = 10f;
            label.style.color = new Color(0.62f, 0.67f, 0.73f);
            return label;
        }

        private static void SetBorder(VisualElement element, Color color, float width)
        {
            element.style.borderLeftWidth = width;
            element.style.borderRightWidth = width;
            element.style.borderTopWidth = width;
            element.style.borderBottomWidth = width;
            element.style.borderLeftColor = color;
            element.style.borderRightColor = color;
            element.style.borderTopColor = color;
            element.style.borderBottomColor = color;
            element.style.borderTopLeftRadius = 4f;
            element.style.borderTopRightRadius = 4f;
            element.style.borderBottomLeftRadius = 4f;
            element.style.borderBottomRightRadius = 4f;
        }
    }
}
