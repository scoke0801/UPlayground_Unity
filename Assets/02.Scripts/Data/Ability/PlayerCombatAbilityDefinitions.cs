using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Gameplay.Tag;
using UPlayGround.Data.Actor.Animation;

namespace UPlayGround.Data.Ability
{
    public enum PlayerCombatAbilitySlot
    {
        LightCombo,
        HeavyCombo,
        JumpCombo,
        DashAttack,
        CounterAttack,
        ParryCounterAttack,
        EntryAttack,
        EntryAttackVsGroggy,
        EntryAttackVsAirborne,
        SwapEvadeCounterAttack,
        SwapSpecialAttack,
        EmpoweredLight,
        Flurry,
        CrossFinish,
        DodgeAttack,
        ShadowReturn,
        ReversalFollowUp,
        HeldLight,
        FangFollowUp,
        HurlFollowUp,
    }

    [Serializable]
    public sealed class PlayerCombatAbilityBinding
    {
        public PlayerCombatAbilitySlot slot;
        [Tooltip("콤보 슬롯은 실행 순서, 단일 슬롯은 첫 번째 항목을 사용합니다.")]
        public List<GameplayAbilitySO> abilities = new();
    }

    [Serializable]
    public sealed class PlayerChargeAbilitySettings
    {
        public GameplayAbilitySO stance;
        [Tooltip("준비 진입과 실제로 채운 각 단의 효과음. 빈 칸은 건너뛴다.")]
        public string[] stageSounds;
        [Tooltip("약공격을 모은 탄으로 바꾸는 최소 시간과 자동 발사까지의 총 시간")]
        [Min(0)] public float lightHoldSeconds, lightFullSeconds;
        public bool consumeCells, consumeShield, consumeFervor;
        [Min(0)] public float damagePerBlade;
        [Min(0)] public int beatReward;
        [Min(0)] public float beatEarly, beatLate, beatDamage, beatBreak;
        [Min(0)] public float finishPerStep, finishCap;

        public bool OnBeat(float offset, bool landed) =>
            landed && beatReward > 0 && offset >= -beatEarly && offset <= beatLate;
        [Min(0)] public float cellSeconds, swiftCellSeconds, fullHoldSeconds;

