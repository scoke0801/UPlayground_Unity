using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UPlayGround;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Path;
using UPlayGround.Data.Quest;
using UPlayGround.Data.UI;
using UPlayGround.InputDefine;
using UPlayGround.Manager;
using UPlayGround.UI;

namespace UPlayGround.UI
{
    /// <summary>
    /// 전체 맵 뷰 UI (M키 토글, ESC 닫기)
    ///
    /// ■ 줌/패닝 방식 (UI_HUD_Minimap과 동일 구조)
    ///   · MapBackground.localScale → 줌  (이미지 크기는 프리팹 고정, 보이는 범위만 변경)
    ///   · MapBackground·IconContainer·QuestContainer.anchoredPosition → 패닝 오프셋 공유
    ///   · 아이콘 위치 = WorldToMapImagePos * currentZoom  (컨테이너 로컬 좌표)
    ///   · PlayerIcon  = panOffset + mapPos * currentZoom  (컨테이너 형제이므로 offset 포함)
    ///
    /// ■ Config 로드
    ///   SceneContext.MapID → MapConfigDatabaseSO → MinimapIconConfigSO
    ///   씬 전환마다 OnShow() 시점에 자동으로 해당 맵 Config를 조회한다.
    ///
    /// ■ 사용자 마커
    ///   MapViewport 위에서 우클릭하면 해당 월드 좌표에 사용자 마커를 추가합니다.
    ///   이미 마커가 있는 위치를 우클릭하면 가장 가까운 마커를 제거합니다.
    ///
    /// ■ 프리팹 구조 (필수)
    /// <code>
    /// UI_Scene_Map (Canvas, CanvasLayer = Popup)
    ///   ├─ MapViewport  (RectTransform + Image(alpha=0) + MapInputReceiver + RectMask2D) ← _mapViewport
    ///   │    └─ MapContainer (RectTransform — 변환 없음, 구조용)
    ///   │         ├─ MapBackground (Image — center anchor, 고정 크기)   ← _mapBackground
    ///   │         ├─ QuestContainer (RectTransform — center anchor)     ← _questContainer
    ///   │         ├─ IconContainer  (RectTransform — center anchor)     ← _iconContainer
    ///   │         └─ PlayerIcon     (Image — center anchor)             ← _playerIcon
    ///   ├─ CloseButton   (Button)  ← _closeButton
    ///   ├─ ZoomInButton  (Button)  ← _zoomInButton
    ///   ├─ ZoomOutButton (Button)  ← _zoomOutButton
    ///   ├─ FindMeButton  (Button)  ← _findMeButton
    ///   ├─ MapRegionSelectorPanel/Content     (RectTransform) ← _regionListContent (지역 버튼 부모)
    ///   │    └─ RegionButtonTemplate (Button, 비활성)          ← _regionButtonTemplate (런타임 복제)
    ///   └─ MapConfirmPanel (GameObject, 기본 비활성)           ← _confirmPanel (이동 확인 팝업)
    ///        └─ Box/{Message, Buttons/{YesButton, NoButton}}   ← _confirmMessageText/_confirmYesButton/_confirmNoButton
    ///
    /// ■ 브라우즈 모드 / 파스트트래블: UI_Scene_Map.Browse.cs 참조.
    /// ■ 디버그 텔레포트 (에디터·Development Build 전용, Ctrl + 좌클릭): UI_Scene_Map.DebugTeleport.cs 참조.
    /// </code>
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public partial class UI_Scene_Map : UI_SceneBase
    {
        [Header("컴포넌트")]
        [SerializeField] private RectTransform _mapViewport;    // 클리핑 영역 (RectMask2D + MapInputReceiver 부착)
        [SerializeField] private Image         _mapBackground;  // 전체 맵 이미지 (크기 고정)
        [SerializeField] private RectTransform _iconContainer;  // 적·NPC 마커 부모
        [SerializeField] private RectTransform _questContainer; // 퀘스트 마커 부모
        [SerializeField] private RectTransform _playerIcon;     // 플레이어 위치 마커
        [SerializeField] private UIVirtualCursorController _virtualCursor;

        [Header("버튼")]
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _zoomInButton;
        [SerializeField] private Button _zoomOutButton;
        [SerializeField] private Button _findMeButton;

        [Header("범례/필터")]
        [SerializeField] private Toggle _togglePlayer;
        [SerializeField] private Toggle _toggleQuest;
        [SerializeField] private Toggle _toggleEnemy;
        [SerializeField] private Toggle _toggleNpc;
        [SerializeField] private Toggle _toggleStatic;
        [SerializeField] private Button _clearAllButton;

        [Header("지역 정보")]
        [SerializeField] private MapRegionInfoSO  _regionInfo;
        [SerializeField] private TextMeshProUGUI  _headerRegionText;
        [SerializeField] private TextMeshProUGUI  _regionNameText;
        [SerializeField] private TextMeshProUGUI  _regionLevelText;
        [SerializeField] private TextMeshProUGUI  _regionDescText;

        [Header("줌 UI")]
        [SerializeField] private Slider           _zoomSlider;
        [SerializeField] private TextMeshProUGUI  _zoomText;

        [Header("설정")]
        [SerializeField] private MapConfigDatabaseSO _mapConfigDB;

        [Tooltip("MapBackground 프리팹 sizeDelta와 일치시킬 것 (픽셀). 좌표 변환 기준값.")]
        [SerializeField] private Vector2 _mapDisplaySize = new(1000f, 1000f);

        [Header("줌")]
        [Tooltip("맵이 열릴 때 초기 줌 배율")]
        [SerializeField] private float _initialZoom      = 2f;
        [SerializeField] private float _minZoom          = 1f;
        [SerializeField] private float _maxZoom          = 4f;
        [SerializeField] private float _zoomStep         = 0.5f;
        [SerializeField] private float _scrollZoomSpeed  = 0.1f;
        [SerializeField] private float _gamepadEdgePanSpeed = 700f;

        [Header("표시 옵션")]
        [Tooltip("미니맵 설정과 무관하게 맵에서 모든 적 표시")]
        [SerializeField] private bool _showAllEnemiesOnMap = false;

        [Tooltip("몬스터·NPC 아이콘을 표시할 플레이어 기준 반경 (월드 단위). 0 이하면 전체 표시.")]
        [SerializeField] private float _entityProximityRadius = 50f;

        // ── 런타임 ───────────────────────────────────────────────
        private PlayerActor         _player;
        private MinimapIconConfigSO _config;
        private MapInputReceiver    _inputReceiver;
        private float               _currentZoom = 1f;
        private Vector2             _panOffset;

        private readonly UIMapFogOverlay _fogOverlay = new();

        private readonly Dictionary<MonsterActor, MinimapEntityIcon> _enemyIconMap        = new();
        private readonly Dictionary<GameActor,    MinimapEntityIcon> _actorIconMap        = new();
        private readonly List<string> _tempRemoveIds = new();
        private readonly Dictionary<string,       MinimapEntityIcon> _questIconMap        = new();
        private readonly Dictionary<string,       MinimapEntityIcon> _staticMarkerIconMap = new();
        private readonly Dictionary<int,          MinimapEntityIcon> _userMarkerIconMap   = new();

        // 카테고리별 표시 여부 (범례/필터). 기본 전부 표시.
        private TextMeshProUGUI _filterAction;
        private readonly Dictionary<MapMarkerCategory, bool> _categoryVisible = new();

        // 우클릭으로 마커를 제거할 때 사용하는 픽셀 거리 임계값
        private const float UserMarkerRemoveThresholdPx = 20f;

        // ── UI_Base ──────────────────────────────────────────────

        protected override void Awake()
        {
            base.Awake();

            // 베이스의 자동 탐색이 지역 목록 Content를 선택하면 슬라이드가 LayoutGroup 위치를 덮어쓴다.
            // 지도는 독립된 코너 패널들이므로 루트 페이드만 사용한다.
            _sceneContent = null;

            ConfigureMainPageShortcut(UIKeyType.Map);
            _canvas = GetComponent<Canvas>();

            if (_closeButton   != null) _closeButton.onClick.AddListener(OnCloseClicked);
            if (_zoomInButton  != null) _zoomInButton.onClick.AddListener(() => ZoomAtCenter(_currentZoom + _zoomStep));
            if (_zoomOutButton != null) _zoomOutButton.onClick.AddListener(() => ZoomAtCenter(_currentZoom - _zoomStep));
            if (_findMeButton  != null) _findMeButton.onClick.AddListener(CenterOnPlayer);

            // 범례/필터 토글 초기화 + 바인딩
            foreach (MapMarkerCategory c in System.Enum.GetValues(typeof(MapMarkerCategory)))
                _categoryVisible[c] = true;

            BindToggle(_togglePlayer, MapMarkerCategory.Player);
            BindToggle(_toggleQuest,  MapMarkerCategory.QuestTarget);
            BindToggle(_toggleEnemy,  MapMarkerCategory.Enemy);
            BindToggle(_toggleNpc,    MapMarkerCategory.Npc);
            BindToggle(_toggleStatic, MapMarkerCategory.StaticMarker);
            // 유저 마커는 범례/필터에서 제외한다(우클릭 배치 기능은 유지, 항상 표시).
            if (_clearAllButton != null)
            {
                _filterAction = _clearAllButton.GetComponentInChildren<TextMeshProUGUI>(true);
                _clearAllButton.onClick.AddListener(OnClearAllFilters);
            }

            HookBrowseUI();

            // 줌 슬라이더
            if (_zoomSlider != null)
            {
                _zoomSlider.minValue = _minZoom;
                _zoomSlider.maxValue = _maxZoom;
                _zoomSlider.onValueChanged.AddListener(OnZoomSliderChanged);
            }

            if (_mapViewport != null)
            {
                _inputReceiver = _mapViewport.GetComponent<MapInputReceiver>();
                if (_inputReceiver != null)
                {
                    _inputReceiver.OnBeginDragEvent  += OnBeginDrag;
                    _inputReceiver.OnDragEvent       += OnDrag;
                    _inputReceiver.OnScrollEvent     += OnScroll;
                    _inputReceiver.OnPrimaryClickEvent += OnMapPrimaryClick;
                    _inputReceiver.OnRightClickEvent += OnMapRightClick;
                }
            }

            if (_virtualCursor != null)
                _virtualCursor.OnEdgeMoveRequested += OnVirtualCursorEdgeMove;
        }

        // 입력 레이어 상승/복원은 UI_Base가 BlocksLowerInput 기준으로 일괄 처리한다.
        protected override bool BlocksLowerInput => true;

        protected override void OnShow()
        {
            base.OnShow();

            if (_mapConfigDB == null)
            {
                Debug.LogError("[UI_Scene_Map] MapConfigDatabaseSO가 할당되지 않았습니다.");
                return;
            }

            string mapId = UISvc.Scene?.CurrentMapID;
            var worldConfig = UISvc.Scene?.GetWorldMapConfig(mapId);
            _usesWorldCoordinates = worldConfig != null;
            _config = worldConfig ?? _mapConfigDB.GetConfig(mapId);

            if (_config == null)
            {
                Debug.LogError($"[UI_Scene_Map] MapID '{mapId}'에 대한 MinimapIconConfigSO를 찾을 수 없습니다.");
                return;
            }

            // 현재 맵의 지역 메타데이터를 DB에서 조회. 없으면 인스펙터에 직접 할당된 기본값을 유지한다.
            var dbRegionInfo = _mapConfigDB.GetRegionInfo(mapId);
            if (dbRegionInfo != null) _regionInfo = dbRegionInfo;

            // 브라우즈 모드 기준점: 열 때는 항상 현재 씬(라이브) 지역을 본다.
            _currentSceneMapId = mapId;
            _viewRegionMapId   = mapId;

            // 커서 표시·입력 레이어 상승은 UI_Base가 일괄 처리한다(BlocksLowerInput/_layer 기준).
            _player = UISvc.Actors?.Player;

            SetupMapBackground();
            SetupMarkers();
            RefreshRegionInfo();
            PopulateRegionList();
            HideConfirm();
            HideRegionDetail();
            RebuildGamepadNavigation();

            // 초기 줌으로 플레이어 위치를 중심으로 열기
            _currentZoom = Mathf.Clamp(_initialZoom, _minZoom, _maxZoom);
            ApplyLayout();
            CenterOnPlayer();
            _virtualCursor?.Activate(InputLayer.Level_1);

            var gom = UISvc.Actors;
            if (gom != null)
            {
                gom.OnActorRegistered   += RegisterActor;
                gom.OnActorUnregistered += UnregisterActor;
            }

            MinimapMarkerRegistry.OnMarkerAdded   += OnMarkerAdded;
            MinimapMarkerRegistry.OnMarkerRemoved += OnMarkerRemoved;

            MinimapUserMarkerSystem.OnMarkerAdded      += AddUserMarker;
            MinimapUserMarkerSystem.OnMarkerRemoved    += RemoveUserMarker;
            MinimapUserMarkerSystem.OnAllMarkersCleared += ClearUserMarkers;

            var ev = Svc.Events;
            if (ev != null)
            {
                ev.Subscribe<QuestEvent, QuestStateEventData>(QuestEvent.QuestAccepted,  OnQuestStateChanged);
                ev.Subscribe<QuestEvent, QuestStateEventData>(QuestEvent.QuestCompleted, OnQuestStateChanged);
                ev.Subscribe<QuestEvent, QuestStateEventData>(QuestEvent.QuestFailed,    OnQuestStateChanged);
                // 목표가 하나 끝나면 다음 목표가 공개된다. 지도를 연 채로도 마커가 따라가야 한다.
                ev.Subscribe<QuestEvent, QuestObjectiveEventData>(QuestEvent.QuestObjectiveUpdated, OnQuestObjectiveChanged);
            }
        }

        protected override void OnHide()
        {
            _virtualCursor?.Deactivate();
            base.OnHide();

            // 커서 숨김·입력 레이어 복원도 UI_Base가 짝 맞춰 처리한다.
            if (UISvc.Actors != null)
            {
                UISvc.Actors.OnActorRegistered   -= RegisterActor;
                UISvc.Actors.OnActorUnregistered -= UnregisterActor;
            }

            MinimapMarkerRegistry.OnMarkerAdded   -= OnMarkerAdded;
            MinimapMarkerRegistry.OnMarkerRemoved -= OnMarkerRemoved;

            MinimapUserMarkerSystem.OnMarkerAdded      -= AddUserMarker;
            MinimapUserMarkerSystem.OnMarkerRemoved    -= RemoveUserMarker;
            MinimapUserMarkerSystem.OnAllMarkersCleared -= ClearUserMarkers;

            if (Svc.Events != null)
            {
                var ev = Svc.Events;
                ev.Unsubscribe<QuestEvent, QuestStateEventData>(QuestEvent.QuestAccepted,  OnQuestStateChanged);
                ev.Unsubscribe<QuestEvent, QuestStateEventData>(QuestEvent.QuestCompleted, OnQuestStateChanged);
                ev.Unsubscribe<QuestEvent, QuestStateEventData>(QuestEvent.QuestFailed,    OnQuestStateChanged);
                ev.Unsubscribe<QuestEvent, QuestObjectiveEventData>(QuestEvent.QuestObjectiveUpdated, OnQuestObjectiveChanged);
            }

            ClearAllIcons();
            ClearBrowsePortals();
            _fogOverlay.Release();
        }


        private void LateUpdate()
        {
            if (!IsVisible || _config == null) return;

            _fogOverlay.Refresh(UISvc.MapExploration, _mapBackground, _viewRegionMapId,
                _config, _usesWorldCoordinates);
            UpdateBrowsePortals();
            // 브라우즈 모드: 다른 지역 미리보기 — 라이브 마커는 갱신하지 않고 데이터 포탈만 배치한다.
            if (IsBrowsing)
            {
                return;
            }

            if (_player == null) return;

            UpdatePlayerIcon();
            UpdateEnemyIcons();
            UpdateActorIcons();
            UpdateQuestMarkers();
            UpdateStaticMarkers();
            UpdateUserMarkers();
        }

        // ── 초기 설정 ────────────────────────────────────────────

        private void SetupMapBackground()
        {
            if (_mapBackground == null) return;

            // 프리팹이 스트레치 앵커여도 sizeDelta가 누적되지 않도록 센터 앵커로 고정한다.
            NormalizeRectTransforms();

            if (_config.backgroundSprite != null)
            {
                _mapBackground.sprite  = _config.backgroundSprite;
                _mapBackground.enabled = true;
                _mapBackground.rectTransform.sizeDelta = CalcFillMapSize(_config.GetBackgroundAspect());
            }
            else
            {
                _mapBackground.enabled = false;
            }

            // 좌표 변환 크기를 배경 실제 크기와 동기화
            _mapDisplaySize = _mapBackground.rectTransform.rect.size;
        }

        /// <summary>줌 1배에서 뷰포트를 빈틈없이 채우도록 종횡비를 유지한 지도 크기를 계산한다.</summary>
        private Vector2 CalcFillMapSize(float aspect)
        {
            Vector2 viewSize = _mapViewport != null ? _mapViewport.rect.size : _mapDisplaySize;
            if (viewSize.x <= 0f || viewSize.y <= 0f) viewSize = _mapDisplaySize;

            float height = Mathf.Max(viewSize.y, viewSize.x / aspect);
            return new Vector2(height * aspect, height);
        }

        private void NormalizeRectTransforms()
        {
            SetupCenteredRect(_mapBackground.rectTransform);
            SetupCenteredRect(_iconContainer);
            SetupCenteredRect(_questContainer);
            SetupCenteredRect(_playerIcon);
        }

        private static void SetupCenteredRect(RectTransform rect)
        {
            if (rect == null) return;

            rect.anchorMin  = new Vector2(0.5f, 0.5f);
            rect.anchorMax  = new Vector2(0.5f, 0.5f);
            rect.pivot      = new Vector2(0.5f, 0.5f);
            rect.localScale = Vector3.one;
        }

        private void SetupMarkers()
        {
            ClearAllIcons();

            if (UISvc.Actors?.AllActors != null)
                foreach (var actor in UISvc.Actors.AllActors)
                    RegisterActor(actor);

            RefreshAllQuestMarkers();
            RefreshAllStaticMarkers();
            BuildBrowsePortals();

            foreach (var marker in MinimapUserMarkerSystem.GetAll())
                AddUserMarker(marker);
        }

        // ── 범례 / 필터 ──────────────────────────────────────────

        private bool Cat(MapMarkerCategory c) => !_categoryVisible.TryGetValue(c, out var v) || v;

        /// <summary> 카테고리 표시 여부 설정. 다음 프레임 갱신부터 반영된다. </summary>
        public void SetCategoryVisible(MapMarkerCategory c, bool visible) => _categoryVisible[c] = visible;

        private void BindToggle(Toggle toggle, MapMarkerCategory category)
        {
            if (toggle == null) return;
            toggle.SetIsOnWithoutNotify(true);
            toggle.onValueChanged.AddListener(v =>
            {
                SetCategoryVisible(category, v);
                if (_filterAction != null)
                    _filterAction.text = HasVisibleFilter ? "전체 해제" : "전체 표시";
            });
        }

        private bool HasVisibleFilter =>
            Cat(MapMarkerCategory.Player) || Cat(MapMarkerCategory.QuestTarget) ||
            Cat(MapMarkerCategory.Enemy) || Cat(MapMarkerCategory.Npc) || Cat(MapMarkerCategory.StaticMarker);

        private void OnClearAllFilters()
        {
            bool show = !HasVisibleFilter;
            if (_togglePlayer != null) _togglePlayer.isOn = show;
            if (_toggleQuest != null) _toggleQuest.isOn = show;
            if (_toggleEnemy != null) _toggleEnemy.isOn = show;
            if (_toggleNpc != null) _toggleNpc.isOn = show;
            if (_toggleStatic != null) _toggleStatic.isOn = show;
        }

        // ── 지역 정보 ────────────────────────────────────────────

        private void RefreshRegionInfo()
        {
            string regionLabel = RegionDisplayName(_viewRegionMapId);

            // 상단 헤더는 continentName을 표시하되, showContinentName 플래그가 허용한 지역만 노출(끄면 빈 문자열).
            if (_headerRegionText != null)
                _headerRegionText.text = _regionInfo != null && _regionInfo.showContinentName &&
                                         !string.IsNullOrWhiteSpace(regionLabel) ? regionLabel : "지도";

            if (_regionNameText != null) _regionNameText.text = regionLabel;

            if (_regionInfo != null)
            {
                if (_regionLevelText != null) _regionLevelText.text = _regionInfo.GetRecommendedLevelText();
                if (_regionDescText  != null) _regionDescText.text  = _regionInfo.description;
            }
            else
            {
                if (_regionLevelText != null) _regionLevelText.text = string.Empty;
                if (_regionDescText  != null) _regionDescText.text  = string.Empty;
            }
        }

        // ── 줌 / 패닝 ────────────────────────────────────────────

        private void OnZoomSliderChanged(float value) => ZoomAtCenter(value);

        private void RefreshZoomUI()
        {
            if (_zoomSlider != null) _zoomSlider.SetValueWithoutNotify(_currentZoom);
            if (_zoomText != null)
                _zoomText.text = $"{Mathf.RoundToInt(_currentZoom * 100f)}%";
        }

        /// <summary>뷰 중심 기준 줌 변경 (±버튼용)</summary>
        private void ZoomAtCenter(float newZoom)
        {
            newZoom      = Mathf.Clamp(newZoom, _minZoom, _maxZoom);
            _panOffset   = _panOffset * (newZoom / _currentZoom);
            _currentZoom = newZoom;
            _panOffset   = ClampPan(_panOffset);
            ApplyLayout();
        }

        /// <summary>마우스 위치 기준 줌 변경 (스크롤용)</summary>
        private void ZoomAtMouse(float newZoom, Vector2 screenMousePos)
        {
            newZoom = Mathf.Clamp(newZoom, _minZoom, _maxZoom);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _mapViewport, screenMousePos, _canvas.worldCamera, out Vector2 mouseLocal);

            // 마우스 아래 맵 좌표를 고정한 채 줌
            _panOffset   = mouseLocal + (_panOffset - mouseLocal) * (newZoom / _currentZoom);
            _currentZoom = newZoom;
            _panOffset   = ClampPan(_panOffset);
            ApplyLayout();
        }

