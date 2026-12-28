using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UPlayGround.Ability.Core;
using UPlayGround.Components;
using UPlayGround.Data.Combat;
using UPlayGround.Contracts.Ability;

namespace UPlayGround.UI.InputPrompt
{
    /// <summary>
    /// 고정 스킬바의 슬롯 1개. Ability(Skill1) / Ultimate(Skill2)는 <see cref="ComboInputToken"/>으로 정의되며
    /// 그 토큰이 키캡 글리프·콤보 힌트 매칭·게이지 슬롯을 모두 결정한다.
    ///
    /// 콤보 힌트와 스킬 사용 가능 효과는 서로 독립적으로 표시한다.
    /// </summary>
    public class UISkillSlot : MonoBehaviour, IPointerClickHandler
    {
        [Header("정의")]
        [Tooltip("이 슬롯이 대표하는 입력 토큰. Skill1은 Ability, Skill2는 Ultimate로 취급한다.")]
        [SerializeField] private ComboInputToken _token = ComboInputToken.Skill1;

        [Tooltip("Ability에 전용 아이콘이 없을 때 사용할 기본 아이콘.")]
        [SerializeField] private Sprite _icon;

        [Tooltip("게이지 비용 슬롯 오버라이드(-1=토큰에서 자동: Skill1→0, Skill2→1, 그 외 게이지 없음).")]
        [SerializeField] private int _gaugeSlotOverride = -1;

        [Tooltip("키캡 표시용 입력 액션 오버라이드. 비우면 토큰 기본 매핑을 사용한다.")]
        [SerializeField] private string _inputActionOverride;

        [Header("자원 표시 옵션")]
        [Tooltip("이 슬롯에서 Ability/Ultimate 비용 및 쿨타임 판정을 사용할지 여부. 약공격/강공격처럼 자원 UI가 필요 없는 슬롯은 끈다.")]
        [SerializeField] private bool _useGaugeFeature = true;
        [Tooltip("슬롯 내부 게이지 UI를 표시할지 여부.")]
        [SerializeField] private bool _showGaugeUi = true;
        [Tooltip("슬롯 내부 쿨타임 UI를 표시할지 여부.")]
        [SerializeField] private bool _showCooldownUi = true;
        [Tooltip("쿨타임 텍스트 표시 형식. 예: 0.0 = 소수 1자리, 0.00 = 소수 2자리")]
        [SerializeField, Min(0f)] private float _shortCooldownThreshold = 3f;
        [SerializeField] private Image _lockedIcon;
        private int _displayedCooldownTick = int.MinValue;

        [Header("렌더 타깃")]
        [SerializeField] private Image              _iconImage;
        [SerializeField] private UIInputPromptIcon _keyIcon;   // 키캡 글리프(디바이스 자동 전환)
        [SerializeField] private TextMeshProUGUI    _labelText;
        [SerializeField] private string             _defaultLabel;
        [SerializeField] private GameObject         _readyGlow;  // 콤보 다음 키 발광
        [SerializeField] private GameObject         _comboGlow;  // 콤보 다음 키 강조(추가 연출)
        [Tooltip("스킬을 사용할 수 있는 동안 표시하는 효과. 콤보 힌트와 별도다.")]
        [SerializeField] private Image _availableEffect;
        
        [Tooltip("게이지 부족 시 어둡게(선택). 없으면 무시.")]
        [SerializeField] private CanvasGroup        _dimGroup;
        [SerializeField] private float              _dimAlpha = 0.5f;
        [Tooltip("Ability 미할당 상태일 때만 기본 프리팹 아이콘을 숨긴다. 잠금·쿨타임·자원 부족 중에는 아이콘을 유지한다(잠금은 자물쇠 아이콘으로 표현).")]
        [SerializeField] private bool               _hideIconWhenUnavailable = true;
        
        [SerializeField] private GameObject         _availableRoot;
        [SerializeField] private Image              _gaugeFill;
        [SerializeField] private TextMeshProUGUI    _gaugeText;
        [SerializeField] private GameObject         _cooldownRoot;
        [SerializeField] private Image              _cooldownFill;
        [SerializeField] private TextMeshProUGUI    _cooldownText;

