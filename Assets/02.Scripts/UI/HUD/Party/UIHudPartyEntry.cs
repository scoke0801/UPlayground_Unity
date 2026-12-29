using TMPro;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;

namespace UPlayGround.UI
{
    public class UIHudPartyEntry : MonoBehaviour
    {
        [SerializeField] private Image _characterIcon;

        [SerializeField] private Image _hpFill;

        [SerializeField] private GameObject _swapCooldownRoot;
        [SerializeField] private Image _swapCooldownFill;
        [SerializeField] private TextMeshProUGUI _swapCooldownText;
        [Tooltip("대상 파티원이 현재 필드에 스폰되어 있을 때 켜는 UI")]
        [SerializeField] private GameObject _spawnedObject;
        [Tooltip("선택 여부와 무관하게 각 파티원의 스킬 게이지가 가득 차면 표시하는 물길")]
        [SerializeField] private RectTransform _gaugeFlow;
        private bool _gaugeFull;
        private TextMeshProUGUI _name, _health, _status, _effect;
        private UIHudGauge _jade, _energyRail;
        private HudGoldTrim _frame;
        private float _energyFrom, _energyClock;
        private bool _energyChanging;
        private UIVisualThemeSO _theme;
        private float _hpTarget = -1, _shown, _previous, _hpClock, _flashEnd;
        private bool _healing, _changing;
        private static readonly Color Jade = new Color(.173f, .804f, .647f);
        private bool _sweeping;
        private float _lastRatio = -1;
        private RawImage _plate;


        private Vector2 _destination;
        private Tween _swap;
        private bool _active;

