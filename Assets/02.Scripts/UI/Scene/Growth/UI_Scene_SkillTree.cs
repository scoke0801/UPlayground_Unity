using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;
using UPlayGround.Data.Sound;
using UPlayGround.Data.Stat;
using UPlayGround.Manager;
using UPlayGround.UI.HUD.Notification;

namespace UPlayGround.UI
{
    /// <summary>캐릭터별 고정 스킬 트리를 표시하는 전용 팝업.</summary>
    public sealed class UI_Scene_SkillTree : UI_PopupBase
    {
        public const string UIKey = "SkillTree";

        private static readonly Color Panel = new(0.055f, 0.075f, 0.105f, 0.98f);
        private static readonly Color Card = new(0.11f, 0.14f, 0.19f, 1f);
        private static readonly Color Acquired = new(0.25f, 0.70f, 0.48f, 1f);
        private static readonly Color Ink = new Color32(32, 35, 55, 255);
        private static readonly Color Cyan = new Color32(51, 220, 195, 255);
        private static readonly Color Gold = new(0.95f, 0.68f, 0.25f, 1f);
        private static readonly Color TextMuted = new(0.62f, 0.70f, 0.78f, 1f);
        private static readonly Vector2 NodeSize = new(144f, 128f);
        private enum Art { Paper, Night, Red, Ink, Stars, Circle, Rim, Hexagon, Diamond, Glow, Check, Lock, Basic }
        private Sprite Picture(Art art) => _growthArt != null && (int)art < _growthArt.Length
            ? _growthArt[(int)art] : null;
        private ScrollRect _scroll;
        private RectTransform _sheet;
        private Tween _follow;
        private float _zoom = 1f;
        private InputAction _zoomIn, _zoomOut;
        private TextMeshProUGUI _typeLabel;
        private Image _statCard;
        private TextMeshProUGUI _statBeforeLabel, _statAfterLabel, _statBefore, _statAfter, _statBase, _statName;
        private UICharacterPreviewRenderer _renderer;
        private readonly Dictionary<string, string> _returnPath = new();
        private readonly List<(UISkillTreeCurve line, Image stroke, string from)> _links = new();
        private Image _headingBrush, _pointStar;
        private CharacterSkillTreeSO _shown;
        private const float TopInset = 85f;

        [Header("시안 스타일")]
        [SerializeField] private Sprite[] _growthArt;
        [SerializeField] private Sprite _nodeFrameSprite;
        [SerializeField] private Sprite _actionButtonSprite;
        [SerializeField] private Sprite _fallbackNodeIcon;
        [SerializeField] private Material _flowMaterial;
        [SerializeField, Min(1f)] private float _pathWidth = 12f;
        [SerializeField, Range(0.1f, 0.8f)] private float _pathBend = 0.5f;
        [SerializeField, Range(8, 96)] private int _pathSegments = 40;

        private static readonly int FlowClockId = Shader.PropertyToID("_UnscaledTime");
        private Material _runtimeFlowMaterial;
        private Tween _flowClock;
        private UITabGroup _characterTabs;
        private Image _detailIcon;
        private Image _portrait;
        private CanvasGroup _graphInput;
        private RectTransform _content;
        private TextMeshProUGUI _ultimate;
        private TextMeshProUGUI _challengeTitle;
        private readonly TextMeshProUGUI[] _challenges = new TextMeshProUGUI[3];
        private readonly Image[] _challengeBars = new Image[3];
        private readonly Image[] _challengeTracks = new Image[3];
        private SkillPurchasePlan _purchase;
        private readonly Dictionary<CharacterActorType, string> _lastSelection = new();
        private string _pendingSkill;
        private bool _detailFocused;
        private bool InCombat => UISvc.Party?.ActiveCharacter?.IsInCombat == true;

        private RectTransform _tabRoot;
        private RectTransform _edgeRoot;
        private RectTransform _nodeRoot;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _points;
        private TextMeshProUGUI _detailName;
        private TextMeshProUGUI _detailState;
        private TextMeshProUGUI _detailEffects;
        private TextMeshProUGUI _preview;
        private TextMeshProUGUI _rankGauge;
        private Button _acquireButton;
        private Button _respecButton;
        private Button _closeButton;
        private readonly Button[] _loadout = new Button[PlayerSkillLayout.EquippedCount];

        private readonly List<Button> _tabs = new();
        private readonly List<CharacterActorType> _visibleCharacters = new();
        private readonly List<NodeView> _nodes = new();
        private CharacterActorType _targetType;
        private string _selectedNodeId;
        private bool _pausedByThisPopup;
        private bool _respecArmed;
        private bool _missingTreeReported;
        private Sequence _feedbackSequence;
        private Transform _feedbackTarget;

        protected override bool BlocksLowerInput => true;

        protected override void Awake()
        {
            BuildRuntimeView();
            _content = (RectTransform)_closeButton.transform.parent.parent;
            GameObject backdrop = NewUI("Backdrop", transform);
            backdrop.transform.SetAsFirstSibling();
            Stretch(backdrop);
            // 상위 동료 화면의 실제 공통 탭을 그대로 보이게 하되 모달 아래 클릭은 막는다.
            backdrop.AddComponent<Image>().color = Color.clear;
            _content.anchorMin = _content.anchorMax = _content.pivot = new Vector2(.5f, 0f);
            _content.anchoredPosition = Vector2.zero;
            OnRectTransformDimensionsChange();
            if (!_nodeRoot.TryGetComponent(out _graphInput))
                _graphInput = _nodeRoot.gameObject.AddComponent<CanvasGroup>();
            Transform window = _closeButton.transform.parent;
            _portrait = NewUI("Portrait", window).AddComponent<Image>();
            _portrait.preserveAspect = true;
            _portrait.raycastTarget = false;
            SetTopLeft(_portrait.transform, new Vector2(24f, -8f), new Vector2(64f, 64f));
            SetTopLeft(_title.transform, new Vector2(100f, -8f), new Vector2(204f, 64f));
            ConfigureSingleLineText(_title, 16f, 26f);
            _title.alignment = TextAlignmentOptions.MidlineLeft;
            _ultimate = MakeText(window, "Ultimate", string.Empty, 19f,
                new Vector2(310f, -10f), new Vector2(322f, 60f));
            _ultimate.color = Gold;
            _ultimate.alignment = TextAlignmentOptions.MidlineLeft;
            _ultimate.enableAutoSizing = true;
            _ultimate.fontSizeMin = 14f;
            _ultimate.fontSizeMax = 19f;
            ConfigureSingleLineText(_points, 17f, 25f);
            _preview.enableAutoSizing = true;
            _preview.fontSizeMin = 14f;
            _preview.fontSizeMax = 19f;
            ConfigureSingleLineText(_detailName, 18f, 30f);
            for (int i = 0; i < _loadout.Length; i++)
            {
                int index = i;
                Button button = MakeButton(_closeButton.transform.parent, "Skill" + i, string.Empty);
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2((i - 1.5f) * 152f, -15f);
                rect.sizeDelta = new Vector2(146f, 50f);
                var label = button.GetComponentInChildren<TextMeshProUGUI>();
                label.enableAutoSizing = true;
                label.fontSizeMin = 13f;
                label.fontSizeMax = 21f;
                button.onClick.AddListener(() => ChangeSlot(index));
                _loadout[i] = button;
            }
            PrepareBoard(window);
            _zoomIn = ZoomKey("<Keyboard>/equals", "<Gamepad>/rightStick/up", .1f);
            _zoomOut = ZoomKey("<Keyboard>/minus", "<Gamepad>/rightStick/down", -.1f);
            _characterTabs = _tabRoot.GetComponent<UITabGroup>() ?? _tabRoot.gameObject.AddComponent<UITabGroup>();
            ConfigureTabShortcuts(subTabs: _characterTabs);
            _layer = CanvasLayer.Popup;
            base.Awake();
        }

        private InputAction ZoomKey(string key, string pad, float amount)
        {
            var action = new InputAction(type: InputActionType.Button);
            action.AddBinding(key);
            action.AddBinding(pad);
            action.performed += _ => Zoom(amount);
            return action;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_content == null) return;
            Vector2 size = ((RectTransform)transform).rect.size;
            if (size.x <= 0f || size.y <= 0f) return;
            float scale = Mathf.Min(size.x / 1500f, size.y / 1080f);
            _content.localScale = Vector3.one * scale;
            _content.sizeDelta = new Vector2(size.x, size.y * .91f) / scale;
            ArrangeHeader();
        }

        // 좌우 여백이 좁을 때는 표제를 스크롤 영역 위 한 줄에 모은다.
        private void ArrangeHeader()
        {
            if (!_pointStar || !_scroll || !_scroll.viewport) return;
            float width = _content.rect.width - 620;
            bool compact = width * .5f < 314 + 320 * _zoom;
            bool strip = compact && _challengeTitle.gameObject.activeSelf;
            _scroll.viewport.offsetMax = new Vector2(-620, strip ? -182 : compact ? -112 : 0);
            SetTopLeft(_challengeTitle.transform, compact ? new Vector2(24, -109) : new Vector2(32, -309),
                new Vector2(compact ? 148 : 270, 48));
            float column = compact ? (width - 212) / 3 : 267;
            for (int i = 0; i < _challenges.Length; i++)
            {
                var pos = compact ? new Vector2(196 + i * column, -107) : new Vector2(32, -364 - i * 70);
                SetTopLeft(_challenges[i].transform, pos, new Vector2(column - 14, 44));
                SetTopLeft(_challengeTracks[i].transform, pos + Vector2.down * 46, new Vector2(column - 14, 5));
            }
            SetTopLeft(_headingBrush.transform, new Vector2(14, -14), new Vector2(compact ? 186 : 254, 76));
            SetTopLeft(_portrait.transform, compact ? new Vector2(207, -6) : new Vector2(24, -98),
                Vector2.one * (compact ? 94 : 104));
            SetTopLeft(_title.transform, compact ? new Vector2(308, -8) : new Vector2(136, -104),
                compact ? new Vector2(208, 46) : new Vector2(180, 72));
            SetTopLeft(_ultimate.transform, compact ? new Vector2(308, -54) : new Vector2(32, -212),
                compact ? new Vector2(210, 49) : new Vector2(202, 70));
            SetTopRight(_points.transform, new Vector2(-674, -22), new Vector2(240, 64));
            SetTopRight(_pointStar.transform, new Vector2(-655, -18), new Vector2(276, 72));
        }