        [Header("트윈 (DOTween)")]
        [Tooltip("스킬 입력과 게이지 충족 시 펀치 트윈을 재생할지 여부.")]
        [SerializeField] private bool _enableTween = true;
        [Tooltip("펀치 대상. 비우면 이 슬롯 자신의 transform을 사용한다.")]
        [SerializeField] private RectTransform _tweenTarget;
        [Tooltip("스킬 사용 순간 슬롯 펀치 세기(스케일 가산). 0.15=1.0→1.15.")]
        [SerializeField] private float _usePunch = 0.15f;
        [Tooltip("스킬 사용 순간 펀치 지속(초).")]
        [SerializeField] private float _useDuration = 0.25f;
        [Tooltip("사용 가능 복귀 시 슬롯 펀치 세기(사용보다 살짝 크게).")]
        [SerializeField] private float _readyPunch = 0.2f;
        [Tooltip("사용 가능 복귀 펀치 지속(초).")]
        [SerializeField] private float _readyDuration = 0.3f;
        [Tooltip("게이지 충족 시 사용 가능 오버레이 팝-인 세기.")]
        [SerializeField] private float _overlayPunch = 0.25f;
        [Tooltip("오버레이 팝-인 지속(초).")]
        [SerializeField] private float _overlayDuration = 0.25f;

        public ComboInputToken Token => _token;
        internal Sprite DefaultIcon => _icon;
        internal UIInputPromptIcon KeyIcon => _keyIcon;
        internal TextMeshProUGUI Label => _labelText;
        internal string SharedModifier { get; set; }

        public void AlignCombatIcons(UIVisualThemeSO theme)
        {
            if (_keyIcon != null)
            {
                ((RectTransform)_keyIcon.transform).anchoredPosition = new Vector2(0, 45);
                _keyIcon.StyleHud(31, 102);
            }
            // 입력 펀치의 부모와 클릭 영역은 유지하고 마름모 배경만 투명하게 한다.
            if (_tweenTarget != null && _tweenTarget.TryGetComponent<Image>(out var frame))
            {
                frame.color = Color.clear;
            }
            if (theme != null)
            {
                if (_cooldownFill != null)
                {
                    _cooldownFill.sprite = theme.CombatPanel;
                    _cooldownFill.type = Image.Type.Filled;
                    _cooldownFill.fillMethod = Image.FillMethod.Radial360;
                    _cooldownFill.fillOrigin = (int)Image.Origin360.Top;
                    _cooldownFill.rectTransform.sizeDelta = Vector2.one * 60;
                }
                if (_comboGlow != null && _comboGlow.TryGetComponent<Image>(out var glow))
                {
                    glow.sprite = theme.RevivalRing;
                    glow.rectTransform.sizeDelta = Vector2.one * 60;
                }
                if (_availableEffect != null)
                {
                    _availableEffect.sprite = theme.RevivalRing;
                    _availableEffect.rectTransform.sizeDelta = Vector2.one * 60;
                }
            }
            if (_iconImage == null) return;
            if (!UI_HUD_Skill.IsSkillSlot(Token)) _iconImage.color = HudGoldTrim.Ivory;
            _iconImage.rectTransform.sizeDelta = Vector2.one * 56;
            _iconImage.rectTransform.anchoredPosition = Vector2.zero;
        }