        /// <summary>
        /// Background.localScale = 줌 / Background·Container.anchoredPosition = 패닝 오프셋.
        /// MapContainer는 변환하지 않아 이미지 크기가 프리팹 값으로 유지된다.
        /// </summary>
        private void ApplyLayout()
        {
            if (_mapBackground != null)
            {
                _mapBackground.rectTransform.localScale       = Vector3.one * _currentZoom;
                _mapBackground.rectTransform.anchoredPosition = _panOffset;
            }
            if (_iconContainer  != null) _iconContainer.anchoredPosition  = _panOffset;
            if (_questContainer != null) _questContainer.anchoredPosition = _panOffset;

            RefreshZoomUI();
        }

        private Vector3 ToMapPosition(Vector3 worldPosition) =>
            _usesWorldCoordinates ? worldPosition : WorldCoordinates.ToSource(_viewRegionMapId, worldPosition);

        /// <summary>플레이어 위치가 뷰 중심에 오도록 패닝 오프셋 재설정</summary>
        public void CenterOnPlayer()
        {
            if (_player == null || _config == null) return;
            Vector2 playerMapPos = _config.WorldToMapImagePos(ToMapPosition(_player.transform.position), _mapDisplaySize);
            _panOffset = -playerMapPos * _currentZoom;
            _panOffset = ClampPan(_panOffset);
            ApplyLayout();
            UpdatePlayerIcon();
        }

