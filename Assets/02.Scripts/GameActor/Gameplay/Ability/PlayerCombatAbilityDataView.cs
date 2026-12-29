using System.Collections.Generic;
using UPlayGround.Ability.UPlayGround;
using UPlayGround.Data;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Actor.Animation;

namespace UPlayGround.Gameplay.Ability
{
    /// <summary>
    /// AbilitySet의 전투 Ability/Payload를 기존 PlayerCombat 실행기가 소비할 읽기 전용 형태로 해석한다.
    /// 직렬화 데이터의 진실 소스는 AbilitySetSO이며 별도 플레이어 공격 SO를 보관하지 않는다.
    /// </summary>
    public sealed class PlayerCombatAbilityDataView
    {
        public readonly List<AbilityAttackInfo> releaseAttacks = new();
        public readonly List<AbilityAttackInfo> empoweredLight = new();
        public readonly List<AbilityAttackInfo> flurry = new();
        public readonly List<AbilityAttackInfo> crossFinish = new();
        public readonly List<AbilityAttackInfo> fangFollowUp = new();
        public readonly List<AbilityAttackInfo> reversalFollowUp = new();
        public readonly List<AbilityAttackInfo> liteComboAttackList = new();
        public readonly List<GameplayAbilitySO> liteComboAbilities = new();
        public readonly List<AbilityAttackInfo> heavyComboAttackList = new();
        public readonly List<GameplayAbilitySO> heavyComboAbilities = new();
        public readonly List<AbilityAttackInfo> jumpAttackList = new();
        public readonly List<GameplayAbilitySO> jumpAttackAbilities = new();
        public readonly List<AbilityAttackInfo> dashAttackList = new();
        public readonly List<AbilityAttackInfo> skillAttackList = new();
        public readonly List<ChargeStageData> chargeStages = new();
        public readonly List<GameplayAbilitySO> chargeStageAbilities = new();
        public PlayerChargeAbilitySettings drawSettings;
        public readonly List<float> chargeStageThresholds = new();
        public readonly List<ComboRouteEntry> comboRoutes = new();

        public AbilityAttackInfo dodgeAttack, heldLight;
        public AbilityAttackInfo shadowReturn, hurlFollowUp;
        public AbilityAttackInfo counterAttack;
        public AbilityAttackInfo parryCounterAttack;
        public AbilityAttackInfo entryAttack;
        public bool useEntryAttackVsGroggy;
        public AbilityAttackInfo entryAttackVsGroggy;
        public bool useEntryAttackVsAirborne;
        public AbilityAttackInfo entryAttackVsAirborne;
        public AbilityAttackInfo swapEvadeCounterAttack;
        public AbilityAttackInfo swapSpecialAttack;
        public MotionKey chargeMotionKey;
        public AbilityAttackInfo stanceAttack;
        public PlayerInterruptAction chargeInterruptActions;
        public string fullChargeVfxKey;
        public ActorSocketType fullChargeVfxSocket;
        public UnityEngine.Vector3 fullChargeVfxOffset;
        public bool reserveJumpFinisher;
        public int counterBladeEnergy;
        public int evadeBladeEnergy;
        public float comboLinkWindow = 1f;