        // 슬롯이 소유해 연속 입력에도 오브젝트가 쌓이지 않는다. 펀치와 독립된 크기로 퍼진다.
        internal void PreparePaintBloom(UIVisualThemeSO theme)
        {
            if (_paintBloom != null || theme == null || theme.PaintBloom == null) return;
            _paintBloom = new GameObject("PaintBloom", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            _paintBloom.rectTransform.SetParent(transform, false);
            _paintBloom.rectTransform.SetAsFirstSibling();
            _paintBloom.rectTransform.sizeDelta = Vector2.one * theme.BloomSize;
            _paintBloom.sprite = theme.PaintBloom;
            _paintBloom.raycastTarget = false;
            _paintBloom.canvasRenderer.SetAlpha(0f);
            _bloomDuration = theme.BloomDuration;
        }

        private void PaintAt(float progress) => ApplyPaintBloom(_paintBloom, progress);

        /// <summary>번짐 FX의 진행도별 크기·투명도를 적용한다. 화면 클릭 FX와 공유한다.</summary>
        internal static void ApplyPaintBloom(Image bloom, float progress)
        {
            // 처음에는 빠르게 스며들고 외곽이 퍼지는 동안 잔색을 걷어낸다.
            float remaining = 1f - progress;
            bloom.rectTransform.localScale = Vector3.one * (1f - remaining * remaining * remaining);
            bloom.canvasRenderer.SetAlpha(remaining * remaining);
        }

        internal void StopPaintBloom()
        {
            _bloomTween?.Kill();
            _bloomTween = null;
            if (_paintBloom != null) _paintBloom.canvasRenderer.SetAlpha(0f);
        }

        /// <summary>이 슬롯이 게이지를 요구하는지(스킬 슬롯).</summary>
        public bool RequiresGauge { get; private set; }
        /// <summary>게이지 비용 슬롯 인덱스(RequiresGauge일 때 유효).</summary>
        public int GaugeSlot { get; private set; }

        // 게이지/쿨타임 UI가 _availableRoot 하위인지 여부. UI 계층은 런타임에 불변이라 Initialize에서 1회 캐시한다.
        private bool _gaugeUiUnderAvailableRoot;
        private bool _cooldownUiUnderAvailableRoot;
        private UPlayGround.Data.Config.SettingsData _settings;
        private bool _unavailable;
        private bool _layerVisible = true;
        private float _layerOpacity = 1f;
        private HudGoldTrim _emptyKnot;
        internal void SetLayerOpacity(float opacity)
        {
            _layerOpacity = opacity;
            if (_dimGroup) _dimGroup.alpha = opacity * Mathf.Max(.59f, _stateAlpha * _contextAlpha);
        }

        internal void SetEmptySkill()
        {
            SetIcon(null);
            SetDefaultLabel(string.Empty);
            if (!_emptyKnot) _emptyKnot = HudGoldTrim.Create(transform, HudGoldTrim.Shape.Knot, Vector2.one * 36, Vector2.zero);
            _emptyKnot.enabled = true;
        }
        private float _stateAlpha = 1f;
        private bool _contextIdle;
        private float _contextAlpha = 1f;

        // 슬롯 전체에 같은 투명도를 적용해 대기 중에도 키와 이름을 함께 읽을 수 있게 한다.
        internal void SetContextIdle(bool idle, UIVisualThemeSO theme)
        {
            _contextIdle = idle;
            _contextAlpha = idle ? theme?.ChainIdleAlpha ?? _dimAlpha : 1f;
            if (idle) _entryTween?.Kill(true);
            SetLayerOpacity(_layerOpacity);
            if (_dimGroup) _dimGroup.blocksRaycasts = _layerVisible && !_unavailable && !_contextIdle;
        }

        internal void PlayChainReady()
        {
            if (!_contextIdle && CanAnimate && _iconImage != null)
                Punch(ref _entryTween, _iconImage.rectTransform, _readyPunch, _readyDuration);
        }

        // 숨긴 동안에도 쿨다운과 키 표시를 갱신해 전환 첫 프레임부터 정확한 상태를 보여 준다.
        public void SetLayerVisible(bool visible)
        {
            if (_layerVisible && !visible)
            {
                KillTweens();
                ScaleTarget.localScale = _baseScale;
            }
            _layerVisible = visible;
            if (_dimGroup == null) return;
            _dimGroup.blocksRaycasts = visible && !_unavailable && !_contextIdle;
            SetLayerOpacity(visible ? 1f : 0f);
        }

        private void SetStateAlpha(float alpha)
        {
            _stateAlpha = alpha;
            SetLayerOpacity(_layerOpacity);
            if (_dimGroup) _dimGroup.blocksRaycasts = _layerVisible && !_unavailable && !_contextIdle;
        }
        private System.Action<UISkillSlot> _clickHandler;

        /// <summary>HUD가 슬롯 클릭을 gameplay 입력으로 연결할 때 호출한다.</summary>
        public void SetClickHandler(System.Action<UISkillSlot> clickHandler) =>
            _clickHandler = clickHandler;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_contextIdle || _unavailable || !_layerVisible || eventData.button != PointerEventData.InputButton.Left)
                return;

            _clickHandler?.Invoke(this);
        }

        /// <summary>
        /// 게이지와 무관한 외부 쿨타임 소스(remaining, duration)를 샘플링한다. 예: 대시 쿨타임은
        /// 이동 컨트롤러가 소유한다. null이면 게이지 슬롯(<see cref="GaugeSlot"/>)에서 쿨타임을 읽는다.
        /// </summary>
        public delegate void CooldownSample(out float remaining, out float duration);
        private CooldownSample _cooldownSource;

