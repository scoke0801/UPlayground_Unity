using System;
using UnityEngine;
using UPlayGround.Ability.Core;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Gameplay.Ability;
using UPlayGround.State;

namespace UPlayGround.Components
{
    /// <summary>한 프레임의 스태미나 소비·회복 처리 방식을 나타낸다.</summary>
    public enum PlayerStaminaActivity
    {
        Resting = 0,
        Sprinting = 1,
        RecoveryBlocked = 2,
        /// <summary>머리가 수면 아래. 지속 소모하고 회복하지 않으며, 바닥나면 Tick이 false를 돌려준다.</summary>
        Submerged = 3,
        /// <summary>활공 순항과 가속. 장착한 등급의 비용을 지속 소모하고, 바닥나면 Tick이 false를 돌려준다.</summary>
        Gliding = 4,
    }

    /// <summary>플레이어 스태미나의 행동 비용, 지연 회복, HUD 변경 알림을 관리한다.</summary>
    public sealed class PlayerStaminaRuntime : IDisposable
    {
        private readonly PlayerActor _owner;
        private readonly AbilitySystemComponent _abilitySystem;
        private readonly AttributeSetRuntime _attributes;
        private readonly PlayerStaminaSettingsSO _settings;
        private float _recoveryStartsAt;
        private float _dodgeAvailableAt;

        public event Action<float, float> Changed;

        public float Current =>
            _attributes.GetCurrent(
                global::UPlayGround.Data.Stat.Attributes.Resource.Stamina);
        public float Maximum =>
            _attributes.GetCurrent(
                global::UPlayGround.Data.Stat.Attributes.Resource.MaxStamina);
        public float Ratio => Maximum > 0f
            ? Mathf.Clamp01(Current / Maximum)
            : 0f;
        public bool CanStartSprint =>
            Current >= _settings.minimumSprintStartStamina;
        public bool CanStartDive =>
            Current >= _settings.minimumDiveStartStamina && Current > 0f;
        public bool CanDash => CanSpend(_settings.dashCost);
        public bool CanSuperJumpInAir => _settings.superJumpAirCost > 0f
            && CanSpend(_settings.superJumpAirCost);
        public bool CanDodge =>
            _owner.ActorTime >= _dodgeAvailableAt
            && CanSpend(_settings.dodgeCost);

        /// <summary>플레이어 Ability Attribute와 이동 스태미나 정책을 연결한다.</summary>
        public PlayerStaminaRuntime(
            PlayerActor owner,
            AbilitySystemComponent abilitySystem,
            PlayerStaminaSettingsSO settings)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
            _abilitySystem = abilitySystem
                ?? throw new ArgumentNullException(nameof(abilitySystem));
            _settings = settings
                ?? throw new ArgumentNullException(nameof(settings));
            _abilitySystem.EnsureInitialized();
            _attributes = _abilitySystem.Attributes;
            _attributes.AttributeChanged += OnAttributeChanged;
        }

        /// <summary>대시 1회 비용을 지불한다.</summary>
        public bool TrySpendDash() => TrySpend(_settings.dashCost);

        /// <summary>행글라이더 등급이 정한 비행 중 재도약 비용을 낼 수 있는지 확인한다.</summary>
        public bool CanSpendAirRelaunch(float cost) => cost > 0f && CanSpend(cost);

        /// <summary>비행 중 재도약 비용을 전액 낼 수 있을 때만 지불한다.</summary>
        public bool TrySpendAirRelaunch(float cost) => CanSpendAirRelaunch(cost) && TrySpend(cost);

        /// <summary>일반 점프의 공중 재도약 비용을 지불한다.</summary>
        public bool TrySpendSuperJumpInAir() =>
            CanSuperJumpInAir && TrySpend(_settings.superJumpAirCost);

        /// <summary>회피 1회 비용을 지불한다.</summary>
        public bool TrySpendDodge() =>
            CanDodge && TrySpend(_settings.dodgeCost);