        public static PlayerCombatAbilityDataView Build(AbilitySetSO set, ActorAbilitySystem runtime = null)
        {
            if (set == null) return null;
            var view = new PlayerCombatAbilityDataView
            {
                reserveJumpFinisher = set.reserveJumpFinisher,
                counterBladeEnergy = set.counterBladeEnergy,
                evadeBladeEnergy = set.evadeBladeEnergy,
                comboLinkWindow = set.GetEffectiveComboLinkWindow(),
            };
            AddSequence(
                set,
                PlayerCombatAbilitySlot.LightCombo,
                view.liteComboAttackList,
                view.liteComboAbilities);
            AddSequence(
                set,
                PlayerCombatAbilitySlot.HeavyCombo,
                view.heavyComboAttackList,
                view.heavyComboAbilities);
            AddSequence(
                set,
                PlayerCombatAbilitySlot.JumpCombo,
                view.jumpAttackList,
                view.jumpAttackAbilities);
            AddSequence(set, PlayerCombatAbilitySlot.DashAttack, view.dashAttackList);
            AddSequence(set, PlayerCombatAbilitySlot.EmpoweredLight, view.empoweredLight);
            AddSequence(set, PlayerCombatAbilitySlot.Flurry, view.flurry);
            AddSequence(set, PlayerCombatAbilitySlot.CrossFinish, view.crossFinish);
            AddSequence(set, PlayerCombatAbilitySlot.FangFollowUp, view.fangFollowUp);
            AddSequence(set, PlayerCombatAbilitySlot.ReversalFollowUp, view.reversalFollowUp);
            AddPlayerSlot(set, PlayerSkillSlot.Ability, view.skillAttackList, runtime);
            AddPlayerSlot(set, PlayerSkillSlot.Ultimate, view.skillAttackList, runtime);
            for (int i = 1; i < PlayerSkillLayout.EquippedCount; i++)
                AddPlayerSlot(set, PlayerSkillLayout.At(i), view.skillAttackList, runtime);

            view.shadowReturn = Resolve(set.GetCombatAbility(PlayerCombatAbilitySlot.ShadowReturn));
            view.hurlFollowUp = Resolve(set.GetCombatAbility(PlayerCombatAbilitySlot.HurlFollowUp));
            view.heldLight = Resolve(set.GetCombatAbility(PlayerCombatAbilitySlot.HeldLight));
            view.dodgeAttack = Resolve(set.GetCombatAbility(PlayerCombatAbilitySlot.DodgeAttack));
            view.counterAttack = Resolve(
                set.GetCombatAbility(PlayerCombatAbilitySlot.CounterAttack));
            view.parryCounterAttack = Resolve(
                set.GetCombatAbility(PlayerCombatAbilitySlot.ParryCounterAttack));
            view.entryAttack = Resolve(
                set.GetCombatAbility(PlayerCombatAbilitySlot.EntryAttack));
            view.entryAttackVsGroggy = Resolve(
                set.GetCombatAbility(PlayerCombatAbilitySlot.EntryAttackVsGroggy));
            view.useEntryAttackVsGroggy = view.entryAttackVsGroggy?.baseInfo != null;
            view.entryAttackVsAirborne = Resolve(
                set.GetCombatAbility(PlayerCombatAbilitySlot.EntryAttackVsAirborne));
            view.useEntryAttackVsAirborne = view.entryAttackVsAirborne?.baseInfo != null;
            view.swapEvadeCounterAttack = Resolve(
                set.GetCombatAbility(PlayerCombatAbilitySlot.SwapEvadeCounterAttack));
            view.swapSpecialAttack = Resolve(
                set.GetCombatAbility(PlayerCombatAbilitySlot.SwapSpecialAttack));

            PlayerChargeAbilitySettings charge = set.GetEffectiveCharge();
            if (charge != null)
            {
                if (charge.HoldsUntilRelease) view.drawSettings = charge;
                if (charge.stance != null)
                {
                    var pose = Resolve(charge.stance);
                    view.stanceAttack = pose;
                    if (pose != null) view.chargeMotionKey = pose.motionKey;
                }
                view.chargeStageThresholds.AddRange(charge.stageThresholds);
                view.chargeInterruptActions = charge.interruptActions;
                view.fullChargeVfxKey = charge.fullChargeVfxKey;
                view.fullChargeVfxSocket = charge.fullChargeVfxSocket;
                view.fullChargeVfxOffset = charge.fullChargeVfxOffset;
                for (int i = 0; i < charge.stages.Count; i++)
                {
                    GameplayAbilitySO ability =
                        set.ResolveEffectiveChargeAbility(charge.stages[i]);
                    AbilityAttackInfo attack = Resolve(ability);
                    if (attack?.baseInfo == null) continue;
                    if (!view.chargeMotionKey.IsValid)
                        view.chargeMotionKey = attack.motionKey;
                    view.chargeStages.Add(new ChargeStageData
                    {
                        hitPhases = attack.baseInfo.hitPhases,
                        interruptActions = attack.interruptActions,
                    });
                    view.chargeStageAbilities.Add(ability);
                    view.releaseAttacks.Add(attack);
                }
            }

            IReadOnlyList<AbilityComboRouteDefinition> routes =
                set.GetEffectiveComboRoutes();
            for (int i = 0; i < routes.Count; i++)
            {
                AbilityComboRouteDefinition source = routes[i];
                if (source == null) continue;
                GameplayAbilitySO routeAbility =
                    set.ResolveEffectiveComboRouteAbility(source.ability);
                GameplayAbilitySO enhancedRouteAbility =
                    set.ResolveEffectiveComboRouteAbility(
                        source.enhancedAbility);
                view.comboRoutes.Add(new ComboRouteEntry
                {
                    routeName = source.routeId,
                    displayName = source.displayName,
                    inputPattern = source.inputPattern,
                    matchMode = source.matchMode,
                    sourceMotionKeys = source.sourceMotionKeys,
                    requiresSourceHit = source.requiresSourceHit,
                    purpose = source.purpose,
                    requiredTagIds = source.requiredTagIds,
                    blockedTagIds = source.blockedTagIds,
                    groundCondition = source.groundCondition,
                    skillGaugeIndex = source.skillGaugeIndex,
                    attackInfo = Resolve(routeAbility),
                    ability = routeAbility,
                    priority = source.priority,
                    perfectWindow = source.perfectWindow,
                    perfectUnlockAbility = source.perfectUnlockAbility,
                    dodgeResumeSeconds = source.dodgeResumeSeconds,
                    routeBreakMultiplier = source.routeBreakMultiplier,
                    bladeEnergyOnHit = source.bladeEnergyOnHit,
                    enhancedAttackInfo = Resolve(enhancedRouteAbility),
                    enhancedAbility = enhancedRouteAbility,
                    enhancedDamageMultiplier = source.enhancedDamageMultiplier,
                    enhancedPoiseMultiplier = source.enhancedPoiseMultiplier,
                    enhancedGrantTagId = source.enhancedGrantTagId,
                });
            }
            return view;
        }

