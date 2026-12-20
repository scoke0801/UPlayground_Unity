using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.Crafting;
using UPlayGround.Data.Path;
using UPlayGround.InputDefine;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>
    /// 제작(크래프팅) UI — Popup 레이어
    ///
    /// 레이아웃:
    ///   왼쪽 패널  : 카테고리 탭 + 레시피 리스트 (스크롤)
    ///   오른쪽 패널: 레시피 상세 (결과 아이콘/이름/설명 + 재료 목록 + 비용/시간)
    ///   하단 패널  : 수량 스텝퍼 + 제작 버튼 + 진행 바
    ///
    /// UIPrefabDatabase 키: "Craft" (UIKeyType.Craft)
    /// 호출 예: UISvc.UI.Toggle(UIKeyType.Craft);
    ///
    /// 프리팹 구조는 "UPlayGround/UI 에디터"의 제작 빌더로 생성하거나 갱신한다.
    /// </summary>
    public class UI_Scene_CraftMenu : UI_SceneBase
    {
        // 매니저 참조 캐싱 — 반복 Instance 조회(락 경합) 방지, 파괴 시 fake-null로 재조회
        private IUIRecipeService _cachedRecipeManager;
        private IUIRecipeService RecipeMgr => _cachedRecipeManager != null ? _cachedRecipeManager : (_cachedRecipeManager = UISvc.Recipe);
        private IUIInventoryService _cachedInventoryManager;
        private IUIInventoryService InventoryMgr => _cachedInventoryManager != null ? _cachedInventoryManager : (_cachedInventoryManager = UISvc.Inventory);


        // ──── 왼쪽: 레시피 리스트 ────
        [Header("레시피 리스트")]
        [SerializeField] private Transform              _recipeListContent;
        [SerializeField] private UICraftingRecipeSlot  _recipeSlotPrefab;

        [Header("카테고리 탭")]
        // 탭 하이라이트/단일 선택은 UITabGroup이 관리한다. 인덱스 순서는 TabCategories와 일치.
        [SerializeField] private UITabGroup _tabGroup;

        // ──── 오른쪽: 레시피 상세 ────
        [Header("레시피 상세")]
        [SerializeField] private GameObject           _detailPanel;
        [SerializeField] private Image                _imgResultIcon;
        [SerializeField] private TextMeshProUGUI      _txtResultName;
        [SerializeField] private TextMeshProUGUI      _txtCategoryBadge; // 이름 아래 카테고리 배지 ("장비" 등)
        [SerializeField] private TextMeshProUGUI      _txtDescription;
        [SerializeField] private Transform            _ingredientContent;
        [SerializeField] private UICraftingIngredientSlot _ingredientSlotPrefab;
        [SerializeField] private TextMeshProUGUI      _txtCost;
        [SerializeField] private TextMeshProUGUI      _txtCastTime;

        // ──── 하단: 제작 조작 ────
        [Header("제작 조작")]
        [SerializeField] private Button              _btnCraft;
        [SerializeField] private TextMeshProUGUI     _txtCraftButton;
        [SerializeField] private Button              _btnQtyMinus;
        [SerializeField] private Button              _btnQtyPlus;
        [SerializeField] private Button              _btnQtyMax;
        [SerializeField] private TextMeshProUGUI     _txtQty;
        [SerializeField] private GameObject          _progressRoot;
        [SerializeField] private Image               _imgProgressBar;
        [SerializeField] private TextMeshProUGUI     _txtProgressPercent; // 진행바 위 "0%" 퍼센트 표시
        [SerializeField] private TextMeshProUGUI     _txtCraftStatus;
        [SerializeField] private Button              _btnClose;

        // ──── 런타임 상태 ────
        private readonly List<UICraftingRecipeSlot>      _spawnedRecipeSlots     = new List<UICraftingRecipeSlot>();
        private readonly List<UICraftingIngredientSlot>  _spawnedIngredientSlots = new List<UICraftingIngredientSlot>();

        private int               _selectedRecipeID = -1;
        private int               _quantity         = 1;
        private CraftingCategory? _categoryFilter   = null;  // null = 전체

        // ──────────────────────────────────────────────────────────
        #region UI_Base 생명주기

        private ScrollRect _detailScroll;
        private UIEmptyStateView _emptyState;
        private float _clearAt;
        private int _lastPercent = -1;

        protected override void Awake()
        {
            base.Awake();
            _detailScroll = _detailPanel?.GetComponent<ScrollRect>();
            _emptyState = GetComponentInChildren<UIEmptyStateView>(true);

            _btnCraft.onClick.AddListener(OnClickCraft);
            _btnQtyMinus.onClick.AddListener(() => ChangeQuantity(-1));
            _btnQtyPlus.onClick.AddListener(()  => ChangeQuantity(+1));
            _btnQtyMax?.onClick.AddListener(SetQuantityMax);
            _btnClose?.onClick.AddListener(Hide);

            if (_tabGroup != null)
                _tabGroup.SelectionChanged += OnTabSelected;

            ConfigureTabShortcuts(subTabs: _tabGroup);
            ConfigureMainPageShortcut(UIKeyType.Craft);
        }

        // 탭 인덱스 → 카테고리 필터 (프리팹의 탭 배치 순서와 반드시 일치, null = 전체)
        private static readonly CraftingCategory?[] TabCategories =
        {
            null,
            CraftingCategory.Consumable,
            CraftingCategory.Equipment,
            CraftingCategory.Material,
            CraftingCategory.Special,
        };

        // UITabGroup 선택 콜백 (탭 클릭 및 초기 Select 모두 여기로 들어온다)
        private void OnTabSelected(int index)
        {
            if (index < 0 || index >= TabCategories.Length) return;
            SetCategoryFilter(TabCategories[index]);
        }

        // 입력 레이어 상승/복원은 UI_Base가 BlocksLowerInput 기준으로 일괄 처리한다.
        protected override bool BlocksLowerInput => true;

        protected override void OnShow()
        {
            base.OnShow();

            // IUIRecipeService 이벤트 구독
            RecipeMgr.OnRecipeUnlocked    += OnRecipeUnlocked;
            RecipeMgr.OnCraftingStarted   += OnCraftingStarted;
            RecipeMgr.OnCraftingCompleted += OnCraftingCompleted;
            RecipeMgr.OnCraftingCancelled += OnCraftingCancelled;

            // 인벤토리 수량 변동(제작 차감, 외부 아이템 획득 등)을 실시간으로 반영
            InventoryMgr.OnInventoryChanged += OnInventoryChanged;
            InventoryMgr.OnGoldChanged += OnInventoryChanged;

            _clearAt = 0;
            ClearCraftStatus();
            _selectedRecipeID          = -1;
            _quantity                  = 1;

            if (_detailPanel != null)
                _detailPanel.SetActive(false);

            // "전체" 탭(인덱스 0)을 선택 상태로 시작 → SelectionChanged → SetCategoryFilter(null) → RefreshRecipeList
            if (_tabGroup != null)
            {
                _tabGroup.Select(0);
            }
            else
            {
                _categoryFilter = null;
                RefreshRecipeList();
            }
        }

        protected override void OnHide()
        {
            base.OnHide();

            RecipeMgr.OnRecipeUnlocked    -= OnRecipeUnlocked;
            RecipeMgr.OnCraftingStarted   -= OnCraftingStarted;
            RecipeMgr.OnCraftingCompleted -= OnCraftingCompleted;
            RecipeMgr.OnCraftingCancelled -= OnCraftingCancelled;

            if (InventoryMgr != null)
            {
                InventoryMgr.OnInventoryChanged -= OnInventoryChanged;
                InventoryMgr.OnGoldChanged -= OnInventoryChanged;
            }
        }

        protected override void OnDispose()
        {
            base.OnDispose();

            if (_tabGroup != null)
                _tabGroup.SelectionChanged -= OnTabSelected;

            // 혹시 구독이 남아있으면 정리
            if (RecipeMgr != null)
            {
                RecipeMgr.OnRecipeUnlocked    -= OnRecipeUnlocked;
                RecipeMgr.OnCraftingStarted   -= OnCraftingStarted;
                RecipeMgr.OnCraftingCompleted -= OnCraftingCompleted;
                RecipeMgr.OnCraftingCancelled -= OnCraftingCancelled;
            }

            if (InventoryMgr != null)
            {
                InventoryMgr.OnInventoryChanged -= OnInventoryChanged;
                InventoryMgr.OnGoldChanged -= OnInventoryChanged;
            }
        }

        public override bool PerformBackFunction()
        {
            Hide();
            return false;
        }

        protected override void Update()
        {
            base.Update();
            if (_clearAt > 0 && Time.unscaledTime >= _clearAt)
            {
                _clearAt = 0;
                ClearCraftStatus();
            }

            if (RecipeMgr.IsCrafting())
                SetProgress(RecipeMgr.GetCraftingProgress());
        }

        /// <summary>
        /// 진행바 fillAmount와 퍼센트 텍스트를 함께 갱신한다.
        /// </summary>
        private void SetProgress(float progress01)
        {
            if (!_progressRoot.activeSelf) _progressRoot.SetActive(true);
            progress01 = Mathf.Clamp01(progress01);
            _imgProgressBar.fillAmount = progress01;
            int percent = Mathf.RoundToInt(progress01 * 100f);
            if (_lastPercent == percent) return;
            _lastPercent = percent;
            _txtProgressPercent.SetText("{0}%", percent);
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region 레시피 리스트

        private void RefreshRecipeList()
        {
            // 기존 슬롯 제거
            foreach (var slot in _spawnedRecipeSlots)
            {
                if (slot == null) continue;
                slot.gameObject.SetActive(false);
                Destroy(slot.gameObject);
            }
            _spawnedRecipeSlots.Clear();

            if (!RecipeMgr.IsDBLoaded)
            {
                ShowEmptyRecipes();
                return;
            }

            var ids = RecipeMgr.GetUnlockedRecipeIDs();

            bool selectionStillVisible = false;

            foreach (var id in ids)
            {
                var data = RecipeMgr.GetRecipeData(id);
                if (data == null) continue;

                // 카테고리 필터
                if (_categoryFilter.HasValue && data.category != _categoryFilter.Value)
                    continue;

                var slot = Instantiate(_recipeSlotPrefab, _recipeListContent);
                slot.Init(id, this);
                _spawnedRecipeSlots.Add(slot);

                // 이전 선택 유지
                if (id == _selectedRecipeID)
                {
                    slot.SetSelected(true);
                    selectionStillVisible = true;
                }
            }

            if (_spawnedRecipeSlots.Count == 0)
            {
                ShowEmptyRecipes();
                return;
            }
            _emptyState?.Hide(true);
            _btnCraft.transform.parent.parent.gameObject.SetActive(true);
            SetCraftingControlsLocked(RecipeMgr.IsCrafting());
            RefreshAllSlotCraftability();

            // 현재 선택이 목록에 없으면(최초 진입/카테고리 전환 등) 첫 번째 레시피를 자동 선택한다.
            if (!selectionStillVisible && _spawnedRecipeSlots.Count > 0)
                OnRecipeSlotClicked(_spawnedRecipeSlots[0].RecipeID);

            RefreshCraftButton();
            RebuildNavigation(resetFocus: true);
        }

        private void ShowEmptyRecipes()
        {
            _selectedRecipeID = -1;
            _detailPanel.SetActive(false);
            _btnCraft.transform.parent.parent.gameObject.SetActive(false);
            _emptyState?.Show("아직 배운 제작법이 없습니다", "다른 분류를 살펴보세요.");
            RebuildNavigation(resetFocus: true);
        }

        private void RefreshAllSlotCraftability()
        {
            foreach (var slot in _spawnedRecipeSlots)
                slot.RefreshCraftable();
        }

        private void SetCategoryFilter(CraftingCategory? category)
        {
            _categoryFilter = category;
            RefreshRecipeList();
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region 레시피 선택 (슬롯에서 호출)

        public void OnRecipeSlotClicked(int recipeID)
        {
            if (_selectedRecipeID == recipeID) return;

            // 선택 표시 갱신
            foreach (var slot in _spawnedRecipeSlots)
                slot.SetSelected(slot.RecipeID == recipeID);

            _selectedRecipeID = recipeID;
            if (_detailScroll != null)
            {
                _detailScroll.StopMovement();
                _detailScroll.content.anchoredPosition = Vector2.zero;
            }
            _quantity         = 1;

            ShowRecipeDetail(recipeID);
            RefreshCraftButton();
        }

        private void RebuildNavigation(bool resetFocus = false)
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

            var recipeSelectables = new List<Selectable>();
            foreach (UICraftingRecipeSlot slot in _spawnedRecipeSlots)
            {
                if (slot != null && slot.Selectable != null)
                    recipeSelectables.Add(slot.Selectable);
            }
            UIFocusNavigation.ConfigureVertical(recipeSelectables);

            var actionSelectables = new Selectable[]
            {
                _btnQtyMinus,
                _btnQtyPlus,
                _btnQtyMax,
                _btnCraft,
            };
            UIFocusNavigation.ConfigureHorizontal(actionSelectables);

            Selectable firstAction = UIFocusNavigation.FirstNavigable(actionSelectables);
            Selectable firstRecipe = recipeSelectables.Count > 0 ? recipeSelectables[0] : null;
            Selectable selectedTab = _tabGroup?.GetTab(_tabGroup.SelectedIndex)?.Button;
            foreach (Selectable tab in tabs)
            {
                Navigation navigation = tab.navigation;
                navigation.selectOnDown = firstRecipe ?? firstAction;
                tab.navigation = navigation;
            }
            for (int i = 0; i < recipeSelectables.Count; i++)
            {
                Navigation navigation = recipeSelectables[i].navigation;
                if (i == 0)
                    navigation.selectOnUp = selectedTab ?? (tabs.Count > 0 ? tabs[0] : null);
                navigation.selectOnRight = firstAction ?? _detailScroll?.verticalScrollbar;
                recipeSelectables[i].navigation = navigation;
            }

            Selectable selectedRecipe = null;
            foreach (UICraftingRecipeSlot slot in _spawnedRecipeSlots)
            {
                if (slot != null && slot.RecipeID == _selectedRecipeID)
                {
                    selectedRecipe = slot.Selectable;
                    break;
                }
            }

            var scrollBar = _detailScroll?.verticalScrollbar;
            if (scrollBar != null)
            {
                scrollBar.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = selectedRecipe
                };
            }

            foreach (Selectable action in actionSelectables)
            {
                if (action == null)
                    continue;
                Navigation navigation = action.navigation;
                navigation.selectOnLeft ??= selectedRecipe;
                navigation.selectOnUp = scrollBar;
                action.navigation = navigation;
            }

            Selectable initial = selectedRecipe ?? firstRecipe ?? (tabs.Count > 0 ? tabs[0] : firstAction);
            SetDefaultFocus(initial, resetFocus && IsVisible);
        }

        private void ShowRecipeDetail(int recipeID)
        {
            var recipe = RecipeMgr.GetRecipeData(recipeID);
            if (recipe == null) return;

            if (_detailPanel != null)
                _detailPanel.SetActive(true);

            // 결과 아이콘
            var resultItem = Svc.Item.GetItemData(recipe.resultItemID);
            if (resultItem != null)
            {
                _imgResultIcon.sprite  = resultItem.icon;
                _imgResultIcon.color   = Color.white;
                _imgResultIcon.enabled = resultItem.icon != null;
                _txtResultName.text    = recipe.resultQuantity > 1
                    ? $"{recipe.recipeName}  <size=75%>x{recipe.resultQuantity}</size>"
                    : recipe.recipeName;
            }
            else
            {
                _imgResultIcon.enabled = false;
                _txtResultName.text    = recipe.recipeName;
            }

            // 카테고리 배지
            if (_txtCategoryBadge != null)
                _txtCategoryBadge.text = GetCategoryLabel(recipe.category);

            _txtDescription.text = recipe.description;

            // 비용 / 시간
            _txtCost.text = recipe.costType == CostType.Free
                ? "무료"
                : $"{recipe.costAmount} G";

            _txtCastTime.text = $"{recipe.castTimeSeconds:0.0}초";

            // 재료 슬롯 재생성
            foreach (var s in _spawnedIngredientSlots)
                if (s != null) Destroy(s.gameObject);
            _spawnedIngredientSlots.Clear();

            var availability = RecipeMgr.GetIngredientAvailability(recipeID, _quantity);
            foreach (var ingr in RecipeMgr.GetEffectiveIngredients(recipeID, _quantity))
            {
                var slot = Instantiate(_ingredientSlotPrefab, _ingredientContent);
                availability.TryGetValue(ingr.ingredientItemID, out bool isAvailable);
                slot.Init(ingr.ingredientItemID, ingr.requiredQuantity, 1, isAvailable);
                _spawnedIngredientSlots.Add(slot);
            }

            UpdateQuantityText();
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region 수량 스텝퍼

        private void ChangeQuantity(int delta)
        {
            _quantity = Mathf.Max(1, _quantity + delta);
            UpdateQuantityText();
            RefreshIngredientCounts();
            RefreshCraftButton();
        }

        /// <summary>
        /// 현재 보유 재료·골드로 만들 수 있는 최대 수량으로 설정한다.
        /// 제작 가능한 조합이 없으면 최소 1로 유지한다.
        /// </summary>
        private void SetQuantityMax()
        {
            if (_selectedRecipeID == -1) return;
            if (RecipeMgr.IsCrafting()) return;

            int max     = RecipeMgr.GetMaxCraftableQuantity(_selectedRecipeID);
            _quantity   = Mathf.Max(1, max);

            UpdateQuantityText();
            RefreshIngredientCounts();
            RefreshCraftButton();
        }

        private static string GetCategoryLabel(CraftingCategory category)
        {
            switch (category)
            {
                case CraftingCategory.Consumable: return "소비";
                case CraftingCategory.Equipment:  return "장비";
                case CraftingCategory.Material:   return "재료";
                case CraftingCategory.Special:    return "특수";
                default:                          return string.Empty;
            }
        }

        private void UpdateQuantityText()
        {
            _txtQty.text = _quantity.ToString();
            UpdateResultTotals();
        }

        private void UpdateResultTotals()
        {
            if (_selectedRecipeID == -1) return;
            var recipe = RecipeMgr.GetRecipeData(_selectedRecipeID);
            if (recipe == null) return;
            int owned = InventoryMgr.GetItemCount(recipe.resultItemID);
            _txtCategoryBadge.text = $"{GetCategoryLabel(recipe.category)}    보유 {owned:N0}개    제작 {(long)recipe.resultQuantity * _quantity:N0}개";
            _txtCost.text = recipe.costType == CostType.Free
                ? "무료" : $"비용  {(long)recipe.costAmount * _quantity:N0} G";
        }

        private void RefreshIngredientCounts()
        {
            if (_selectedRecipeID == -1) return;

            var ingredients = RecipeMgr.GetEffectiveIngredients(_selectedRecipeID, _quantity);
            var availability = RecipeMgr.GetIngredientAvailability(_selectedRecipeID, _quantity);
            for (int i = 0; i < _spawnedIngredientSlots.Count && i < ingredients.Count; i++)
            {
                availability.TryGetValue(ingredients[i].ingredientItemID, out bool isAvailable);
                _spawnedIngredientSlots[i].RefreshCount(ingredients[i].requiredQuantity, 1, isAvailable);
            }
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region 제작 버튼

        private void OnClickCraft()
        {
            if (_selectedRecipeID == -1) return;

            if (RecipeMgr.IsCrafting())
            {
                RecipeMgr.CancelCrafting();
                return;
            }

            RecipeMgr.TryStartCrafting(_selectedRecipeID, _quantity);
        }

        private void RefreshCraftButton()
        {
            if (_selectedRecipeID == -1)
            {
                _btnCraft.interactable = false;
                _txtCraftButton.text   = "레시피 선택";
            }
            else if (RecipeMgr.IsCrafting())
            {
                _btnCraft.interactable = true;
                _txtCraftButton.text   = "취소";
            }
            else
            {
                bool canCraft = RecipeMgr.CanCraft(_selectedRecipeID, _quantity);
                CraftAvailabilityReason reason = RecipeMgr.GetCraftAvailabilityReason(_selectedRecipeID, _quantity);
                _btnCraft.interactable = canCraft;
                _txtCraftButton.text   = canCraft ? "제작" : GetUnavailableLabel(reason);
            }

            RebuildNavigation();
        }

        private static string GetUnavailableLabel(CraftAvailabilityReason reason)
        {
            switch (reason)
            {
                case CraftAvailabilityReason.InvalidResult:
                    return "결과 아이템 없음";
                case CraftAvailabilityReason.NotEnoughCost:
                    return "골드 부족";
                case CraftAvailabilityReason.IngredientEquipped:
                    return "재료로 쓸 장비를 먼저 해제하세요";
                case CraftAvailabilityReason.NotEnoughIngredients:
                    return "재료 부족";
                case CraftAvailabilityReason.Locked:
                    return "레시피 잠김";
                case CraftAvailabilityReason.AlreadyCrafting:
                    return "제작 중";
                default:
                    return "제작 불가";
            }
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region IUIRecipeService 이벤트 콜백

        private void OnRecipeUnlocked(int recipeID)
        {
            RefreshRecipeList();
        }

        /// <summary>
        /// 인벤토리 수량이 바뀔 때(제작 재료 차감, 외부 아이템 획득/소모 등) 호출된다.
        /// 목록 재생성 없이 좌측 제작 가능 여부·우측 재료 카운트·제작 버튼만 갱신한다.
        /// </summary>
        private void OnInventoryChanged()
        {
            RefreshAllSlotCraftability();
            UpdateResultTotals();
            RefreshIngredientCounts();
            RefreshCraftButton();
        }

        private void OnCraftingStarted(int recipeID)
        {
            SetProgress(0f);
            _clearAt = 0;
            _txtCraftStatus.text = "제작 중…";
            _txtCraftButton.text       = "취소";

            SetCraftingControlsLocked(true);
            RebuildNavigation();
        }

        private void OnCraftingCompleted(int recipeID, int resultCount)
        {
            SetProgress(1f);
            _txtCraftStatus.text = $"제작 완료  +{resultCount:N0}";
            SetCraftingControlsLocked(false);

            // 새 레시피는 해금 이벤트에서 목록에 반영한다.
            OnInventoryChanged();

            // 완료 메시지 1.5초 후 초기화
            _clearAt = Time.unscaledTime + 1.5f;
        }

        private void OnCraftingCancelled()
        {
            _progressRoot.SetActive(false);
            _txtCraftStatus.text       = "취소됨";
            SetCraftingControlsLocked(false);
            RefreshCraftButton();

            _clearAt = Time.unscaledTime + 1f;
        }

        /// <summary>
        /// 제작 진행 중 수량·닫기 조작을 잠그고 취소(=제작) 버튼만 활성화한다.
        /// SetInteractable(CanvasGroup 전체)과 달리 개별 버튼을 제어하므로
        /// 취소 버튼 클릭이 blocksRaycasts에 막히지 않는다.
        /// </summary>
        private void SetCraftingControlsLocked(bool locked)
        {
            _btnQtyMinus.interactable             = !locked;
            _btnQtyPlus.interactable              = !locked;
            if (_btnQtyMax != null) _btnQtyMax.interactable = !locked;
            if (_btnClose != null) _btnClose.interactable = !locked;
            _btnCraft.interactable                = true;   // 제작/취소 버튼은 항상 활성
        }

        private void ClearCraftStatus()
        {
            _progressRoot.SetActive(false);
            _txtCraftStatus.text = string.Empty;
        }

        #endregion
    }
}