        /// <summary>회피 동작이 끝난 시점부터 캐릭터 성장 효과가 반영된 재사용 대기를 시작한다.</summary>
        public void StartDodgeCooldown()
        {
            float multiplier = UPlayGround.Manager.Svc.Party
                ?.GetDodgeCooldownMultiplier(_owner.CharacterType) ?? 1f;
            _dodgeAvailableAt = _owner.ActorTime
                + _settings.dodgeCooldownSeconds * multiplier;
        }

        /// <summary>최대 스태미나 변경 뒤 현재값을 회복시키지 않고 새 상한 안으로 제한한다.</summary>
        public void Restore(float amount) => SetCurrent(Current + Mathf.Max(0, amount));

        public void ClampToMaximum()
        {
            if (Current > Maximum)
                SetCurrent(Maximum);
        }

        /// <summary>현재 행동에 맞춰 달리기 소비, 차지 중 회복 차단, 지연 회복을 진행한다.</summary>
        public bool Tick(float deltaTime, PlayerStaminaActivity activity, float glidingCostPerSecond = 0f)
        {
            bool isDraining = activity is PlayerStaminaActivity.Sprinting or PlayerStaminaActivity.Submerged
                or PlayerStaminaActivity.Gliding;
            if (deltaTime <= 0f)
                return !isDraining || Current > 0f;

            if (activity == PlayerStaminaActivity.Sprinting)
                return Drain(_settings.sprintCostPerSecond, deltaTime);
            if (activity == PlayerStaminaActivity.Submerged)
                return Drain(_settings.underwaterCostPerSecond, deltaTime);
            if (activity == PlayerStaminaActivity.Gliding)
                return Drain(glidingCostPerSecond, deltaTime);
            if (activity == PlayerStaminaActivity.RecoveryBlocked)
            {
                DelayRecovery();
                return true;
            }

            if (_owner.ActorTime < _recoveryStartsAt || Current >= Maximum)
                return true;

            SetCurrent(Current + _settings.recoveryPerSecond * deltaTime);
            return true;
        }

        /// <summary>
        /// 공중에서는 동작 상태와 무관하게, 지상에서는 차지 중 회복을 차단한다.
        /// 수영은 지면 판정을 끄지만 수면 위에서는 쉬는 것이므로 회복을 허용한다(잠수 중 차단은 Submerged가 맡는다).
        /// </summary>
        public static bool IsRecoveryBlockedState(ActorStateId stateId, bool isStableOnGround) =>
            (!isStableOnGround && stateId != ActorStateId.Swim) || stateId == ActorStateId.Charge;

        /// <summary>Attribute 변경 구독과 HUD 알림 구독을 해제한다.</summary>
        public void Dispose()
        {
            _attributes.AttributeChanged -= OnAttributeChanged;
            Changed = null;
        }

        private bool CanSpend(float amount) =>
            amount <= 0f || Current >= amount;

        private bool TrySpend(float amount)
        {
            return amount <= 0f
                || _abilitySystem.TryApplyResourceCost(
                    AbilityResourceType.Stamina,
                    amount);
        }

        private bool Drain(float costPerSecond, float deltaTime)
        {
            float current = Current;
            if (current <= 0f) return false;

            float drain = costPerSecond * deltaTime;
            if (drain <= 0f) return true;

            float next = Mathf.Max(0f, current - drain);
            SetCurrent(next);
            return next > 0f;
        }

        private void DelayRecovery()
        {
            _recoveryStartsAt = _owner.ActorTime
                + _settings.recoveryDelaySeconds;
        }

        private void SetCurrent(float value)
        {
            _attributes.SetBase(
                global::UPlayGround.Data.Stat.Attributes.Resource.Stamina,
                Mathf.Clamp(value, 0f, Maximum));
        }

        private void OnAttributeChanged(AttributeChangedEvent change)
        {
            if (change.AttributeId
                == global::UPlayGround.Data.Stat.Attributes.Resource.Stamina)
            {
                if (change.NewCurrent < change.OldCurrent)
                    DelayRecovery();
                Changed?.Invoke(Current, Maximum);
                return;
            }

            if (change.AttributeId
                == global::UPlayGround.Data.Stat.Attributes.Resource.MaxStamina)
                Changed?.Invoke(Current, Maximum);
        }
    }
}
