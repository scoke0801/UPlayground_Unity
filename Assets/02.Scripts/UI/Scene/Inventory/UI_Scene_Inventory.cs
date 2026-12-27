using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UPlayGround;
using UPlayGround.Ability.Core;
using UPlayGround.Components;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Item;
using UPlayGround.Data.Party;
using UPlayGround.Data.Path;
using UPlayGround.Data.Sound;
using UPlayGround.Data.Stat;
using UPlayGround.Manager;
using Image = UnityEngine.UI.Image;

namespace UPlayGround.UI
{
    /// <summary>
    /// 인벤토리 UI
    /// </summary>
    public partial class UI_Scene_Inventory : UI_SceneBase
    {
        // 화면에서 사용하는 서비스 참조를 보관한다.
        private IUIInventoryService _cachedInventoryManager;
        private IUIInventoryService InventoryMgr => _cachedInventoryManager != null ? _cachedInventoryManager : (_cachedInventoryManager = UISvc.Inventory);
        private IUIPartyService _cachedPartyManager;
        private IUIPartyService PartyMgr => _cachedPartyManager != null ? _cachedPartyManager : (_cachedPartyManager = UISvc.Party);


        [SerializeField] private UIInventorySlot _itemPanelPrefab;
        [SerializeField] private Transform _content;
        [SerializeField] private GridLayoutGroup _itemGrid;
        [SerializeField] private ScrollRect _itemScrollRect;
        [SerializeField] private Image _imgWeightFill;
        [SerializeField] private TextMeshProUGUI _txtWeight;

        [Header("선택한 물품")]
        [SerializeField] private GameObject _selectedItemPrefab;
        [SerializeField] private Image _selectedItemImage;
        [SerializeField] private TextMeshProUGUI _selectedItemCountText;
        [SerializeField] private TextMeshProUGUI _selectedItemNameText;
        [SerializeField] private TextMeshProUGUI _selectedItemTypeText;
        [SerializeField] private TextMeshProUGUI _selectedItemDescText;

        [Header("물품 행동")]
        [SerializeField] private UICommonButton _useButton;
        [SerializeField] private UICommonButton _equipButton;
        [SerializeField] private UICommonButton _dropButton;
        [Tooltip("소비 아이템을 위/오른쪽/아래/왼쪽 퀵슬롯에 등록하는 버튼.")]
        [SerializeField] private UICommonButton[] _quickSlotButtons;
        [Tooltip("퀵슬롯 등록 라벨과 방향별 버튼을 함께 숨기기 위한 루트.")]
        [SerializeField] private GameObject _quickSlotRegistrationRoot;

        [Header("분류")]
        // 탭 하이라이트/단일 선택은 UITabGroup이 관리한다. 인덱스 순서는 TabCategories와 일치.
        [SerializeField] private UITabGroup _tabGroup;

        [Header("정렬과 요약")]
        [SerializeField] private TextMeshProUGUI _txtItemCount; // "전체 38 / 120"
        [SerializeField] private TextMeshProUGUI _txtGold;      // 골드
        [SerializeField] private UICommonButton  _sortButton;   // 하단 정렬 버튼 (선택, 클릭 시 순환)
        [SerializeField] private TextMeshProUGUI _sortModeText;

        [Header("빈 상태")]
        [SerializeField] private UIEmptyStateView _emptyState;

        [Header("효과와 장비 비교")]
        [SerializeField] private TextMeshProUGUI _selectedRarityText;
        [SerializeField] private TextMeshProUGUI _selectedWeightText;
        [SerializeField] private GameObject      _statPanel;
        [SerializeField] private TextMeshProUGUI _statTemplate;
        [SerializeField] private GameObject _comparisonPanel;
        [SerializeField] private TextMeshProUGUI _comparisonItemNameText;
        [SerializeField] private TextMeshProUGUI _comparisonStatsText;

        [Header("동료 장비")]
        [SerializeField] private Transform _partySelectorContainer;                 // 파티원 선택 버튼 컨테이너
        [SerializeField] private UIPartyEquipSelectorEntry _partyEntryPrefab;       // 파티원 선택 버튼 프리팹
        [SerializeField] private UIEquipmentSlot[] _equipmentSlots;                 // 선택 캐릭터 장비 슬롯(주/보조 무기 + 방어구 5) + 파티 행글라이더
        [SerializeField] private TextMeshProUGUI _selectedCharacterNameText;        // 선택 캐릭터 이름

        [Header("동료 능력치")]
        [SerializeField] private Image _selectedCharacterPortrait;
        [SerializeField] private TextMeshProUGUI _selectedCharacterLevelText;
        [SerializeField] private Image _selectedCharacterExpFill;
        [SerializeField] private TextMeshProUGUI _selectedCharacterExpText;
        [SerializeField] private TextMeshProUGUI _selectedCharacterCombatPowerText;
        [SerializeField] private TextMeshProUGUI _selectedCharacterHpText;
        [SerializeField] private TextMeshProUGUI _selectedCharacterAttackText;
        [SerializeField] private TextMeshProUGUI _selectedCharacterDefenseText;
        [SerializeField] private TextMeshProUGUI _selectedCharacterCritText;

        [Header("메뉴")]
        [SerializeField] private Button              _btnClose;

        private enum InventorySortMode { Default = 0, Name = 1, Rarity = 2, Weight = 3 }

        private readonly List<UIPartyEquipSelectorEntry> _partyEntries = new List<UIPartyEquipSelectorEntry>();
        private CharacterActorType _selectedCharacter = CharacterActorType.None;

        private readonly List<UIInventorySlot> _uiSlots = new List<UIInventorySlot>();
        private readonly List<TextMeshProUGUI> _statRows = new List<TextMeshProUGUI>();
        private ItemSO _selectedItemData;
        private int _selectedItemCount;
        private int _selectedInventorySlotKey = -1;
        private ItemType? _categoryFilter = null;   // null = 전체
        private InventorySortMode _sortMode = InventorySortMode.Default;
        private int _visibleItemCount;
        private float _lastGridWidth = -1f;
        private Tween _goldTween;
        private int _displayedGold;
        private int _selectedIndex = -1;

