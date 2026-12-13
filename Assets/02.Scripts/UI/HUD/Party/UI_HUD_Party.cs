using System.Collections.Generic;
using UnityEngine;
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

        private const int UltimateSkillSlot = (int)UPlayGround.Data.Combat.PlayerSkillSlot.Ultimate;
        private PlayerActor _subscribedPlayer;
        private bool _isSubscribedToPartyEvents;
        private bool _hasSwapCooldownVisible;
        private TMPro.TextMeshProUGUI _rescue;
        private int _lastCrisis = -1, _lastRecovery = -1, _lastMode = -1, _lastMedicine = -1;

        private void UpdateRecovery()
        {
            var player = UISvc.Party?.ActiveCharacter;
            bool show = player != null && player.DownCount > 0 && !player.PartyDefeated;
            if (!show)
            {
                if (_rescue != null && _rescue.gameObject.activeSelf) _rescue.gameObject.SetActive(false);
                return;
            }
            if (_rescue == null)
            {
                var label = new GameObject("Recovery", typeof(RectTransform), typeof(UnityEngine.UI.LayoutElement),
                    typeof(TMPro.TextMeshProUGUI));
                label.transform.SetParent(transform, false);
                label.GetComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
                _rescue = label.GetComponent<TMPro.TextMeshProUGUI>();
                var template = GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                if (template != null) _rescue.font = template.font;
                _rescue.fontSize = 23;
                _rescue.alignment = TMPro.TextAlignmentOptions.TopRight;
                _rescue.raycastTarget = false;
                var rect = _rescue.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
                rect.sizeDelta = new Vector2(540, 100);
                rect.anchoredPosition = new Vector2(-230, 0);
            }
            int crisis = Mathf.CeilToInt(player.CrisisRemaining * 100);
            int recovery = Mathf.FloorToInt(player.RecoveryProgress * 100);
            int mode = !player.IsAlive() ? 2 : player.RescueAvailable ? 1 : 0;
            if (_rescue.gameObject.activeSelf && crisis == _lastCrisis && recovery == _lastRecovery &&
                mode == _lastMode && player.RecoveryMedicine == _lastMedicine) return;
            _rescue.gameObject.SetActive(true);
            _lastMode = mode;
            _lastCrisis = crisis;
            _lastRecovery = recovery;
            _lastMedicine = player.RecoveryMedicine;
            string hint = mode == 0 ? "쓰러진 동료에게 다가가기" :
                mode == 1 ? "상호작용 길게 눌러 구조" : "상호작용 길게 눌러 일어나기";
            if (mode == 2 && _lastMedicine > 0) hint += "  ·  강공격으로 소생약 사용";
            _rescue.text = $"<color=#FFC682>위기 {crisis}%</color>   회복 {recovery}%\n{hint}";
        }

        protected override void OnShow()
        {
            base.OnShow();

            SubscribePartyEvents();
            Refresh();
        }

        protected override void OnHide()
        {
            UnsubscribePlayer();
            UnsubscribePartyEvents();

            foreach (var entry in _entries)
                entry.Unbind();
        }

        protected override void OnDispose()
        {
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
            if (IsVisible) UpdateRecovery();

            if (IsVisible && (_hasSwapCooldownVisible || UISvc.Party?.IsSwapOnCooldown == true))
                RefreshSwapCooldown();
        }

        private void SubscribePlayer(PlayerActor player)
        {
            UnsubscribePlayer();
            if (player == null) return;
            _subscribedPlayer                    = player;
            player.OnHpChanged                  += OnActiveHpChanged;
            player.OnSkillGaugeChanged          += OnActiveSkillGaugeChanged;
            if (player.SkillGauge != null)
                player.SkillGauge.OnCooldownChanged += OnActiveSkillCooldownChanged;
        }

        private void UnsubscribePlayer()
        {
            if (_subscribedPlayer == null) return;
            _subscribedPlayer.OnHpChanged         -= OnActiveHpChanged;
            _subscribedPlayer.OnSkillGaugeChanged -= OnActiveSkillGaugeChanged;
            if (_subscribedPlayer.SkillGauge != null)
                _subscribedPlayer.SkillGauge.OnCooldownChanged -= OnActiveSkillCooldownChanged;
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
            RefreshUltimateReady(UISvc.Party?.ActiveCharacterType ?? CharacterActorType.None);
        }

        private void OnActiveSkillCooldownChanged(int skillSlot, float remaining, float duration)
        {
            if (skillSlot == UltimateSkillSlot)
                RefreshUltimateReady(UISvc.Party?.ActiveCharacterType ?? CharacterActorType.None);
        }

        private void RefreshUltimateReady(CharacterActorType type)
        {
            if (type == CharacterActorType.None) return;

            var player = UISvc.Party?.ActiveCharacter;
            foreach (var entry in _entries)
            {
                if (entry != null && entry.BoundType == type)
                {
                    entry.SetUltimateReady(player != null && player.IsUltimateReadyForCharacter(type));
                    break;
                }
            }
        }

        private void OnPartySkillGaugeChanged(CharacterActorType type, float current, float max)
        {
            foreach (var entry in _entries)
            {
                if (entry != null && entry.BoundType == type)
                {
                    var player = UISvc.Party?.ActiveCharacter;
                    entry.SetUltimateReady(player != null
                        ? player.IsUltimateReadyForCharacter(type)
                        : max > 0f && current >= max);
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
                entry.SetConcerto(current, max, ready);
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

            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry == null || entry.BoundType == UPlayGround.Data.EnumType.CharacterActorType.None)
                    continue;

                var type = entry.BoundType;
                entry.SetHealth(
                    player.GetHealthForCharacter(type),
                    player.GetMaxHealthForCharacter(type));
                entry.SetUltimateReady(player.IsUltimateReadyForCharacter(type));
                entry.SetConcerto(
                    player.GetConcertoForCharacter(type),
                    player.GetMaxConcertoForCharacter(type),
                    player.HasSwapSpecialAbilityForCharacter(type)
                    && player.IsConcertoFullForCharacter(type),
                    false);
            }

            RefreshSpawnedState();
            RefreshSwapCooldown();
        }

        private void RefreshSpawnedState()
        {
            var activeType = UISvc.Party?.ActiveCharacterType ?? CharacterActorType.None;
            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry == null) continue;
                entry.SetSpawned(entry.BoundType != CharacterActorType.None && entry.BoundType == activeType);
            }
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