        /// <summary>외부 쿨타임 소스를 주입/해제한다. HUD가 슬롯 토큰에 맞는 소스를 배선한다.</summary>
        public void SetCooldownSource(CooldownSample source) => _cooldownSource = source;

        /// <summary>런타임에서 HUD가 고정 슬롯을 보강할 때 사용한다.</summary>
        public void Configure(
            ComboInputToken token,
            Sprite icon,
            string inputActionOverride,
            bool useGaugeFeature,
            bool showGaugeUi,
            bool showCooldownUi)
        {
            _token = token;
            _gaugeSlotOverride = -1;
            _icon = icon;
            _inputActionOverride = inputActionOverride;
            _useGaugeFeature = useGaugeFeature;
            _showGaugeUi = showGaugeUi;
            _showCooldownUi = showCooldownUi;
        }

        /// <summary>아이콘/키캡/게이지 슬롯을 1회 설정한다(바인드 시 호출).</summary>
        public void Initialize()
        {
            _settings = UISvc.Settings?.Data;
            if (string.IsNullOrWhiteSpace(_defaultLabel) && _labelText != null)
                _defaultLabel = _labelText.text;

            if (_iconImage != null)
            {
                if (_emptyKnot) _emptyKnot.enabled = false;
                _iconImage.sprite  = _icon;
            }
            _unavailable = false;
            if (_lockedIcon != null) _lockedIcon.gameObject.SetActive(false);
            RefreshIconVisibility();

            if (_keyIcon != null && TryResolveInputAction(out string map, out string action))
                _keyIcon.SetAction(map, action, SharedModifier);

            ResolveGaugeSlot();
            CacheAvailableRootMembership();
            SetComboHint(false);
            SetHintLabel(null);
            ClearGaugeState();
            ResetTweenState();   // 바인드/스왑 시 트윈 베이스라인 재설정(오발화 방지).
        }

        /// <summary>현재 입력으로 이어지는 Ability 라우트명을 표시하고, 힌트가 끝나면 기본 라벨로 복구한다.</summary>
        public void SetHintLabel(string routeLabel)
        {
            if (_labelText == null)
                return;

            _labelText.text = _unavailable || string.IsNullOrWhiteSpace(routeLabel)
                ? _defaultLabel
                : routeLabel;
        }

        public void SetLocked(bool locked)
        {
            if (_lockedIcon != null) _lockedIcon.gameObject.SetActive(locked);
            RefreshIconVisibility();
        }

        public void SetPresentationIcon(Sprite icon) => SetIcon(icon != null ? icon : _icon);

        public void SetIcon(Sprite icon) => SetIcon(icon, false);

        private bool? _iconDefaultPreserveAspect;

        /// <summary>초상처럼 비율이 정사각형이 아닌 그림은 비율을 유지해 찌그러지지 않게 한다.</summary>
        public void SetIcon(Sprite icon, bool preserveAspect)
        {
            if (_iconImage == null)
                return;
            _iconDefaultPreserveAspect ??= _iconImage.preserveAspect;
            if (_emptyKnot) _emptyKnot.enabled = false;
            _iconImage.sprite = icon;
            _iconImage.preserveAspect = preserveAspect || _iconDefaultPreserveAspect.Value;
            RefreshIconVisibility();
        }

        public void SetDefaultLabel(string label)
        {
            _defaultLabel = label;
            SetHintLabel(null);
        }

        private bool TryResolveInputAction(out string map, out string action)
        {
            if (!string.IsNullOrEmpty(_inputActionOverride)
                && ComboTokenInput.TryGetAction(_token, out map, out _, out _))
            {
                action = _inputActionOverride;
                return true;
            }

            return ComboTokenInput.TryGetAction(_token, out map, out action, out _);
        }

        /// <summary>게이지/쿨타임 UI가 _availableRoot 하위인지 1회 계산해 캐시한다(계층은 런타임 불변).</summary>
        private void CacheAvailableRootMembership()
        {
            _gaugeUiUnderAvailableRoot =
                IsChildOfAvailableRoot(_gaugeFill) || IsChildOfAvailableRoot(_gaugeText);

            _cooldownUiUnderAvailableRoot =
                IsChildOfAvailableRoot(_cooldownRoot)
                || IsChildOfAvailableRoot(_cooldownFill)
                || IsChildOfAvailableRoot(_cooldownText);
        }