        [Header("물품 상세와 퀵슬롯")]
        [SerializeField] private TextMeshProUGUI _feedback;
        [SerializeField] private ScrollRect _detailScroll;
        [SerializeField] private RectTransform _readingArea;
        [SerializeField] private UIInventoryDetailScroll _detailFocus;
        [SerializeField] private GameObject _detailEmpty;
        [SerializeField] private GameObject[] _quickMarks;
        [SerializeField] private Image[] _quickIcons;

        [Header("버리기 확인")]
        [SerializeField] private CanvasGroup _body;
        [SerializeField] private GameObject _dropConfirm;
        [SerializeField] private TextMeshProUGUI _dropQuestion;
        [SerializeField] private UICommonButton _dropCancel;
        [SerializeField] private UICommonButton _dropAccept;
        private ItemInstance _pendingDrop;
        private CharacterActorType _potionTarget;
        private string _dropAcceptLabel;

        protected override bool BlocksLowerInput => true;
        internal override bool HasMenuOverlay => _dropConfirm != null && _dropConfirm.activeSelf;

        protected override void Awake()
        {
            base.Awake();
            BindActionButtons();
            _tabGroup.SelectionChanged += OnTabSelected;
            _sortButton.BindClickResult(OnClickCycleSort);
            _dropCancel.BindClickResult(CancelDrop);
            _dropAccept.BindClickResult(ConfirmDrop);
            _dropAcceptLabel = _dropAccept.Text?.text;
            foreach (var slot in _equipmentSlots)
                slot.SetClickHandler(OnClickEquipmentSlot);
            ConfigureTabShortcuts(subTabs: _tabGroup);
            ConfigureMainPageShortcut(UIKeyType.Inventory);
        }

        protected override void OnDispose()
        {
            if (_tabGroup != null) _tabGroup.SelectionChanged -= OnTabSelected;
            Unsubscribe();
            base.OnDispose();
        }

        private void Unsubscribe()
        {
            if (_cachedInventoryManager != null)
            {
                _cachedInventoryManager.OnPartyEquipmentChanged -= OnPartyEquipmentChanged;
                _cachedInventoryManager.OnGoldChanged -= OnGoldChanged;
            }
            KillGoldTween();
        }

        protected override void OnShow()
        {
            base.OnShow();
            Unsubscribe();
            InventoryMgr.OnPartyEquipmentChanged += OnPartyEquipmentChanged;
            InventoryMgr.OnGoldChanged += OnGoldChanged;
            _categoryFilter = null;
            _tabGroup.Select(0, notify: false);
            RefreshSortLabel();
            _selectedInventorySlotKey = -1;
            _selectedItemData = null;
            _selectedIndex = -1;
            BuildPartySelector();
            SelectCharacter(PartyMgr?.ActiveCharacterType is { } active && active != CharacterActorType.None
                ? active : _partyEntries.Count > 0 ? _partyEntries[0].Type : CharacterActorType.None);
            _lastGridWidth = -1f;
            RefreshItems(true);
            SetFocusTarget(CurrentItemOrTab);
        }

        protected override void OnHide()
        {
            Unsubscribe();
            if (HasMenuOverlay) DismissDrop();
            base.OnHide();
        }

        public override bool PerformBackFunction()
        {
            if (HasMenuOverlay)
            {
                CancelDrop();
                return true;
            }
            Hide();
            return false;
        }

        private void RefreshSummary()
        {
            float weight = InventoryMgr.GetTotalWeight();
            float capacity = InventoryMgr.MaxWeight;
            _imgWeightFill.fillAmount = capacity > 0f ? Mathf.Clamp01(weight / capacity) : 0f;
            _txtWeight.text = $"{weight:0.#} / {capacity:0.#} kg";
            RefreshGoldDisplay(animate: false);
            string slots = $"{InventoryMgr.ItemDict.Count} / {InventoryMgr.MaxSlots}";
            _txtItemCount.text = _categoryFilter.HasValue ? $"{slots}       분류 {_visibleItemCount}" : slots;
        }

        private void OnGoldChanged()
        {
            RefreshGoldDisplay(animate: true);
        }

        private void RefreshGoldDisplay(bool animate)
        {
            if (_txtGold == null || InventoryMgr == null)
                return;

            int targetGold = InventoryMgr.Gold;
            KillGoldTween();
            if (!animate || !IsVisible || _displayedGold == targetGold)
            {
                _displayedGold = targetGold;
                _txtGold.text = _displayedGold.ToString("N0");
                return;
            }

            _goldTween = DOTween.To(
                    () => _displayedGold,
                    value =>
                    {
                        _displayedGold = value;
                        _txtGold.text = value.ToString("N0");
                    },
                    targetGold,
                    0.25f)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true);
        }

        private void KillGoldTween()
        {
            _goldTween?.Kill();
            _goldTween = null;
        }


        private void BuildPartySelector()
        {
            var party = PartyMgr;
            var members = party?.PartyMemberDataSO;
            var order = party?.BattleOrder;
            if (order == null || order.Count == 0) order = party?.Roster;
            int count = 0;
            if (order != null)
            {
                foreach (var type in order)
                {
                    if (type == CharacterActorType.None) continue;
                    if (count == _partyEntries.Count)
                        _partyEntries.Add(Instantiate(_partyEntryPrefab, _partySelectorContainer));
                    var entry = _partyEntries[count++];
                    entry.gameObject.SetActive(true);
                    entry.Bind(type, members?.GetHeadSprite(type), members?.GetName(type) ?? "동료",
                        type == party.ActiveCharacterType, SelectCharacter);
                    if (count >= party.MaxBattleSize) break;
                }
            }
            for (int i = count; i < _partyEntries.Count; i++)
                _partyEntries[i].gameObject.SetActive(false);
        }

        /// <summary> 장비 편집 대상 캐릭터를 선택한다. </summary>
        public void SelectCharacter(CharacterActorType type)
        {
            _selectedCharacter = type;

            foreach (var e in _partyEntries)
                if (e != null) e.SetSelected(e.Type == type);

            if (_selectedCharacterNameText != null)
            {
                var memberData = PartyMgr?.PartyMemberDataSO;
                _selectedCharacterNameText.text = type == CharacterActorType.None ? "동료 없음" : memberData?.GetName(type) ?? "동료";
            }

            RefreshEquipmentPanel();
            RefreshSelectedCharacterSummary();
            if (_selectedItemData is EquipmentSO equipment) RefreshEquipmentComparison(equipment);
            RefreshActionButtons();
            RebuildItemNavigation();
        }