        /// <summary>패닝 범위를 맵 경계 안으로 제한</summary>
        private Vector2 ClampPan(Vector2 pos)
        {
            if (_mapViewport == null) return pos;

            float mapHalfX  = _mapDisplaySize.x * _currentZoom * 0.5f;
            float mapHalfY  = _mapDisplaySize.y * _currentZoom * 0.5f;
            float viewHalfX = _mapViewport.rect.width  * 0.5f;
            float viewHalfY = _mapViewport.rect.height * 0.5f;
            float maxX = Mathf.Max(0f, mapHalfX - viewHalfX);
            float maxY = Mathf.Max(0f, mapHalfY - viewHalfY);

            return new Vector2(Mathf.Clamp(pos.x, -maxX, maxX), Mathf.Clamp(pos.y, -maxY, maxY));
        }

        // ── 입력 핸들러 ───────────────────────────────────────────

        private void OnBeginDrag(PointerEventData e) { }

        private void OnDrag(PointerEventData e)
        {
            // e.delta는 스크린 픽셀 단위 → Canvas scaleFactor로 나눠 UI 좌표계로 변환
            float scaleFactor = _canvas != null ? _canvas.scaleFactor : 1f;
            PanMap(e.delta / scaleFactor);
        }

        private void OnVirtualCursorEdgeMove(Vector2 direction)
        {
            // 스틱 방향은 카메라가 살펴볼 방향이므로 맵 콘텐츠는 반대로 이동한다.
            PanMap(-direction * (_gamepadEdgePanSpeed * Time.unscaledDeltaTime));
        }