        private void ResolveGaugeSlot()
        {
            if (!_useGaugeFeature)
            {
                RequiresGauge = false;
                GaugeSlot     = -1;
                return;
            }

            if (_gaugeSlotOverride >= 0)
            {
                RequiresGauge = true;
                GaugeSlot     = _gaugeSlotOverride;
                return;
            }

            switch (_token)
            {
                case ComboInputToken.Equipped2: RequiresGauge = true; GaugeSlot = (int)PlayerSkillSlot.Skill2; break;
                case ComboInputToken.Equipped3: RequiresGauge = true; GaugeSlot = (int)PlayerSkillSlot.Skill3; break;
                case ComboInputToken.Equipped4: RequiresGauge = true; GaugeSlot = (int)PlayerSkillSlot.Skill4; break;
                case ComboInputToken.Skill1: RequiresGauge = true; GaugeSlot = 0; break;
                case ComboInputToken.Skill2: RequiresGauge = true; GaugeSlot = 1; break;
                case ComboInputToken.ElementalImbue:
                    RequiresGauge = true;
                    GaugeSlot = (int)PlayerSkillSlot.ElementalImbue;
                    break;
                default:                     RequiresGauge = false; GaugeSlot = -1; break;
            }
        }

        /// <summary>
        /// 게이지 상태 갱신. 자원 부족은 dim으로 표현하며 잠금 여부와 구분한다.
        /// 공유 게이지의 연속 fill은 파티 패널이 담당.
        /// 게이지 비요구 슬롯(약/강 등)은 항상 ready 취급.
        /// </summary>
        public void SetGaugeState(bool ready)
        {
            _unavailable = false;
            SetLocked(false);
            RefreshIconVisibility();

            SetStateAlpha(RequiresGauge && !ready ? _dimAlpha : 1f);
        }

        /// <summary>Ability 슬롯 자체가 없거나 런타임 상태를 조회할 수 없을 때 명시적으로 비활성화한다.</summary>
        public void SetUnavailable()
        {
            _unavailable = true;
            SetAvailableEffect(false);
            _stateInitialized = false;
            SetLocked(false);
            RefreshIconVisibility();

            SetComboHint(false);
            SetStateAlpha(_dimAlpha * .7f);
            ClearGaugeState();
        }

        private void RefreshIconVisibility()
        {
            if (_iconImage == null)
                return;

            // 잠금 상태에서도 아이콘은 노출한다(빈 슬롯이 어색해 보이는 문제).
            // 잠금은 자물쇠 아이콘으로 표현하고, 아이콘 자체는 Ability 미할당일 때만 숨긴다.
            bool hideForAvailability =
                _hideIconWhenUnavailable && _unavailable;
            _iconImage.enabled = _iconImage.sprite != null && !hideForAvailability;
        }