        private void RefreshSelectedCharacterSummary()
        {
            var party = PartyMgr;
            var memberData = party?.PartyMemberDataSO;
            if (party == null || _selectedCharacter == CharacterActorType.None)
                return;

            if (_selectedCharacterPortrait != null)
            {
                _selectedCharacterPortrait.sprite = memberData?.GetFullBodySprite(_selectedCharacter)
                                                    ?? memberData?.GetHeadSprite(_selectedCharacter);
                _selectedCharacterPortrait.enabled = _selectedCharacterPortrait.sprite != null;
            }

            int level = party.GetLevel(_selectedCharacter);
            long exp = party.GetExp(_selectedCharacter);
            long requiredExp = party.GetRequiredExp(_selectedCharacter);
            if (_selectedCharacterLevelText != null)
                _selectedCharacterLevelText.text = $"Lv.{level}";
            if (_selectedCharacterExpFill != null)
                _selectedCharacterExpFill.fillAmount = requiredExp > 0
                    ? Mathf.Clamp01((float)exp / requiredExp)
                    : 1f;
            if (_selectedCharacterExpText != null)
                _selectedCharacterExpText.text = $"{exp:N0} / {requiredExp:N0}";

            PartyCombatPowerResult power = party.GetEffectiveCombatPower(_selectedCharacter);
            if (_selectedCharacterCombatPowerText != null)
                _selectedCharacterCombatPowerText.text = power.CombatPower.ToString("N0");

            var stats = power.Stats;
            float maxHp = GetAttribute(stats, global::UPlayGround.Data.Stat.Attributes.Vital.MaxHealth);
            float currentHp = maxHp;
            var player = UISvc.Actors?.Player;
            if (player != null)
                currentHp = player.GetHealthForCharacter(_selectedCharacter);

            if (_selectedCharacterHpText != null)
                _selectedCharacterHpText.text = $"{Mathf.RoundToInt(currentHp):N0} / {Mathf.RoundToInt(maxHp):N0}";
            if (_selectedCharacterAttackText != null)
                _selectedCharacterAttackText.text = StatDisplayFormatter.FormatValue(
                    global::UPlayGround.Data.Stat.Attributes.Combat.AttackPower,
                    GetAttribute(stats, global::UPlayGround.Data.Stat.Attributes.Combat.AttackPower));
            if (_selectedCharacterDefenseText != null)
                _selectedCharacterDefenseText.text = StatDisplayFormatter.FormatValue(
                    global::UPlayGround.Data.Stat.Attributes.Combat.Defense,
                    GetAttribute(stats, global::UPlayGround.Data.Stat.Attributes.Combat.Defense));
            if (_selectedCharacterCritText != null)
                _selectedCharacterCritText.text = StatDisplayFormatter.FormatValue(
                    global::UPlayGround.Data.Stat.Attributes.Combat.CritRate,
                    GetAttribute(stats, global::UPlayGround.Data.Stat.Attributes.Combat.CritRate));
        }

        private static float GetAttribute(
            IReadOnlyDictionary<AttributeId, float> attributes,
            AttributeId attributeId)
            => attributes != null
               && attributes.TryGetValue(attributeId, out float value)
                ? value
                : UPlayGroundAttributeDefaults.Get(attributeId);

        // 선택 캐릭터의 장비 슬롯과 파티 행글라이더 칸의 아이콘을 레지스트리 값대로 갱신한다.
        private void RefreshEquipmentPanel()
        {
            if (_equipmentSlots == null) return;

            var inv = InventoryMgr;
            for (int i = 0; i < _equipmentSlots.Length; i++)
            {
                var slot = _equipmentSlots[i];
                if (slot == null) continue;

                EquipPosition pos = slot.Slot;

                slot.SetLabel(pos.ToDisplayString());

                int inventorySlotKey = inv != null && _selectedCharacter != CharacterActorType.None
                    ? inv.GetEquippedItem(_selectedCharacter, pos)
                    : -1;

                ItemSO item = inventorySlotKey >= 0
                    ? inv.GetInventoryItemBySlotKey(inventorySlotKey)?.data
                    : null;
                slot.SetItem(item);
            }
        }

        // 착용 중인 장비를 고르면 같은 종류의 다른 장비가 아닌 실제 착용한 칸을 펼친다.
        private void OnClickEquipmentSlot(EquipPosition slot)
        {
            if (_selectedCharacter == CharacterActorType.None || HasMenuOverlay) return;
            int key = InventoryMgr.GetEquippedItem(_selectedCharacter, slot);
            if (key >= 0)
            {
                RevealEquipment(key);
                return;
            }

            if (_selectedItemData is EquipmentSO equip && InventoryMgr.CanEquipItem(_selectedCharacter, equip, slot))
            {
                var result = InventoryMgr.TryEquipInventorySlot(_selectedCharacter, _selectedInventorySlotKey, slot);
                _feedback.text = result == InventoryActionResult.Success ? "장착했습니다." : FailureText(result);
                return;
            }

            foreach (var item in InventoryMgr.ItemDict.Values)
            {
                if (item?.data is not EquipmentSO candidate ||
                    !InventoryMgr.CanEquipItem(_selectedCharacter, candidate, slot)) continue;
                RevealEquipment(item.inventorySlotKey);
                _feedback.text = $"{slot.ToDisplayString()}에 장착할 장비를 선택하세요.";
                return;
            }
            _feedback.text = $"{slot.ToDisplayString()}에 맞는 장비가 없습니다.";
        }

        private void RevealEquipment(int key)
        {
            _categoryFilter = ItemType.EQUIPMENT;
            _tabGroup.Select(Array.IndexOf(TabCategories, _categoryFilter), notify: false);
            _selectedInventorySlotKey = key;
            RefreshItems(true);
            SetFocusTarget(CurrentItemOrTab);
        }

        private void OnPartyEquipmentChanged()
        {
            RefreshEquipmentPanel();
            RefreshSelectedCharacterSummary();
            for (int i = 0; i < _visibleItemCount; i++) _uiSlots[i].RefreshStatus();
            if (_selectedItemData is EquipmentSO equipment) RefreshEquipmentComparison(equipment);
            RefreshActionButtons();
            RebuildItemNavigation();
        }