        private void PanMap(Vector2 delta)
        {
            _panOffset += delta;
            _panOffset = ClampPan(_panOffset);
            ApplyLayout();
        }

        private void OnScroll(PointerEventData e)
        {
            ZoomAtMouse(_currentZoom + e.scrollDelta.y * _scrollZoomSpeed, e.position);
        }

        internal override bool HasMenuOverlay =>
            (_confirmPanel != null && _confirmPanel.activeSelf)
            || (_regionDetailPanel != null && _regionDetailPanel.activeSelf);

        public override bool PerformBackFunction()
        {
            if (_confirmPanel != null && _confirmPanel.activeSelf)
                HideConfirm();
            else if (_regionDetailPanel != null && _regionDetailPanel.activeSelf)
                HideRegionDetail();
            else
                return base.PerformBackFunction();
            return true;
        }

        private void OnCloseClicked() => UISvc.UI.HideUI(UIKeyType.Map);


        // ── 플레이어 아이콘 ──────────────────────────────────────

        private void UpdatePlayerIcon()
        {
            if (_playerIcon == null) return;

            bool visible = Cat(MapMarkerCategory.Player);
            if (_playerIcon.gameObject.activeSelf != visible)
                _playerIcon.gameObject.SetActive(visible);
            if (!visible) return;

            // PlayerIcon은 IconContainer의 형제 → 동일한 공식: panOffset + mapPos * zoom
            Vector2 mapPos = _config.WorldToMapImagePos(ToMapPosition(_player.transform.position), _mapDisplaySize);
            _playerIcon.anchoredPosition = _panOffset + mapPos * _currentZoom;
            _playerIcon.localRotation    = Quaternion.Euler(0f, 0f, -(_usesWorldCoordinates ? _player.transform.rotation : WorldCoordinates.ToSource(_viewRegionMapId, _player.transform.rotation)).eulerAngles.y);
        }