        /// <summary>
        /// 이 슬롯에 연결된 자원/쿨타임 UI를 갱신한다. Ability는 쿨타임만, Ultimate는 게이지와 쿨타임을 표시한다.
        /// 반환값은 프레임 갱신이 필요한 쿨타임 표시 여부.
        /// </summary>
        public bool SetGaugeState(PlayerAbilityResourceView gauge)
        {
            bool hasGauge = RequiresGauge && gauge != null;

            // 쿨타임 소스 결정: 외부 소스(대시 등)가 있으면 우선, 없으면 게이지 슬롯에서 읽는다.
            float cooldownRemaining = 0f;
            float cooldownDuration  = 0f;
            if (_cooldownSource != null)
                _cooldownSource(out cooldownRemaining, out cooldownDuration);
            else if (hasGauge)
            {
                cooldownRemaining = gauge.GetSkillCooldownRemaining(GaugeSlot);
                cooldownDuration  = gauge.GetSkillCooldownDuration(GaugeSlot);
            }

            // 표시할 자원도 쿨타임 소스도 없는 슬롯(약/강 등)은 비활성 처리한다.
            if (!hasGauge && _cooldownSource == null)
            {
                SetGaugeState(true);
                ClearGaugeState();
                return false;
            }

            bool hasCooldown  = cooldownRemaining > 0f;
            bool showCooldown = _showCooldownUi && hasCooldown;

            // ── 게이지(자원) 표시: 게이지 슬롯일 때만 유효. 외부 쿨타임 전용 슬롯은 0 처리. ──
            float current = hasGauge ? gauge.CurrentGauge : 0f;
            float max     = hasGauge ? gauge.MaxGauge : 0f;
            bool usesGaugeCost = hasGauge && PlayerAbilityResourceView.UsesGaugeCost(GaugeSlot);
            bool showGauge = _showGaugeUi && usesGaugeCost;
            float gaugeRatio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            bool isFullGauge = max > 0f && current >= max;
            // 게이지 슬롯은 게이지 충족, 외부 쿨타임 전용 슬롯은 쿨타임이 없을 때 사용 가능.
            bool ready = hasGauge ? gauge.CanUseSkill(GaugeSlot) : !hasCooldown;

            SetGaugeState(ready);

            bool gaugeCharged = hasGauge && usesGaugeCost && isFullGauge;
            SetAvailableEffect(gaugeCharged);
            if (_availableRoot != null)
                _availableRoot.SetActive(ShouldShowAvailableRoot(gaugeCharged, showCooldown));

            if (_gaugeFill != null)
            {
                _gaugeFill.gameObject.SetActive(showGauge);
                _gaugeFill.fillAmount = showGauge ? gaugeRatio : 0f;
            }

            if (_gaugeText != null)
            {
                _gaugeText.gameObject.SetActive(showGauge);
                _gaugeText.text = showGauge && max > 0f
                    ? $"{Mathf.FloorToInt(current)}/{Mathf.FloorToInt(max)}"
                    : string.Empty;
            }

            if (_cooldownRoot != null)
                _cooldownRoot.SetActive(showCooldown);

            if (_cooldownFill != null)
            {
                _cooldownFill.gameObject.SetActive(_showCooldownUi);
                _cooldownFill.fillAmount = showCooldown && cooldownDuration > 0f
                    ? Mathf.Clamp01(cooldownRemaining / cooldownDuration)
                    : 0f;
            }

            if (_cooldownText != null)
            {
                _cooldownText.gameObject.SetActive(showCooldown);
                UpdateCooldownText(showCooldown ? cooldownRemaining : 0f);
            }

            // 상태 전이 트윈은 오버레이 SetActive 이후에 평가한다(팝-인 대상이 활성 상태여야 함).
            DriveTweens(hasGauge ? gaugeCharged : !hasCooldown);

            return showCooldown;
        }

        /// <summary>
        /// 신규 Ability 런타임의 읽기 전용 상태를 표시한다.
        /// UI는 비용/사용 가능 여부를 재계산하지 않고 전달된 값을 그대로 사용한다.
        /// </summary>
        public bool SetAbilityState(in AbilitySlotViewState state)
        {
            bool isLocked = !state.IsUnlocked || state.BlockReason == AbilityActivationResult.Locked;
            float cooldownRemaining = Mathf.Max(0f, state.CooldownRemaining);
            float cooldownDuration = Mathf.Max(0f, state.CooldownDuration);
            bool hasCooldown = cooldownRemaining > 0f;
            bool showCooldown = _showCooldownUi && hasCooldown && !isLocked;
            bool hasResourceCost = state.ResourceRequired > 0f;
            float resourceRatio = hasResourceCost
                ? Mathf.Clamp01(state.ResourceCurrent / state.ResourceRequired)
                : 1f;

            // 미습득 → 쿨타임 → 자원 부족 순으로 표시하여 서로 다른 상태를 겹쳐 전달하지 않는다.
            bool isResourceInsufficient = hasResourceCost && state.ResourceCurrent < state.ResourceRequired;
            SetGaugeState(!isLocked && (hasCooldown || !isResourceInsufficient));
            SetLocked(isLocked);
            bool gaugeCharged = state.IsGranted && !isLocked && hasResourceCost && !isResourceInsufficient;
            SetAvailableEffect(gaugeCharged);
            if (_availableRoot != null)
                _availableRoot.SetActive(ShouldShowAvailableRoot(gaugeCharged, showCooldown));

            if (_gaugeFill != null)
            {
                bool showGauge = _showGaugeUi && hasResourceCost;
                _gaugeFill.gameObject.SetActive(showGauge);
                _gaugeFill.fillAmount = showGauge ? resourceRatio : 0f;
            }

            if (_gaugeText != null)
            {
                bool showGauge = _showGaugeUi && hasResourceCost;
                _gaugeText.gameObject.SetActive(showGauge);
                _gaugeText.text = showGauge
                    ? $"{Mathf.FloorToInt(state.ResourceCurrent)}/{Mathf.FloorToInt(state.ResourceRequired)}"
                    : string.Empty;
            }

            if (_cooldownRoot != null)
                _cooldownRoot.SetActive(showCooldown);
            if (_cooldownFill != null)
            {
                _cooldownFill.gameObject.SetActive(_showCooldownUi);
                _cooldownFill.fillAmount = showCooldown && cooldownDuration > 0f
                    ? Mathf.Clamp01(cooldownRemaining / cooldownDuration)
                    : 0f;
            }
            if (_cooldownText != null)
            {
                _cooldownText.gameObject.SetActive(showCooldown);
                UpdateCooldownText(showCooldown ? cooldownRemaining : 0f);
            }

            DriveTweens(!isLocked && !hasCooldown && !isResourceInsufficient);
            return showCooldown;
        }