        private void RefreshItems(bool resetScroll)
        {
            List<ItemInstance> items = GetFilteredSortedItems();
            int previousIndex = _selectedIndex;
            _selectedIndex = -1;
            _visibleItemCount = items.Count;
            for (int i = 0; i < items.Count; i++)
            {
                if (i == _uiSlots.Count)
                    _uiSlots.Add(Instantiate(_itemPanelPrefab, _content));
                _uiSlots[i].Bind(this, items[i]);
                if (items[i].inventorySlotKey == _selectedInventorySlotKey) _selectedIndex = i;
            }
            for (int i = items.Count; i < _uiSlots.Count; i++)
                _uiSlots[i].gameObject.SetActive(false);

            RefreshSummary();
            RefreshResponsiveGrid();
            if (resetScroll) UIFocusNavigation.ResetScrollToTop(_itemScrollRect);
            if (items.Count == 0)
            {
                _emptyState.Show(_categoryFilter.HasValue ? "이 분류에 물품이 없습니다" : "가방이 비어 있습니다",
                    _categoryFilter.HasValue ? "다른 분류를 확인해 보세요." : "탐험하며 얻은 물품이 이곳에 모입니다.");
                ClearSelectedItemDetail();
                return;
            }
            _emptyState.Hide(immediate: true);
            if (_selectedIndex < 0)
                _selectedIndex = resetScroll ? 0 : Mathf.Clamp(previousIndex, 0, items.Count - 1);
            var selected = items[_selectedIndex];
            ShowSelectedItemDetail(selected.data, selected.count, selected.inventorySlotKey);
            if (resetScroll && _selectedIndex > 0)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_itemScrollRect.content);
                _itemScrollRect.normalizedPosition = UIFocusScope.CalculateNormalizedPositionFor(
                    _itemScrollRect, (RectTransform)_uiSlots[_selectedIndex].transform, 10f);
            }
        }

        /// <summary> 현재 카테고리 필터 + 정렬을 적용한 아이템 목록을 반환한다. </summary>
        private List<ItemInstance> GetFilteredSortedItems()
        {
            IEnumerable<ItemInstance> src = InventoryMgr.ItemDict.Values
                .Where(i => i != null && i.data != null);

            if (_categoryFilter.HasValue)
                src = src.Where(i => i.data.itemType == _categoryFilter.Value);

            src = _sortMode switch
            {
                InventorySortMode.Name   => src.OrderBy(i => i.data.itemName),
                InventorySortMode.Rarity => src.OrderByDescending(i => (int)i.data.itemRarity)
                                               .ThenBy(i => i.data.itemId),
                InventorySortMode.Weight => src.OrderByDescending(i => i.data.weight)
                                               .ThenBy(i => i.data.itemId),
                _                        => src.OrderBy(i => i.data.itemId),
            };

            return src.ToList();
        }

        // ──── 카테고리 / 정렬 ────

        // 탭 인덱스 → 카테고리 필터 (프리팹의 탭 배치 순서와 반드시 일치, null = 전체)
        private static readonly ItemType?[] TabCategories =
        {
            null,
            ItemType.CONSUMABLE,
            ItemType.EQUIPMENT,
            ItemType.MATERIAL,
            ItemType.QUEST,
            ItemType.IMPORTANT,
        };

        private void OnTabSelected(int index)
        {
            if (HasMenuOverlay || index < 0 || index >= TabCategories.Length) return;
            if (_categoryFilter == TabCategories[index]) return;
            _categoryFilter = TabCategories[index];
            _selectedInventorySlotKey = -1;
            RefreshItems(true);
            var system = EventSystem.current;
            if (system != null && !system.alreadySelecting)
            {
                bool fromTab = system.currentSelectedGameObject != null &&
                    system.currentSelectedGameObject.transform.IsChildOf(_tabGroup.transform);
                SetFocusTarget(fromTab ? CurrentTab : CurrentItemOrTab);
            }
        }

        private UICommonButtonClickResult OnClickCycleSort()
        {
            _sortMode = (InventorySortMode)(((int)_sortMode + 1) % 4);
            RefreshSortLabel();
            RefreshItems(true);
            return UICommonButtonClickResult.Success;
        }

        private void RefreshSortLabel()
        {
            _sortModeText.text = _sortMode switch
            {
                InventorySortMode.Name => "정렬   이름순",
                InventorySortMode.Rarity => "정렬   등급순",
                InventorySortMode.Weight => "정렬   무게순",
                _ => "정렬   기본순",
            };
        }

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled && IsVisible)
                RefreshResponsiveGrid();
        }

        private void RefreshResponsiveGrid()
        {
            if (_itemGrid == null || _content == null)
                return;

            var contentRect = _content as RectTransform;
            if (contentRect == null)
                return;

            // Content는 첫 활성화 프레임에 이전/기본 폭을 잠시 가질 수 있다.
            // 실제 표시 폭의 소유자인 Viewport를 기준으로 계산해야 첫 진입도 안정적이다.
            var viewportRect = contentRect.parent as RectTransform;
            float width = viewportRect != null ? viewportRect.rect.width : contentRect.rect.width;
            if (width <= 1f || Mathf.Approximately(width, _lastGridWidth))
                return;

            _lastGridWidth = width;
            const float preferredCellSize = 194f;
            const int minColumns = 3;
            const int maxColumns = 9;

            float horizontalPadding = _itemGrid.padding.left + _itemGrid.padding.right;
            float usableWidth = Mathf.Max(0f, width - horizontalPadding);
            int columns = Mathf.Clamp(
                Mathf.FloorToInt((usableWidth + _itemGrid.spacing.x) /
                                 (preferredCellSize + _itemGrid.spacing.x)),
                minColumns,
                maxColumns);
            float horizontalSpacing = _itemGrid.spacing.x * (columns - 1);
            float cellSize = Mathf.Max(72f, Mathf.Floor((usableWidth - horizontalSpacing) / columns));
            _itemGrid.constraintCount = columns;
            _itemGrid.cellSize = new Vector2(cellSize, cellSize * 1.14f);
            RebuildItemNavigation();
        }

        internal void SelectSlot(ItemSO data, int count, int key)
        {
            if (HasMenuOverlay || key == _selectedInventorySlotKey) return;
            for (int i = 0; i < _visibleItemCount; i++)
            {
                if (_uiSlots[i].SlotKey != key) continue;
                _selectedIndex = i;
                ShowSelectedItemDetail(data, count, key);
                return;
            }
        }

        private void ShowSelectedItemDetail(ItemSO itemData, int count, int inventorySlotKey)
        {
            _selectedItemData = itemData;
            _selectedItemCount = count;
            _selectedInventorySlotKey = inventorySlotKey;
            for (int i = 0; i < _visibleItemCount; i++)
                _uiSlots[i].SetSelected(i == _selectedIndex);

            var inst = InventoryMgr.GetInventoryItemBySlotKey(inventorySlotKey);
            var equip = itemData as EquipmentSO;
            bool isEquip = equip != null;
            _detailEmpty.SetActive(false);
            _selectedItemPrefab.SetActive(true);
            _selectedItemImage.sprite = itemData.icon;
            _selectedItemImage.enabled = itemData.icon != null;
            _selectedItemCountText.text = $"보유  {count:N0}개";
            _selectedItemNameText.text = isEquip && inst?.enhancementLevel > 0
                ? $"{itemData.itemName} +{inst.enhancementLevel}"
                : itemData.itemName;
            _selectedItemTypeText.text = isEquip
                ? equip.equipSlot.ToDisplayString(equip.weaponType)
                : itemData.itemType.ToDisplayString();
            _selectedItemDescText.gameObject.SetActive(!string.IsNullOrWhiteSpace(itemData.itemDescription));
            _selectedItemDescText.text = itemData.itemDescription;
            _selectedRarityText.text = itemData.itemRarity.ToDisplayString();
            _selectedRarityText.color = Color.Lerp(itemData.itemRarity.ToColor(), Color.white, 0.32f);
            _selectedWeightText.text = $"무게  {itemData.weight:0.##} kg";

            // 능력치 (장비) / 회복량 (소비)
            if (isEquip)
            {
                RefreshSelectedEquipmentStats(equip, inst);
                RefreshEquipmentComparison(equip);
            }
            else if (itemData is ConsumableSO consumable)
            {
                RefreshSelectedConsumableStats(consumable);
                SetComparisonPanelActive(false);
            }
            else
            {
                if (_statPanel != null) _statPanel.SetActive(false);
                ClearSelectedEquipmentStats();
                SetComparisonPanelActive(false);
            }

            RefreshActionButtons();
            UIFocusNavigation.ResetScrollToTop(_detailScroll);
            RebuildItemNavigation();
        }

        private void ClearSelectedItemDetail()
        {
            _selectedItemData = null;
            _selectedItemCount = 0;
            _selectedInventorySlotKey = -1;
            _selectedItemPrefab.SetActive(false);
            _detailEmpty.SetActive(true);
            RefreshActionButtons();
            RebuildItemNavigation();
        }

        private void RefreshSelectedEquipmentStats(EquipmentSO equip, ItemInstance instance)
        {
            var modifiers = new List<AttributeModifierValue>();
            equip?.AddAttributeModifiersTo(modifiers);

            var displayRows = new List<string>(modifiers.Count + (instance?.growthAttributeRolls?.Count ?? 0));
            for (int i = 0; i < modifiers.Count; i++)
            {
                AttributeModifierValue modifier = modifiers[i];
                if (modifier.AttributeId.IsValid)
                    displayRows.Add(StatDisplayFormatter.FormatModifier(
                        modifier.AttributeId,
                        modifier.Operation,
                        modifier.Value));
            }

            if (instance?.growthAttributeRolls != null)
            {
                for (int i = 0; i < instance.growthAttributeRolls.Count; i++)
                    displayRows.Add(FormatGrowthAttributeRoll(instance.growthAttributeRolls[i]));
            }

            if (_statPanel != null)
                _statPanel.SetActive(displayRows.Count > 0);

            EnsureStatRows(displayRows.Count);

            for (int i = 0; i < _statRows.Count; i++)
            {
                TextMeshProUGUI row = _statRows[i];
                if (row == null)
                    continue;

                bool active = i < displayRows.Count;
                SetStatRowActive(row, active);
                row.text = active
                    ? displayRows[i]
                    : string.Empty;
            }
        }

        private void RefreshEquipmentComparison(EquipmentSO selected)
        {
            if (selected == null ||
                _selectedCharacter == CharacterActorType.None ||
                selected.equipSlot == EquipPosition.None)
            {
                SetComparisonPanelActive(false);
                return;
            }

            int equippedSlotKey = InventoryMgr.GetEquippedItem(_selectedCharacter, selected.equipSlot);
            if (equippedSlotKey < 0 || equippedSlotKey == _selectedInventorySlotKey)
            {
                SetComparisonPanelActive(false);
                return;
            }

            ItemInstance equippedInstance = InventoryMgr.GetInventoryItemBySlotKey(equippedSlotKey);
            var equipped = equippedInstance?.data as EquipmentSO;
            if (equipped == null)
            {
                SetComparisonPanelActive(false);
                return;
            }

            SetComparisonPanelActive(true);
            if (_comparisonItemNameText != null)
                _comparisonItemNameText.text = $"착용 중   {equipped.itemName}";
            if (_comparisonStatsText != null)
            {
                ItemInstance selectedInstance =
                    InventoryMgr.GetInventoryItemBySlotKey(_selectedInventorySlotKey)
                    ?? InventoryMgr.GetItem(selected.itemId);
                _comparisonStatsText.text = BuildEquipmentComparisonText(
                    equipped,
                    equippedInstance,
                    selected,
                    selectedInstance);
            }
        }

        private void SetComparisonPanelActive(bool active)
        {
            if (_comparisonPanel != null)
                _comparisonPanel.SetActive(active);
            if (!active && _comparisonStatsText != null)
                _comparisonStatsText.text = string.Empty;
        }

        private static string BuildEquipmentComparisonText(
            EquipmentSO equipped,
            ItemInstance equippedInstance,
            EquipmentSO selected,
            ItemInstance selectedInstance)
        {
            var equippedValues = CollectModifierValues(equipped);
            var selectedValues = CollectModifierValues(selected);
            var keys = new HashSet<(AttributeId attribute, AttributeModifierOperation modifier)>(
                equippedValues.Keys);
            keys.UnionWith(selectedValues.Keys);

            var orderedKeys = keys
                .OrderBy(key => key.attribute.Value, StringComparer.Ordinal)
                .ThenBy(key => (int)key.modifier);
            var rows = new List<string>();

            foreach (var key in orderedKeys)
            {
                float baseline = key.modifier == AttributeModifierOperation.Multiply ? 1f : 0f;
                if (!equippedValues.TryGetValue(key, out float current)) current = baseline;
                if (!selectedValues.TryGetValue(key, out float next)) next = baseline;
                float delta = next - current;
                rows.Add(
                    $"{StatDisplayFormatter.GetDisplayName(key.attribute)}  " +
                    $"{FormatComparisonValue(key.attribute, key.modifier, current)} → " +
                    $"{FormatComparisonValue(key.attribute, key.modifier, next)}  " +
                    FormatComparisonDelta(key.attribute, key.modifier, delta));
            }

            AppendGrowthComparisonRows(
                rows,
                equippedInstance?.growthAttributeRolls,
                selectedInstance?.growthAttributeRolls);

            return rows.Count > 0
                ? string.Join("\n", rows)
                : "비교할 능력치가 없습니다.";
        }

        private static Dictionary<(AttributeId attribute, AttributeModifierOperation modifier), float>
            CollectModifierValues(
            EquipmentSO equipment)
        {
            var modifiers = new List<AttributeModifierValue>();
            equipment?.AddAttributeModifiersTo(modifiers);
            var values =
                new Dictionary<(AttributeId, AttributeModifierOperation), float>();

            for (int i = 0; i < modifiers.Count; i++)
            {
                AttributeModifierValue modifier = modifiers[i];
                if (!modifier.AttributeId.IsValid)
                    continue;
                var key = (modifier.AttributeId, modifier.Operation);
                if (modifier.Operation == AttributeModifierOperation.Multiply)
                {
                    float previous = values.TryGetValue(key, out float value) ? value : 1f;
                    values[key] = previous * modifier.Value;
                }
                else
                {
                    values[key] = values.TryGetValue(key, out float value)
                        ? value + modifier.Value
                        : modifier.Value;
                }
            }

            return values;
        }

        private static void AppendGrowthComparisonRows(
            ICollection<string> rows,
            IReadOnlyList<EquipmentGrowthAttributeRoll> equippedRolls,
            IReadOnlyList<EquipmentGrowthAttributeRoll> selectedRolls)
        {
            var currentRanks = CollectGrowthRanks(equippedRolls);
            var selectedRanks = CollectGrowthRanks(selectedRolls);
            var types = new HashSet<AttributeId>(currentRanks.Keys);
            types.UnionWith(selectedRanks.Keys);

            foreach (AttributeId type in types.OrderBy(value => value.Value))
            {
                currentRanks.TryGetValue(type, out int current);
                selectedRanks.TryGetValue(type, out int next);
                int delta = next - current;
                string deltaText = delta == 0
                    ? "<color=#A6B3C2>—</color>"
                    : delta > 0
                        ? $"<color=#78D86B>▲ +{delta}</color>"
                        : $"<color=#F06B67>▼ {delta}</color>";
                rows.Add($"랜덤 성장 {GetGrowthAttributeName(type)}  R{current} → R{next}  {deltaText}");
            }
        }

        private static Dictionary<AttributeId, int> CollectGrowthRanks(
            IReadOnlyList<EquipmentGrowthAttributeRoll> rolls)
        {
            var ranks = new Dictionary<AttributeId, int>();
            if (rolls == null)
                return ranks;

            for (int i = 0; i < rolls.Count; i++)
            {
                EquipmentGrowthAttributeRoll roll = rolls[i];
                if (!roll.AttributeId.IsValid)
                    continue;
                ranks[roll.AttributeId] = ranks.TryGetValue(roll.AttributeId, out int rank)
                    ? rank + Mathf.Max(0, roll.rank)
                    : Mathf.Max(0, roll.rank);
            }

            return ranks;
        }

        private static string FormatComparisonValue(
            AttributeId attributeId,
            AttributeModifierOperation modifier,
            float value)
        {
            return modifier switch
            {
                AttributeModifierOperation.Percent => $"{value * 100f:0.#}%",
                AttributeModifierOperation.Multiply => $"x{value:0.##}",
                _ when IsRatioAttribute(attributeId) =>
                    $"{value * 100f:0.#}%",
                _ => $"{value:0.##}",
            };
        }

        private static string FormatComparisonDelta(
            AttributeId attributeId,
            AttributeModifierOperation modifier,
            float delta)
        {
            if (Mathf.Approximately(delta, 0f))
                return "<color=#A6B3C2>—</color>";

            string marker = delta > 0f ? "▲" : "▼";
            string color = delta > 0f ? "#78D86B" : "#F06B67";
            string sign = delta > 0f ? "+" : string.Empty;
            string value = modifier == AttributeModifierOperation.Percent ||
                           (modifier != AttributeModifierOperation.Multiply && IsRatioAttribute(attributeId))
                ? $"{sign}{delta * 100f:0.#}%"
                : $"{sign}{delta:0.##}";
            return $"<color={color}>{marker} {value}</color>";
        }

        private static bool IsRatioAttribute(AttributeId attributeId)
            => attributeId == global::UPlayGround.Data.Stat.Attributes.Combat.Defense
               || attributeId == global::UPlayGround.Data.Stat.Attributes.Combat.CritRate
               || attributeId == global::UPlayGround.Data.Stat.Attributes.Combat.CritMultiplier;

        private static string GetGrowthAttributeName(AttributeId type) =>
            GrowthAttributeCatalog.GetDisplayName(type);

        private static string FormatGrowthAttributeRoll(EquipmentGrowthAttributeRoll roll)
        {
            return $"랜덤 성장 - {GetGrowthAttributeName(roll.AttributeId)} +{Mathf.Max(0, roll.rank)}랭크";
        }

        private void RefreshSelectedConsumableStats(ConsumableSO consumable)
        {
            string effectText = BuildConsumableEffectText(consumable);
            bool hasInfo = !string.IsNullOrEmpty(effectText);

            if (_statPanel != null)
                _statPanel.SetActive(hasInfo);

            EnsureStatRows(hasInfo ? 1 : 0);

            for (int i = 0; i < _statRows.Count; i++)
            {
                TextMeshProUGUI row = _statRows[i];
                if (row == null)
                    continue;

                bool active = hasInfo && i == 0;
                SetStatRowActive(row, active);
                row.text = active ? effectText : string.Empty;
            }
        }

        private static string BuildConsumableEffectText(ConsumableSO consumable)
        {
            if (consumable == null)
                return string.Empty;

            switch (consumable.effectType)
            {
                case ConsumableEffectType.HealFlat:
                    return consumable.amount > 0f
                        ? $"체력 회복 +{consumable.amount:0.#}"
                        : string.Empty;
                case ConsumableEffectType.HealPercent:
                    return consumable.amount > 0f
                        ? $"체력 회복 +{consumable.amount * 100f:0.#}%"
                        : string.Empty;
                case ConsumableEffectType.GrowthPoint:
                    return $"선택한 동료 성장 포인트 +{consumable.amount:0}";
                case ConsumableEffectType.CompanionExperience:
                    return consumable.experienceAmount > 0
                        ? $"선택한 동료 경험치 +{consumable.experienceAmount:N0}"
                        : string.Empty;
                default:
                    return string.Empty;
            }
        }

        private void ClearSelectedEquipmentStats()
        {
            EnsureStatRows(0);
            for (int i = 0; i < _statRows.Count; i++)
            {
                if (_statRows[i] == null)
                    continue;

                _statRows[i].text = string.Empty;
                SetStatRowActive(_statRows[i], false);
            }
        }

        private void EnsureStatRows(int requiredCount)
        {
            if (_statRows.Count == 0) _statRows.Add(_statTemplate);
            while (_statRows.Count < requiredCount)
                _statRows.Add(Instantiate(_statTemplate, _statTemplate.transform.parent));
        }

        private static void SetStatRowActive(TextMeshProUGUI valueText, bool active)
            => valueText.gameObject.SetActive(active);

        private void BindActionButtons()
        {
            _useButton?.BindClickResult(OnClickUseSelectedItem);
            _equipButton?.BindClickResult(OnClickEquipSelectedItem);
            _dropButton?.BindClickResult(OnClickDropSelectedItem);
            if (_quickSlotButtons != null)
            {
                for (int i = 0; i < _quickSlotButtons.Length; i++)
                {
                    int slotIndex = i;
                    _quickSlotButtons[i]?.BindClickResult(
                        () => OnClickAssignQuickSlot(slotIndex));
                }
            }

            _btnClose?.onClick.AddListener(Hide);
        }

        private bool InCombat => UISvc.Actors?.Player?.GetCombat()?.IsInCombat == true;

        private void RefreshActionButtons()
        {
            bool hasItem = _selectedItemData != null && _selectedItemCount > 0;
            bool worn = hasItem && InventoryMgr.IsInventorySlotEquipped(_selectedInventorySlotKey);
            bool equipment = hasItem && _selectedItemData is EquipmentSO;
            bool canEquip = equipment && _selectedCharacter != CharacterActorType.None &&
                InventoryMgr.CanEquipItem(_selectedCharacter, _selectedItemData.itemId);
            bool canRemove = worn && FindWornPosition() != EquipPosition.None;
            _equipButton.Text.text = canRemove ? "장착 해제" : worn ? "옮겨 장착" : "장착";
            var consumable = _selectedItemData as ConsumableSO;
            bool canUse = hasItem && consumable != null &&
                (!consumable.RequiresCharacterTarget || _selectedCharacter != CharacterActorType.None);
            bool battle = canUse && InCombat;
            _useButton.gameObject.SetActive(canUse && !battle);
            _equipButton.gameObject.SetActive(canEquip || canRemove);
            _dropButton.gameObject.SetActive(hasItem && !worn && _selectedItemData.itemType != ItemType.QUEST);
            _quickSlotRegistrationRoot.SetActive(hasItem && consumable != null && consumable.IsQuickSlotCompatible);
            _readingArea.anchorMin = new Vector2(0f, _quickSlotRegistrationRoot.activeSelf ? .322f : .195f);
            _feedback.text = battle
                ? consumable.IsQuickSlotCompatible ? "전투 중에는 퀵슬롯에서만 사용할 수 있습니다." : "전투 중에는 사용할 수 없습니다."
                : canRemove ? "착용 중인 장비입니다."
                : worn ? "다른 동료가 착용 중입니다."
                : equipment && !canEquip ? "이 동료는 장착할 수 없습니다." : string.Empty;
            RefreshQuickSlots();
        }

        private void RefreshQuickSlots()
        {
            if (!_quickSlotRegistrationRoot.activeSelf) return;
            for (int i = 0; i < _quickSlotButtons.Length; i++)
            {
                int id = UIQuickSlotAssignments.GetItemId(i);
                _quickMarks[i].SetActive(id == _selectedItemData.itemId);
                var icon = id == 0 ? null : InventoryMgr.GetItem(id)?.data?.icon;
                _quickIcons[i].sprite = icon;
                _quickIcons[i].enabled = icon != null;
            }
        }

        private UICommonButtonClickResult OnClickAssignQuickSlot(int slotIndex)
        {
            if (_selectedItemData == null) return UICommonButtonClickResult.Failed;
            bool clearing = UIQuickSlotAssignments.GetItemId(slotIndex) == _selectedItemData.itemId;
            bool changed = clearing ? UIQuickSlotAssignments.Clear(slotIndex)
                : UIQuickSlotAssignments.Assign(slotIndex, _selectedItemData);
            if (!changed) return UICommonButtonClickResult.Failed;
            RefreshQuickSlots();
            _feedback.text = clearing ? "퀵슬롯에서 해제했습니다." : "등록했습니다. 다시 누르면 해제합니다.";
            return UICommonButtonClickResult.Success;
        }

        private UICommonButtonClickResult OnClickUseSelectedItem()
        {
            if (_selectedItemData == null || InCombat)
            {
                RefreshActionButtons();
                return UICommonButtonClickResult.Failed;
            }

            if (_selectedItemData is ConsumableSO { effectType: ConsumableEffectType.GrowthPoint } potion)
            {
                if (HasMenuOverlay || UISvc.Party == null || _selectedCharacter == CharacterActorType.None)
                    return UICommonButtonClickResult.Failed;
                int amount = Mathf.FloorToInt(potion.amount);
                if (UISvc.Party.GetGrowthRewardRoom(_selectedCharacter, "potion") < amount)
                {
                    int next = UISvc.Party.GetNextTrainingLevel(_selectedCharacter);
                    _feedback.text = next > 0
                        ? $"수련 한도에 도달했습니다. Lv.{next}부터 다시 사용할 수 있습니다."
                        : "수련을 마쳤습니다. 다른 동료를 선택하세요.";
                    return UICommonButtonClickResult.Failed;
                }

                _pendingDrop = InventoryMgr.GetInventoryItemBySlotKey(_selectedInventorySlotKey);
                if (_pendingDrop == null) return Fail(InventoryActionResult.InvalidItem);
                _potionTarget = _selectedCharacter;
                int before = UISvc.Party.GetAvailableSkillPoints(_potionTarget);
                _dropQuestion.text = $"{_selectedCharacterNameText.text}에게 수련약을 사용할까요?\n성장 포인트  {before} → {before + amount}";
                if (_dropAccept.Text != null) _dropAccept.Text.text = "사용";
                _body.interactable = false;
                _body.blocksRaycasts = false;
                _dropConfirm.SetActive(true);
                SetFocusTarget(_dropCancel.Button);
                return UICommonButtonClickResult.Success;
            }

            InventoryActionResult result = InventoryMgr.TryUseItem(_selectedItemData.itemId, _selectedCharacter);
            if (result == InventoryActionResult.Success && _selectedItemData is ConsumableSO { IsHealingEffect: true })
                Svc.Sound?.PlayUi(GameSoundKey.Heal);
            return RefreshAfterAction(result, "사용했습니다.");
        }

        private EquipPosition FindWornPosition()
        {
            if (_selectedCharacter == CharacterActorType.None || _selectedInventorySlotKey < 0)
                return EquipPosition.None;
            foreach (var slot in _equipmentSlots)
                if (InventoryMgr.GetEquippedItem(_selectedCharacter, slot.Slot) == _selectedInventorySlotKey)
                    return slot.Slot;
            return EquipPosition.None;
        }

        private UICommonButtonClickResult OnClickEquipSelectedItem()
        {
            if (_selectedItemData is not EquipmentSO || _selectedCharacter == CharacterActorType.None)
                return UICommonButtonClickResult.Failed;
            EquipPosition worn = FindWornPosition();
            var result = worn == EquipPosition.None
                ? InventoryMgr.TryEquipInventorySlot(_selectedCharacter, _selectedInventorySlotKey)
                : InventoryMgr.TryUnequipItem(_selectedCharacter, worn);
            if (result != InventoryActionResult.Success) return Fail(result);
            _feedback.text = worn == EquipPosition.None ? "장착했습니다." : "장비를 해제했습니다.";
            return UICommonButtonClickResult.Success;
        }

        private UICommonButtonClickResult OnClickDropSelectedItem()
        {
            if (HasMenuOverlay || _selectedItemData == null) return UICommonButtonClickResult.Failed;
            _pendingDrop = InventoryMgr.GetInventoryItemBySlotKey(_selectedInventorySlotKey);
            if (_pendingDrop == null) return Fail(InventoryActionResult.InvalidItem);
            _dropQuestion.text = $"{_selectedItemNameText.text}  1개를 버릴까요?";
            _body.interactable = false;
            _body.blocksRaycasts = false;
            _dropConfirm.SetActive(true);
            SetFocusTarget(_dropCancel.Button);
            return UICommonButtonClickResult.Success;
        }

        private void DismissDrop()
        {
            _pendingDrop = null;
            _potionTarget = CharacterActorType.None;
            if (_dropAccept.Text != null) _dropAccept.Text.text = _dropAcceptLabel;
            _dropConfirm.SetActive(false);
            _body.interactable = true;
            _body.blocksRaycasts = true;
        }

        private UICommonButtonClickResult CancelDrop()
        {
            bool usingPotion = _potionTarget != CharacterActorType.None;
            DismissDrop();
            SetFocusTarget(usingPotion ? _useButton.Button : _dropButton.Button);
            return UICommonButtonClickResult.Success;
        }

        private UICommonButtonClickResult ConfirmDrop()
        {
            var item = _pendingDrop;
            var target = _potionTarget;
            DismissDrop();
            SetFocusTarget(CurrentItemOrTab);
            if (item == null || !ReferenceEquals(item, InventoryMgr.GetInventoryItemBySlotKey(item.inventorySlotKey)))
                return Fail(InventoryActionResult.InvalidItem);
            if (target != CharacterActorType.None)
            {
                if (target != _selectedCharacter || InCombat) return Fail(InventoryActionResult.NoEffect);
                return RefreshAfterAction(InventoryMgr.TryUseItem(item.data.itemId, target), "성장 포인트를 얻었습니다.");
            }
            return RefreshAfterAction(InventoryMgr.TryDropInventorySlot(item.inventorySlotKey), "버렸습니다.");
        }

        private static string FailureText(InventoryActionResult result) => result switch
        {
            InventoryActionResult.NoEffect => "지금은 효과가 없습니다.",
            InventoryActionResult.OnCooldown => "아직 다시 사용할 수 없습니다.",
            InventoryActionResult.EquippedItem => "먼저 장착을 해제하세요.",
            InventoryActionResult.NotEquippable => "장착할 수 없는 물품입니다.",
            InventoryActionResult.NotDroppable => "버릴 수 없는 물품입니다.",
            InventoryActionResult.InvalidItem or InventoryActionResult.NotEnoughCount => "물품이 부족합니다.",
            _ => "지금은 사용할 수 없습니다.",
        };

        private UICommonButtonClickResult Fail(InventoryActionResult result)
        {
            _feedback.text = FailureText(result);
            return UICommonButtonClickResult.Failed;
        }

        private UICommonButtonClickResult RefreshAfterAction(InventoryActionResult result, string message)
        {
            if (result != InventoryActionResult.Success) return Fail(result);
            RefreshSelectedCharacterSummary();
            RefreshItems(false);
            _feedback.text = message;
            SetFocusTarget(CurrentItemOrTab);
            return UICommonButtonClickResult.Success;
        }
    }
}