        /// <summary>
        /// 마을·포탈·NPC·적처럼 가 봐야 알 수 있는 아이콘은 안개 속에서 숨긴다(클릭 이동도 함께 막힌다).
        /// 퀘스트·사용자 마커는 길찾기 수단이라 이 경로를 쓰지 않는다.
        /// </summary>
        private void PlaceIconUnderFog(MinimapEntityIcon icon, Vector3 mapPosition, bool isVisible)
        {
            icon.UpdateIcon(_config.WorldToMapImagePos(mapPosition, _mapDisplaySize) * _currentZoom,
                isVisible && _fogOverlay.IsRevealed(mapPosition));
        }

        // ── 적 아이콘 ────────────────────────────────────────────

        private void UpdateEnemyIcons()
        {
            var toRemove = new List<MonsterActor>();
            foreach (var (monster, icon) in _enemyIconMap)
            {
                if (monster == null || icon == null) { toRemove.Add(monster); continue; }
                bool isDetected = monster.Detection?.HasTarget == true;
                icon.SetColor(isDetected ? _config.enemyDetected.color : _config.enemy.color);
                bool inRange = IsInProximity(monster.transform.position) && Cat(MapMarkerCategory.Enemy);
                PlaceIconUnderFog(icon, ToMapPosition(monster.transform.position), inRange);
            }
            CleanupDeadEntries(toRemove, _enemyIconMap);
        }

