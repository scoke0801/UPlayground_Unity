using UnityEngine;

namespace UPlayGround.Data.Item
{
    public enum ConsumableEffectType
    {
        None = 0,
        HealFlat,
        HealPercent,
        CompanionExperience,
        GrowthPoint,
    }

    [CreateAssetMenu(fileName = "ConsumableSO", menuName = "UPlayGround/아이템/Consumable")]
    public class ConsumableSO : ItemSO
    {
        [Header("Consumable Effect")]
        public ConsumableEffectType effectType = ConsumableEffectType.None;
        [Min(0f)] public float amount;
        [Tooltip("동료 경험치 효과가 지정 캐릭터에게 지급할 경험치.")]
        public long experienceAmount;
        public bool requireEffectiveUse = true;

        [Header("Cooldown")]
        [Tooltip("같은 계열의 모든 아이템이 대기시간을 공유한다. 비워 두면 아이템별로 적용한다.")]
        public ConsumableCooldownGroupSO cooldownGroup;
        [Tooltip("계열이 없는 아이템에만 적용하는 개별 대기시간(초).")]
        [Min(0f)] public float cooldownDuration = 5f;

        public bool RequiresCharacterTarget =>
            effectType is ConsumableEffectType.CompanionExperience or ConsumableEffectType.GrowthPoint;

        public bool IsHealingEffect =>
            effectType is ConsumableEffectType.HealFlat or ConsumableEffectType.HealPercent;

        public bool IsQuickSlotCompatible => IsHealingEffect;

#if UNITY_EDITOR
        private void OnValidate()
        {
            amount = Mathf.Max(0f, amount);
            experienceAmount = System.Math.Max(0L, experienceAmount);
            cooldownDuration = Mathf.Max(0f, cooldownDuration);
        }
#endif
    }
}
