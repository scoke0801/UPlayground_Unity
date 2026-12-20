using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.Codex;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Path;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>종별 기록과 상대 전용 보정을 표시하는 Scene 레이어 몬스터 도감.</summary>
    public sealed class UI_Scene_MonsterCodex : UI_SceneBase
    {
        [Header("필터")]
        [SerializeField] private TMP_Dropdown _gradeFilter;
        [SerializeField] private TMP_Dropdown _elementFilter;

        [Header("목록")]
        [SerializeField] private Transform _listContent;
        [SerializeField] private UIMonsterCodexSlot _slotPrefab;
        [SerializeField] private UIEmptyStateView _emptyState;

        [Header("상세")]
        [SerializeField] private CanvasGroup _detailGroup;
        [SerializeField] private Image _portrait;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _description;
        [SerializeField] private TextMeshProUGUI _element;
        [SerializeField] private TextMeshProUGUI _progress;
        [SerializeField] private TextMeshProUGUI _bonuses;
        [SerializeField] private Button _closeButton;

        // 항목 생성 비용이 커서 한 프레임에 모두 만들면 탭 전환이 멈춘다. 화면에 보이는 수보다 크게 잡는다.
        private const int SlotsPerFrame = 12;

        private readonly List<UIMonsterCodexSlot> _spawned = new();
        private readonly List<UIMonsterCodexSlot> _pool = new();
        private readonly List<MonsterCodexEntryView> _filtered = new();
        private Coroutine _fillRoutine;
        private IReadOnlyList<MonsterCodexEntryView> _entries = Array.Empty<MonsterCodexEntryView>();
        private string _selectedActorId;
        private UIInventoryDetailScroll _notes;
        private ScrollRect _notesScroll;
        private Selectable _activeSlot;

        internal override bool HasMenuOverlay =>
            (_gradeFilter != null && _gradeFilter.IsExpanded) ||
            (_elementFilter != null && _elementFilter.IsExpanded);

        protected override bool BlocksLowerInput => true;

        protected override void Awake()
        {
            base.Awake();
            _notes = GetComponentInChildren<UIInventoryDetailScroll>(true);
            _notesScroll = _notes != null ? _notes.GetComponent<ScrollRect>() : null;
            _emptyState ??= GetComponentInChildren<UIEmptyStateView>(true);
            ConfigureMainPageShortcut(UIKeyType.MonsterCodex);
            NormalizeFullScreenLayout();
            _gradeFilter?.onValueChanged.AddListener(_ => RefreshList());
            _elementFilter?.onValueChanged.AddListener(_ => RefreshList());
            _closeButton?.onClick.AddListener(Hide);
            BuildFilterOptions();
        }

        protected override void OnShow()
        {
            NormalizeFullScreenLayout();
            base.OnShow();
            _entries = Svc.MonsterCodex?.GetAllEntries() ??
                       Array.Empty<MonsterCodexEntryView>();
            SetDetailVisible(false);
            RefreshList();
        }

        protected override void OnDispose()
        {
            _gradeFilter?.onValueChanged.RemoveAllListeners();
            _elementFilter?.onValueChanged.RemoveAllListeners();
            _closeButton?.onClick.RemoveListener(Hide);
            base.OnDispose();
        }

        public override bool PerformBackFunction()
        {
            if (HasMenuOverlay)
            {
                _gradeFilter?.Hide();
                _elementFilter?.Hide();
                return true;
            }
            if (_notes != null && UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject == _notes.gameObject && _activeSlot != null)
            {
                _activeSlot.Select();
                return true;
            }
            return base.PerformBackFunction();
        }

        private void BuildFilterOptions()
        {
            if (_gradeFilter != null)
            {
                _gradeFilter.ClearOptions();
                var labels = new List<string> { "전체 등급" };
                foreach (MonsterActorGrade grade in Enum.GetValues(typeof(MonsterActorGrade)))
                    labels.Add(GradeLabel(grade));
                _gradeFilter.AddOptions(labels);
            }

            if (_elementFilter != null)
            {
                _elementFilter.ClearOptions();
                var labels = new List<string> { "전체 속성" };
                foreach (CombatElement element in Enum.GetValues(typeof(CombatElement)))
                    labels.Add(UICombatElementDisplay.Label(element));
                _elementFilter.AddOptions(labels);
            }
        }

        private static string GradeLabel(MonsterActorGrade grade) => grade switch
        {
            MonsterActorGrade.Normal => "일반",
            MonsterActorGrade.Elite => "정예",
            MonsterActorGrade.Boss => "우두머리",
            MonsterActorGrade.Weak => "하급",
            _ => "알 수 없음",
        };

        private void RefreshList()
        {
            if (_fillRoutine != null)
                StopCoroutine(_fillRoutine);
            _fillRoutine = null;
            _spawned.Clear();
            _activeSlot = null;

            _filtered.Clear();
            foreach (MonsterCodexEntryView view in _entries)
            {
                if (view != null && MatchesFilters(view))
                    _filtered.Add(view);
            }

            // 이미 만든 항목은 다시 묶기만 하므로 한 번에 처리한다.
            ShowSlots(Mathf.Max(SlotsPerFrame, _pool.Count));
            for (int i = _spawned.Count; i < _pool.Count; i++)
                _pool[i].gameObject.SetActive(false);

            MonsterCodexEntryView first = _filtered.Count > 0 ? _filtered[0] : null;

            if (_spawned.Count == 0)
            {
                _emptyState?.Show(
                    "조건에 맞는 기록이 없습니다",
                    "다른 필터를 선택하거나 새로운 적을 만나 보세요.");
            }
            else
            {
                _emptyState?.Hide();
            }

            if (!string.IsNullOrEmpty(_selectedActorId))
            {
                foreach (MonsterCodexEntryView view in _filtered)
                {
                    if (view.actorId == _selectedActorId)
                    {
                        first = view;
                        break;
                    }
                }
            }

            if (first != null)
                Select(first);
            else
                SetDetailVisible(false);

            RebuildNavigation();
            RebuildLayout();

            if (_spawned.Count < _filtered.Count)
                _fillRoutine = StartCoroutine(FillRemainingSlots());
        }

        private void ShowSlots(int count)
        {
            count = Mathf.Min(count, _filtered.Count);
            while (_spawned.Count < count)
            {
                int index = _spawned.Count;
                if (index == _pool.Count)
                    _pool.Add(Instantiate(_slotPrefab, _listContent));

                UIMonsterCodexSlot slot = _pool[index];
                slot.gameObject.SetActive(true);
                slot.Bind(_filtered[index], Select);
                _spawned.Add(slot);

                // 선택해 둔 기록이 나중 묶음에 있으면 만들어질 때 표시한다.
                if (slot.ActorId == _selectedActorId)
                {
                    slot.SetSelected(true);
                    _activeSlot = slot.Selectable;
                }
            }
        }

        private IEnumerator FillRemainingSlots()
        {
            while (_spawned.Count < _filtered.Count)
            {
                yield return null;
                ShowSlots(_spawned.Count + SlotsPerFrame);
            }

            RebuildNavigation();
            _fillRoutine = null;
        }

        private void RebuildNavigation()
        {
            var slots = new List<Selectable>();
            foreach (UIMonsterCodexSlot slot in _spawned)
            {
                if (slot != null && slot.Selectable != null)
                    slots.Add(slot.Selectable);
            }
            UIFocusNavigation.ConfigureVertical(slots);

            var filters = new Selectable[] { _gradeFilter, _elementFilter, _closeButton };
            UIFocusNavigation.ConfigureHorizontal(filters);
            Selectable firstFilter = UIFocusNavigation.FirstNavigable(filters);

            foreach (Selectable slot in slots)
            {
                Navigation navigation = slot.navigation;
                navigation.selectOnUp ??= firstFilter;
                navigation.selectOnRight = _notes;
                slot.navigation = navigation;
            }

            Selectable initial = _activeSlot ?? firstFilter;
            foreach (Selectable filter in filters)
            {
                if (filter == null) continue;
                Navigation navigation = filter.navigation;
                navigation.selectOnDown = _activeSlot;
                filter.navigation = navigation;
            }
            SetDefaultFocus(initial, IsVisible);
        }

        private void RebuildLayout()
        {
            Canvas.ForceUpdateCanvases();
            if (_sceneContent != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_sceneContent);
            if (_listContent is RectTransform listRect)
                LayoutRebuilder.ForceRebuildLayoutImmediate(listRect);
        }

        private void NormalizeFullScreenLayout()
        {
            if (_rectTransform != null)
            {
                _rectTransform.anchorMin = Vector2.zero;
                _rectTransform.anchorMax = Vector2.one;
                _rectTransform.pivot = new Vector2(0.5f, 0.5f);
                _rectTransform.anchoredPosition = Vector2.zero;
                _rectTransform.offsetMin = Vector2.zero;
                _rectTransform.offsetMax = Vector2.zero;
                _rectTransform.localScale = Vector3.one;
            }

            if (_sceneContent != null)
            {
                const float safeInset = 0f;
                _sceneContent.anchorMin = Vector2.zero;
                _sceneContent.anchorMax = Vector2.one;
                _sceneContent.pivot = new Vector2(0.5f, 0.5f);
                _sceneContent.anchoredPosition = Vector2.zero;
                _sceneContent.offsetMin = new Vector2(safeInset, safeInset);
                _sceneContent.offsetMax = new Vector2(-safeInset, -safeInset);
                _sceneContent.localScale = Vector3.one;
            }
        }

        private bool MatchesFilters(MonsterCodexEntryView view)
        {
            if (_gradeFilter != null && _gradeFilter.value > 0)
            {
                MonsterActorGrade selected =
                    (MonsterActorGrade)(_gradeFilter.value - 1);
                if (view.grade != selected)
                    return false;
            }

            if (_elementFilter != null && _elementFilter.value > 0)
            {
                CombatElement selected = (CombatElement)(_elementFilter.value - 1);
                if (view.element != selected)
                    return false;
            }

            return true;
        }

        private void Select(MonsterCodexEntryView view)
        {
            _selectedActorId = view.actorId;
            foreach (UIMonsterCodexSlot slot in _spawned)
            {
                bool selected = slot.ActorId == view.actorId;
                slot.SetSelected(selected);
                if (selected) _activeSlot = slot.Selectable;
            }
            if (_notes != null)
            {
                _notes.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = _activeSlot,
                    selectOnUp = _closeButton
                };
                UIFocusNavigation.ResetScrollToTop(_notesScroll);
            }

            SetDetailVisible(true);
            bool discovered = view.discovered;
            if (_portrait != null)
            {
                _portrait.sprite = view.portrait;
                _portrait.enabled = view.portrait != null;
                _portrait.color = discovered ? Color.white : Color.black;
            }
            if (_name != null) _name.text = discovered ? view.displayName : "미발견";
            if (_description != null) _description.text = discovered ? view.description : "아직 만난 적이 없습니다.";
            if (_progress != null)
            {
                _progress.text = discovered
                    ? $"기록 {view.recordRatio * 100f:0}% ({view.killCount:N0}/{view.fullRecordKillCount:N0})"
                    : "기록 0%";
            }
            if (_element != null)
            {
                _element.text = !discovered
                    ? "속성: ?"
                    : view.elementAssignmentMode == CombatElementAssignmentMode.RandomPerNewGame &&
                      view.element == CombatElement.None
                        ? "속성: ?"
                        : UICombatElementDisplay.RichLabel(view.element);
                _element.color = discovered && view.element != CombatElement.None
                    ? UICombatElementDisplay.Color(view.element)
                    : Color.white;
            }
            if (_bonuses != null)
            {
                _bonuses.text = discovered
                    ? $"경험치 +{(view.ExpMultiplier - 1f) * 100f:0.#}%\n" +
                      $"가하는 피해 +{(view.DamageDealtMultiplier - 1f) * 100f:0.#}%\n" +
                      $"입는 피해 {(view.DamageTakenMultiplier - 1f) * 100f:0.#}%"
                    : string.Empty;
            }
        }

        private void SetDetailVisible(bool visible)
        {
            if (_detailGroup == null)
                return;
            _detailGroup.alpha = visible ? 1f : 0f;
            _detailGroup.interactable = visible;
            _detailGroup.blocksRaycasts = visible;
        }
    }
}