        // ── 일반 액터 아이콘 ─────────────────────────────────────

        private void UpdateActorIcons()
        {
            var toRemove = new List<GameActor>();
            foreach (var (actor, icon) in _actorIconMap)
            {
                if (actor == null || icon == null) { toRemove.Add(actor); continue; }
                bool inRange = IsInProximity(actor.transform.position) && Cat(MapMarkerCategory.Npc);
                PlaceIconUnderFog(icon, ToMapPosition(actor.transform.position), inRange);
            }
            CleanupDeadEntries(toRemove, _actorIconMap);
        }

        // ── 퀘스트 마커 ──────────────────────────────────────────

        private void UpdateQuestMarkers()
        {
            if (!_config.showQuestMarkers) return;
            foreach (var (locationId, icon) in _questIconMap)
            {
                if (!MinimapMarkerRegistry.TryGet(locationId, out var registrar) || icon == null) continue;
                icon.UpdateIcon(_config.WorldToMapImagePos(ToMapPosition(registrar.WorldPosition), _mapDisplaySize) * _currentZoom, Cat(MapMarkerCategory.QuestTarget));
            }
        }

        private void RefreshAllQuestMarkers()
        {
            if (IsBrowsing) return;
            foreach (var icon in _questIconMap.Values) if (icon) Destroy(icon.gameObject);
            _questIconMap.Clear();

            if (!_config.showQuestMarkers) return;
            var questManager = UISvc.Quest;
            if (questManager == null || !questManager.IsDBLoaded) return;

            foreach (var runtime in questManager.GetActiveQuests())
                foreach (var obj in runtime.GetActiveObjectives())
                    TryAddQuestMarker(obj);
        }

        private void TryAddQuestMarker(QuestObjectiveData objective)
        {
            if (!_config.showQuestMarkers) return;
            string locationId = QuestObjectiveMarker.ResolveLocationId(objective);
            if (string.IsNullOrEmpty(locationId) || _questIconMap.ContainsKey(locationId)) return;
            if (!MinimapMarkerRegistry.TryGet(locationId, out _)) return;

            var entry = _config.GetQuestMarkerEntry(objective);
            if (entry.sprite == null) return;

            var container = _questContainer != null ? _questContainer : _iconContainer;
            if (container == null) return;

            _questIconMap[locationId] = MinimapEntityIcon.CreateStatic(container, locationId, entry);
        }


        // ── 정적 마커 (마을·포탈·고정 NPC·Custom) ────────────────

        private void RefreshAllStaticMarkers()
        {
            foreach (var icon in _staticMarkerIconMap.Values) if (icon) Destroy(icon.gameObject);
            _staticMarkerIconMap.Clear();

            if (_config == null) return;

            foreach (var registrar in MinimapMarkerRegistry.GetAll())
            {
                if (registrar.MarkerType != MinimapMarkerType.QuestTarget)
                    AddStaticMarker(registrar);
            }
        }

        private void AddStaticMarker(MinimapMarkerRegistrar registrar)
        {
            if (IsBrowsing) return;
            if (_config == null) return;
            if (!_config.IsStaticMarkerVisible(registrar.MarkerType)) return;
            if (_staticMarkerIconMap.ContainsKey(registrar.LocationId)) return;
            if (_iconContainer == null) return;

            var entry = _config.GetStaticMarkerEntry(registrar.MarkerType);
            var icon  = MinimapEntityIcon.CreateStatic(_iconContainer, registrar.LocationId, entry);
            _staticMarkerIconMap[registrar.LocationId] = icon;

            if (registrar.MarkerType == MinimapMarkerType.Portal)
            {
                string locationId = registrar.LocationId;
                icon.OnClickEvent += _ => TeleportToPortal(locationId);
            }
        }