        private void PrepareBoard(Transform window)
        {
            _content.GetComponent<Image>().color = Color.clear;
            Image background = window.GetComponent<Image>();
            background.sprite = Picture(Art.Paper);
            background.color = Color.white;
            window.Find("HeaderLine").gameObject.SetActive(false);
            // 초상화를 누르거나 서브 탭 단축키로 동료를 넘긴다. 본문에는 선택한 한 명만 표시한다.
            var shortcutGroup = _tabRoot.gameObject.AddComponent<CanvasGroup>();
            shortcutGroup.alpha = 0;
            shortcutGroup.blocksRaycasts = false;
            _portrait.raycastTarget = true;
            var cycle = _portrait.gameObject.AddComponent<Button>();
            cycle.targetGraphic = _portrait;
            cycle.navigation = new Navigation { mode = Navigation.Mode.None };
            cycle.onClick.AddListener(() => _characterTabs.SelectRelative(1));
            RectTransform graph = (RectTransform)window.Find("Graph");
            SetStretchRect(graph, new Vector2(0, 58), new Vector2(-620, 0));
            graph.GetComponent<Image>().color = Color.clear;
            if (graph.TryGetComponent<Outline>(out var outline)) outline.enabled = false;
            _scroll = graph.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 45;
            _scroll.viewport = graph;
            _sheet = (RectTransform)NewUI("Path", graph).transform;
            _sheet.anchorMin = Vector2.up;
            _sheet.anchorMax = Vector2.one;
            _sheet.pivot = new Vector2(.5f, 1);
            _sheet.anchoredPosition = _sheet.sizeDelta = Vector2.zero;
            _scroll.content = _sheet;
            _edgeRoot.SetParent(_sheet, false);
            _nodeRoot.SetParent(_sheet, false);
            Stretch(_edgeRoot.gameObject);
            Stretch(_nodeRoot.gameObject);
            Image track = PictureOn(graph, "Track", Art.Circle, new Color(0, 0, .15f, .12f));
            SetRightStretchRect(track.transform, new Vector2(-34f, 36), new Vector2(-22f, -36));
            track.sprite = null;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            var handle = PictureOn(track.transform, "Handle", Art.Circle, Ink);
            handle.sprite = null;
            Stretch(handle.gameObject);
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            track.raycastTarget = handle.raycastTarget = true;
            _scroll.verticalScrollbar = bar;

            _headingBrush = PictureOn(window, "Brush", Art.Ink, Color.white);
            var label = MakeText(window, "Heading", "성장", 34, new Vector2(67, -20), new Vector2(160, 60));
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.raycastTarget = false;
            _portrait.transform.SetAsLastSibling();
            _title.transform.SetAsLastSibling();
            _title.color = Ink;
            _title.raycastTarget = false;
            ConfigureSingleLineText(_title, 19, 32);
            _title.fontStyle = FontStyles.Bold;
            _ultimate.color = Ink;
            _ultimate.raycastTarget = false;
            _points.transform.SetAsLastSibling();
            _points.raycastTarget = false;
            _points.fontStyle = FontStyles.Bold;
            ConfigureSingleLineText(_points, 21, 31);
            _challengeTitle = MakeText(window, "BattleGoals", "", 23, Vector2.zero, Vector2.one);
            _challengeTitle.color = Ink;
            _challengeTitle.fontStyle = FontStyles.Bold;
            _challengeTitle.raycastTarget = false;
            _challengeTitle.alignment = TextAlignmentOptions.MidlineLeft;
            ConfigureSingleLineText(_challengeTitle, 15, 23);
            for (int i = 0; i < _challenges.Length; i++)
            {
                var text = _challenges[i] = MakeText(window, "Challenge" + i, "", 21, Vector2.zero, Vector2.one);
                text.alignment = TextAlignmentOptions.MidlineLeft;
                text.raycastTarget = false;
                ConfigureSingleLineText(text, 14, 21);
                var meter = _challengeTracks[i] = PictureOn(window, "Progress" + i, Art.Ink, new Color32(38, 45, 69, 50));
                var fill = _challengeBars[i] = PictureOn(meter.transform, "Fill", Art.Ink, new Color32(16, 138, 114, 255));
                Stretch(fill.gameObject);
                meter.raycastTarget = fill.raycastTarget = false;
            }
            _pointStar = PictureOn(window, "Star", Art.Stars, Color.white);
            ArrangeHeader();
            var detail = window.Find("Detail");
            SetRightStretchRect(detail, new Vector2(-620, 58), Vector2.zero);
            ConsoleMenuFrame.ApplyDetail(detail.GetComponent<Image>(), Picture(Art.Night));
            _typeLabel = MakeText(detail, "Type", "", 27, new Vector2(38, -18), new Vector2(540, 46));
            _typeLabel.color = Gold;
            SetTopLeft(_detailIcon.transform, new Vector2(38, -65), new Vector2(102, 102));
            SetTopLeft(_detailName.transform, new Vector2(160, -64), new Vector2(424, 102));
            _detailName.alignment = TextAlignmentOptions.MidlineLeft;
            ConfigureSingleLineText(_detailName, 22, 44);
            var art = PictureOn(detail, "Stage", Art.Paper, new Color(.77f, .86f, 1));
            SetTopLeft(art.transform, new Vector2(28, -175), new Vector2(564, 306));
            var screen = NewUI("Motion", art.transform).AddComponent<RawImage>();
            Stretch(screen.gameObject);
            screen.enabled = false;
            CreateStatCard(detail);
            _renderer = screen.gameObject.AddComponent<UICharacterPreviewRenderer>();
            _renderer.Initialize(screen);
            _renderer.PreviewLoadFailed += () => art.gameObject.SetActive(false);
            SetTopLeft(_detailEffects.transform, new Vector2(40, -490), new Vector2(540, 86));
            _detailEffects.alignment = TextAlignmentOptions.MidlineLeft;
            _detailEffects.color = Color.white;
            Fit(_detailEffects, 25);
            var divider = PictureOn(detail, "Line", Art.Ink, Gold);
            SetTopLeft(divider.transform, new Vector2(28, -582), new Vector2(564, 4));
            SetTopLeft(_detailState.transform, new Vector2(40, -595), new Vector2(540, 85));
            Fit(_detailState, 26);
            SetStretchRect(_preview.transform, new Vector2(40, 152), new Vector2(-40, -683));
            Fit(_preview, 22);
            _rankGauge.gameObject.SetActive(false);
            SetBottomLeft(_acquireButton.transform, new Vector2(78, 38), new Vector2(464, 96));
            Dress(_acquireButton, Art.Red, 30);
            var footer = NewUI("Footer", window).AddComponent<Image>();
            footer.color = Ink;
            footer.rectTransform.anchorMin = Vector2.zero;
            footer.rectTransform.anchorMax = Vector2.right;
            footer.rectTransform.pivot = new Vector2(.5f, 0);
            footer.rectTransform.anchoredPosition = Vector2.zero;
            footer.rectTransform.sizeDelta = new Vector2(0, 58);
            var hint = MakeText(footer.transform, "Controls",
                "방향키 / 십자키  이동     + - / 오른쪽 스틱  확대·축소     LB / RB  동료 변경     확인  상세", 21,
                new Vector2(28, 0), new Vector2(960, 58));
            hint.alignment = TextAlignmentOptions.MidlineLeft;
            _respecButton.transform.SetParent(window, false);
            _respecButton.transform.SetAsLastSibling();
            _closeButton.transform.SetAsLastSibling();
            SetBottomRight(_respecButton.transform, -201, 280);
            SetBottomRight(_closeButton.transform, -22, 163);
            Dress(_respecButton, Art.Ink, 21);
            Dress(_closeButton, Art.Ink, 21);
            for (int i = 0; i < _loadout.Length; i++)
            {
                SetTopLeft(_loadout[i].transform, new Vector2(35, -334 - i * 92), new Vector2(266, 80));
                Dress(_loadout[i], Art.Ink, 21);
            }
        }

        private void CreateStatCard(Transform detail)
        {
            _statCard = PictureOn(detail, "Attribute", Art.Paper, new Color32(255, 250, 236, 255));
            SetTopLeft(_statCard.transform, new Vector2(32, -182), new Vector2(556, 322));
            var frame = _statCard.gameObject.AddComponent<Outline>();
            frame.effectColor = new Color32(224, 179, 108, 227);
            frame.effectDistance = new Vector2(2, -2);
            var paper = _statCard.transform;
            var brush = PictureOn(paper, "AttributeBrush", Art.Ink, Color.white);
            SetTopLeft(brush.transform, new Vector2(111, -14), new Vector2(334, 68));
            _statName = Label("AttributeName", 138, 17, 280, 60, 28, new Color32(255, 222, 144, 255));
            var jade = new Color32(5, 113, 94, 255);
            _statBeforeLabel = Label("From", 23, 95, 210, 39, 24, Ink);
            _statAfterLabel = Label("To", 323, 95, 210, 39, 24, jade);
            _statBefore = Label("Before", 23, 132, 210, 86, 52, Ink);
            _statAfter = Label("After", 323, 132, 210, 86, 59, jade);
            _statBefore.fontStyle = _statAfter.fontStyle = FontStyles.Bold;
            var glint = PictureOn(paper, "Gold", Art.Stars, Color.white);
            SetTopLeft(glint.transform, new Vector2(316, -128), new Vector2(224, 96));
            Label("Direction", 238, 127, 80, 88, 48, new Color32(163, 104, 40, 255)).text = "→";
            _statBase = Label("BaseAtLevel", 32, 221, 492, 49, 22, Ink);
            _statCard.gameObject.SetActive(false);

            TextMeshProUGUI Label(string name, float x, float y, float width, float height, float size, Color color)
            {
                var label = MakeText(paper, name, "", size, new Vector2(x, -y), new Vector2(width, height));
                label.raycastTarget = false;
                label.alignment = TextAlignmentOptions.Midline;
                label.color = color;
                ConfigureSingleLineText(label, 18, size);
                return label;
            }
        }

        private static void SetBottomRight(Transform target, float x, float width)
        {
            var rect = (RectTransform)target;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.right;
            rect.anchoredPosition = new Vector2(x, 2);
            rect.sizeDelta = new Vector2(width, 54);
        }