        private void UpdateCooldownText(float remaining)
        {
            bool shortTime = remaining > 0f && remaining < _shortCooldownThreshold;
            int tick = Mathf.CeilToInt(remaining * (shortTime ? 10f : 1f));
            int signature = shortTime ? -tick - 2 : tick;
            if (_displayedCooldownTick == signature) return;
            // 흰 문양 위에서도 남은 시간을 읽을 수 있게 표시 전환 시에만 밝기를 바꾼다.
            bool wasCounting = _displayedCooldownTick != 0 && _displayedCooldownTick != int.MinValue;
            if (_iconImage != null && wasCounting != (remaining > 0f))
                _iconImage.canvasRenderer.SetAlpha(remaining > 0f ? .22f : 1f);
            _displayedCooldownTick = signature;
            if (remaining <= 0f) _cooldownText.text = string.Empty;
            else _cooldownText.SetText(shortTime ? "{0:1}" : "{0:0}", shortTime ? tick / 10f : tick);
        }

        private bool ShouldShowAvailableRoot(bool canShowAvailable, bool showCooldown)
        {
            if (canShowAvailable)
                return true;

            bool containsGaugeUi = _showGaugeUi
                                   && PlayerAbilityResourceView.UsesGaugeCost(GaugeSlot)
                                   && _gaugeUiUnderAvailableRoot;
            bool containsCooldownUi = showCooldown && _cooldownUiUnderAvailableRoot;

            return containsGaugeUi || containsCooldownUi;
        }

        private bool IsChildOfAvailableRoot(UnityEngine.Component component)
        {
            return component != null
                   && _availableRoot != null
                   && component.transform.IsChildOf(_availableRoot.transform);
        }

        private bool IsChildOfAvailableRoot(GameObject target)
        {
            return target != null
                   && _availableRoot != null
                   && target.transform.IsChildOf(_availableRoot.transform);
        }

        private void ClearGaugeState()
        {
            bool showGauge = _showGaugeUi
                             && RequiresGauge
                             && PlayerAbilityResourceView.UsesGaugeCost(GaugeSlot);

            if (_availableRoot != null)
                _availableRoot.SetActive(false);

            if (_gaugeFill != null)
            {
                _gaugeFill.gameObject.SetActive(showGauge);
                _gaugeFill.fillAmount = 0f;
            }

            if (_gaugeText != null)
            {
                _gaugeText.gameObject.SetActive(showGauge);
                _gaugeText.text = string.Empty;
            }

            if (_cooldownRoot != null)
                _cooldownRoot.SetActive(false);

            if (_cooldownFill != null)
            {
                _cooldownFill.gameObject.SetActive(_showCooldownUi && (RequiresGauge || _cooldownSource != null));
                _cooldownFill.fillAmount = 0f;
            }

            if (_cooldownText != null)
            {
                _cooldownText.gameObject.SetActive(false);
                UpdateCooldownText(0f);
            }
        }

        /// <summary>콤보 '다음 키' 강조 토글. ReadyGlow/ComboGlow 모두 콤보 힌트로만 켠다.</summary>
        public void SetComboHint(bool active)
        {
            active &= !_unavailable;
            if (_readyGlow != null)
                _readyGlow.SetActive(active);

            if (_comboGlow != null)
                _comboGlow.SetActive(active);
        }

        // ── 트윈(DOTween) ────────────────────────────────────────────
        // 게이지 충족 전이에서만 한 번 강조하고, 일시적인 행동 제한에는 반응하지 않는다.
        private bool _stateInitialized;
        private bool _prevReady;
        private Vector3 _baseScale = Vector3.one;
        private Tween _slotTween;
        private Image _paintBloom;
        private Tween _bloomTween;
        private float _bloomDuration;
        private Tween _entryTween;
        private Tween _availableTween;