        private static void AddSequence(
            AbilitySetSO set,
            PlayerCombatAbilitySlot slot,
            List<AbilityAttackInfo> destination,
            List<GameplayAbilitySO> abilityDestination = null)
        {
            IReadOnlyList<GameplayAbilitySO> abilities = set.GetCombatSequence(slot);
            for (int i = 0; i < abilities.Count; i++)
            {
                AbilityAttackInfo attack = Resolve(abilities[i]);
                if (attack?.baseInfo == null) continue;
                destination.Add(attack);
                abilityDestination?.Add(abilities[i]);
            }
        }

        private static void AddPlayerSlot(
            AbilitySetSO set,
            PlayerSkillSlot slot,
            List<AbilityAttackInfo> destination, ActorAbilitySystem runtime)
        {
            AbilityAttackInfo attack = Resolve(runtime != null ? runtime.ResolvePlayerAbility(slot) : set.GetPlayerAbility(slot));
            if (attack?.baseInfo != null) destination.Add(attack);
        }

        private static AbilityAttackInfo Resolve(GameplayAbilitySO ability)
        {
            if (ability?.variants == null) return null;
            AbilityVariantDefinition best = null;
            for (int i = 0; i < ability.variants.Count; i++)
            {
                AbilityVariantDefinition candidate = ability.variants[i];
                if (!UPlayGroundAbilityPayloadResolver.IsExecutable(candidate))
                    continue;
                if (best == null || candidate.priority > best.priority)
                    best = candidate;
            }
            return UPlayGroundAbilityPayloadResolver.TryResolveAttackInfo(
                best, out AbilityAttackInfo attack)
                ? attack
                : null;
        }
    }
}
