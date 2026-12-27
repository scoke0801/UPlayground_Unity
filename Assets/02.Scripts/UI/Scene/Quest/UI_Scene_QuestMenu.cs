using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.Quest;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Path;
using UPlayGround.InputDefine;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>
    /// 퀘스트 UI — Popup 레이어
    ///
    /// 레이아웃:
    ///   왼쪽 : 상태 탭(수락가능/진행중/완료/실패) + 퀘스트 리스트
    ///   오른쪽: 상세(제목/상태/설명 + 목표 + 보상 + 추적/완료/포기 버튼)
    ///
    /// UIPrefabDatabase 키: "Quest" (UIKeyType.Quest)
    /// 프리팹 구조는 "UPlayGround/UI 에디터"의 퀘스트 빌더로 생성하거나 갱신한다.
    /// </summary>
    public class UI_Scene_QuestMenu : UI_SceneBase
    {
        // ──── 카테고리 탭 ────
        [Header("상태 탭")]
        [SerializeField] private UITabGroup _tabGroup;
        [SerializeField] private TextMeshProUGUI _txtCountAvailable;
        [SerializeField] private TextMeshProUGUI _txtCountActive;
        [SerializeField] private TextMeshProUGUI _txtCountCompleted;
        [SerializeField] private TextMeshProUGUI _txtCountFailed;

        // ──── 리스트 ────
        [Header("퀘스트 리스트")]
        [SerializeField] private Transform    _questListContent;
        [SerializeField] private UIQuestSlot _questSlotPrefab;
        [SerializeField] private UIEmptyStateView _emptyState;

        // ──── 상세 ────
        [Header("퀘스트 상세")]
        [SerializeField] private GameObject      _detailPanel;
        [SerializeField] private CanvasGroup     _detailPanelGroup;
        [SerializeField] private TextMeshProUGUI _txtQuestTitle;
        [SerializeField] private TextMeshProUGUI _txtStatusBadge;
        [SerializeField] private TextMeshProUGUI _txtQuestDesc;
        [SerializeField] private Transform             _objectiveContent;
        [SerializeField] private UIQuestObjectiveSlot  _objectiveSlotPrefab;
        [SerializeField] private GameObject      _rewards;
        [SerializeField] private GameObject      _rewardTotals;
        [SerializeField] private TextMeshProUGUI _txtRewardGold;
        [SerializeField] private TextMeshProUGUI _txtRewardExp;
        [SerializeField] private Transform          _rewardItemContent;
        [SerializeField] private UIQuestRewardSlot _rewardItemSlotPrefab;

        // ──── 버튼 ────
        [Header("조작")]
        [SerializeField] private Button          _btnTrack;
        [SerializeField] private TextMeshProUGUI _txtTrackButton;
        [SerializeField] private Button          _btnComplete;
        [SerializeField] private Button          _btnAbandon;
        [SerializeField] private Button          _btnClose;

        // ──── 런타임 상태 ────
        private readonly List<UIQuestSlot>          _spawnedSlots      = new List<UIQuestSlot>();
        private readonly List<UIQuestObjectiveSlot> _spawnedObjectives = new List<UIQuestObjectiveSlot>();
        private readonly List<UIQuestRewardSlot>    _spawnedRewards    = new List<UIQuestRewardSlot>();

        private QuestStatus _currentTab       = QuestStatus.Available;
        private string      _selectedQuestId  = null;
        private QuestStatus _selectedStatus   = QuestStatus.Active;

        // 탭 인덱스 → 상태 매핑 (프리팹의 탭 배치 순서와 반드시 일치)
        private static readonly QuestStatus[] TabOrder =
        {
            QuestStatus.Available,
            QuestStatus.Active,
            QuestStatus.Completed,
            QuestStatus.Failed,
        };

        // ──────────────────────────────────────────────────────────
        #region UI_Base 생명주기

        private ScrollRect _detailScroll;
        private GameObject _confirm;
        private Button _cancel;
        private Button _accept;
        private TextMeshProUGUI _question;
        private string _pendingQuest;
        private int _recipientIndex = -1;
        private string _acceptText;
        private string _cancelText;
        internal override bool HasMenuOverlay => _pendingQuest != null;

        protected override void Awake()
        {
            base.Awake();
            _detailScroll = _detailPanel?.GetComponent<ScrollRect>();
            _confirm = transform.Find("AbandonConfirm")?.gameObject;
            if (_confirm != null)
            {
                _question = _confirm.transform.Find("Panel/Question").GetComponent<TextMeshProUGUI>();
                var choices = _confirm.transform.Find("Panel/Choices");
                _cancel = choices.Find("Cancel").GetComponent<Button>();
                _accept = choices.Find("Accept").GetComponent<Button>();
                _acceptText = _accept.GetComponentInChildren<TMP_Text>(true)?.text;
                _cancelText = _cancel.GetComponentInChildren<TMP_Text>(true)?.text;
                _cancel.onClick.AddListener(() =>
                {
                    if (_recipientIndex >= 0) SelectRecipient(_recipientIndex + 1);
                    else ResolveAbandon(false);
                });
                _accept.onClick.AddListener(() => ResolveAbandon(true));
            }

            _emptyState ??= GetComponentInChildren<UIEmptyStateView>(true);

            if (_tabGroup != null)
                _tabGroup.SelectionChanged += OnTabSelected;

            _btnTrack?.onClick.AddListener(OnClickTrack);
            _btnComplete?.onClick.AddListener(OnClickComplete);
            _btnAbandon?.onClick.AddListener(OnClickAbandon);
            _btnClose?.onClick.AddListener(Hide);
            ConfigureTabShortcuts(subTabs: _tabGroup);
            ConfigureMainPageShortcut(UIKeyType.Quest);
        }

        protected override bool BlocksLowerInput => true;

        protected override void OnShow()
        {
            base.OnShow();
            _pendingQuest = null;
            ResetRecipient();
            _confirm?.SetActive(false);

            _selectedQuestId = null;
            _currentTab = UISvc.Quest != null && CountEnumerable(UISvc.Quest.GetActiveQuests()) > 0
                ? QuestStatus.Active : QuestStatus.Available;

            SetDetailVisible(false);
            RefreshTabCounts();

            if (_tabGroup != null)
            {
                _tabGroup.Select(IndexOfTab(_currentTab));
            }
            else
            {
                RefreshList(); // 그룹 미연결 폴백
            }
        }

        protected override void OnDispose()
        {
            base.OnDispose();

            if (_tabGroup != null)
                _tabGroup.SelectionChanged -= OnTabSelected;
        }

        public override bool PerformBackFunction()
        {
            if (HasMenuOverlay)
            {
                ResolveAbandon(false);
                return true;
            }
            Hide();
            return false;
        }

        protected override void Update()
        {
            base.Update();
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region 탭 / 리스트

        // UITabGroup 선택 콜백 (탭 클릭 및 초기 Select 모두 여기로 들어온다)
        private void OnTabSelected(int index)
        {
            if (index < 0 || index >= TabOrder.Length) return;
            SetTab(TabOrder[index]);
        }

        private static int IndexOfTab(QuestStatus status)
        {
            for (int i = 0; i < TabOrder.Length; i++)
                if (TabOrder[i] == status) return i;
            return 0;
        }

        private void SetTab(QuestStatus tab)
        {
            _currentTab      = tab;
            _selectedQuestId = null;

            SetDetailVisible(false);

            RefreshList();
        }

        private void RefreshTabCounts()
        {
            if (UISvc.Quest == null) return;

            SetCount(_txtCountAvailable, UISvc.Quest.GetAvailableQuests().Count);
            SetCount(_txtCountActive,    CountEnumerable(UISvc.Quest.GetActiveQuests()));
            SetCount(_txtCountCompleted, UISvc.Quest.GetCompletedQuests().Count);
            SetCount(_txtCountFailed,    UISvc.Quest.GetFailedQuests().Count);
        }

        private void RefreshList()
        {
            ClearSlots();

            var qm = UISvc.Quest;
            if (qm == null) return;

            switch (_currentTab)
            {
                case QuestStatus.Available:
                    foreach (var so in qm.GetAvailableQuests())  AddSlot(so, QuestStatus.Available);
                    break;
                case QuestStatus.Active:
                    foreach (var rt in qm.GetActiveQuests())     AddSlot(rt.QuestSO, QuestStatus.Active);
                    break;
                case QuestStatus.Completed:
                    foreach (var so in qm.GetCompletedQuests())  AddSlot(so, QuestStatus.Completed);
                    break;
                case QuestStatus.Failed:
                    foreach (var so in qm.GetFailedQuests())     AddSlot(so, QuestStatus.Failed);
                    break;
            }

            if (_spawnedSlots.Count == 0)
            {
                _emptyState?.Show(
                    EmptyStateTitle(_currentTab),
                    EmptyStateHint(_currentTab));
            }
            else
            {
                _emptyState?.Hide();
            }

            // 선택 상태 복원 (탭 내에 여전히 존재하면)
            bool stillPresent = false;
            foreach (var slot in _spawnedSlots)
            {
                bool selected = slot.QuestId == _selectedQuestId;
                slot.SetSelected(selected);
                stillPresent |= selected;
            }

            if (!stillPresent)
            {
                _selectedQuestId = null;

                // 선택된 퀘스트가 없으면 리스트의 첫 대상 퀘스트를 자동 선택
                if (_spawnedSlots.Count > 0)
                    OnQuestSlotClicked(_spawnedSlots[0].QuestId, _currentTab);
                else
                    SetDetailVisible(false);
            }

            RebuildNavigation();
        }

        private static string EmptyStateTitle(QuestStatus status) => status switch
        {
            QuestStatus.Available => "새로 시작할 임무가 없습니다",
            QuestStatus.Active => "진행 중인 임무가 없습니다",
            QuestStatus.Completed => "아직 완료한 임무가 없습니다",
            QuestStatus.Failed => "놓친 임무가 없습니다",
            _ => "표시할 임무가 없습니다",
        };

        private static string EmptyStateHint(QuestStatus status) => status switch
        {
            QuestStatus.Available => "세계를 탐험하고 사람들의 이야기에 귀 기울여 보세요.",
            QuestStatus.Active => "수락 가능한 임무에서 새로운 목표를 선택할 수 있습니다.",
            QuestStatus.Completed => "임무를 마치면 이곳에 기록됩니다.",
            QuestStatus.Failed => string.Empty,
            _ => string.Empty,
        };

        private void AddSlot(QuestSO so, QuestStatus status)
        {
            if (so == null) return;

            var slot = Instantiate(_questSlotPrefab, _questListContent);
            bool tracked = UISvc.Quest.IsQuestTracked(so.questId);
            slot.Init(so, status, tracked, this);
            _spawnedSlots.Add(slot);
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region 선택 / 상세

        public void OnQuestSlotClicked(string questId, QuestStatus status)
        {
            if (HasMenuOverlay || _selectedQuestId == questId) return;
            _selectedQuestId = questId;
            _selectedStatus  = status;
            if (_detailScroll != null)
            {
                _detailScroll.StopMovement();
                _detailScroll.content.anchoredPosition = Vector2.zero;
            }

            foreach (var slot in _spawnedSlots)
                slot.SetSelected(slot.QuestId == questId);

            ShowDetail(questId, status);
            RebuildNavigation(false);
        }

        private void RebuildNavigation(bool reset = true)
        {
            var tabs = new List<Selectable>();
            if (_tabGroup != null)
            {
                for (int i = 0; i < _tabGroup.TabCount; i++)
                {
                    Button button = _tabGroup.GetTab(i)?.Button;
                    if (button != null)
                        tabs.Add(button);
                }
            }
            UIFocusNavigation.ConfigureHorizontal(tabs, wrap: true);

            var slotSelectables = new List<Selectable>();
            foreach (UIQuestSlot slot in _spawnedSlots)
            {
                if (slot != null && slot.Selectable != null)
                    slotSelectables.Add(slot.Selectable);
            }
            UIFocusNavigation.ConfigureVertical(slotSelectables);

            var actions = new Selectable[]
            {
                _btnTrack,
                _btnComplete,
                _btnAbandon,
            };
            UIFocusNavigation.ConfigureHorizontal(actions);
            Selectable firstAction = UIFocusNavigation.FirstNavigable(actions);
            Selectable firstSlot = slotSelectables.Count > 0 ? slotSelectables[0] : null;
            Selectable selectedTab = _tabGroup?.GetTab(_tabGroup.SelectedIndex)?.Button;
            foreach (Selectable tab in tabs)
            {
                Navigation navigation = tab.navigation;
                navigation.selectOnDown = firstSlot ?? firstAction;
                tab.navigation = navigation;
            }

            for (int i = 0; i < slotSelectables.Count; i++)
            {
                Selectable slot = slotSelectables[i];
                Navigation navigation = slot.navigation;
                if (i == 0)
                    navigation.selectOnUp = selectedTab ?? (tabs.Count > 0 ? tabs[0] : null);
                navigation.selectOnRight = firstAction ?? _detailScroll?.verticalScrollbar;
                slot.navigation = navigation;
            }

            Selectable selectedSlot = null;
            foreach (UIQuestSlot slot in _spawnedSlots)
            {
                if (slot != null && slot.QuestId == _selectedQuestId)
                {
                    selectedSlot = slot.Selectable;
                    break;
                }
            }

            var scrollBar = _detailScroll?.verticalScrollbar;
            if (scrollBar != null)
            {
                scrollBar.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = selectedSlot
                };
            }

            foreach (Selectable action in actions)
            {
                if (action == null)
                    continue;
                Navigation navigation = action.navigation;
                navigation.selectOnLeft ??= selectedSlot;
                navigation.selectOnUp = scrollBar;
                action.navigation = navigation;
            }

            Selectable initial = selectedSlot ?? firstSlot
                ?? selectedTab ?? (tabs.Count > 0 ? tabs[0] : firstAction);
            SetDefaultFocus(initial, reset && IsVisible);
        }

        private void ShowDetail(string questId, QuestStatus status)
        {
            var qm = UISvc.Quest;
            var so = qm?.GetQuestData(questId);
            if (so == null) return;

            SetDetailVisible(true);

            _txtQuestTitle.text  = so.questName;
            if (_txtStatusBadge != null) _txtStatusBadge.text = StatusLabel(status);
            if (_txtQuestDesc != null)
            {
                _txtQuestDesc.text = so.questDescription;
                if (so.reward?.growthPoints > 0)
                    _txtQuestDesc.text += $"\n\n보상  {GuildQuestOfferText.Growth(so.reward)}";
            }

            var runtime = qm.GetActiveQuestRuntime(questId);

            // 목표
            ClearObjectives();
            foreach (var obj in so.objectives)
            {
                if (!QuestObjectiveVisibility.IsVisible(
                        so,
                        runtime,
                        obj,
                        revealAll: status == QuestStatus.Completed))
                {
                    continue;
                }

                int current = ResolveObjectiveProgress(runtime, obj, status);
                var slot = Instantiate(_objectiveSlotPrefab, _objectiveContent);
                slot.Init(obj, current);
                _spawnedObjectives.Add(slot);
            }

            RefreshRewards(so.reward);
            RefreshDetailButtons(so, status, runtime);
        }

        private void RefreshRewards(QuestRewardData reward)
        {
            ClearRewards();
            bool gold = reward != null && reward.gold > 0;
            bool exp = reward != null && reward.exp > 0;
            _rewardTotals.SetActive(gold || exp);
            _txtRewardGold.transform.parent.gameObject.SetActive(gold);
            _txtRewardExp.transform.parent.gameObject.SetActive(exp);
            if (gold) _txtRewardGold.text = reward.gold.ToString("N0");
            if (exp) _txtRewardExp.text = reward.exp.ToString("N0");

            if (reward?.items != null)
            {
                foreach (var item in reward.items)
                {
                    if (item == null || item.count <= 0) continue;
                    var slot = Instantiate(_rewardItemSlotPrefab, _rewardItemContent);
                    slot.Init(item.itemId, item.count);
                    _spawnedRewards.Add(slot);
                }
            }
            _rewardItemContent.gameObject.SetActive(_spawnedRewards.Count > 0);
            _rewards.SetActive(gold || exp || _spawnedRewards.Count > 0);
        }

        private static int ResolveObjectiveProgress(QuestRuntimeData runtime, QuestObjectiveData obj, QuestStatus status)
        {
            if (runtime != null && runtime.ObjectiveProgress.TryGetValue(obj.objectiveId, out var c))
                return c;

            // 진행 런타임이 없는 경우(수락 전/완료/실패): 완료 상태만 목표 달성으로 간주
            return status == QuestStatus.Completed ? obj.requiredCount : 0;
        }

        private void RefreshDetailButtons(QuestSO so, QuestStatus status, QuestRuntimeData runtime)
        {
            bool active  = status == QuestStatus.Active;
            bool tracked = UISvc.Quest.IsQuestTracked(so.questId);

            if (_btnTrack != null)      _btnTrack.interactable = active;
            if (_txtTrackButton != null) _txtTrackButton.text  = tracked ? "추적 해제" : "추적";

            if (_btnAbandon != null)    _btnAbandon.interactable = active;

            bool canComplete = active && runtime != null
                               && runtime.AreAllObjectivesComplete() && !so.autoComplete;
            if (_btnComplete != null)   _btnComplete.interactable = canComplete;
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region 버튼 핸들러

        private void OnClickTrack()
        {
            if (string.IsNullOrEmpty(_selectedQuestId)) return;

            var qm = UISvc.Quest;
            if (qm == null) return;

            if (qm.IsQuestTracked(_selectedQuestId))
                qm.UntrackQuest();
            else
                qm.TrackQuest(_selectedQuestId);

            RefreshList();
            ShowDetail(_selectedQuestId, _selectedStatus);
        }

        private void OnClickComplete()
        {
            if (string.IsNullOrEmpty(_selectedQuestId)) return;

            var runtime = UISvc.Quest?.GetActiveQuestRuntime(_selectedQuestId);
            if (runtime?.QuestSO.reward?.growthSource == "training" && _confirm != null)
            {
                if (HasMenuOverlay || UISvc.Party?.Roster == null || UISvc.Party.Roster.Count == 0)
                    return;
                _pendingQuest = _selectedQuestId;
                _confirm.SetActive(true);
                UIFocusNavigation.ConfigureHorizontal(new Selectable[] { _cancel, _accept });
                SelectRecipient(0);
                _accept.Select();
                return;
            }

            CompleteSelected();
        }

        private void SelectRecipient(int index)
        {
            var party = UISvc.Party;
            var reward = UISvc.Quest.GetQuestData(_pendingQuest).reward;
            if (index >= party.Roster.Count)
            {
                ResolveAbandon(false);
                return;
            }
            _recipientIndex = index;
            CharacterActorType target = party.Roster[index];
            int before = party.GetAvailableSkillPoints(target);
            bool eligible = party.GetGrowthRewardRoom(target, "training") >= reward.growthPoints;
            string detail = eligible
                ? $"성장 포인트  {before} → {before + reward.growthPoints}"
                : $"수련 한도 도달 · {Svc.Item?.GetItemData(reward.alternativeItemId)?.itemName} {reward.alternativeCount}개";
            _question.text = $"{party.PartyMemberDataSO.GetName(target)} ({index + 1}/{party.Roster.Count})\n{detail}";
            SetCaption(_cancel, index + 1 < party.Roster.Count ? "다음 동료" : "취소");
            SetCaption(_accept, "받기");
        }

        private static void SetCaption(Button button, string text)
        {
            var label = button?.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = text;
        }

        private void ResetRecipient()
        {
            _recipientIndex = -1;
            SetCaption(_accept, _acceptText);
            SetCaption(_cancel, _cancelText);
        }

        private void CompleteSelected()
        {
            if (UISvc.Quest != null && UISvc.Quest.CompleteQuest(_selectedQuestId))
            {
                RefreshTabCounts();
                RefreshList();  // 완료 탭으로 이동 → 현재(진행중) 리스트에서 사라지며 상세 자동 닫힘
            }
        }

        private void OnClickAbandon()
        {
            if (HasMenuOverlay || _confirm == null || string.IsNullOrEmpty(_selectedQuestId)) return;
            _pendingQuest = _selectedQuestId;
            _question.text = $"‘{_txtQuestTitle.text}’ 임무를 포기할까요?\n지금까지 진행한 내용을 잃게 됩니다.";
            _confirm.SetActive(true);
            UIFocusNavigation.ConfigureHorizontal(new Selectable[] { _cancel, _accept });
            _cancel.Select();
        }

        private void ResolveAbandon(bool accepted)
        {
            string quest = _pendingQuest;
            _pendingQuest = null;
            _confirm.SetActive(false);
            if (_recipientIndex >= 0)
            {
                int selected = _recipientIndex;
                ResetRecipient();
                _btnComplete.Select();
                var runtime = UISvc.Quest?.GetActiveQuestRuntime(quest);
                if (accepted && runtime != null && quest == _selectedQuestId && selected < UISvc.Party.Roster.Count)
                {
                    runtime.growthRecipient = UISvc.Party.Roster[selected];
                    try { CompleteSelected(); }
                    finally { runtime.growthRecipient = CharacterActorType.None; }
                }
                return;
            }
            _btnAbandon.Select();
            if (accepted && quest == _selectedQuestId && !string.IsNullOrEmpty(quest)
                && UISvc.Quest != null && UISvc.Quest.AbandonQuest(quest))
            {
                RefreshTabCounts();
                RefreshList();
            }
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region 헬퍼

        private static string StatusLabel(QuestStatus status) => status switch
        {
            QuestStatus.Available => "수락 가능",
            QuestStatus.Active    => "진행 중",
            QuestStatus.Completed => "완료",
            QuestStatus.Failed    => "실패",
            _                     => string.Empty,
        };

        private static void SetCount(TextMeshProUGUI label, int count)
        {
            if (label != null) label.text = count.ToString();
        }

        private static int CountEnumerable<T>(IEnumerable<T> src)
        {
            if (src is ICollection<T> c) return c.Count;
            int n = 0;
            foreach (var _ in src) n++;
            return n;
        }

        private void SetDetailVisible(bool visible)
        {
            if (_btnTrack != null)
                _btnTrack.transform.parent.gameObject.SetActive(visible);
            if (_detailPanel == null) return;
            _detailScroll?.gameObject.SetActive(visible);
            if (_detailScroll != null) return;

            if (_detailPanelGroup == null)
                _detailPanelGroup = _detailPanel.GetComponent<CanvasGroup>();

            if (_detailPanelGroup == null)
            {
                _detailPanel.SetActive(visible);
                return;
            }

            if (!_detailPanel.activeSelf)
                _detailPanel.SetActive(true);

            _detailPanelGroup.alpha = visible ? 1f : 0f;
            _detailPanelGroup.interactable = visible;
            _detailPanelGroup.blocksRaycasts = visible;
        }

        private void ClearSlots()
        {
            foreach (var s in _spawnedSlots)
            {
                if (s == null) continue;
                s.gameObject.SetActive(false);
                Destroy(s.gameObject);
            }
            _spawnedSlots.Clear();
        }

        private void ClearObjectives()
        {
            foreach (var s in _spawnedObjectives)
                if (s != null) Destroy(s.gameObject);
            _spawnedObjectives.Clear();
        }

        private void ClearRewards()
        {
            foreach (var s in _spawnedRewards)
            {
                if (s == null) continue;
                s.gameObject.SetActive(false);
                Destroy(s.gameObject);
            }
            _spawnedRewards.Clear();
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region 외부 API (기존 유지)

        public void TrackQuest(string questId)   => UISvc.Quest?.TrackQuest(questId);
        public void UntrackQuest()               => UISvc.Quest?.UntrackQuest();

        public void ToggleTrackQuest(string questId)
        {
            var qm = UISvc.Quest;
            if (qm == null) return;

            if (qm.IsQuestTracked(questId)) qm.UntrackQuest();
            else                            qm.TrackQuest(questId);
        }

        #endregion
    }
}