        private Transform ScaleTarget => _tweenTarget != null ? (Transform)_tweenTarget : transform;

        private void Awake()
        {
            // 스왑 중 펀치 진행 도중 Initialize가 다시 호출되어도 베이스 스케일이 어긋나지 않도록 1회만 캐시한다.
            _baseScale = ScaleTarget.localScale;
        }

        private void OnDisable()
        {
            KillTweens();
            SetAvailableEffect(false);
            _stateInitialized = false;
            ScaleTarget.localScale = _baseScale;
        }

        private void SetAvailableEffect(bool ready)
        {
            if (_availableEffect == null || _availableEffect.gameObject.activeSelf == ready)
                return;

            _availableEffect.gameObject.SetActive(ready);
        }

        private void DriveTweens(bool ready)
        {
            if (_unavailable) return;

            // 첫 갱신은 베이스라인만 잡고 연출하지 않는다(바인드/스왑 직후 오발화 방지).
            if (!_stateInitialized)
            {
                _prevReady        = ready;
                _stateInitialized = true;
                return;
            }

            if (ready && !_prevReady && CanAnimate)
            {
                Punch(ref _slotTween, ScaleTarget, _readyPunch, _readyDuration);        // #3
                if (_availableRoot != null)
                    Punch(ref _availableTween, _availableRoot.transform, _overlayPunch, _overlayDuration);
            }

            _prevReady      = ready;
        }

        private bool CanAnimate => _layerVisible && _enableTween && _settings?.reduceHudMotion != true;

        // 프레임·키·이름표의 위치는 고정하고 그림만 강조한다.
        internal void PlayLayerEntry(UIVisualThemeSO theme)
        {
            if (!CanAnimate || _unavailable || _iconImage == null || theme == null) return;
            var icon = _iconImage.rectTransform;
            _entryTween?.Kill(true);
            var scale = icon.localScale;
            icon.localScale = scale * theme.PressedScale;
            _entryTween = icon.DOScale(scale, theme.FocusDuration).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        /// <summary>슬롯 입력이 수행됐을 때 즉시 사용 펀치를 재생한다.</summary>
        public void PlayUseFeedback()
        {
            if (_unavailable || !CanAnimate)
                return;

            // Ability/Ultimate가 이미 사용 불가 상태라면 입력 반복으로 피드백을 재생하지 않는다.
            if (_stateInitialized && !_prevReady)
                return;

            Punch(ref _slotTween, ScaleTarget, _usePunch, _useDuration);
            if (_paintBloom != null)
            {
                if (_bloomTween == null)
                    _bloomTween = DOVirtual.Float(0f, 1f, _bloomDuration, PaintAt)
                        .SetEase(Ease.Linear).SetUpdate(true).SetAutoKill(false);
                else
                    _bloomTween.Restart();
            }
        }

        // 공용 펀치 스케일. 대상이 비활성이면 건너뛰고, 직전 펀치는 원복(complete:true)한 뒤 새로 시작한다.
        private static void Punch(ref Tween tween, Transform target, float strength, float duration)
        {
            if (target == null || !target.gameObject.activeInHierarchy) return;
            tween?.Kill(complete: true);
            tween = target.DOPunchScale(Vector3.one * strength, duration, vibrato: 1, elasticity: 0.5f)
                          .SetUpdate(true);
        }

        /// <summary>서비스 재조회 없이 숨겨지는 슬롯의 강조와 잔여 상태를 정리합니다.</summary>
        public void ClearPresentation()
        {
            ResetTweenState();
            SetUnavailable();
            SetComboHint(false);
            SetHintLabel(null);
        }

        private void ResetTweenState()
        {
            KillTweens();
            SetAvailableEffect(false);
            ScaleTarget.localScale = _baseScale;
            _stateInitialized = false;
        }

        private void KillTweens()
        {
            StopPaintBloom();
            _entryTween?.Kill(true);
            _entryTween = null;
            // complete:true로 종료해 펀치를 시작(클린) 스케일로 스냅한다.
            // 중간 스케일에서 멈추면 다음 DOPunchScale이 드리프트를 기준으로 시작·복귀해
            // 오버레이 루트(_cooldownRoot/_availableRoot) 스케일이 누적 드리프트한다.
            _slotTween?.Kill(complete: true);
            _availableTween?.Kill(complete: true);
            _slotTween = _availableTween = null;
        }
    }
}