        public int PouredCells(float elapsed, bool swift, int available)
        {
            float step = swift ? swiftCellSeconds : cellSeconds;
            if (step <= 0 || available <= 0) return 0;
            return Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0, elapsed - stanceSeconds) / step), 0, available);
        }
        [Min(0)] public float flashEarly, flashLate, flashDamage = 1, flashBreak = 1;
        [Min(0)] public float armorAfter, resistance, riposteWindow;
        [Min(0)] public float riposteSafe, riposteRange;
        // 모으기를 시작한 것만으로는 피해를 줄이지 않는다. 방어 불가 공격은 자세를 끊는다.
        public bool CanWithstand(bool armored, bool released, AttackDefenseType type) =>
            armorAfter > 0f && armored && !released && type != AttackDefenseType.Unblockable;

        public bool CanAnswer(float elapsed, bool blockable) =>
            blockable && riposteWindow > 0 && elapsed >= 0f && elapsed <= riposteWindow;
        public List<GameplayAbilitySO> stages = new();

        // 준비 동작과 해제 동작을 따로 재생할 때 임계값은 입력부터의 경과 초다.
        // 섬광 직전의 놓기 보정은 실제로 채운 단에 포함하지 않는다.
        public float CompletedLoad(float elapsed, bool withstand = false)
        {
            if (stageThresholds == null || stageThresholds.Count == 0) return 0;
            int stage = 0;
            while (stage < stageThresholds.Count && elapsed >= stageThresholds[stage]) stage++;
            if (withstand && stage < stageThresholds.Count) stage++;
            return stage == 0 ? 0 : stageThresholds[stage - 1];
        }

        public int SelectStage(float held, out bool exact)
        {
            int stage = 0;
            exact = false;
            foreach (float at in stageThresholds)
            {
                bool last = stage == stageThresholds.Count - 1;
                if (held < at - (last ? flashEarly : 0)) break;
                stage++;
                exact = last && flashLate > 0 && held <= at + flashLate;
            }
            return Mathf.Min(stage, stages.Count - 1);
        }
        public List<float> stageThresholds = new();

        [Tooltip("누르기 시작부터 발도 자세에 들어갈 때까지의 시간")]
        [Min(0)] public float stanceSeconds;
        [Tooltip("누르기 시작부터 모은 발도가 준비될 때까지의 시간")]
        [Min(0)] public float readySeconds;
        [Min(0)] public float readyDamageMultiplier = 1f;

        [Tooltip("모으는 동안 락온과 이동 입력으로 몸을 돌리지 않는다. 놓은 뒤에는 공격 방향을 보정한다.")]
        public bool holdFacing;
        [Min(0)] public float drawWalkSpeed;
        [Range(0, 1)] public float minimumDrawDamage;

        public float PartialDamage(float progress) => minimumDrawDamage > 0
            ? Mathf.Lerp(minimumDrawDamage, 1f, progress) : 1f;

        public bool HoldsUntilRelease => stanceSeconds > 0f && readySeconds > stanceSeconds;

        /// <summary>루프 진입과 무관하게 강공격을 누른 총 시간으로 발도 준비도를 계산한다.</summary>
        public float DrawProgress(float heldSeconds) => Mathf.InverseLerp(stanceSeconds, readySeconds, heldSeconds);
        public PlayerInterruptAction interruptActions = PlayerInterruptAction.Dodge;
        public string fullChargeVfxKey;
        [Tooltip("모으는 동안 소켓을 따르고 단계마다 다시 점등하는 풀 전용 효과")]
        public GameObject chargeFocus;
        [Range(0f, 1f)] public float initialFocusScale = .45f;
        public ActorSocketType fullChargeVfxSocket = ActorSocketType.Center;
        public Vector3 fullChargeVfxOffset;
    }

    [Serializable]
    public sealed class AbilityComboRouteDefinition
    {
        public string routeId = "Route";
        public string displayName;
        public List<ComboInputToken> inputPattern = new();
        public ComboMatchMode matchMode = ComboMatchMode.Suffix;
        [Tooltip("이 모션에서 이어지는 후속 공격입니다. 비우면 입력 패턴만 검사합니다.")]
        public List<MotionKey> sourceMotionKeys = new();
        [Tooltip("직전 공격이 실제 피해를 준 경우에만 연결합니다.")]
        public bool requiresSourceHit;
        [Tooltip("훈련장에 표시할 용도: 압박 유지, 재진입, 강한 마무리 등")]
        public string purpose;
        public List<GameplayTag> requiredTagIds = new();
        public List<GameplayTag> blockedTagIds = new();
        public RouteGroundCondition groundCondition = RouteGroundCondition.Any;
        public int skillGaugeIndex = -1;
        public GameplayAbilitySO ability;
        public int priority;
        [Min(0f)] public float perfectWindow;
        public GameplayAbilitySO enhancedAbility;
        public GameplayAbilitySO perfectUnlockAbility;
        [UnityEngine.Min(0)] public float dodgeResumeSeconds;
        [Min(0f)] public float routeBreakMultiplier = 1f;
        [Min(0)] public int bladeEnergyOnHit;
        [Min(0f)] public float enhancedDamageMultiplier = 1.15f;
        [Min(0f)] public float enhancedPoiseMultiplier = 1.15f;
        public GameplayTag enhancedGrantTagId;

        public string DisplayLabel =>
            string.IsNullOrWhiteSpace(displayName) ? routeId : displayName;
        public bool IsEmpty => inputPattern == null || inputPattern.Count == 0;
        public bool HasPerfectWindow => perfectWindow > 0f;
    }
}