        private void TeleportToPortal(string locationId)
        {
            if (!MinimapMarkerRegistry.TryGet(locationId, out var registrar)) return;
            var portal = registrar.GetComponent<PortalActor>();
            if (portal == null) return;
            var player = UISvc.Actors?.Player;
            if (player == null) return;
            portal.TeleportPlayerHere(player);
        }

        private void UpdateStaticMarkers()
        {
            _tempRemoveIds.Clear();

            foreach (var (locationId, icon) in _staticMarkerIconMap)
            {
                if (icon == null) { _tempRemoveIds.Add(locationId); continue; }
                if (!MinimapMarkerRegistry.TryGet(locationId, out var registrar))
                { _tempRemoveIds.Add(locationId); continue; }
                PlaceIconUnderFog(icon, ToMapPosition(registrar.WorldPosition), Cat(MapMarkerCategory.StaticMarker));
            }

            foreach (var id in _tempRemoveIds)
            {
                if (_staticMarkerIconMap.TryGetValue(id, out var icon) && icon != null) Destroy(icon.gameObject);
                _staticMarkerIconMap.Remove(id);
            }
        }

        // ── 사용자 마커 ──────────────────────────────────────────

        private void AddUserMarker(UserMapMarker marker)
        {
            if (IsBrowsing) return;
            if (_config == null || !_config.showUserMarkers) return;
            if (_userMarkerIconMap.ContainsKey(marker.Id)) return;
            if (_iconContainer == null) return;

            var entry = _config.userMarker;
            var icon = MinimapEntityIcon.CreateStatic(
                _iconContainer,
                $"user_{marker.Id}",
                entry);
            int markerId = marker.Id;
            icon.OnClickEvent += _ => MinimapUserMarkerSystem.RemoveMarker(markerId);
            _userMarkerIconMap[marker.Id] = icon;
        }

        private void RemoveUserMarker(UserMapMarker marker)
        {
            if (!_userMarkerIconMap.TryGetValue(marker.Id, out var icon)) return;
            _userMarkerIconMap.Remove(marker.Id);
            if (icon != null) Destroy(icon.gameObject);
        }

        private void ClearUserMarkers()
        {
            foreach (var icon in _userMarkerIconMap.Values) if (icon) Destroy(icon.gameObject);
            _userMarkerIconMap.Clear();
        }

        private void UpdateUserMarkers()
        {
            if (_config == null || !_config.showUserMarkers) return;

            foreach (var (id, icon) in _userMarkerIconMap)
            {
                if (icon == null) continue;
                if (!MinimapUserMarkerSystem.TryGet(id, out var marker)) continue;
                icon.UpdateIcon(_config.WorldToMapImagePos(ToMapPosition(marker.WorldPosition), _mapDisplaySize) * _currentZoom, Cat(MapMarkerCategory.UserMarker));
            }
        }

        /// <summary>
        /// 맵 위에서 주 입력(좌클릭/패드 Submit)하면 해당 위치에 사용자 마커를 추가합니다.
        /// 사용자 마커 자체를 주 입력하면 제거됩니다.
        /// 마우스 우클릭은 기존의 근접 배치/제거 단축 동작을 유지합니다.
        /// </summary>
        private void OnMapPrimaryClick(PointerEventData e)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TryHandleDebugTeleportClick(e))
                return;