        private TextMeshProUGUI AddText(string id, float x, float y, float width, float size, bool right)
        {
            var label = new GameObject(id, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(transform, false);
            label.rectTransform.anchoredPosition = new Vector2(x, y);
            label.rectTransform.sizeDelta = new Vector2(width, 40);
            label.color = HudGoldTrim.Ivory;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.fontStyle = FontStyles.Bold;
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(1, -1.5f);
            shadow.effectColor = new Color(0, 0, 0, .9f);
            label.alignment = right ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
            label.fontSizeMax = size;
            label.fontSizeMin = 16;
            label.enableAutoSizing = true;
            label.raycastTarget = false;
            return label;
        }

        internal void PrepareStatus(Texture2D ink, Texture2D disc)
        {
            if (_name || !ink) return;
            var plate = new GameObject("PartyInk", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            plate.transform.SetParent(transform, false);
            plate.transform.SetAsFirstSibling();
            _plate = plate;
            UI_HUD_WorldMarker.Avoid(_characterIcon.rectTransform);
            UI_HUD_WorldMarker.Avoid(plate.rectTransform);
            _theme = UIVisualThemeProvider.Current;
            plate.texture = _theme && _theme.HudWash ? _theme.HudWash : ink;
            plate.color = new Color(.89f, .98f, 1, .86f);
            plate.uvRect = new Rect(0, .22f, 1, .56f);
            plate.rectTransform.sizeDelta = new Vector2(356, 114);
            plate.rectTransform.anchoredPosition = new Vector2(204, 6);
            plate.raycastTarget = false;
            var backing = new GameObject("PortraitInk", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            backing.transform.SetParent(transform, false);
            backing.transform.SetSiblingIndex(1);
            backing.texture = disc;
            backing.rectTransform.anchoredPosition = _characterIcon.rectTransform.anchoredPosition;
            backing.rectTransform.sizeDelta = Vector2.one * 126;
            backing.raycastTarget = false;
            if (_spawnedObject && _spawnedObject.GetComponentInChildren<Image>(true) is Image inkRing)
                inkRing.color = new Color(.82f, .76f, .59f, .32f);
            if (disc)
            {
                // 선택 윤곽선이 켜져도 초상은 금테 안쪽에서만 보이게 한다.
                var mask = new GameObject("PortraitMask", typeof(RectTransform), typeof(RawImage), typeof(Mask))
                    .GetComponent<Mask>();
                mask.transform.SetParent(backing.transform, false);
                mask.showMaskGraphic = false;
                var circle = (RawImage)mask.graphic;
                circle.texture = disc;
                circle.raycastTarget = false;
                circle.rectTransform.sizeDelta = Vector2.one * 116;

                _characterIcon.rectTransform.SetParent(mask.transform, false);
                _characterIcon.preserveAspect = true;
            }
            if (_swapCooldownRoot && _swapCooldownFill && _swapCooldownText)
            {
                var root = (RectTransform)_swapCooldownRoot.transform;
                root.anchoredPosition = backing.rectTransform.anchoredPosition;
                root.sizeDelta = Vector2.one * 116;
                var shade = new GameObject("CooldownInk", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                shade.transform.SetParent(root, false);
                shade.transform.SetAsFirstSibling();
                shade.rectTransform.sizeDelta = root.sizeDelta;
                shade.texture = disc;
                shade.color = new Color(.04f, .045f, .055f, .5f);
                shade.raycastTarget = false;
                _swapCooldownFill.rectTransform.sizeDelta = root.sizeDelta;
                _swapCooldownFill.rectTransform.anchoredPosition = Vector2.zero;
                _swapCooldownFill.color = new Color(.02f, .02f, .03f, .3f);
                _swapCooldownFill.raycastTarget = false;
                _swapCooldownText.rectTransform.anchoredPosition = Vector2.zero;
                _swapCooldownText.fontSize = 40;
                _swapCooldownText.fontStyle = FontStyles.Bold;
                _swapCooldownText.color = HudGoldTrim.Ivory;
                _swapCooldownText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1, -2);
            }
            _frame = HudGoldTrim.Create(transform, HudGoldTrim.Shape.Portrait, Vector2.one * 130, backing.rectTransform.anchoredPosition);
            _name = AddText("Name", 192, 36, 132, 28, false);
            _status = AddText("State", 309, 36, 100, 21, true);
            _effect = AddText("Effect", 386, 36, 50, 18, true);
            if (transform.Find("InputPrompt") is RectTransform prompt)
            {
                prompt.anchoredPosition = new Vector2(96, 36);
                prompt.sizeDelta = Vector2.one * 37;
                if (prompt.TryGetComponent<InputPrompt.UIInputPromptIcon>(out var icon)) icon.StyleHud(32, 52);
            }
            var border = transform.Find("HpFullBar") as RectTransform;
            if (border) border.gameObject.SetActive(false);
            _hpFill.enabled = false;
            _jade = UIHudGauge.Create(transform, false);
            _energyRail = UIHudGauge.Create(transform, true);
            _jade.transform.SetSiblingIndex(_frame.transform.GetSiblingIndex());
            _energyRail.transform.SetSiblingIndex(_frame.transform.GetSiblingIndex());
            _health = AddText("Health", 470, 36, 210, 34, true);
            _health.color = new Color32(255, 253, 243, 255);
            _health.rectTransform.pivot = Vector2.right + Vector2.up * .5f;
            _health.rectTransform.anchoredPosition = new Vector2(531, 36);
            _lastRatio = _hpTarget = -1;
            ApplyRole(_active);
        }

        internal void TickEnergyRail(float clock, bool reduceMotion)
        {
            if (!_frame || !_theme) return;
            if (_changing) AnimateHealth(clock, reduceMotion);
            bool danger = _hpTarget > 0 && _hpTarget <= _theme.lowHealth;
            float pulse = danger && !reduceMotion ? .5f + .5f * Mathf.Sin(clock * Mathf.PI * 2 / _theme.dangerPeriod) : 0;
            float flash = reduceMotion ? 0 : Mathf.Clamp01((_flashEnd - clock) / _theme.chargedFlash);
            var tint = danger ? Color.Lerp(HudGoldTrim.Gold, HealthColor(), .5f + pulse * (_active ? .45f : .18f)) : Color.white;
            _frame.SetAccent(reduceMotion || _isDead ? 0 : Mathf.Clamp01((_swapFlashEnd - clock) * 5));
            var color = Color.Lerp(tint, Color.white, flash);
            if (_frame.canvasRenderer.GetColor() != color) _frame.canvasRenderer.SetColor(color);
            if (_energyChanging)
            {
                float t = reduceMotion ? 1 : Mathf.Clamp01((clock - _energyClock) / _theme.healDuration);
                _energyChanging = t < 1;
                float trail = Mathf.SmoothStep(_energyFrom, _lastRatio, t);
                ShowEnergy(_energyFrom < _lastRatio ? t : 0, trail);
            }
            if (_sweeping)
            {
                _sweeping = flash > 0;
                ShowEnergy(1 - flash);
                if (!_sweeping) RefreshGaugeFlow();
            }
        }

        private void ShowEnergy(float sweep, float trail = 0)
        {
            if (!_energyRail) return;
            Color gold = _gaugeFull ? new Color32(255, 223, 127, 255) : new Color32(234, 196, 106, 255);
            _energyRail.Show(Mathf.Max(0, _lastRatio), trail, gold, sweep);
        }

        internal void SetEffects(bool buff, bool debuff)
        {
            if (!_effect) return;
            _effect.text = debuff ? "약화" : buff ? "강화" : "";
            _effect.color = debuff ? new Color(1, .52f, .46f) : new Color(.57f, .98f, .8f);
        }

        internal void RefreshMemberInfo(PartyMemberDataSO data)
        {
            if (!data || _boundType == CharacterActorType.None) return;
            if (_characterIcon)
            {
                var member = data.GetMemberSpriteData(_boundType);
                _characterIcon.sprite = member.headSprite;
                // 최초 바인딩과 HUD 배경 준비 순서에 관계없이 마스크를 붙인 뒤에만 확대한다.
                var portrait = _characterIcon.rectTransform;
                if (portrait.parent != transform)
                {
                    portrait.sizeDelta = Vector2.one * (member.hudPortraitSize > 0 ? member.hudPortraitSize : 126);
                    portrait.anchoredPosition = member.hudPortraitOffset;
                }
            }
            if (_name) _name.text = data.GetName(_boundType);

        }

        private void RefreshStatus()
        {
            if (!_status) return;
            _status.text = _isDead ? "쓰러짐" : _isConcertoReady ? "교대 공격" : "";
            _status.color = _isDead ? new Color(1, .5f, .4f) : new Color(1, .85f, .52f);
            _name.color = _isDead ? new Color(.72f, .71f, .68f) :
                HudGoldTrim.Ivory;
        }

        [Header("협주 / 교체 특수")]
        [Tooltip("교체 특수 공격 자원의 진행도를 표시하는 Fill 이미지")]
        [SerializeField] private Image _concertoFill;
        [Tooltip("교체 특수 공격이 준비됐을 때 켜는 강조 오브젝트")]
        [SerializeField] private GameObject _concertoReadyObject;

        [SerializeField] private Animator _animator;

        [Tooltip("쿨타임 텍스트 표시 형식. 예: 0.0 = 소수 1자리, 0.00 = 소수 2자리")]
        [SerializeField] private string _cooldownTextFormat = "0.0";

        [Tooltip("대상 파티원이 전투 불능(사망) 상태일 때 적용할 초상화 밝기")]
        [UnityEngine.Serialization.FormerlySerializedAs("_deadDimAlpha")]
        [SerializeField, Range(0f, 1f)] private float _deadBrightness = 0.4f;

        private CharacterActorType _boundType = CharacterActorType.None;

        private bool _isDead;
        private bool _isConcertoReady;

        public CharacterActorType BoundType => _boundType;

        public bool IsDead => _isDead;

        public void Bind(CharacterActorType type, PartyMemberDataSO memberData)
        {
            if (_boundType != type) _hpTarget = -1;
            _boundType = type;
            _lastRatio = -1;
            RefreshMemberInfo(memberData);

            if (_hpFill != null) _hpFill.fillAmount = 1f;
            SetSpawned(false);
            SetGaugeFull(false);
            SetConcertoReady(false);
            SetSwapCooldown(0f, 0f);
            SetDead(false);

            gameObject.SetActive(true);
        }

        public void Unbind()
        {
            _boundType = CharacterActorType.None;

            SetSpawned(false);
            SetGaugeFull(false);
            SetConcertoReady(false);
            SetSwapCooldown(0f, 0f);
            SetDead(false);
            gameObject.SetActive(false);
        }

        // ─── 추후 연동 예정 ────────────────────────────────────────────

        public void SetIsInCombat(bool isInCombat)
        {
        }

        public void SetHealth(float current, float max)
        {
            // max가 0인 초기화 프레임(데이터 미바인딩)에서 current=0으로 오탐 사망 처리되는 것을 방지
            SetDead(max > 0f && current <= 0f);
            if (_health) _health.SetText("<mspace=0.63em>{0}</mspace><size=70%><color=#DED6C3> / <mspace=0.63em>{1}</mspace></color></size>", Mathf.Ceil(current), Mathf.Ceil(max));
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0;
            if (_hpFill) _hpFill.fillAmount = ratio;
            if (!_jade || ratio == _hpTarget) return;
            bool instant = _hpTarget < 0 || !_theme || UISvc.Settings?.Data?.reduceHudMotion == true;
            _healing = ratio > _hpTarget;
            _previous = Mathf.Max(0, _shown);
            _hpTarget = ratio;
            _health.color = _theme && ratio > 0 && ratio <= _theme.criticalHealth
                ? new Color32(255, 134, 109, 255) : new Color32(255, 253, 243, 255);
            _hpClock = Time.unscaledTime;
            _changing = !instant;
            AnimateHealth(_hpClock, instant);
        }

        private Color HealthColor()
        {
            if (!_theme || _hpTarget > _theme.lowHealth) return Jade;
            return _hpTarget <= _theme.criticalHealth ? new Color(.85f, .33f, .26f) : new Color(1, .54f, .17f);
        }

        private void AnimateHealth(float clock, bool instant)
        {
            float t = instant ? 1 : Mathf.Clamp01((clock - _hpClock - (_healing ? 0 : _theme.damageHold)) /
                (_healing ? _theme.healDuration : _theme.damageFade));
            float follow = Mathf.SmoothStep(_previous, _hpTarget, t);
            _shown = _healing ? _hpTarget : follow;
            _changing = t < 1;
            _jade.Show(_hpTarget, _shown, HealthColor(), _healing ? t : 0);
        }

        public void SetDead(bool isDead)
        {
            _isDead = isDead;
            if (isDead) SetSwapCooldown(0, 0);
            RefreshStatus();

            // 카드 전체를 흐리면 먹지 경계가 초상 안쪽까지 비친다.
            if (_characterIcon)
                _characterIcon.color = isDead
                    ? new Color(_deadBrightness, _deadBrightness, _deadBrightness)
                    : Color.white;
            RefreshGaugeFlow();
            if (isDead) SetConcertoReady(false);
        }

        public void SetSkillGauge(float current, float max)
        {
            float ratio = max > 0 ? Mathf.Clamp01(current / max) : 0;
            if (_lastRatio == ratio) return;
            SetGaugeFull(max > 0 && current >= max);
            _energyChanging = !_sweeping && _theme && _lastRatio >= 0 && UISvc.Settings?.Data?.reduceHudMotion != true;
            _energyClock = Time.unscaledTime;
            _energyFrom = _lastRatio;
            _lastRatio = ratio;
            ShowEnergy(0, _energyChanging ? _energyFrom : 0);
        }

        internal void Place(Vector2 target, float duration)
        {
            // 체력 갱신으로 같은 자리를 다시 요청해도 진행 중인 교대는 유지한다.
            if (_destination == target && _swap.IsActive()) return;
            _swap?.Kill();
            _destination = target;
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            var from = rect.anchoredPosition;
            var startScale = rect.localScale;
            var endScale = Vector3.one * (_active ? 1.3f : .86f);
            if (duration <= 0 || Vector2.Distance(from, target) < 1)
            {
                rect.localScale = endScale;
                rect.anchoredPosition = target;
                return;
            }
            // 새 주체가 앞쪽으로 살짝 돌아 나오며 아래 자리에 안착한다.
            _swap = DOVirtual.Float(0, 1, duration, t =>
            {
                var pos = Vector2.LerpUnclamped(from, target, t);
                if (_active) pos.x += 52 * Mathf.Sin(t * Mathf.PI);
                rect.localScale = Vector3.Lerp(startScale, endScale, t);
                rect.anchoredPosition = pos;
            }).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(gameObject);
        }

        public void SetSelected(bool selected)
        {
            SetSpawned(selected);
        }

        public void SetSpawned(bool spawned)
        {
            bool changed = _active != spawned;
            _active = spawned;
            if (_plate && changed) ApplyRole(spawned);
            if (changed && !spawned) RefreshAilment();
            RefreshStatus();
            if (_spawnedObject) _spawnedObject.SetActive(spawned);
        }

        private void ApplyRole(bool spawned)
        {
            _plate.color = new Color(.255f, .29f, .32f, spawned ? .78f : .68f);
            if (_theme && _theme.HudWash)
            {
                int stroke = spawned ? 0 : 1 + transform.GetSiblingIndex() % 2;
                _plate.uvRect = stroke switch
                {
                    0 => new Rect(0, .665f, 1, .335f),
                    1 => new Rect(0, .319f, 1, .34f),
                    _ => new Rect(0, 0, 1, .313f)
                };
            }
            _health.enabled = spawned;
            _name.fontSizeMax = spawned ? 28 : 35;
            _status.rectTransform.anchoredPosition = new Vector2(spawned ? 300 : 399, 36);
            _effect.rectTransform.anchoredPosition = new Vector2(spawned ? 383 : 297, 36);
            _effect.rectTransform.sizeDelta = new Vector2(spawned ? 52 : 88, 34);
            LayoutBars();
        }

        private Contracts.Ability.IGameplayEffectRuntimeReader _companion;
        private readonly System.Collections.Generic.List<Contracts.Ability.GameplayEffectViewState> _ailments = new();

        internal void ObserveCompanion(Contracts.Ability.IGameplayEffectRuntimeReader reader)
        {
            if (_companion == reader) return;
            if (_companion != null) _companion.StateChanged -= RefreshAilment;
            _companion = reader;
            if (_companion != null) _companion.StateChanged += RefreshAilment;
            RefreshAilment();
        }

        private void RefreshAilment()
        {
            if (!_effect || _active) return;
            _ailments.Clear();
            _companion?.CopyVisibleEffects(_ailments);
            int highest = 0;
            string label = string.Empty;
            foreach (var state in _ailments)
            {
                if (state.Polarity != Data.Ability.GameplayEffectPolarity.Harmful || state.HudPriority <= highest) continue;
                highest = state.HudPriority;
                label = string.IsNullOrEmpty(state.DisplayName) || state.DisplayName.Length > 5 ? "약화" : state.DisplayName;
            }
            _effect.text = label;
            _effect.color = new Color(1, .58f, .44f);
        }

        private void LayoutBars()
        {
            float width = _active ? 471 : 399;
            float middle = 60 + width * .5f;
            _plate.rectTransform.sizeDelta = new Vector2(width + 148, 136);
            _plate.rectTransform.anchoredPosition = new Vector2(middle - 3, 10);
            _jade.rectTransform.sizeDelta = new Vector2(width, 20);
            _jade.rectTransform.anchoredPosition = new Vector2(middle, 2);
            _energyRail.rectTransform.anchoredPosition = new Vector2(56 + width * .44f, -23);
            _energyRail.rectTransform.sizeDelta = new Vector2(width * .88f, 12);
        }

        public void SetGaugeFull(bool full)
        {
            if (!full || _isDead)
            {
                _sweeping = false;
                _flashEnd = 0;
            }
            else if (!_gaugeFull && _theme && _lastRatio >= 0 && UISvc.Settings?.Data?.reduceHudMotion != true)
            {
                _flashEnd = Time.unscaledTime + _theme.chargedFlash;
                _sweeping = true;
            }
            _gaugeFull = full;
            RefreshGaugeFlow();
        }

        private void OnEnable()
        {
            // 교대 공격은 준비 문구만 표시한다. 기존 프리팹의 게이지와 발광은 숨긴다.
            if (_concertoFill && _concertoFill.transform.parent != transform)
                _concertoFill.transform.parent.gameObject.SetActive(false);
            if (_concertoReadyObject) _concertoReadyObject.SetActive(false);
            RefreshGaugeFlow();
        }

        private void RefreshGaugeFlow()
        {
            if (!_gaugeFlow) return;
            bool visible = !_energyRail && _gaugeFull && !_isDead && isActiveAndEnabled;
            if (_gaugeFlow.gameObject.activeSelf != visible) _gaugeFlow.gameObject.SetActive(visible);
        }

        internal void SetConcertoReady(bool ready)
        {
            ready &= !_isDead;
            if (_isConcertoReady == ready) return;
            _isConcertoReady = ready;
            RefreshStatus();
        }

        private void OnDisable()
        {
            _swap?.Kill();
            _shownTenths = -1;
            _swapFlashEnd = 0;
            ObserveCompanion(null);
            _lastRatio = _hpTarget = -1;
            _changing = _energyChanging = _sweeping = false;
            _flashEnd = 0;
        }

        private float _swapFlashEnd;
        private int _shownTenths = -1;

        public void SetSwapCooldown(float remaining, float duration)
        {
            float safeRemaining = Mathf.Max(0f, remaining);
            float ratio = duration > 0f ? Mathf.Clamp01(safeRemaining / duration) : 0f;
            bool isVisible = !_isDead && safeRemaining > 0f;

            if (_swapCooldownRoot != null && _swapCooldownRoot.activeSelf != isVisible)
                _swapCooldownRoot.SetActive(isVisible);

            if (_swapCooldownFill != null)
                _swapCooldownFill.fillAmount = ratio;

            if (_swapCooldownText != null)
            {
                int tenths = isVisible ? Mathf.Max(1, Mathf.RoundToInt(safeRemaining * 10)) : 0;
                if (_shownTenths == tenths) return;
                if (isVisible) _swapFlashEnd = 0;
                if (_shownTenths > 0 && !isVisible && !_isDead && !_active && _theme &&
                    UISvc.Settings?.Data?.reduceHudMotion != true)
                    _swapFlashEnd = Time.unscaledTime + .2f;
                _shownTenths = tenths;
                _swapCooldownText.gameObject.SetActive(isVisible);
                _swapCooldownText.text = isVisible ? (tenths * .1f).ToString(_cooldownTextFormat) : string.Empty;
            }
        }
    }
}
