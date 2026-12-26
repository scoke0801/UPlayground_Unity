using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;
using UPlayGround.InputDefine;
using UPlayGround.UI.InputPrompt;
using UPlayGround;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>
    /// HUD 파티 정보 UI — BattleOrder에 배치된 슬롯만 노출하고, 변경 시 자동 갱신.
    /// </summary>
    public class UI_HUD_Party : UI_Base
    {
        [SerializeField] private List<UIHudPartyEntry> _entries = new();

        private PlayerActor _subscribedPlayer;

        private void PlaceParty()
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(.5f, 0);
            rect.anchoredPosition = new Vector2(148, 66);
            var layout = GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.LowerCenter;
            layout.spacing = 64;
            layout.childScaleHeight = true;
        }

        private readonly List<Contracts.Ability.GameplayEffectViewState> _effects = new();
        private Contracts.Ability.IGameplayEffectRuntimeReader _reader;


        internal void SetStatusArt(Texture2D ink, Texture2D disc, Texture2D brush, UIUltimateEnergyRail rail)
        {
            var data = UISvc.Party?.PartyMemberDataSO;
            foreach (var entry in _entries)
            {
                entry.PrepareStatus(ink, disc, brush);
                entry.BindEnergyRail(rail);
                entry.SetMemberName(data);
            }
            RefreshEntryValues();
        }

        // 교대 대기 중 저장된 자원은 전투 외 충전이나 소비 시 별도 알림이 없을 수 있다.
        internal void RefreshStoredEnergy(PlayerActor player)
        {
            foreach (var entry in _entries)
            {
                if (!entry || !entry.isActiveAndEnabled || entry.BoundType == CharacterActorType.None ||
                    entry.BoundType == player.CharacterType) continue;
                var type = entry.BoundType;
                entry.SetSkillGauge(player.GetSkillGaugeForCharacter(type), player.GetMaxSkillGaugeForCharacter(type));
            }
        }

        private void RefreshEffects()
        {
            _effects.Clear();
            _reader?.CopyVisibleEffects(_effects);
            bool buff = false, debuff = false;
            foreach (var effect in _effects)
            {
                buff |= effect.Polarity == Data.Ability.GameplayEffectPolarity.Beneficial;
                debuff |= effect.Polarity == Data.Ability.GameplayEffectPolarity.Harmful;
            }
            foreach (var entry in _entries)
                if (entry.BoundType == _displayedActiveType) entry.SetEffects(buff, debuff);
        }

        private static readonly int WaterPhaseId = Shader.PropertyToID("_UPlayPartyWaterPhase");
        private float _waterPhase;
        private CharacterActorType _displayedActiveType = CharacterActorType.None;
        private bool _isSubscribedToPartyEvents;
        private bool _hasSwapCooldownVisible;
        private RectTransform _recoveryRoot;
        private const float RecoveryDiameter = 110f;

        internal float RecoveryTop(RectTransform screen)
        {
            if (!_recoveryRoot || !_recoveryRoot.gameObject.activeInHierarchy) return screen.rect.yMin;
            return screen.InverseTransformPoint(_recoveryRoot.position).y + RecoveryDiameter * .5f;
        }
        private RectTransform _screen;
        private readonly List<(Image face, Image fill)> _portraits = new();
        private Image _crisis;
        private Image _hint;
        private TextMeshProUGUI _label;
        private UIInputPromptIcon _key;
        private int _hintMode = -1;

        private static Image CreateImage(Transform parent, string name, Vector2 size, Sprite sprite, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.sizeDelta = size;
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void PrepareRecovery()
        {
            if (_recoveryRoot != null) return;
            _screen = (RectTransform)_canvas.rootCanvas.transform;
            var root = new GameObject("PartyRecovery", typeof(RectTransform), typeof(LayoutElement), typeof(CanvasGroup));
            root.GetComponent<LayoutElement>().ignoreLayout = true;
            root.GetComponent<CanvasGroup>().blocksRaycasts = false;
            _recoveryRoot = (RectTransform)root.transform;
            _recoveryRoot.SetParent(transform, false);
            root.SetActive(false);

            var theme = UIVisualThemeProvider.Current;
            var track = CreateImage(_recoveryRoot, "CrisisTrack", new Vector2(206, 10), null, Color.black);
            track.rectTransform.anchoredPosition = Vector2.down * 60;
            _crisis = CreateImage(track.transform, "Crisis", new Vector2(202, 6), null, theme != null ? theme.Negative : Color.red);
            _crisis.rectTransform.anchorMin = _crisis.rectTransform.anchorMax = _crisis.rectTransform.pivot = new Vector2(0, .5f);
            _crisis.rectTransform.anchoredPosition = Vector2.right * 2;

            var fontSource = GetComponentInChildren<TextMeshProUGUI>(true);
            var keySource = GetComponentInChildren<UIInputPromptIcon>(true);
            _hint = CreateImage(_recoveryRoot, "Hold", Vector2.zero, null, Color.black);
            _hint.rectTransform.anchoredPosition = Vector2.down * 106;
            _label = new GameObject("Action", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            _label.rectTransform.SetParent(_hint.transform, false);
            if (fontSource != null) _label.font = fontSource.font;
            _label.fontSize = theme != null ? theme.BodySize : 24;
            _label.alignment = TextAlignmentOptions.Center;
            _label.raycastTarget = false;
            _label.rectTransform.sizeDelta = new Vector2(270, 66);
            if (keySource == null) return;
            _key = Instantiate(keySource, _hint.transform);
            var keyRect = (RectTransform)_key.transform;
            keyRect.anchorMin = keyRect.anchorMax = keyRect.pivot = Vector2.one * .5f;
            keyRect.anchoredPosition = new Vector2(-122, 0);
            keyRect.sizeDelta = Vector2.one * 36;
            _label.rectTransform.anchoredPosition = Vector2.right * 18;
        }

        private void AddPortrait()
        {
            var ring = UIVisualThemeProvider.Current?.RevivalRing;
            var track = CreateImage(_recoveryRoot, "Recovery", Vector2.one * RecoveryDiameter, ring, Color.black);
            var face = CreateImage(track.transform, "Portrait", Vector2.one * 84, null, Color.white);
            var fill = CreateImage(track.transform, "Progress", Vector2.one * RecoveryDiameter, ring, Color.white);
            // 독립 프리뷰처럼 테마가 없을 때 불투명 사각형이 얼굴을 덮지 않게 한다.
            if (ring == null)
            {
                track.enabled = false;
                fill.rectTransform.anchoredPosition = Vector2.down * 46;
                fill.rectTransform.sizeDelta = new Vector2(84, 5);
            }
            fill.type = Image.Type.Filled;
            fill.fillMethod = ring != null ? Image.FillMethod.Radial360 : Image.FillMethod.Horizontal;
            fill.fillOrigin = ring != null ? (int)Image.Origin360.Top : (int)Image.OriginHorizontal.Left;
            fill.fillClockwise = true;
            _portraits.Add((face, fill));
        }

        private void UpdateRecovery()
        {
            var party = UISvc.Party;
            var player = party?.ActiveCharacter;
            if (player == null || player.DownCount == 0 || player.PartyDefeated)
            {
                if (_recoveryRoot.gameObject.activeSelf) _recoveryRoot.gameObject.SetActive(false);
                return;
            }

            var theme = UIVisualThemeProvider.Current;
            var order = party.BattleOrder;
            int count = 0;
            for (int i = 0; i < order.Count; i++)
            {
                var member = order[i];
                if (!party.TryGetRecovery(member, out float progress)) continue;
                var (face, fill) = _portraits[count++];
                var sprite = party.PartyMemberDataSO?.GetHeadSprite(member);
                if (face.sprite != sprite) face.sprite = sprite;
                fill.fillAmount = progress;
                fill.color = party.RecoveryBoostTarget == member
                    ? theme != null ? theme.Positive : Color.green
                    : theme != null ? theme.Warning : Color.yellow;
            }
            for (int i = 0; i < _portraits.Count; i++)
            {
                var slot = (RectTransform)_portraits[i].face.transform.parent;
                if (slot.gameObject.activeSelf != (i < count)) slot.gameObject.SetActive(i < count);
                if (i < count) slot.anchoredPosition = Vector2.right * ((i - (count - 1) * .5f) * 112);
            }

            _crisis.rectTransform.sizeDelta = new Vector2(202 * player.CrisisRemaining, 6);
            int mode = player.IsAlive() ? (player.ContextAction == UPlayGround.Core.Input.ContextActionKind.Revive ? 1 : 0) : player.RecoveryMedicine > 0 ? 3 : 2;
            if (_hintMode != mode)
            {
                _hintMode = mode;
                _hint.gameObject.SetActive(mode != 0);
                // 구조 전용 그림은 투명 여백을 포함한다. 본인 회복 안내는 기존 먹선으로 되돌린다.
                bool rescue = mode == 1 && theme != null && theme.RescueInk != null;
                _hint.sprite = rescue ? theme.RescueInk : theme?.HudInkHeader;
                _hint.type = rescue ? Image.Type.Simple : Image.Type.Sliced;
                _hint.rectTransform.sizeDelta = rescue ? new Vector2(390, 158) : new Vector2(354, 74);
                _hint.color = _hint.sprite == null ? Color.black : new Color(1, 1, 1, rescue ? 1f : theme.HudInkOpacity);
                if (_key != null) _key.SetAction(InputMapNames.PlayerAction, mode == 1 ? PlayerAction.Interact : PlayerAction.Attack);
                _label.text = mode == 1 ? "길게 눌러 구조" : mode == 3 ? "길게 눌러 일어나기\n강공격으로 소생약 사용" : "길게 눌러 일어나기";
            }
            // 파티 목록의 위치나 해상도가 바뀌어도 화면 하단 중앙을 기준으로 둔다.
            _recoveryRoot.position = _screen.TransformPoint(Rect.NormalizedToPoint(_screen.rect, new Vector2(.5f, .24f)));
            if (_recoveryRoot.gameObject.activeSelf) return;
            _recoveryRoot.gameObject.SetActive(true);
            _recoveryRoot.DOKill();
            _recoveryRoot.localScale = Vector3.one;
            if (theme != null && UISvc.Settings?.Data?.reduceHudMotion != true)
                _recoveryRoot.DOScale(Vector3.one, theme.FocusDuration).From(Vector3.one * theme.PressedScale)
                    .SetEase(Ease.OutCubic).SetUpdate(true).SetLink(_recoveryRoot.gameObject);
        }

        protected override void OnShow()
        {
            base.OnShow();
            PlaceParty();
            PrepareRecovery();
            _displayedActiveType = CharacterActorType.None;

            SubscribePartyEvents();
            Refresh();
        }

        protected override void OnHide()
        {
            _displayedActiveType = CharacterActorType.None;
            if (_recoveryRoot != null) _recoveryRoot.gameObject.SetActive(false);
            UnsubscribePlayer();
            UnsubscribePartyEvents();

            foreach (var entry in _entries)
                entry.Unbind();
        }

        protected override void OnDispose()
        {
            _displayedActiveType = CharacterActorType.None;
            UnsubscribePlayer();
            UnsubscribePartyEvents();
        }

        private void SubscribePartyEvents()
        {
            if (_isSubscribedToPartyEvents || UISvc.Party == null) return;

            UISvc.Party.OnBattleOrderChanged += Refresh;
            UISvc.Party.OnSwapCompleted += OnSwapCompleted;
            UISvc.Party.OnPartySkillGaugeChanged += OnPartySkillGaugeChanged;
            UISvc.Party.OnConcertoChanged += OnConcertoChanged;
            UISvc.Party.OnSwapCooldownChanged += OnSwapCooldownChanged;
            UISvc.Party.OnPartyHealthRefreshed += RefreshEntryValues;
            _isSubscribedToPartyEvents = true;
        }

        private void UnsubscribePartyEvents()
        {
            if (!_isSubscribedToPartyEvents || UISvc.Party == null)
            {
                _isSubscribedToPartyEvents = false;
                return;
            }

            UISvc.Party.OnBattleOrderChanged -= Refresh;
            UISvc.Party.OnSwapCompleted -= OnSwapCompleted;
            UISvc.Party.OnPartySkillGaugeChanged -= OnPartySkillGaugeChanged;
            UISvc.Party.OnConcertoChanged -= OnConcertoChanged;
            UISvc.Party.OnSwapCooldownChanged -= OnSwapCooldownChanged;
            UISvc.Party.OnPartyHealthRefreshed -= RefreshEntryValues;
            _isSubscribedToPartyEvents = false;
        }

        private void Refresh()
        {
            var pm = UISvc.Party;
            if (pm == null) return;

            var battleOrder = pm.BattleOrder;
            while (_portraits.Count < battleOrder.Count) AddPortrait();
            while (_entries.Count > 0 && _entries.Count < battleOrder.Count)
            {
                var original = _entries[0];
                _entries.Add(Instantiate(original, original.transform.parent));
            }
            var memberData  = pm.PartyMemberDataSO;

            for (int i = 0; i < _entries.Count; i++)
            {
                if (i < battleOrder.Count)
                    _entries[i].Bind(battleOrder[i], memberData);
                else
                    _entries[i].Unbind();
            }

            SubscribePlayer(pm.ActiveCharacter);
            RefreshEntryValues();
            RefreshSwapCooldown();
        }

        protected override void Update()
        {
            base.Update();
            if (!IsVisible) return;
            // 파티 전체가 같은 물결 시계를 쓴다. 모션 축소 시 현재 물빛을 유지한다.
            var theme = UIVisualThemeProvider.Current;
            bool reduceMotion = UISvc.Settings?.Data?.reduceHudMotion == true;
            foreach (var entry in _entries)
                if (entry && entry.isActiveAndEnabled) entry.TickEnergyRail(Time.unscaledTime, reduceMotion);
            if (theme != null && !reduceMotion)
                _waterPhase = Mathf.Repeat(_waterPhase + Time.unscaledDeltaTime / theme.PartyFlowPeriod, 1f);
            Shader.SetGlobalFloat(WaterPhaseId, _waterPhase * (2f * Mathf.PI));
            var party = UISvc.Party;
            // 첫 편성 알림보다 늦게 준비되는 액터와 선택 정보를 한 번 더 반영한다.
            if (party != null && (!_isSubscribedToPartyEvents || party.ActiveCharacter != _subscribedPlayer))
            {
                SubscribePartyEvents();
                Refresh();
            }
            else if (party?.ActiveCharacter != null && party.ActiveCharacterType != _displayedActiveType)
            {
                RefreshEntryValues();
            }
            if (_recoveryRoot != null) UpdateRecovery();

            if (_hasSwapCooldownVisible || party?.IsSwapOnCooldown == true)
                RefreshSwapCooldown();
        }

        private void SubscribePlayer(PlayerActor player)
        {
            UnsubscribePlayer();
            if (player == null) return;
            _subscribedPlayer                    = player;
            _reader = player.Effects;
            if (_reader != null) _reader.StateChanged += RefreshEffects;
            player.OnHpChanged                  += OnActiveHpChanged;
            player.OnSkillGaugeChanged          += OnActiveSkillGaugeChanged;
        }

        private void UnsubscribePlayer()
        {
            if (_reader != null) _reader.StateChanged -= RefreshEffects;
            _reader = null;
            if (_subscribedPlayer == null) return;
            _subscribedPlayer.OnHpChanged         -= OnActiveHpChanged;
            _subscribedPlayer.OnSkillGaugeChanged -= OnActiveSkillGaugeChanged;
            _subscribedPlayer = null;
        }

        private void OnSwapCompleted(PlayerActor player)
        {
            SubscribePlayer(player);
            RefreshEntryValues();
            RefreshSwapCooldown();
        }

        private void OnActiveHpChanged(float current, float max)
        {
            var activeType = UISvc.Party?.ActiveCharacterType
                             ?? UPlayGround.Data.EnumType.CharacterActorType.None;
            foreach (var entry in _entries)
            {
                if (entry != null && entry.BoundType == activeType)
                {
                    entry.SetHealth(current, max);
                    break;
                }
            }
        }

        private void OnActiveSkillGaugeChanged(float current, float max)
        {
            OnPartySkillGaugeChanged(UISvc.Party?.ActiveCharacterType ?? CharacterActorType.None, current, max);
        }

        private void OnPartySkillGaugeChanged(CharacterActorType type, float current, float max)
        {
            if (type == CharacterActorType.None) return;
            foreach (var entry in _entries)
            {
                if (entry != null && entry.BoundType == type)
                {
                    entry.SetSkillGauge(current, max);
                    break;
                }
            }
        }

        private void OnConcertoChanged(CharacterActorType type, float current, float max)
        {
            var player = UISvc.Party?.ActiveCharacter;
            foreach (var entry in _entries)
            {
                if (entry == null || entry.BoundType != type) continue;

                bool ready = player != null
                             && player.HasSwapSpecialAbilityForCharacter(type)
                             && player.IsConcertoFullForCharacter(type);
                entry.SetConcertoReady(ready);
                break;
            }
        }

        private void OnSwapCooldownChanged(CharacterActorType type, float remaining, float duration)
        {
            _hasSwapCooldownVisible = remaining > 0f || _hasSwapCooldownVisible;

            foreach (var entry in _entries)
            {
                if (entry != null && entry.BoundType == type)
                {
                    entry.SetSwapCooldown(remaining, duration);
                    break;
                }
            }
        }

        private void RefreshEntryValues()
        {
            var pm = UISvc.Party;
            var player = pm?.ActiveCharacter;
            if (pm == null || player == null) return;
            RefreshSpawnedState();

            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry == null || entry.BoundType == UPlayGround.Data.EnumType.CharacterActorType.None)
                    continue;

                var type = entry.BoundType;
                entry.SetHealth(
                    player.GetHealthForCharacter(type),
                    player.GetMaxHealthForCharacter(type));
                entry.SetSkillGauge(player.GetSkillGaugeForCharacter(type), player.GetMaxSkillGaugeForCharacter(type));
                entry.SetConcertoReady(player.HasSwapSpecialAbilityForCharacter(type)
                    && player.IsConcertoFullForCharacter(type));
            }

            RefreshSwapCooldown();
        }

        private void RefreshSpawnedState()
        {
            var activeType = UISvc.Party?.ActiveCharacterType ?? CharacterActorType.None;
            var previous = _displayedActiveType;
            _displayedActiveType = activeType;
            // 모델 준비 전에도 단독 출전인 경우 선택 대상이 명확하다.
            var order = UISvc.Party?.BattleOrder;
            if (activeType == CharacterActorType.None && order?.Count == 1)
                activeType = order[0];
            var theme = UIVisualThemeProvider.Current;
            bool swap = previous != CharacterActorType.None && activeType != CharacterActorType.None &&
                        previous != activeType && theme != null && UISvc.Settings?.Data?.reduceHudMotion != true;
            if (swap)
                foreach (var card in _entries)
                    if (card && card.isActiveAndEnabled) card.CapturePosition();
            int row = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry == null) continue;
                bool active = entry.BoundType != CharacterActorType.None && entry.BoundType == activeType;
                entry.SetSpawned(active);
                // 표시 순서만 바꾸고 입력 슬롯은 전투 편성 순서를 따른다.
                if (active)
                {
                    entry.transform.SetAsLastSibling();
                }
                else entry.transform.SetSiblingIndex(row++);
            }
            if (swap)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
                foreach (var card in _entries)
                    if (card && card.isActiveAndEnabled) card.PlaySwap(theme.FocusDuration * 2);
            }
            RefreshEffects();
        }

        private void RefreshSwapCooldown()
        {
            var pm = UISvc.Party;
            if (pm == null)
            {
                _hasSwapCooldownVisible = false;
                foreach (var entry in _entries)
                    entry?.SetSwapCooldown(0f, 0f);
                return;
            }

            float duration = pm.SwapCooldownDuration;
            bool hasVisibleCooldown = false;

            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry == null || entry.BoundType == UPlayGround.Data.EnumType.CharacterActorType.None)
                    continue;

                float remaining = pm.GetSwapCooldownRemaining(entry.BoundType);
                if (remaining > 0f) hasVisibleCooldown = true;
                entry.SetSwapCooldown(remaining, duration);
            }

            _hasSwapCooldownVisible = hasVisibleCooldown;
        }
    }
}