#endif

            if (!TryResolveUserMarkerPoint(e, out Vector2 localPoint))
                return;

            Vector3 worldPos = MapLocalPosToWorld(localPoint);
            MinimapUserMarkerSystem.AddMarker(worldPos);
        }

        private void OnMapRightClick(PointerEventData e)
        {
            if (!TryResolveUserMarkerPoint(e, out Vector2 localPoint))
                return;

            // 근처 사용자 마커가 있으면 제거
            float threshold = UserMarkerRemoveThresholdPx * _currentZoom;
            int   nearest   = FindNearestUserMarker(localPoint, threshold);
            if (nearest >= 0)
            {
                MinimapUserMarkerSystem.RemoveMarker(nearest);
                return;
            }

            // 없으면 해당 위치에 새 마커 추가
            Vector3 worldPos = MapLocalPosToWorld(localPoint);
            MinimapUserMarkerSystem.AddMarker(worldPos);
        }

        private bool TryResolveUserMarkerPoint(PointerEventData e, out Vector2 localPoint)
        {
            localPoint = default;

            if (IsBrowsing || _config == null || !_config.showUserMarkers)
                return false;

            return TryResolveMapLocalPoint(e, out localPoint);
        }

        /// <summary>포인터 스크린 좌표 → iconContainer 로컬 좌표</summary>
        private bool TryResolveMapLocalPoint(PointerEventData e, out Vector2 localPoint)
        {
            localPoint = default;

            if (_iconContainer == null || e == null)
                return false;

            Camera eventCamera = _canvas != null ? _canvas.worldCamera : null;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _iconContainer,
                e.position,
                eventCamera,
                out localPoint);
        }

        private int FindNearestUserMarker(Vector2 localPoint, float threshold)
        {
            int   bestId   = -1;
            float bestDist = threshold;

            foreach (var (id, icon) in _userMarkerIconMap)
            {
                if (icon == null) continue;
                float dist = Vector2.Distance(icon.GetComponent<RectTransform>().anchoredPosition, localPoint);
                if (dist < bestDist) { bestDist = dist; bestId = id; }
            }
            return bestId;
        }

        /// <summary>iconContainer 로컬 좌표 → 월드 XZ 좌표 (Y = 0)</summary>
        private Vector3 MapLocalPosToWorld(Vector2 localPoint)
        {
            Vector2 mapPos = localPoint / _currentZoom;
            Vector3 position = _config.MapImagePosToWorld(mapPos, _mapDisplaySize);
            return _usesWorldCoordinates ? position : WorldCoordinates.ToWorld(_viewRegionMapId, position);
        }

        // ── 이벤트 핸들러 ────────────────────────────────────────

        private void OnQuestStateChanged(QuestStateEventData data) => RefreshAllQuestMarkers();
        private void OnQuestObjectiveChanged(QuestObjectiveEventData data) => RefreshAllQuestMarkers();

        private void OnMarkerAdded(MinimapMarkerRegistrar registrar)
        {
            if (IsBrowsing) return;
            if (registrar.MarkerType == MinimapMarkerType.QuestTarget)
            {
                if (!_config.showQuestMarkers) return;
                var questManager = UISvc.Quest;
                if (questManager == null) return;
                foreach (var runtime in questManager.GetActiveQuests())
                    foreach (var obj in runtime.GetActiveObjectives())
                        if (QuestObjectiveMarker.ResolveLocationId(obj) == registrar.LocationId)
                            TryAddQuestMarker(obj);
            }
            else
            {
                AddStaticMarker(registrar);
            }
        }

        private void OnMarkerRemoved(MinimapMarkerRegistrar registrar)
        {
            if (registrar.MarkerType == MinimapMarkerType.QuestTarget)
            {
                if (!_questIconMap.TryGetValue(registrar.LocationId, out var icon)) return;
                _questIconMap.Remove(registrar.LocationId);
                if (icon != null) Destroy(icon.gameObject);
            }
            else
            {
                if (!_staticMarkerIconMap.TryGetValue(registrar.LocationId, out var icon)) return;
                _staticMarkerIconMap.Remove(registrar.LocationId);
                if (icon != null) Destroy(icon.gameObject);
            }
        }

        // ── 액터 등록/해제 ───────────────────────────────────────

        private void RegisterActor(GameActor actor)
        {
            if (IsBrowsing) return;
            if (actor is PlayerActor || actor.HasActorType(ActorType.Obstacle)) return;

            if (actor is MonsterActor monster)
            {
                if (!_config.showEnemies && !_showAllEnemiesOnMap) return;
                if (_enemyIconMap.ContainsKey(monster)) return;
                var entry = _config.enemy;
                if (entry.sprite == null || _iconContainer == null) return;
                _enemyIconMap[monster] = MinimapEntityIcon.Create(_iconContainer, monster, entry);
                return;
            }

            if (actor.HasActorType(ActorType.NPC) && !_config.showNpcs) return;
            if (!actor.HasActorType(ActorType.NPC) && !_config.showGathering) return;
            if (_actorIconMap.ContainsKey(actor)) return;

            var actorEntry = _config.GetActorIconEntry(actor.ActorType);
            if (actorEntry.sprite == null || _iconContainer == null) return;
            _actorIconMap[actor] = MinimapEntityIcon.Create(_iconContainer, actor, actorEntry);
        }

        private void UnregisterActor(GameActor actor)
        {
            if (actor is MonsterActor monster) { RemoveFromMap(monster, _enemyIconMap); return; }
            RemoveFromMap(actor, _actorIconMap);
        }

        private static void RemoveFromMap<T>(T key, Dictionary<T, MinimapEntityIcon> map)
        {
            if (!map.TryGetValue(key, out var icon)) return;
            map.Remove(key);
            if (icon != null) UnityEngine.Object.Destroy(icon.gameObject);
        }

        private void ClearAllIcons()
        {
            foreach (var icon in _enemyIconMap.Values)        if (icon) Destroy(icon.gameObject);
            foreach (var icon in _actorIconMap.Values)         if (icon) Destroy(icon.gameObject);
            foreach (var icon in _questIconMap.Values)         if (icon) Destroy(icon.gameObject);
            foreach (var icon in _staticMarkerIconMap.Values)  if (icon) Destroy(icon.gameObject);
            foreach (var icon in _userMarkerIconMap.Values)    if (icon) Destroy(icon.gameObject);
            _enemyIconMap.Clear();
            _actorIconMap.Clear();
            _questIconMap.Clear();
            _staticMarkerIconMap.Clear();
            _userMarkerIconMap.Clear();
        }

        // ── 유틸 ─────────────────────────────────────────────────

        private bool IsInProximity(Vector3 worldPos)
        {
            if (_entityProximityRadius <= 0f || _player == null) return true;
            float sqDist = (worldPos - _player.transform.position).sqrMagnitude;
            return sqDist <= _entityProximityRadius * _entityProximityRadius;
        }

        private static void CleanupDeadEntries<T>(List<T> toRemove, Dictionary<T, MinimapEntityIcon> map)
            where T : class
        {
            foreach (var dead in toRemove)
            {
                if (map.TryGetValue(dead, out var icon) && icon != null) UnityEngine.Object.Destroy(icon.gameObject);
                map.Remove(dead);
            }
        }
    }
}