        private static void Fit(TextMeshProUGUI text, float size)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = 16;
            text.fontSizeMax = size;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }

        private void Dress(Button button, Art sprite, float size)
        {
            button.image.sprite = Picture(sprite);
            button.image.type = Image.Type.Simple;
            button.image.color = Color.white;
            ConsoleMenuFrame.ApplyButtonTint(button);
            if (button.TryGetComponent<Outline>(out var outline)) outline.enabled = false;
            Fit(button.GetComponentInChildren<TextMeshProUGUI>(), size);
        }

        private Image PictureOn(Transform parent, string name, Art art, Color color)
        {
            var image = NewUI(name, parent).AddComponent<Image>();
            image.sprite = Picture(art);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void Zoom(float amount)
        {
            if (!IsVisible || _pendingSkill != null || _respecArmed) return;
            _zoom = Mathf.Clamp(_zoom + amount, .7f, 1.3f);
            _sheet.localScale = Vector3.one * _zoom;
            ArrangeHeader();
            Follow(FindSelectedNodeButton(), true);
        }

        private void Follow(Button button, bool immediate = false)
        {
            _follow?.Kill();
            if (!button || !_sheet) return;
            _scroll.StopMovement();
            float height = _scroll.viewport.rect.height;
            float y = (_sheet.rect.height * .5f - ((RectTransform)button.transform).anchoredPosition.y) * _zoom;
            float current = _sheet.anchoredPosition.y;
            float margin = Mathf.Min(height * .4f, 170f * _zoom);
            if (!immediate && y - current > margin && y - current < height - margin) return;
            float target = Mathf.Clamp(y - height * .5f, 0, Mathf.Max(0, _sheet.rect.height * _zoom - height));
            if (immediate) _sheet.anchoredPosition = new Vector2(0, target);
            else _follow = DOTween.To(() => _sheet.anchoredPosition.y, v => _sheet.anchoredPosition = new Vector2(0, v),
                target, .18f).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        /// <summary>편성을 바꾸지 않고 선택한 인물의 마지막 성장 위치를 연다.</summary>
        public void Configure(CharacterActorType type)
        {
            _targetType = type;
            ClearChoice();
            if (IsVisible)
                RebuildAll();
        }

        protected override void OnInit()
        {
            _characterTabs.SelectionChanged += SelectCharacterTab;
            AddSelectionHandler(_acquireButton.gameObject, () => _detailFocused = true);
            AddSelectionHandler(_respecButton.gameObject, () => _detailFocused = true);
            _closeButton.onClick.AddListener(CloseOrCancel);
            _acquireButton.onClick.AddListener(TakeSelectedNode);
            _respecButton.onClick.AddListener(Respec);
        }

        protected override void OnDispose()
        {
            _follow?.Kill();
            _zoomIn?.Dispose();
            _zoomOut?.Dispose();
            StopFlow();
            if (_runtimeFlowMaterial != null) Destroy(_runtimeFlowMaterial);
            if (_characterTabs != null) _characterTabs.SelectionChanged -= SelectCharacterTab;
            KillFeedbackTween();
            if (_closeButton != null) _closeButton.onClick.RemoveListener(CloseOrCancel);
            if (_acquireButton != null) _acquireButton.onClick.RemoveListener(TakeSelectedNode);
            if (_respecButton != null) _respecButton.onClick.RemoveListener(Respec);
            base.OnDispose();
        }

        protected override void OnShow()
        {
            base.OnShow();
            _zoomIn.Enable();
            _zoomOut.Enable();
            StartFlow();
            if (Svc.GameTime != null && !Svc.GameTime.IsPaused)
            {
                Svc.GameTime.SetPause(true);
                _pausedByThisPopup = true;
            }
            if (_targetType == CharacterActorType.None)
                _targetType = UISvc.Party?.ActiveCharacterType ?? CharacterActorType.None;
            if (UISvc.Party != null)
                UISvc.Party.OnSkillProgressChanged += OnProgressChanged;
            RebuildAll();
        }

        protected override void OnHide()
        {
            _zoomIn.Disable();
            _zoomOut.Disable();
            _follow?.Kill();
            _renderer.HidePreview();
            StopFlow();
            KillFeedbackTween();
            if (UISvc.Party != null)
                UISvc.Party.OnSkillProgressChanged -= OnProgressChanged;
            if (_pausedByThisPopup)
            {
                Svc.GameTime?.SetPause(false);
                _pausedByThisPopup = false;
            }
            ClearChoice();
            _targetType = CharacterActorType.None;
            _selectedNodeId = null;
            base.OnHide();
        }

        private void OnProgressChanged(CharacterActorType type)
        {
            if (type != _targetType) return;
            ClearChoice();
            RefreshProgress();
            RefreshDetail();
            RefreshLoadout();
            ConfigureSpatialNavigation();
        }

        private void RebuildAll()
        {
            KillFeedbackTween();
            RebuildTabs();
            _lastSelection.TryGetValue(_targetType, out _selectedNodeId);
            RebuildGraph();
            RefreshDetail();
            RefreshLoadout();
            ConfigureSpatialNavigation();
        }

        private void RefreshLoadout()
        {
            string pendingName = _pendingSkill == null ? null : UISvc.Party.GetPoolSkillName(_targetType, _pendingSkill);
            for (int i = 0; i < _loadout.Length; i++)
            {
                string skill = UISvc.Party?.GetEquippedSkillName(_targetType, i);
                _loadout[i].gameObject.SetActive(pendingName != null && skill != null);
                _loadout[i].interactable = !InCombat && !_respecArmed;
                if (pendingName != null) _loadout[i].transform.SetAsLastSibling();
                bool same = pendingName != null && UISvc.Party.GetEquippedSkillId(_targetType, i) == _pendingSkill;
                SetButtonLabel(_loadout[i], same ? $"{i + 1}  {skill}\n해제" : pendingName == null ? $"{i + 1}  {skill}" : $"{i + 1}  {skill}\n→ {pendingName}");
            }
        }

        private void RebuildTabs()
        {
            ClearChildren(_tabRoot);
            _tabs.Clear();
            _visibleCharacters.Clear();
            IReadOnlyList<CharacterActorType> roster = UISvc.Party?.Roster;
            if (roster == null) return;
            for (int i = 0; i < roster.Count; i++)
                if (UISvc.Party.GetSkillTree(roster[i]) != null)
                    _visibleCharacters.Add(roster[i]);
            if (!_visibleCharacters.Contains(_targetType))
            {
                _targetType = _visibleCharacters.Count > 0 ? _visibleCharacters[0] : CharacterActorType.None;
                _selectedNodeId = null;
            }
            var shortcutTabs = new List<UITabButton>(_visibleCharacters.Count);
            int selectedIndex = 0;
            for (int i = 0; i < _visibleCharacters.Count; i++)
            {
                CharacterActorType type = _visibleCharacters[i];
                int points = UISvc.Party.GetAvailableSkillPoints(type);
                Button tab = MakeCharacterTab(type, points);
                shortcutTabs.Add(tab.gameObject.AddComponent<UITabButton>());
                if (type == _targetType) selectedIndex = i;
                CharacterActorType captured = type;
                tab.onClick.AddListener(() =>
                {
                    Svc.Sound?.PlayUi(GameSoundKey.UiClick);
                    SelectCharacter(captured);
                });
                bool selected = type == _targetType;
                tab.image.color = selected
                    ? new Color(0.10f, 0.28f, 0.42f, 1f)
                    : new Color(0.055f, 0.075f, 0.10f, 0.96f);
                Outline outline = tab.GetComponent<Outline>();
                if (outline != null) outline.enabled = selected;
                _tabs.Add(tab);
            }
            foreach (Button tab in _tabs) tab.navigation = new Navigation { mode = Navigation.Mode.None };
            _characterTabs.SetTabs(shortcutTabs);
            _characterTabs.Select(selectedIndex, notify: false);
        }

        private void SelectCharacterTab(int index)
        {
            if (index >= 0 && index < _visibleCharacters.Count)
                SelectCharacter(_visibleCharacters[index]);
        }

        private void StartFlow()
        {
            StopFlow();
            if (_runtimeFlowMaterial == null && _flowMaterial != null)
                _runtimeFlowMaterial = new Material(_flowMaterial);
            if (_runtimeFlowMaterial == null) return;
            _runtimeFlowMaterial.SetFloat(FlowClockId, Time.unscaledTime);
            // 한 화면의 모든 곡선이 머티리얼 하나와 정지에 독립적인 시계를 공유한다.
            _flowClock = DOTween.To(() => 0f,
                    _ => _runtimeFlowMaterial.SetFloat(FlowClockId, Time.unscaledTime), 1f, 1f)
                .SetLoops(-1).SetUpdate(true);
        }

        private void StopFlow()
        {
            _flowClock?.Kill();
            _flowClock = null;
        }

        private Button MakeCharacterTab(CharacterActorType type, int points)
        {
            GameObject go = NewUI($"Character_{type}", _tabRoot);
            Image background = go.AddComponent<Image>();
            background.color = Card;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = background;
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = Cyan;
            outline.effectDistance = new Vector2(2f, -2f);
            outline.enabled = false;
            LayoutElement layout = go.AddComponent<LayoutElement>();
            layout.preferredHeight = 70f;
            layout.minHeight = 66f;

            Sprite portrait = UISvc.Party?.PartyMemberDataSO?.GetHeadSprite(type);
            GameObject portraitObject = NewUI("Portrait", go.transform);
            SetTopLeft(portraitObject.transform, new Vector2(6f, -4f), new Vector2(60f, 60f));
            Image portraitImage = portraitObject.AddComponent<Image>();
            portraitImage.sprite = portrait;
            portraitImage.preserveAspect = true;
            portraitImage.color = portrait != null ? Color.white : new Color(0.18f, 0.22f, 0.28f, 1f);
            portraitImage.raycastTarget = false;

            string displayName = UISvc.Party?.PartyMemberDataSO?.GetName(type);
            if (string.IsNullOrWhiteSpace(displayName)) displayName = type.ToString();
            TextMeshProUGUI name = MakeText(go.transform, "Name", displayName, 22f,
                new Vector2(72f, -5f), new Vector2(104f, 32f));
            ConfigureSingleLineText(name, 15f, 22f);
            name.fontStyle = FontStyles.Bold;
            TextMeshProUGUI level = MakeText(go.transform, "Level", $"Lv. {UISvc.Party?.GetLevel(type) ?? 0}", 16f,
                new Vector2(178f, -10f), new Vector2(74f, 24f));
            level.color = TextMuted;

            TextMeshProUGUI pointBadge = MakeText(go.transform, "Points", $"성장 포인트 {points}", 16f,
                new Vector2(72f, -36f), new Vector2(164f, 24f));
            ConfigureSingleLineText(pointBadge, 14f, 16f);
            pointBadge.color = points > 0 ? Cyan : TextMuted;
            return button;
        }

        private void SelectCharacter(CharacterActorType type)
        {
            Configure(type);
            if (IsVisible) FindSelectedNodeButton()?.Select();
        }

        private void RebuildGraph()
        {
            CharacterSkillTreeSO tree = UISvc.Party?.GetSkillTree(_targetType);
            _portrait.sprite = UISvc.Party?.PartyMemberDataSO?.GetHeadSprite(_targetType);
            _portrait.enabled = _portrait.sprite != null;
            if (_shown != tree)
            {
                _shown = tree;
                ClearChildren(_edgeRoot);
                ClearChildren(_nodeRoot);
                _links.Clear();
                _nodes.Clear();
                _returnPath.Clear();
                _ultimate.text = string.Empty;
                if (tree?.nodes == null || tree.nodes.Count == 0) return;
                float height = 0;
                var definition = UISvc.Party.GetCharacterDefinition(_targetType);
                var ultimate = definition?.abilitySet?.GetPlayerAbility(PlayerSkillSlot.Ultimate);
                var starting = new List<SkillNodeDefinition>();
                foreach (var node in tree.nodes)
                {
                    if (node.IsGrantedByDefault)
                    {
                        if (ultimate != null && node.effects[0] is AbilityUnlockEffect basic &&
                            basic.abilityId == ultimate.abilityId)
                            _ultimate.text = $"오의   {node.displayNameKey}\n처음부터 사용 가능";
                        else if (definition?.guardRules != null && FindLoadoutSkill(node) != null)
                            starting.Add(node);
                        continue;
                    }
                    height = Mathf.Max(height, node.layoutPosition.y);
                }
                _sheet.sizeDelta = new Vector2(0, height + TopInset * 2);
                Vector2 top = Vector2.up * (height * .5f);
                var basicIcon = PictureOn(_nodeRoot, "Basic", Art.Circle, new Color(.83f, .86f, .93f));
                basicIcon.rectTransform.sizeDelta = Vector2.one * 110;
                basicIcon.rectTransform.anchoredPosition = top;
                var rim = basicIcon.gameObject.AddComponent<Outline>();
                rim.effectColor = Ink;
                rim.effectDistance = new Vector2(2,-2);
                var basicSkill = PictureOn(basicIcon.transform, "Icon", Art.Basic, Color.white);
                basicSkill.rectTransform.sizeDelta = Vector2.one * 100;
                foreach (var node in tree.nodes)
                {
                    if (node.IsGrantedByDefault) continue;
                    Vector2 position = top + new Vector2(node.layoutPosition.x, -node.layoutPosition.y);
                    if (node.requiredNodeIds == null || node.requiredNodeIds.Count == 0)
                        MakeEdge(top, position, null);
                    else foreach (string id in node.requiredNodeIds)
                    {
                        var parent = tree.FindNode(id);
                        if (parent == null) continue;
                        Vector2 from = parent.IsGrantedByDefault ? top :
                            top + new Vector2(parent.layoutPosition.x, -parent.layoutPosition.y);
                        MakeEdge(from, position, parent.IsGrantedByDefault ? null : id);
                    }
                    AddNode(node, position);
                }
                // 공격의 뿌리 양옆에서 처음 배운 기술도 다시 선택할 수 있다.
                for (int i = 0; i < starting.Count; i++)
                {
                    float offset = (i % 2 == 0 ? -1 : 1) * (1 + i / 2) * 192f;
                    AddNode(starting[i], top + Vector2.right * offset);
                }

                void AddNode(SkillNodeDefinition node, Vector2 position)
                {
                    Button button = MakeNodeButton(node, position);
                    _nodes.Add(new NodeView(node, button, position, button.targetGraphic.GetComponent<Outline>()));
                }
            }
            if (!FindSelectedNodeButton() && _nodes.Count > 0)
                _selectedNodeId = _nodes[0].Definition.NormalizedId;
            RefreshProgress();
            Follow(FindSelectedNodeButton(), true);
        }

        private static bool IsTrait(SkillNodeDefinition node) => node.effects?.Exists(effect => effect is GrowthTraitEffect) == true;

        private Button MakeNodeButton(SkillNodeDefinition node, Vector2 position)
        {
            GameObject go = NewUI($"Node_{node.NormalizedId}", _nodeRoot);
            Button button = go.AddComponent<Button>();
            RectTransform rect = (RectTransform)button.transform;
            rect.sizeDelta = NodeSize;
            rect.anchoredPosition = position;
            var brush = PictureOn(rect, "Brush", Art.Red, Color.white);
            brush.rectTransform.sizeDelta = new Vector2(180, 140);
            brush.rectTransform.localRotation = Quaternion.Euler(0, 0, 32);
            var stars = PictureOn(brush.transform, "Spark", Art.Stars, Color.white);
            Stretch(stars.gameObject);
            bool trait = IsTrait(node);
            bool upgrade = node.effects?.Exists(e => e is AbilityScalarEffect) == true;
            bool action = GrantsNewAction(node) || upgrade;
            Art shape = trait ? Art.Hexagon : action ? Art.Diamond : Art.Circle;
            float size = trait ? 134 : action ? 108 : 112;
            var frame = PictureOn(rect, "Frame", shape, Color.white);
            frame.raycastTarget = true;
            frame.rectTransform.sizeDelta = Vector2.one * size;
            button.targetGraphic = frame;
            var selection = frame.gameObject.AddComponent<Outline>();
            selection.effectColor = Gold;
            selection.effectDistance = new Vector2(5, -5);
            var border = PictureOn(frame.transform, "Border", shape,
                trait ? new Color(.42f, .25f, .67f) : new Color(.34f, .38f, .53f));
            border.rectTransform.sizeDelta = Vector2.one * (size - 4);
            var inner = PictureOn(frame.transform, "Silver", shape, new Color(.91f, .93f, .99f));
            inner.rectTransform.sizeDelta = Vector2.one * (size - 12);
            var icon = PictureOn(frame.transform, "Icon", Art.Basic, Color.white);
            icon.sprite = node.icon ? node.icon : _fallbackNodeIcon;
            icon.preserveAspect = true;
            icon.rectTransform.sizeDelta = Vector2.one * (action ? 112 : trait ? 106 : 100);
            if (action)
            {
                // 원화의 잘린 모서리를 피하고 아이콘은 글자와 같은 방향으로 둔다.
                frame.sprite = border.sprite = inner.sprite = null;
                frame.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                icon.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
                inner.color = node.icon && node.icon.texture != Picture(Art.Basic)?.texture
                    ? new Color32(45, 58, 86, 255) : new Color32(233, 237, 252, 255);
            }
            var badge = PictureOn(rect, "Badge", Art.Circle, Color.white);
            badge.rectTransform.sizeDelta = Vector2.one * 43;
            badge.rectTransform.anchoredPosition = new Vector2(41, -40);
            var symbol = PictureOn(badge.transform, "Symbol", Art.Check, Color.white);
            symbol.preserveAspect = true;
            symbol.rectTransform.sizeDelta = Vector2.one * 30;
            if (upgrade)
            {
                var mark = MakeText(go.transform, "Upgrade", "+", 36, new Vector2(96, 6), new Vector2(48, 48));
                mark.fontStyle = FontStyles.Bold;
                mark.color = Ink;
                mark.raycastTarget = false;
            }
            string captured = node.NormalizedId;
            AddSelectionHandler(go, () => SelectNode(captured, button));
            EventTrigger trigger = go.GetComponent<EventTrigger>();
            void Relay(EventTriggerType type, Action<PointerEventData> handler)
            {
                var entry = new EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(data =>
                {
                    _follow?.Kill();
                    handler((PointerEventData)data);
                });
                trigger.triggers.Add(entry);
            }
            Relay(EventTriggerType.Scroll, _scroll.OnScroll);
            Relay(EventTriggerType.InitializePotentialDrag, _scroll.OnInitializePotentialDrag);
            Relay(EventTriggerType.BeginDrag, _scroll.OnBeginDrag);
            Relay(EventTriggerType.Drag, data => { data.eligibleForClick = false; _scroll.OnDrag(data); });
            Relay(EventTriggerType.EndDrag, _scroll.OnEndDrag);
            button.onClick.AddListener(() =>
            {
                Svc.Sound?.PlayUi(GameSoundKey.UiClick);
                SelectNode(captured, button);
                _detailFocused = true;
                UIFocusNavigation.FirstNavigable(_acquireButton, _respecButton, _closeButton)?.Select();
            });
            return button;
        }

        private void RefreshChallenges()
        {
            int reward = 0, completed = 0, visible = 0;
            for (int i = 0; i < _challenges.Length; i++)
            {
                var challenge = UISvc.Party.GetGrowthChallenge(_targetType, i);
                bool show = _pendingSkill == null && challenge.Goal > 0;
                var text = _challenges[i];
                text.gameObject.SetActive(show);
                _challengeTracks[i].gameObject.SetActive(show);
                if (!show) continue;
                visible++;
                if (challenge.Complete) completed++;
                reward = challenge.Points;
                text.color = challenge.Complete ? new Color32(12, 116, 96, 255) : Ink;
                string count = challenge.Complete ? "달성" : $"{challenge.Count}/{challenge.Goal}";
                text.text = $"{challenge.Action}   <b>{count}</b>";
                _challengeBars[i].rectTransform.anchorMax = new Vector2((float)challenge.Count / challenge.Goal, 1);
            }
            _challengeTitle.gameObject.SetActive(visible > 0);
            _challengeTitle.text = completed == visible ? "전투 도전 완료" : reward > 0
                ? $"전투 도전   <color=#A93529>각 +{reward}점</color>" : "전투 도전";
            ArrangeHeader();
        }

        private void RefreshProgress()
        {
            _title.text = $"{UISvc.Party?.PartyMemberDataSO?.GetName(_targetType)}   Lv. {UISvc.Party?.GetLevel(_targetType)}";
            RefreshChallenges();
            _points.text = $"성장 포인트   {UISvc.Party?.GetAvailableSkillPoints(_targetType) ?? 0}";
            _points.color = Ink;
            foreach (var link in _links)
            {
                bool active = link.from == null || UISvc.Party.GetSkillNodeRank(_targetType, link.from) > 0;
                link.line.enabled = active && _runtimeFlowMaterial != null;
                link.line.SetActivePath(active);
                link.stroke.color = active ? new Color32(45, 154, 122, 255) : new Color32(93, 103, 138, 242);
                link.line.color = Color.white;
            }
            foreach (var view in _nodes)
            {
                string id = view.Definition.NormalizedId;
                bool acquired = view.Definition.IsGrantedByDefault || UISvc.Party.GetSkillNodeRank(_targetType, id) > 0;
                bool available = UISvc.Party.CanTakeSkillNode(_targetType, id, out var reason);
                bool needPoints = reason == SkillNodeBlockReason.InsufficientPoints;
                bool equipped = acquired && IsTrait(view.Definition) && UISvc.Party.IsTraitEquipped(_targetType, id);
                view.Button.image.color = equipped ? Gold : acquired ? Acquired : available ? Cyan : Ink;
                view.Button.transform.Find("Frame/Icon").GetComponent<Image>().color =
                    acquired || available || needPoints ? Color.white : new Color(.7f, .73f, .84f);
                var badge = view.Button.transform.Find("Badge").GetComponent<Image>();
                badge.gameObject.SetActive(acquired || !available);
                badge.color = equipped ? Gold : acquired ? new Color(.03f, .31f, .21f) : Ink;
                badge.transform.GetChild(0).GetComponent<Image>().sprite =
                    Picture(equipped || (!acquired && needPoints) ? Art.Stars : acquired ? Art.Check : Art.Lock);
            }
        }

        private static void ConfigureSingleLineText(
            TextMeshProUGUI text,
            float minimumSize,
            float maximumSize)
        {
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
            text.enableAutoSizing = true;
            text.fontSizeMin = minimumSize;
            text.fontSizeMax = maximumSize;
            text.extraPadding = true;
        }

        private void SelectNode(string nodeId, Button button)
        {
            _detailFocused = false;
            if (!_respecArmed && _pendingSkill == null && string.Equals(_selectedNodeId, nodeId, StringComparison.Ordinal))
            {
                Follow(button);
                return;
            }

            if (_shown?.FindNode(nodeId)?.requiredNodeIds?.Contains(_selectedNodeId) == true)
                _returnPath[nodeId] = _selectedNodeId;
            _selectedNodeId = nodeId;
            Follow(button);
            _lastSelection[_targetType] = nodeId;
            ClearChoice();
            RefreshLoadout();
            RefreshDetail();
            ConfigureSpatialNavigation();
            PlayFeedback(button.targetGraphic?.transform, includePoints: false);
        }

        private static void AddSelectionHandler(GameObject target, Action onSelected)
        {
            EventTrigger trigger = target.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.Select };
            entry.callback.AddListener(_ => onSelected());
            trigger.triggers.Add(entry);
        }

        private void RefreshNodeSelection()
        {
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i].SelectionOutline != null)
                {
                    bool selected = _nodes[i].Definition.NormalizedId == _selectedNodeId;
                    bool onPath = false;
                    if (!selected && _purchase != null)
                        for (int j = 0; j < _purchase.Steps.Count; j++)
                            if (_purchase.Steps[j] == _nodes[i].Definition) { onPath = true; break; }
                    _nodes[i].Button.transform.GetChild(0).gameObject.SetActive(selected);
                    _nodes[i].SelectionOutline.effectColor = selected ? Gold : new Color32(28, 178, 164, 255);
                    _nodes[i].SelectionOutline.enabled = selected || onPath;
                }
            }
        }

        private void RefreshDetail()
        {
            _purchase = null;
            CharacterSkillTreeSO tree = UISvc.Party?.GetSkillTree(_targetType);
            SkillNodeDefinition node = tree?.FindNode(_selectedNodeId);
            var attack = node?.effects?.Find(effect => effect is AbilityUnlockEffect or AbilityScalarEffect);
            string abilityId = attack switch
            {
                AbilityUnlockEffect skill => skill.abilityId,
                AbilityScalarEffect upgrade => upgrade.abilityId,
                _ => null
            };
            var key = string.IsNullOrEmpty(abilityId) ? default : UISvc.Party.GetSkillPreviewKey(_targetType, abilityId);
            _statCard.gameObject.SetActive(false);
            _detailEffects.color = Color.white;
            _renderer.transform.parent.gameObject.SetActive(key.IsValid);
            _renderer.PreviewSkill(_targetType, key);
            _typeLabel.text = node == null ? "" : IsTrait(node) ? "전투 특성"
                : attack is AbilityScalarEffect ? "기술 강화" : GrantsNewAction(node) ? "기술" : "능력치";
            SetTopLeft(_detailEffects.transform, new Vector2(40, key.IsValid ? -490 : -205),
                new Vector2(540, key.IsValid ? 86 : 230));
            if (_detailIcon != null)
            {
                _detailIcon.sprite = node?.icon != null ? node.icon : _fallbackNodeIcon;
                _detailIcon.enabled = node != null && _detailIcon.sprite != null;
            }
            if (node == null)
            {
                _detailName.text = tree == null ? "성장 경로 없음" : "성장을 선택하세요";
                _detailState.text = string.Empty;
                _detailEffects.text = tree == null
                    ? "아직 펼쳐진 성장 경로가 없습니다."
                    : string.Empty;
                if (tree == null && !_missingTreeReported)
                {
                    _missingTreeReported = true;
                    Debug.LogWarning(
                        $"[SkillTree] {_targetType} 성장 데이터가 연결되지 않았습니다.",
                        this);
                }
                else if (tree != null)
                {
                    _missingTreeReported = false;
                }
                _preview.text = string.Empty;
                if (_rankGauge != null) _rankGauge.text = string.Empty;
                _acquireButton.interactable = false;
                _respecButton.interactable = false;
                return;
            }
            int rank = node.IsGrantedByDefault ? node.maxRank : UISvc.Party.GetSkillNodeRank(_targetType, node.NormalizedId);
            bool canTake = CanTakeForDisplay(node.NormalizedId, out SkillNodeBlockReason reason);
            _detailName.text = string.IsNullOrWhiteSpace(node.displayNameKey) ? node.NormalizedId : node.displayNameKey;
            int maxRank = Mathf.Max(rank, Mathf.Max(1, node.maxRank));
            int available = UISvc.Party.GetAvailableSkillPoints(_targetType);
            int cost = Mathf.Max(1, node.cost);
            int level = UISvc.Party.GetLevel(_targetType);
            if (reason is SkillNodeBlockReason.MissingPrerequisite or SkillNodeBlockReason.LevelTooLow)
            {
                _purchase = UISvc.Party.PlanSkillPurchase(_targetType, node.NormalizedId);
                if (_purchase != null)
                {
                    cost = _purchase.Cost;
                    canTake = !InCombat && level >= _purchase.RequiredLevel && available >= cost;
                }
            }
            RefreshNodeSelection();
            bool batch = _purchase?.Steps.Count > 1;
            int needed = cost - available;
            string status = InCombat ? "전투 중에는 살펴볼 수만 있습니다." : StateLabel(canTake, reason);
            if (rank > node.maxRank) status = $"이전 단계 유지 중  /  초기화 후 최대 {node.maxRank}단계";
            bool trait = IsTrait(node);
            bool equipped = trait && UISvc.Party.IsTraitEquipped(_targetType, node.NormalizedId);
            _detailState.text = rank >= maxRank ? (equipped ? "장착 중" : "습득 완료") :
                (batch ? $"선행 포함 <pos=85%>{cost}점\n" : $"필요 포인트 <pos=85%>{cost}\n") + (available >= cost
                    ? $"습득 후 잔여 <pos=85%>{available - cost}" : $"부족한 포인트 <pos=85%>{cost - available}");
            _detailState.color = rank > 0 || canTake ? Color.white : Gold;
            _detailEffects.text = string.IsNullOrWhiteSpace(node.descriptionKey)
                ? node.effects?.Find(e => e != null)?.Describe(1) ?? "" : node.descriptionKey.Replace("랭크마다", "단계마다");
            string effects = "";
            if (node.effects != null)
            {
                foreach (var effect in node.effects)
                {
                    if (effect is null or AbilityUnlockEffect or GrowthTraitEffect) continue;
                    if (!key.IsValid && effect is StatDeltaEffect stat && !_statCard.gameObject.activeSelf
                        && ShowStatCard(tree, stat, rank < maxRank))
                    {
                        SetTopLeft(_detailEffects.transform, new Vector2(40, -515), new Vector2(540, 58));
                        _detailEffects.text = "장비와 일시적인 효과를 제외한 수치입니다.";
                        _detailEffects.color = TextMuted;
                    }
                    else effects += effect.Describe(rank) + (rank < maxRank ? "  →  " + effect.Describe(rank + 1) : "") + "\n";
                }
            }
            if (rank < maxRank)
            {
                if (InCombat) effects += status + "\n";
                if (batch)
                {
                    var steps = _purchase.Steps;
                    int count = steps.Count - 1;
                    effects += "함께 습득   " + steps[0].displayNameKey;
                    if (count > 2) effects += $" 외 {count - 2}개";
                    if (count > 1) effects += " → " + steps[count - 1].displayNameKey;
                    effects += "\n";
                }
                else if (node.requiredNodeIds?.Count > 0)
                    effects += "선행   " + string.Join(node.anyParent ? " 또는 " : ", ",
                        node.requiredNodeIds.ConvertAll(id => tree.FindNode(id)?.displayNameKey)) + "\n";
                if (!batch && node.additionalRequiredNodeIds?.Count > 0)
                    effects += "필수   " + string.Join(", ", node.additionalRequiredNodeIds.ConvertAll(id =>
                        tree.FindNode(id)?.displayNameKey)) + "\n";
                int required = _purchase?.RequiredLevel ?? node.requiredLevel;
                if (required > level) effects += $"필요 레벨   {required}\n";
                else if (!InCombat && _purchase == null && !canTake && reason != SkillNodeBlockReason.InsufficientPoints)
                    effects += status + "\n";
            }
            if (trait)
            {
                var active = tree.nodes.FindAll(n => IsTrait(n) && UISvc.Party.IsTraitEquipped(_targetType, n.NormalizedId));
                effects += "장착 중   " + (active.Count == 0 ? "없음" : string.Join(", ", active.ConvertAll(n => n.displayNameKey)));
            }
            if (rank < maxRank && needed > 0 && !InCombat && reason is
                (SkillNodeBlockReason.InsufficientPoints or SkillNodeBlockReason.MissingPrerequisite))
            {
                // 현재 부족분을 한 번의 성공으로 채울 수 있을 때만 다음 전투의 선택지를 제시한다.
                for (int i = 0; i < _challenges.Length; i++)
                {
                    var goal = UISvc.Party.GetGrowthChallenge(_targetType, i);
                    if (goal.Points < needed || goal.Goal - goal.Count != 1) continue;
                    effects += $"\n<color=#72E1C6>{goal.Action}   1회 남음   +{goal.Points}점</color>";
                    break;
                }
            }
            _preview.text = effects.Trim();
            string learned = rank > 0 ? FindLoadoutSkill(node) : null;
            if (learned != null)
            {
                _detailState.text = "장착하지 않음";
                for (int i = 0; i < _loadout.Length; i++)
                    if (UISvc.Party.GetEquippedSkillId(_targetType, i) == learned)
                        _detailState.text = $"{i + 1}번 칸에 장착 중";
                if (InCombat) _preview.text = status;
            }
            bool canEquip = rank > 0 && (trait || learned != null);
            SetButtonLabel(_acquireButton, canEquip ? trait ? equipped ? "해제" : "장착" : "장착할 칸 선택"
                : rank >= maxRank ? "습득 완료" : "습득");
            SetButtonLabel(_respecButton, "성장 초기화");
            if (batch) SetButtonLabel(_acquireButton, $"{_purchase.Steps.Count}개 함께 습득    {cost}점");
            _acquireButton.interactable = !InCombat && (canTake || canEquip);
            _respecButton.interactable = !InCombat && UISvc.Party.HasSpentSkillNodes(_targetType);
        }

        private bool ShowStatCard(CharacterSkillTreeSO tree, StatDeltaEffect stat, bool showNext)
        {
            var growth = UISvc.Party.GetGrowthData(_targetType);
            if (growth == null || !growth.baseProfile || !growth.baseProfile.TryGetBaseValue(stat.AttributeId, out float value)
                || stat.operation != Ability.Core.AttributeModifierOperation.Add) return false;
            int level = Mathf.Clamp(UISvc.Party.GetLevel(_targetType), 1, growth.levelCap);
            int levels = level - 1;
            if (stat.AttributeId == GrowthAttributeCatalog.Health) value += levels * growth.healthPerLevel;
            if (stat.AttributeId == GrowthAttributeCatalog.AttackPower) value += levels * growth.attackPerLevel;
            float baseAtLevel = value;
            foreach (var node in tree.nodes)
            {
                if (node?.effects == null) continue;
                foreach (var effect in node.effects)
                    if (effect is StatDeltaEffect other && other.AttributeId == stat.AttributeId && other.operation == stat.operation)
                        value += other.valuePerRank * UISvc.Party.GetSkillNodeRank(_targetType, node.NormalizedId);
            }
            // 이미 습득한 성장도 현재 레벨과 다른 투자 내역을 유지한 채 마지막 한 단계만 비교한다.
            float before = showNext ? value : value - stat.valuePerRank;
            float after = showNext ? value + stat.valuePerRank : value;
            // 일괄 습득 시 같은 능력치를 올리는 선행 효과도 결과에 포함한다. 마지막은 선택한 노드다.
            if (showNext && _purchase != null)
                for (int i = 0; i < _purchase.Steps.Count - 1; i++)
                {
                    var effects = _purchase.Steps[i].effects;
                    if (effects == null) continue;
                    foreach (var effect in effects)
                        if (effect is StatDeltaEffect delta && delta.AttributeId == stat.AttributeId && delta.operation == stat.operation)
                            after += delta.valuePerRank;
                }
            _statName.text = StatDisplayFormatter.GetDisplayName(stat.AttributeId);
            _statBeforeLabel.text = showNext ? "현재" : "습득 전";
            _statAfterLabel.text = showNext ? "습득 후" : "현재";
            _statBefore.text = Format(before);
            _statAfter.text = Format(after);
            _statBase.text = $"Lv. {level}   기본 수치     <b>{Format(baseAtLevel)}</b>";
            _statCard.gameObject.SetActive(true);
            return true;

            string Format(float amount) => stat.AttributeId == GrowthAttributeCatalog.AttackPower
                ? amount.ToString("0.00#") : StatDisplayFormatter.FormatValue(stat.AttributeId, amount);
        }

        private bool CanTakeForDisplay(
            string nodeId,
            out SkillNodeBlockReason reason) =>
            UISvc.Party.CanTakeSkillNode(_targetType, nodeId, out reason) && !InCombat;

        private void TakeSelectedNode()
        {
            if (_pendingSkill != null || _respecArmed)
            {
                GoBack();
                return;
            }
            if (InCombat) return;
            CharacterSkillTreeSO tree = UISvc.Party?.GetSkillTree(_targetType);
            SkillNodeDefinition node = tree?.FindNode(_selectedNodeId);
            if (node == null) return;
            if (node.IsGrantedByDefault)
            {
                if (FindLoadoutSkill(node) is string basic) ChooseSlot(basic);
                return;
            }
            int previousRank = UISvc.Party.GetSkillNodeRank(_targetType, node.NormalizedId);
            if (previousRank > 0 && IsTrait(node))
            {
                if (UISvc.Party.TryToggleTrait(_targetType, node.NormalizedId))
                    PlayFeedback(FindSelectedNodeTransform(), false);
                else _preview.text = "장착 중인 특성을 하나 해제한 뒤 다시 선택하세요.";
                return;
            }
            if (previousRank > 0 && FindLoadoutSkill(node) is string skill)
            {
                ChooseSlot(skill);
                return;
            }
            CharacterActorType target = _targetType;
            // 지급 이벤트가 상세 화면을 갱신하므로 결제 직전 경로를 보관한다.
            var purchase = _purchase;
            bool taken = purchase != null
                ? UISvc.Party.TryTakeSkillPath(target, _selectedNodeId, purchase)
                : CanTakeForDisplay(_selectedNodeId, out _) && UISvc.Party.TryTakeSkillNode(target, _selectedNodeId);
            if (!taken || target != _targetType)
            {
                RefreshDetail();
                return;
            }

            PlayFeedback(FindSelectedNodeTransform(), includePoints: true);
            if (Svc.Sound?.HasSound(GameSoundKey.LevelUp) == true)
                Svc.Sound.PlayUi(GameSoundKey.LevelUp);
            if (previousRank != 0) return;
            if (purchase?.Steps.Count > 1)
            {
                UI_Scene_Notification.ShowSystemMessage(
                    $"{node.displayNameKey} 포함 {purchase.Steps.Count}개 습득",
                    $"성장 포인트 -{purchase.Cost}    남은 포인트 {UISvc.Party.GetAvailableSkillPoints(target)}",
                    node.icon);
                if (FindLoadoutSkill(node) is string unlocked) ChooseSlot(unlocked);
            }
            else if (GrantsNewAction(node))
            {
                UI_Scene_Notification.ShowSystemMessage(
                    "새 기술 획득",
                    $"{node.displayNameKey}     남은 성장 포인트 {UISvc.Party.GetAvailableSkillPoints(target)}",
                    node.icon);
                if (FindLoadoutSkill(node) is string learned) ChooseSlot(learned);
            }
            else
            {
                var opened = new List<string>();
                foreach (SkillNodeDefinition next in tree.nodes)
                {
                    if (next == null || next.IsGrantedByDefault || !GrantsNewAction(next)
                        || next.requiredNodeIds?.Contains(node.NormalizedId) != true
                        || UISvc.Party.GetSkillNodeRank(target, next.NormalizedId) > 0) continue;
                    if (UISvc.Party.CanTakeSkillNode(target, next.NormalizedId, out SkillNodeBlockReason reason)
                        || reason == SkillNodeBlockReason.InsufficientPoints)
                        opened.Add(next.displayNameKey);
                }
                if (opened.Count > 0)
                    UI_Scene_Notification.ShowSystemMessage("새 기술로 가는 길이 열렸습니다",
                        $"{string.Join(", ", opened)}     남은 성장 포인트 {UISvc.Party.GetAvailableSkillPoints(target)}",
                        node.icon);
            }
        }

        private string FindLoadoutSkill(SkillNodeDefinition node)
        {
            if (node.effects == null) return null;
            foreach (SkillNodeEffect effect in node.effects)
            {
                if (effect is not AbilityUnlockEffect unlock || string.IsNullOrEmpty(unlock.abilityId)
                    || UISvc.Party.GetPoolSkillName(_targetType, unlock.abilityId) == null) continue;
                return unlock.abilityId;
            }
            return null;
        }

        private void ChooseSlot(string abilityId)
        {
            _pendingSkill = abilityId;
            RefreshChallenges();
            _graphInput.blocksRaycasts = false;
            _detailFocused = true;
            RefreshLoadout();
            int slot = 0;
            for (int i = 0; i < _loadout.Length; i++)
            {
                if (!string.IsNullOrEmpty(UISvc.Party.GetEquippedSkillId(_targetType, i))) continue;
                slot = i;
                break;
            }
            _preview.text = "장착할 칸을 선택하세요.\n같은 칸을 선택하면 해제하고 다른 칸을 선택하면 자리를 바꿉니다.";
            _acquireButton.interactable = true;
            _respecButton.interactable = false;
            SetButtonLabel(_acquireButton, "나중에 장착");
            SetButtonLabel(_closeButton, "취소");
            ConfigureActionNavigation(FindSelectedNodeButton());
            _loadout[slot].Select();
        }

        private void ChangeSlot(int index)
        {
            if (InCombat || _respecArmed) return;
            // 장착 알림에서 선택 칸이 숨겨지면 포커스가 직전에 열었던 노드로 이동할 수 있다.
            // 요청을 보낸 기술을 먼저 기억하고 화면 갱신이 끝나면 그 노드로 돌아간다.
            bool choosing = _pendingSkill != null;
            Button source = choosing ? FindSelectedNodeButton() : _loadout[index];
            bool changed = choosing
                ? UISvc.Party.TryEquipSkill(_targetType, index, _pendingSkill)
                : UISvc.Party.CycleEquippedSkill(_targetType, index);
            if (!changed)
            {
                _preview.text = choosing ? "이 칸에 장착할 수 없습니다." : "다른 기술을 먼저 배워야 합니다.";
                return;
            }
            ClearChoice();
            RefreshDetail();
            RefreshLoadout();
            ConfigureSpatialNavigation();
            if (source && source.isActiveAndEnabled)
            {
                source.Select();
                PlayFeedback(source.targetGraphic.transform, includePoints: false);
            }
        }

        private void ClearChoice()
        {
            if (_graphInput != null) _graphInput.blocksRaycasts = true;
            if (_pendingSkill != null)
            {
                _pendingSkill = null;
                RefreshChallenges();
            }
            _detailFocused = false;
            _respecArmed = false;
            if (_closeButton != null) SetButtonLabel(_closeButton, "닫기");
        }

        private void CloseOrCancel()
        {
            if (_pendingSkill != null || _respecArmed) GoBack();
            else Hide();
        }

        /// <summary>장착·재분배 선택과 상세를 한 단계씩 닫는다.</summary>
        public override bool PerformBackFunction()
        {
            GoBack();
            return true;
        }

        private void GoBack()
        {
            if (_pendingSkill != null || _respecArmed)
            {
                ClearChoice();
                RefreshDetail();
                RefreshLoadout();
                ConfigureSpatialNavigation();
                _detailFocused = true;
                UIFocusNavigation.FirstNavigable(_acquireButton, _respecButton, _closeButton)?.Select();
                return;
            }
            if (_detailFocused)
            {
                _detailFocused = false;
                FindSelectedNodeButton()?.Select();
                return;
            }
            Hide();
        }

        private void Respec()
        {
            if (InCombat || _pendingSkill != null || UISvc.Party?.HasSpentSkillNodes(_targetType) != true) return;
            if (!_respecArmed)
            {
                _respecArmed = true;
                _graphInput.blocksRaycasts = false;
                _preview.text = BuildRespecPreview();
                _acquireButton.interactable = true;
                SetButtonLabel(_acquireButton, "취소");
                SetButtonLabel(_respecButton, "재분배 확정");
                SetButtonLabel(_closeButton, "취소");
                RefreshLoadout();
                ConfigureActionNavigation(FindSelectedNodeButton());
                _acquireButton.Select();
                return;
            }
            bool reset = UISvc.Party?.TryRespecSkillTree(_targetType) == true;
            ClearChoice();
            if (!reset)
            {
                RebuildAll();
                return;
            }

            PlayFeedback(null, includePoints: true);
            UI_Scene_Notification.ShowSystemMessage(
                "성장 초기화",
                "사용한 포인트를 모두 돌려받았습니다.");
        }

        private string BuildRespecPreview()
        {
            var party = UISvc.Party;
            var lost = new List<string>();
            var emptied = new List<string>();
            bool exceedsLimit = false;
            foreach (SkillNodeDefinition node in party.GetSkillTree(_targetType).nodes)
            {
                if (node == null || node.IsGrantedByDefault) continue;
                int rank = party.GetSkillNodeRank(_targetType, node.NormalizedId);
                exceedsLimit |= rank > node.maxRank;
                if (rank == 0 || !GrantsNewAction(node) || party.IsSkillGrantedAtStart(_targetType, node.NormalizedId))
                    continue;
                lost.Add(node.displayNameKey);
                foreach (SkillNodeEffect effect in node.effects)
                {
                    if (effect is not AbilityUnlockEffect unlock) continue;
                    for (int i = 0; i < _loadout.Length; i++)
                        if (party.GetEquippedSkillId(_targetType, i) == unlock.abilityId)
                            emptied.Add($"{i + 1}번");
                }
            }
            return $"<color=#FFCB70>{party.PartyMemberDataSO?.GetName(_targetType)}의 성장 재분배</color>\n\n" +
                "사용한 점수를 모두 돌려받습니다.\n기본 기술과 궁극기는 그대로 사용할 수 있습니다.\n\n" +
                $"다시 배워야 할 기술\n{(lost.Count == 0 ? "없음" : string.Join(", ", lost))}\n\n" +
                $"비워질 칸   {(emptied.Count == 0 ? "없음" : string.Join(", ", emptied))}" +
                (exceedsLimit ? "\n\n<color=#FFCB70>현재 최대 단계를 넘긴 강화는 같은 단계까지 다시 올릴 수 없습니다.</color>" : string.Empty);
        }

        private static bool GrantsNewAction(SkillNodeDefinition node)
        {
            if (node?.effects == null) return false;
            for (int i = 0; i < node.effects.Count; i++)
                if (node.effects[i] is AbilityUnlockEffect or PassiveGrantEffect)
                    return true;
            return false;
        }

        private static string StateLabel(bool canTake, SkillNodeBlockReason reason) => canTake ? "취득 가능" : reason switch
        {
            SkillNodeBlockReason.MaxRank => "취득 완료",
            SkillNodeBlockReason.MissingPrerequisite => "먼저 배울 기술이 있습니다.",
            SkillNodeBlockReason.IncompatibleSave => "저장된 성장을 읽을 수 없어 원래 기록을 유지합니다.",
            SkillNodeBlockReason.LevelTooLow => "레벨을 더 올리세요.",
            SkillNodeBlockReason.InsufficientPoints => "성장 포인트가 부족합니다.",
            _ => "취득 불가",
        };

        private void ConfigureSpatialNavigation()
        {
            Selectable detailEntry = UIFocusNavigation.FirstNavigable(
                _acquireButton,
                _respecButton,
                _closeButton);
            for (int i = 0; i < _nodes.Count; i++)
            {
                Navigation nav = new() { mode = Navigation.Mode.Explicit };
                nav.selectOnLeft = FindDirectional(i, Vector2.left);
                nav.selectOnRight = FindDirectional(i, Vector2.right);
                nav.selectOnUp = FindDirectional(i, Vector2.up);
                nav.selectOnDown = FindDirectional(i, Vector2.down);
                if (nav.selectOnUp == null && UIFocusNavigation.IsNavigable(_loadout[0])) nav.selectOnUp = _loadout[0];
                nav.selectOnRight ??= detailEntry;
                _nodes[i].Button.navigation = nav;
            }

            Button selectedNode = FindSelectedNodeButton();
            ConfigureActionNavigation(selectedNode);
            SetDefaultFocus(selectedNode ?? (_nodes.Count > 0 ? _nodes[0].Button : _closeButton), IsVisible);
        }

        private void ConfigureActionNavigation(Button selectedNode)
        {
            if (_pendingSkill != null || _respecArmed) selectedNode = null;
            if (_acquireButton != null)
            {
                Navigation acquire = new() { mode = Navigation.Mode.Explicit };
                acquire.selectOnLeft = _pendingSkill != null ? _loadout[0] : selectedNode;
                acquire.selectOnUp = _closeButton;
                acquire.selectOnDown = UIFocusNavigation.IsNavigable(_respecButton)
                    ? _respecButton
                    : _closeButton;
                _acquireButton.navigation = acquire;
            }
            if (_respecButton != null)
            {
                Navigation respec = new() { mode = Navigation.Mode.Explicit };
                respec.selectOnLeft = selectedNode;
                respec.selectOnUp = UIFocusNavigation.IsNavigable(_acquireButton)
                    ? _acquireButton
                    : _closeButton;
                respec.selectOnDown = _closeButton;
                _respecButton.navigation = respec;
            }
            if (_closeButton != null)
            {
                Navigation close = new() { mode = Navigation.Mode.Explicit };
                close.selectOnLeft = UIFocusNavigation.IsNavigable(_loadout[_loadout.Length - 1]) ? _loadout[_loadout.Length - 1] : selectedNode;
                for (int i = 0; i < _loadout.Length; i++)
                    _loadout[i].navigation = new Navigation
                    {
                        mode = Navigation.Mode.Explicit,
                        selectOnLeft = i > 0 ? _loadout[i - 1] : _pendingSkill == null ? selectedNode : _acquireButton,
                        selectOnRight = i + 1 < _loadout.Length ? _loadout[i + 1] : _closeButton,
                        selectOnUp = i > 0 ? _loadout[i - 1] : _closeButton,
                        selectOnDown = i + 1 < _loadout.Length ? _loadout[i + 1] : _acquireButton,
                    };
                close.selectOnDown = UIFocusNavigation.FirstNavigable(
                    _acquireButton,
                    _respecButton,
                    selectedNode);
                _closeButton.navigation = close;
            }
        }

        private Button FindSelectedNodeButton()
        {
            for (int i = 0; i < _nodes.Count; i++)
                if (string.Equals(
                        _nodes[i].Definition.NormalizedId,
                        _selectedNodeId,
                        StringComparison.Ordinal))
                    return _nodes[i].Button;
            return null;
        }

        private Transform FindSelectedNodeTransform() =>
            FindSelectedNodeButton()?.targetGraphic?.transform;

        private Selectable FindDirectional(int sourceIndex, Vector2 direction)
        {
            Vector2 origin = _nodes[sourceIndex].Position;
            SkillNodeDefinition source = _nodes[sourceIndex].Definition;
            float best = float.MaxValue;
            Button result = null;
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (i == sourceIndex) continue;
                SkillNodeDefinition candidate = _nodes[i].Definition;
                // 기본 기술은 성장 점수를 쓰지 않아 선행 조건에 들어 있지 않다.
                if (direction.y > 0f && !candidate.IsGrantedByDefault &&
                    source.requiredNodeIds?.Contains(candidate.NormalizedId) != true) continue;
                if (direction.y < 0f && !source.IsGrantedByDefault &&
                    candidate.requiredNodeIds?.Contains(source.NormalizedId) != true) continue;
                if (direction.x != 0f && !Mathf.Approximately(origin.y, _nodes[i].Position.y)) continue;
                Vector2 delta = _nodes[i].Position - origin;
                float forward = Vector2.Dot(delta, direction);
                if (forward <= 0f) continue;
                float score = forward + Mathf.Abs(Vector2.Dot(delta, new Vector2(-direction.y, direction.x))) * 2f;
                if (direction.y > 0 && _returnPath.TryGetValue(source.NormalizedId, out string previous)
                    && candidate.NormalizedId == previous) return _nodes[i].Button;
                if (score < best) { best = score; result = _nodes[i].Button; }
            }
            return result;
        }

        private void PlayFeedback(Transform target, bool includePoints)
        {
            KillFeedbackTween();
            _feedbackTarget = target;
            if (_feedbackTarget != null)
                _feedbackTarget.localScale = Vector3.one;
            if (_points != null)
            {
                _points.rectTransform.localScale = Vector3.one;
                _points.color = includePoints ? Gold : Ink;
            }

            _feedbackSequence = DOTween.Sequence().SetUpdate(true);
            if (_feedbackTarget != null)
            {
                _feedbackSequence.Append(
                    DOTween.To(
                            () => _feedbackTarget.localScale,
                            value =>
                            {
                                if (_feedbackTarget != null)
                                    _feedbackTarget.localScale = value;
                            },
                            Vector3.one * 1.14f,
                            0.12f)
                        .SetEase(Ease.OutBack)
                        .SetUpdate(true));
                _feedbackSequence.Append(
                    DOTween.To(
                            () => _feedbackTarget != null
                                ? _feedbackTarget.localScale
                                : Vector3.one,
                            value =>
                            {
                                if (_feedbackTarget != null)
                                    _feedbackTarget.localScale = value;
                            },
                            Vector3.one,
                            0.16f)
                        .SetEase(Ease.OutCubic)
                        .SetUpdate(true));
            }
            if (includePoints && _points != null)
            {
                _feedbackSequence.Join(
                    DOTween.To(
                            () => _points.rectTransform.localScale,
                            value => _points.rectTransform.localScale = value,
                            Vector3.one * 1.1f,
                            0.12f)
                        .SetEase(Ease.OutBack)
                        .SetUpdate(true));
                _feedbackSequence.Append(
                    DOTween.To(
                            () => _points.rectTransform.localScale,
                            value => _points.rectTransform.localScale = value,
                            Vector3.one,
                            0.16f)
                        .SetEase(Ease.OutCubic)
                        .SetUpdate(true));
                _feedbackSequence.Join(
                    DOTween.To(
                            () => _points.color,
                            value => _points.color = value,
                            Ink,
                            0.16f)
                        .SetUpdate(true));
            }
        }

        private void KillFeedbackTween()
        {
            if (_feedbackSequence != null && _feedbackSequence.IsActive())
                _feedbackSequence.Kill();
            _feedbackSequence = null;
            if (_feedbackTarget != null)
                _feedbackTarget.localScale = Vector3.one;
            _feedbackTarget = null;
            if (_points != null)
            {
                _points.rectTransform.localScale = Vector3.one;
                _points.color = Ink;
            }
        }

        private void MakeEdge(Vector2 from, Vector2 to, string source)
        {
            // 발광 셰이더와 별개로 원래 두께의 선을 그려 저해상도에서도 연결을 유지한다.
            var stroke = NewUI("Connection", _edgeRoot).AddComponent<Image>();
            stroke.raycastTarget = false;
            var delta = to - from;
            stroke.rectTransform.anchoredPosition = (from + to) * .5f;
            stroke.rectTransform.sizeDelta = new Vector2(delta.magnitude, _pathWidth);
            stroke.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            GameObject go = NewUI("GrowthPath", _edgeRoot);
            Stretch(go);
            UISkillTreeCurve curve = go.AddComponent<UISkillTreeCurve>();
            curve.material = _runtimeFlowMaterial != null ? _runtimeFlowMaterial : _flowMaterial;
            // 광점이 선 바깥까지 번지도록 기본 선보다 넓은 리본을 쓴다.
            curve.Configure(from, to, _pathWidth * 6f, _pathBend, _pathSegments, false, to - from);
            _links.Add((curve, stroke, source));
        }

        private void BuildRuntimeView()
        {
            // 프리팹 빌드/재직렬화 과정에서 루트 Transform 값이 오염돼도
            // UIManager의 Canvas 아래에서 화면 전체를 정상적으로 채우도록 복구한다.
            RectTransform self = (RectTransform)transform;
            self.localScale = Vector3.one;
            self.localRotation = Quaternion.identity;
            self.anchorMin = Vector2.zero;
            self.anchorMax = Vector2.one;
            self.anchoredPosition = Vector2.zero;
            self.offsetMin = Vector2.zero;
            self.offsetMax = Vector2.zero;

            Transform existing = transform.Find("SkillTreeRuntimeRoot");
            if (existing != null)
            {
                ApplyResponsiveLayout(existing);
                BindRuntimeView(existing);
                return;
            }
            GameObject root = NewUI("SkillTreeRuntimeRoot", transform); Stretch(root);
            root.AddComponent<Image>().color = new Color(0.008f, 0.018f, 0.026f, 0.985f);
            GameObject window = NewUI("Window", root.transform); Stretch(window); window.AddComponent<Image>().color = Panel;

            _title = MakeText(window.transform, "Title", "성장 보드", 32, new Vector2(28, -20), new Vector2(520, 55));
            _title.fontStyle = FontStyles.Bold;
            _points = MakeText(window.transform, "Points", "남은 성장 포인트   0", 27, new Vector2(760, -22), new Vector2(400, 48));
            _points.alignment = TextAlignmentOptions.Center;
            _closeButton = MakeButton(window.transform, "Close", "닫기"); Place(_closeButton, new Vector2(1520, -14), new Vector2(58, 58));
            TextMeshProUGUI closeLabel = _closeButton.GetComponentInChildren<TextMeshProUGUI>();
            if (closeLabel != null) closeLabel.fontSize = 20f;

            GameObject headerLine = NewUI("HeaderLine", window.transform);
            Image headerLineImage = headerLine.AddComponent<Image>();
            headerLineImage.color = new Color(0.25f, 0.58f, 0.78f, 0.32f);
            headerLineImage.raycastTarget = false;

            GameObject tabs = NewUI("CharacterTabs", window.transform); Place(tabs, new Vector2(20, -90), new Vector2(340, 790));
            VerticalLayoutGroup tabLayout = tabs.AddComponent<VerticalLayoutGroup>();
            ConfigureTabLayout(tabLayout);
            _tabRoot = (RectTransform)tabs.transform;
            GameObject graph = NewUI("Graph", window.transform); Place(graph, new Vector2(380, -90), new Vector2(900, 790));
            graph.AddComponent<Image>().color = new Color(0.018f, 0.028f, 0.042f, 1f);
            graph.AddComponent<Outline>().effectColor = new Color(0.25f, 0.48f, 0.62f, 0.35f);
            graph.AddComponent<RectMask2D>();
            GameObject edges = NewUI("Edges", graph.transform); Stretch(edges); _edgeRoot = (RectTransform)edges.transform;
            GameObject nodes = NewUI("Nodes", graph.transform); Stretch(nodes); _nodeRoot = (RectTransform)nodes.transform;
            GameObject detail = NewUI("Detail", window.transform); Place(detail, new Vector2(1190, -90), new Vector2(520, 790));
            detail.AddComponent<Image>().color = new Color(0.045f, 0.065f, 0.09f, 0.99f);
            detail.AddComponent<Outline>().effectColor = new Color(0.28f, 0.48f, 0.62f, 0.55f);
            _detailName = MakeText(detail.transform, "Name", "성장 선택", 30, new Vector2(24, -26), new Vector2(472, 48));
            _detailName.fontStyle = FontStyles.Bold;
            _detailState = MakeText(detail.transform, "State", string.Empty, 18, new Vector2(24, -84), new Vector2(472, 58));
            _detailEffects = MakeText(detail.transform, "Description", string.Empty, 19, new Vector2(24, -150), new Vector2(472, 92));
            _detailEffects.color = TextMuted;
            _preview = MakeText(detail.transform, "Preview", string.Empty, 18, new Vector2(24, -264), new Vector2(472, 300));
            _rankGauge = MakeText(detail.transform, "RankGauge", "랭크 진행", 18, new Vector2(24, -600), new Vector2(472, 48));
            _rankGauge.alignment = TextAlignmentOptions.MidlineLeft;
            _acquireButton = MakeButton(detail.transform, "Acquire", "터득하기"); Place(_acquireButton, new Vector2(24, -665), new Vector2(472, 64));
            _respecButton = MakeButton(detail.transform, "Respec", "전체 초기화"); Place(_respecButton, new Vector2(24, -735), new Vector2(472, 58));
            StyleActionButton(_acquireButton, Cyan);
            StyleActionButton(_respecButton, Gold);

            EnsureDetailIcon(detail.transform);
            ApplyResponsiveLayout(root.transform);
        }

