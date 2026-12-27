using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Ability.Core;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Party;
using UPlayGround.Data.Stat;
using UPlayGround.Manager;
using UnityEngine.Serialization;

namespace UPlayGround.UI
{
    /// <summary>
    /// 동료(파티) 화면 우측 상세 패널.
    /// 선택된 캐릭터의 초상/등급/레벨·EXP/무기/전투력/HP/능력치/역할을 표시한다.
    /// </summary>
    public class UIPartyDetailPanel : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject _root;

        [Header("헤더")]
        [SerializeField] private Image           _portrait;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private TextMeshProUGUI _starsText;
        [SerializeField] private TextMeshProUGUI _levelText;
        [SerializeField] private TextMeshProUGUI _expText;

        [Header("무기 / 전투력 / HP")]
        [SerializeField] private TextMeshProUGUI _weaponNameText;
        [SerializeField] private TextMeshProUGUI _combatPowerText;
        [SerializeField] private TextMeshProUGUI _hpText;

        [Header("능력치")]
        [SerializeField] private TextMeshProUGUI _statAttackText;
        [SerializeField] private TextMeshProUGUI _statDefenseText;
        [SerializeField] private TextMeshProUGUI _statHealthText;
        [SerializeField] private TextMeshProUGUI _statCritRateText;
        [SerializeField] private TextMeshProUGUI _statCritDmgText;
        [SerializeField] private TextMeshProUGUI _statAtkSpeedText;

        [Header("역할")]
        [SerializeField] private TextMeshProUGUI _roleText;

        [Header("속성")]
        [FormerlySerializedAs("_weightClassText")]
        [SerializeField] private TextMeshProUGUI _elementText;
        [FormerlySerializedAs("_weightDerivedText")]
        [SerializeField] private TextMeshProUGUI _elementDescriptionText;

        [Header("패시브")]
        [SerializeField] private GameObject _passiveGroup;
        [SerializeField] private TextMeshProUGUI[] _passiveNames;
        [SerializeField] private Image[] _passiveIcons;

        [Header("설정")]
        [SerializeField] private int _maxLevel = 40;

        public void Clear()
        {
            if (_root != null) _root.SetActive(false);
        }

