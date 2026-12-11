using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UPlayGround.Data.Quest;
using UPlayGround.Data.UI;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    public sealed class UI_Scene_GuildQuestBoard : UI_SceneBase
    {
        [SerializeField] private QuestSO[] _offers = Array.Empty<QuestSO>();
        [SerializeField] private Transform _offerList;
        [SerializeField] private Button _offerTemplate;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _posting;
        [SerializeField] private TextMeshProUGUI _description;
        [SerializeField] private TextMeshProUGUI _objective;
        [SerializeField] private TextMeshProUGUI _reward;
        [SerializeField] private Button _accept;
        [SerializeField] private Button _close;
        [SerializeField] private MinimapIconConfigSO _mapConfig;
        [SerializeField] private RawImage _map;
        [SerializeField] private Image _mapPinTemplate;
        [SerializeField] private GameObject _pagination;
        [SerializeField] private Button _previousPage;
        [SerializeField] private Button _nextPage;
        [SerializeField] private TextMeshProUGUI _pageRange;

        private const int DefaultPageSize = 3;
        private readonly List<Button> _offerButtons = new();
        private readonly List<QuestSO> _availableOffers = new();
        private readonly List<QuestSO> _pageOffers = new();
        private readonly List<(QuestSO Quest, Image Icon, Vector2 Uv, Color Color)> _mapPins = new();
        private IQuestFlowService _quests;
        private GuildQuestDesk _desk;
        private QuestSO _selected;
        private Action _restorePresentation;
        private bool _waitingForView;
        private bool _accepted;
        private int _pageIndex;
        private int _pageSize = DefaultPageSize;
        private int PageCount => (_availableOffers.Count + _pageSize - 1) / _pageSize;

        protected override bool BlocksLowerInput => true;

        protected override void Awake()
        {
            base.Awake();
            _accept.onClick.AddListener(Accept);
            _close.onClick.AddListener(Hide);
            _previousPage.onClick.AddListener(() => ChangePage(-1));
            _nextPage.onClick.AddListener(() => ChangePage(1));
        }

        protected override void OnShow()
        {
            _waitingForView = true;
            _accepted = false;
            SetInteractable(false);
            _sceneContent.gameObject.SetActive(false);
        }

        public void Begin(IQuestFlowService quests, GuildQuestDesk desk, Action restorePresentation)
        {
            _quests = quests;
            _desk = desk;
            _restorePresentation = restorePresentation;
            _pageIndex = 0;
            _pageSize = desk != null && desk.Capacity > 0 ? desk.Capacity : DefaultPageSize;

            var availableIds = new HashSet<string>(StringComparer.Ordinal);
            var available = UISvc.Quest?.GetAvailableQuests();
            if (available != null)
            {
                foreach (QuestSO quest in available)
                    availableIds.Add(quest.questId);
            }
            foreach (QuestSO quest in _offers)
            {
                if (quest != null && availableIds.Remove(quest.questId))
                    _availableOffers.Add(quest);
            }

            SetPageOffers();
        }

        public void Reveal()
        {
            if (!_waitingForView || !IsVisible)
                return;

            _waitingForView = false;
            _sceneContent.gameObject.SetActive(true);
            PopulatePage();
            SetInteractable(true);
            base.OnShow();
            SetDefaultFocus(_offerButtons.Count > 0 ? _offerButtons[0] : _close, ensureSelection: true);
        }

        private void SetPageOffers()
        {
            _pageOffers.Clear();
            int start = _pageIndex * _pageSize;
            int end = Mathf.Min(start + _pageSize, _availableOffers.Count);
            for (int i = start; i < end; i++)
                _pageOffers.Add(_availableOffers[i]);

            if (_desk != null)
                _desk.Show(_pageOffers);
        }

        private void ChangePage(int offset)
        {
            int nextIndex = _pageIndex + offset;
            if (_waitingForView || !IsVisible || nextIndex < 0 || nextIndex >= PageCount)
                return;

            GameObject focused = EventSystem.current?.currentSelectedGameObject;
            _pageIndex = nextIndex;
            ClearPage();
            SetPageOffers();
            PopulatePage();

            Button first = _offerButtons[0];
            SetDefaultFocus(first);
            if ((_previousPage.gameObject == focused && !_previousPage.interactable)
                || (_nextPage.gameObject == focused && !_nextPage.interactable))
                first.Select();
        }

        private void PopulatePage()
        {
            foreach (QuestSO quest in _pageOffers)
            {
                Button button = Instantiate(_offerTemplate, _offerList);
                button.GetComponentInChildren<TextMeshProUGUI>(true).text = quest.questName;
                button.onClick.AddListener(() =>
                {
                    PlayDefaultButtonSound();
                    Select(quest);
                    _accept.Select();
                });
                if (button.TryGetComponent(out UICommonButton feedback))
                    feedback.Selected += () => Select(quest);
                button.gameObject.SetActive(true);
                _offerButtons.Add(button);
            }

            int pageCount = PageCount;
            _pagination.SetActive(pageCount > 1);
            _previousPage.interactable = _pageIndex > 0;
            _nextPage.interactable = _pageIndex + 1 < pageCount;
            int start = _pageIndex * _pageSize;
            _pageRange.text = pageCount > 1 ? $"{start + 1}~{start + _pageOffers.Count} / {_availableOffers.Count}" : string.Empty;
            BuildMap();
            Select(_pageOffers.Count > 0 ? _pageOffers[0] : null);
        }

        private void Select(QuestSO quest)
        {
            _selected = quest;
            _title.text = quest != null ? quest.questName : "받을 수 있는 의뢰가 없습니다.";
            _posting.text = GuildQuestOfferText.Details(quest);
            _description.text = quest != null ? quest.questDescription : string.Empty;
            _objective.text = quest != null && quest.objectives.Count > 0
                ? quest.objectives[0].description
                : string.Empty;
            _reward.text = GuildQuestOfferText.Reward(quest);
            _accept.interactable = quest != null;

            if (_desk != null)
                _desk.Select(_pageOffers.IndexOf(quest));

            foreach (var pin in _mapPins)
            {
                bool selected = pin.Quest == quest;
                Color color = pin.Color;
                color.a *= selected ? 1f : 0.58f;
                pin.Icon.color = color;
                pin.Icon.rectTransform.localScale = selected ? Vector3.one : Vector3.one * .8f;
                if (selected)
                    pin.Icon.rectTransform.SetAsLastSibling();
            }
        }

        private void BuildMap()
        {
            if (_mapConfig == null || _mapConfig.backgroundSprite == null || _map == null || _mapPinTemplate == null)
                return;

            _map.texture = _mapConfig.backgroundSprite.texture;
            _map.uvRect = new Rect(0f, 0f, 1f, 1f);
            Vector2 min = Vector2.one;
            Vector2 max = Vector2.zero;

            foreach (QuestSO quest in _pageOffers)
            {
                foreach (QuestObjectiveData objective in quest.objectives)
                {
                    if (string.IsNullOrEmpty(objective.markerLocationId)
                        || !MinimapMarkerRegistry.TryGet(objective.markerLocationId, out var marker)
                        || marker == null)
                        continue;

                    Vector2 uv = _mapConfig.WorldToMapImagePos(marker.WorldPosition, Vector2.one)
                                 + Vector2.one * .5f;
                    if (uv.x < 0f || uv.x > 1f || uv.y < 0f || uv.y > 1f)
                        continue;

                    var icon = Instantiate(_mapPinTemplate, _map.rectTransform);
                    var style = _mapConfig.questTarget;
                    if (_mapConfig.questMarkerIconSet != null)
                    {
                        _mapConfig.questMarkerIconSet.Resolve(objective.type, objective.markerIntent,
                            out style.sprite, out style.color);
                    }
                    if (style.sprite != null)
                        icon.sprite = style.sprite;
                    _mapPins.Add((quest, icon, uv, style.color));
                    min = Vector2.Min(min, uv);
                    max = Vector2.Max(max, uv);
                }
            }

            if (_mapPins.Count == 0)
                return;

            Canvas.ForceUpdateCanvases();
            Vector2 displaySize = _map.rectTransform.rect.size;
            float aspect = Mathf.Clamp(displaySize.x / Mathf.Max(1f, displaySize.y)
                                        / _mapConfig.GetBackgroundAspect(), .5f, 3f);
            const float padding = .02f;
            Vector2 spread = max - min + Vector2.one * padding;
            float height = Mathf.Min(1f, Mathf.Max(spread.y, spread.x / aspect));
            Vector2 size = new(Mathf.Min(1f, height * aspect), height);
            Vector2 lower = (min + max - size) * .5f;
            lower.x = Mathf.Clamp(lower.x, 0f, 1f - size.x);
            lower.y = Mathf.Clamp(lower.y, 0f, 1f - size.y);
            _map.uvRect = new Rect(lower, size);

            foreach (var pin in _mapPins)
            {
                Vector2 mapPosition = new((pin.Uv.x - lower.x) / size.x, (pin.Uv.y - lower.y) / size.y);
                RectTransform rect = pin.Icon.rectTransform;
                rect.anchorMin = mapPosition;
                rect.anchorMax = mapPosition;
                rect.anchoredPosition = Vector2.zero;
                pin.Icon.gameObject.SetActive(true);
            }
        }

        private void Accept()
        {
            if (_accepted || _selected == null)
                return;

            string questId = _selected.questId;
            if (_quests?.AcceptQuest(questId) != true)
            {
                _description.text = "지금은 이 의뢰를 받을 수 없습니다.";
                _accept.interactable = false;
                return;
            }

            _accepted = true;
            _accept.interactable = false;
            if (_quests.GetQuestStatus(questId) == QuestStatus.Active)
                _quests.TrackQuest(questId);
            Hide();
        }

        public override bool PerformBackFunction()
        {
            Hide();
            return false;
        }

        public override void Hide()
        {
            _waitingForView = false;
            SetInteractable(false);
            base.Hide();
        }

        protected override void OnHide()
        {
            ReleasePresentation();
            ClearPage();
            base.OnHide();
        }

        private void ClearPage()
        {
            foreach (Button button in _offerButtons)
            {
                button.gameObject.SetActive(false);
                Destroy(button.gameObject);
            }
            _offerButtons.Clear();
            foreach (var pin in _mapPins)
            {
                pin.Icon.gameObject.SetActive(false);
                Destroy(pin.Icon.gameObject);
            }
            _mapPins.Clear();
        }

        protected override void OnDispose()
        {
            ReleasePresentation();
            base.OnDispose();
        }

        private void ReleasePresentation()
        {
            Action restore = _restorePresentation;
            _restorePresentation = null;
            _quests = null;
            _selected = null;
            _availableOffers.Clear();
            _pageOffers.Clear();
            if (_desk != null)
                _desk.Select(-1);
            _desk = null;
            restore?.Invoke();
        }
    }
}