#if UNITY_EDITOR
        public void RebuildEditorPreview()
        {
            Transform existing = transform.Find("SkillTreeRuntimeRoot");
            if (existing != null)
                DestroyImmediate(existing.gameObject);
            BuildRuntimeView();
        }
#endif

        private void BindRuntimeView(Transform root)
        {
            Transform window = root.Find("Window");
            Transform graph = window?.Find("Graph");
            Transform detail = window?.Find("Detail");
            _title = window?.Find("Title")?.GetComponent<TextMeshProUGUI>();
            _points = window?.Find("Points")?.GetComponent<TextMeshProUGUI>();
            window?.Find("Access")?.gameObject.SetActive(false);
            _closeButton = window?.Find("Close")?.GetComponent<Button>();
            SetButtonLabel(_closeButton, "닫기");
            TextMeshProUGUI closeLabel = _closeButton?.GetComponentInChildren<TextMeshProUGUI>();
            if (closeLabel != null) closeLabel.fontSize = 20f;
            _tabRoot = window?.Find("CharacterTabs") as RectTransform;
            _edgeRoot = graph?.Find("Edges") as RectTransform;
            _nodeRoot = graph?.Find("Nodes") as RectTransform;
            _detailName = detail?.Find("Name")?.GetComponent<TextMeshProUGUI>();
            _detailState = detail?.Find("State")?.GetComponent<TextMeshProUGUI>();
            _detailEffects = detail?.Find("Description")?.GetComponent<TextMeshProUGUI>();
            _preview = detail?.Find("Preview")?.GetComponent<TextMeshProUGUI>();
            _rankGauge = detail?.Find("RankGauge")?.GetComponent<TextMeshProUGUI>();
            _acquireButton = detail?.Find("Acquire")?.GetComponent<Button>();
            _respecButton = detail?.Find("Respec")?.GetComponent<Button>();
            EnsureDetailIcon(detail);
        }

        private void EnsureDetailIcon(Transform detail)
        {
            if (detail == null) return;
            Transform existing = detail.Find("SkillIcon");
            GameObject iconObject = existing != null ? existing.gameObject : NewUI("SkillIcon", detail);
            _detailIcon = iconObject.GetComponent<Image>() ?? iconObject.AddComponent<Image>();
            _detailIcon.preserveAspect = true;
            _detailIcon.raycastTarget = false;
            _detailIcon.enabled = false;
            SetTopLeft(iconObject.transform, new Vector2(24f, -16f), new Vector2(68f, 68f));
            SetTopLeft(detail.Find("Name"), new Vector2(104f, -26f), new Vector2(392f, 48f));
        }

        private static void ApplyResponsiveLayout(Transform root)
        {
            Transform window = root?.Find("Window");
            if (window == null) return;

            Stretch(window.gameObject);
            SetTopLeft(window.Find("Title"), new Vector2(34f, -20f), new Vector2(520f, 55f));
            SetTopRight(window.Find("Points"), new Vector2(-120f, -22f), new Vector2(430f, 48f));
            window.Find("Access")?.gameObject.SetActive(false);
            SetTopRight(window.Find("Close"), new Vector2(-24f, -14f), new Vector2(58f, 58f));
            SetTopLeft(window.Find("HeaderLine"), new Vector2(20f, -78f), new Vector2(1880f, 2f));

            SetLeftStretchRect(window.Find("CharacterTabs"),
                new Vector2(24f, 24f), new Vector2(284f, -96f));
            VerticalLayoutGroup tabLayout = window.Find("CharacterTabs")?.GetComponent<VerticalLayoutGroup>();
            if (tabLayout != null) ConfigureTabLayout(tabLayout);
            SetStretchRect(window.Find("Graph"),
                new Vector2(304f, 24f), new Vector2(-564f, -96f));
            Transform graph = window.Find("Graph");
            if (graph != null && graph.GetComponent<RectMask2D>() == null)
                graph.gameObject.AddComponent<RectMask2D>();
            Transform detail = window.Find("Detail");
            SetRightStretchRect(detail,
                new Vector2(-544f, 24f), new Vector2(-24f, -96f));

            if (detail == null) return;
            SetStretchRect(detail.Find("Preview"),
                new Vector2(24f, 270f), new Vector2(-24f, -264f));
            SetBottomLeft(detail.Find("RankGauge"), new Vector2(24f, 190f), new Vector2(472f, 48f));
            SetBottomLeft(detail.Find("Acquire"), new Vector2(24f, 100f), new Vector2(472f, 64f));
            SetBottomLeft(detail.Find("Respec"), new Vector2(24f, 26f), new Vector2(472f, 58f));
        }

        private static void ConfigureTabLayout(VerticalLayoutGroup layout)
        {
            layout.spacing = 5f;
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        private void StyleActionButton(Button button, Color accent)
        {
            if (button == null) return;
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = _actionButtonSprite;
                image.color = new Color(accent.r * 0.42f, accent.g * 0.42f, accent.b * 0.42f, 1f);
            }
            Outline outline = button.GetComponent<Outline>() ?? button.gameObject.AddComponent<Outline>();
            outline.effectColor = accent;
            outline.effectDistance = new Vector2(1f, -1f);
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
            {
                label.fontSize = 21f;
                label.fontStyle = FontStyles.Bold;
            }
        }

        private static void SetTopLeft(Transform target, Vector2 position, Vector2 size)
        {
            if (target is not RectTransform rect) return;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void SetTopCenter(Transform target, Vector2 position, Vector2 size)
        {
            if (target is not RectTransform rect) return;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void SetTopRight(Transform target, Vector2 position, Vector2 size)
        {
            if (target is not RectTransform rect) return;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void SetBottomLeft(Transform target, Vector2 position, Vector2 size)
        {
            if (target is not RectTransform rect) return;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void SetStretchRect(Transform target, Vector2 offsetMin, Vector2 offsetMax)
        {
            if (target is not RectTransform rect) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static void SetLeftStretchRect(Transform target, Vector2 offsetMin, Vector2 offsetMax)
        {
            if (target is not RectTransform rect) return;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static void SetRightStretchRect(Transform target, Vector2 offsetMin, Vector2 offsetMax)
        {
            if (target is not RectTransform rect) return;
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static GameObject NewUI(string name, Transform parent) { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); return go; }
        private static void Stretch(GameObject go) { RectTransform r=(RectTransform)go.transform; r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one; r.offsetMin=r.offsetMax=Vector2.zero; }
        private static void Place(Component component, Vector2 topLeft, Vector2 size) => Place(component.gameObject, topLeft, size);
        private static void Place(GameObject go, Vector2 topLeft, Vector2 size) { RectTransform r=(RectTransform)go.transform; r.anchorMin=r.anchorMax=new Vector2(0,1); r.pivot=new Vector2(0,1); r.anchoredPosition=topLeft; r.sizeDelta=size; }
        private static TextMeshProUGUI MakeText(Transform parent, string name, string value, float size, Vector2 pos, Vector2 bounds) { GameObject go=NewUI(name,parent); Place(go,pos,bounds); var text=go.AddComponent<TextMeshProUGUI>(); text.text=value; text.fontSize=size; text.color=Color.white; text.textWrappingMode=TextWrappingModes.Normal; return text; }
        private static Button MakeButton(Transform parent, string name, string label) { GameObject go=NewUI(name,parent); var image=go.AddComponent<Image>(); image.color=Card; var button=go.AddComponent<Button>(); GameObject textGo=NewUI("Label",go.transform); Stretch(textGo); var text=textGo.AddComponent<TextMeshProUGUI>(); text.text=label; text.fontSize=20; text.alignment=TextAlignmentOptions.Center; text.color=Color.white; return button; }
        private static void SetButtonLabel(Button button, string value) { TextMeshProUGUI text=button?.GetComponentInChildren<TextMeshProUGUI>(); if (text != null) text.text=value; }
        private static void ClearChildren(Transform root)
        {
            if (root == null) return;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                GameObject child = root.GetChild(i).gameObject;
                // Destroy는 프레임 끝 지연 파괴라 같은 프레임에 구 오브젝트가 남는다.
                // 비활성화 후 부모에서 즉시 떼어내 레이아웃 배치와 rect 계산에서 바로 제외한다.
                child.SetActive(false);
                child.transform.SetParent(null, false);
                Destroy(child);
            }
        }

        private readonly struct NodeView
        {
            public SkillNodeDefinition Definition { get; }
            public Button Button { get; }
            public Vector2 Position { get; }
            public Outline SelectionOutline { get; }
            public NodeView(
                SkillNodeDefinition definition,
                Button button,
                Vector2 position,
                Outline selectionOutline)
            {
                Definition = definition;
                Button = button;
                Position = position;
                SelectionOutline = selectionOutline;
            }
        }
    }
}