        public void Show(CharacterActorType type)
        {
            var pm   = UISvc.Party;
            var data = pm?.PartyMemberDataSO;
            if (pm == null || data == null || type == CharacterActorType.None)
            {
                Clear();
                return;
            }

            if (_root != null) _root.SetActive(true);

            // 초상 / 이름 / 등급
            if (_portrait != null)
            {
                _portrait.sprite  = data.GetHeadSprite(type);
                _portrait.gameObject.SetActive(_portrait.sprite != null);
            }
            if (_nameText != null)  _nameText.text  = data.GetName(type);
            if (_starsText != null) _starsText.text = new string('★', data.GetRarity(type));

            // 레벨 / EXP
            int  level = pm.GetLevel(type);
            long exp   = pm.GetExp(type);
            long req   = pm.GetRequiredExp(type);
            if (_levelText != null) _levelText.text = $"Lv.{level} / {pm.GetGrowthData(type)?.levelCap ?? _maxLevel}";
            if (_expText != null)   _expText.text = $"{exp:N0} / {req:N0}";

            // 무기
            if (_weaponNameText != null) _weaponNameText.text = data.GetWeaponName(type);

            // 전투력
            var cp = pm.GetEffectiveCombatPower(type);
            if (_combatPowerText != null) _combatPowerText.text = cp.CombatPower.ToString("N0");

            // HP (현재/최대) — 액티브/벤치 공통 조회
            var player = UISvc.Actors?.Player;
            float curHp = player != null ? player.GetHealthForCharacter(type) : 0f;
            float maxHp = player != null
                ? player.GetMaxHealthForCharacter(type)
                : Attribute(cp.Stats, global::UPlayGround.Data.Stat.Attributes.Vital.MaxHealth);
            if (_hpText != null) _hpText.text = $"{Mathf.RoundToInt(curHp):N0} / {Mathf.RoundToInt(maxHp):N0}";

            // 능력치
            var s = cp.Stats;
            if (_statAttackText != null) _statAttackText.text = StatDisplayFormatter.FormatValue(global::UPlayGround.Data.Stat.Attributes.Combat.AttackPower, Attribute(s, global::UPlayGround.Data.Stat.Attributes.Combat.AttackPower));
            if (_statDefenseText != null) _statDefenseText.text = StatDisplayFormatter.FormatValue(global::UPlayGround.Data.Stat.Attributes.Combat.Defense, Attribute(s, global::UPlayGround.Data.Stat.Attributes.Combat.Defense));
            if (_statHealthText != null) _statHealthText.text = StatDisplayFormatter.FormatValue(global::UPlayGround.Data.Stat.Attributes.Vital.MaxHealth, Attribute(s, global::UPlayGround.Data.Stat.Attributes.Vital.MaxHealth));
            if (_statCritRateText != null) _statCritRateText.text = StatDisplayFormatter.FormatValue(global::UPlayGround.Data.Stat.Attributes.Combat.CritRate, Attribute(s, global::UPlayGround.Data.Stat.Attributes.Combat.CritRate));
            if (_statCritDmgText != null) _statCritDmgText.text = StatDisplayFormatter.FormatValue(global::UPlayGround.Data.Stat.Attributes.Combat.CritMultiplier, Attribute(s, global::UPlayGround.Data.Stat.Attributes.Combat.CritMultiplier));
            if (_statAtkSpeedText != null) _statAtkSpeedText.text = StatDisplayFormatter.FormatValue(global::UPlayGround.Data.Stat.Attributes.Combat.AttackSpeed, Attribute(s, global::UPlayGround.Data.Stat.Attributes.Combat.AttackSpeed));

            if (_roleText != null)
                _roleText.text = data.GetRole(type) switch
                {
                    PartyRole.Melee => "근접",
                    PartyRole.Balanced => "균형",
                    PartyRole.Mobility => "기동",
                    _ => "—"
                };

            RefreshElement(type, data);
            RefreshPassives(type);
        }

        private void RefreshElement(
            CharacterActorType type,
            PartyMemberDataSO data)
        {
            var element = data.GetCombatElement(type);
            if (_elementText != null)
            {
                _elementText.text = UICombatElementDisplay.Label(element);
                _elementText.color = UICombatElementDisplay.Color(element);
            }
            if (_elementDescriptionText != null)
                _elementDescriptionText.text =
                    element == CombatElement.None
                        ? "속성에 따른 추가 피해가 없습니다."
                        : "상성이 유리하면 피해가 늘어납니다.";
        }

        private void RefreshPassives(CharacterActorType type)
        {
            if (_passiveGroup == null) return;

            CharacterPassiveSetSO set = Svc.Passives?.GetPassiveSet(type);
            bool hasPassive = false;
            for (int i = 0; i < _passiveNames.Length; i++)
            {
                PassiveAbilitySO passive = set?.passives != null && i < set.passives.Count
                    ? set.passives[i]
                    : null;
                var label = _passiveNames[i];
                label.transform.parent.gameObject.SetActive(passive != null);
                if (passive == null) continue;

                hasPassive = true;
                label.text = passive.presentation?.displayName ?? "특성";
                var icon = _passiveIcons[i];
                icon.sprite = passive.presentation?.icon;
                icon.gameObject.SetActive(icon.sprite != null);
            }
            _passiveGroup.SetActive(hasPassive);
        }

        private static float Attribute(
            IReadOnlyDictionary<AttributeId, float> attributes,
            AttributeId attributeId)
            => attributes != null
               && attributes.TryGetValue(attributeId, out float value)
                ? value
                : UPlayGroundAttributeDefaults.Get(attributeId);
    }
}
