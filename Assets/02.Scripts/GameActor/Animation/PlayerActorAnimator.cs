using Animancer;
using UnityEngine;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.EnumType;
using UPlayGround.Components;
using UPlayGround.Manager;
using UPlayGround.Gameplay.Tag;
using UPlayGround.State;

namespace UPlayGround.Animation
{
    public partial class PlayerActorAnimator : ActorAnimator
    {
        // 무기는 오른손에 장착된 무기를 기준으로 한다?
        [Header("PlayerActor Only")]
        [SerializeField] private PlayerActorAnimationMotionSet _playerActorAnimationMotionSet;

        private PlayerActor _playerActor;
        private PlayerEquipment _playerEquipment;
        private PlayerCombat _playerCombat;
        private static readonly string EquipmentPrefix = MotionTags.Equipment.TagName + ".";

        // 같은 슬롯이어도 발도·납도 시 실제 클립 소유자가 달라질 수 있다.
        internal bool IsPlayingMoveSource(GameplayTag slot) =>
            PlayingSlot == slot && CurrentMotionAsset == ResolveMotionSetAsset(slot);
        internal WeaponType ActiveMovementWeapon => GetActiveWeaponTypeForMotion(MotionTags.Run);

        protected override ActorAnimationMotionSet ResolveActionWalkSource()
        {
            if (!_playerActor || !_playerEquipment || !_playerActorAnimationMotionSet ||
                _playerActor.Animator != this || !_playerActor.PlayerController) return null;

            bool walking = _playerActor.PlayerController.CurrentState switch
            {
                PlayerAttackState attack => attack.UsesActionWalk,
                PlayerChargeState charge => charge.UsesActionWalk,
                PlayerGroundMoveState => _playerActor.IsAiming,
                _ => false,
            };
            if (!walking) return null;
            var weapon = _playerActorAnimationMotionSet.GetActorAnimationMotionSet(_playerEquipment.GetMainWeaponType());
            return weapon ? weapon.GetActionWalkSource() : null;
        }

        protected override ActorAnimationMotionSet ResolveStrideSource(GameplayTag slot)
        {
            var map = _playerActorAnimationMotionSet;
            if (!map || map.motionSets == null) return null;
            var owner = map.GetActorAnimationMotionSet(ActiveMovementWeapon);
            return owner && owner.GetMotionSetAsset(slot) ? owner : map.GetActorAnimationMotionSet(WeaponType.NoWeapon);
        }

        [Header("Weapon Aim")]
        [SerializeField] private WeaponAimSettings _weaponAim = new();
        private WeaponAimController _weaponAimController;

        public bool IsOpenedComboWindow { get; set; } = false;
        public PlayerActorAnimationMotionSet PlayerMotionSet => _playerActorAnimationMotionSet;

        public override void Init(GameActor actor)
        {
            base.Init(actor);
            
            _playerActor = actor as PlayerActor;
            if (actor is CompanionActor) _playerEquipment = GetComponent<PlayerEquipment>();
            if (_playerActor != null)
            {
                _playerEquipment = _playerActor.GetPlayerEquipment();
                _playerCombat = _playerActor.GetCombat();
                if (_weaponAim != null && _weaponAim.enabled && GetAnimator != null)
                {
                    _weaponAimController = GetAnimator.GetComponent<WeaponAimController>();
                    if (_weaponAimController == null)
                        _weaponAimController = GetAnimator.gameObject.AddComponent<WeaponAimController>();
                    _weaponAimController.Initialize(this, _playerActor, _weaponAim);
                }
            }
        }

        /// <summary>공격이 선택한 타겟을 모델의 무기 조준에 연결한다.</summary>
        public void SetWeaponAimTarget(Transform target) => _weaponAimController?.SetTarget(target);

        /// <summary>현재 공격의 자세와 투사체가 공유할 조준점을 반환한다.</summary>
        public bool TryGetWeaponAimTarget(out Vector3 position, out Transform target)
        {
            position = default;
            target = null;
            return _weaponAimController != null && _weaponAimController.TryGetTargetPoint(out position, out target);
        }

        /// <summary>
        /// 플레이어는 무기별 세트(_playerActorAnimationMotionSet)에서 모션 에셋을 해석한다.
        /// 상체 오버레이(PlayUpperBodyOverlay)가 올바른 소스를 쓰도록 base의 _motionSet 대신 이걸 사용한다.
        /// </summary>
        protected override MotionSetAsset ResolveMotionSetAsset(GameplayTag slot)
            => _playerActorAnimationMotionSet != null
                ? _playerActorAnimationMotionSet.GetMotionSetAsset(
                    GetActiveWeaponTypeForMotion(slot), slot)
                : null;

        protected override MotionSetAsset ResolveAbilityMotionAsset(
            MotionKey key) =>
            _playerActorAnimationMotionSet != null
                ? _playerActorAnimationMotionSet.GetAbilityMotionAsset(
                    _playerEquipment != null
                        ? _playerEquipment.GetMainWeaponType()
                        : WeaponType.NoWeapon,
                    key)
                : null;

        /// <summary>현재 장착 무기의 MotionKey 해석과 동일한 운동 데이터를 조회한다.</summary>
        public override UPlayGround.Data.Combat.MotionImpactCatalogSO ResolveMotionImpactCatalog(MotionKey key)
            => _playerActorAnimationMotionSet != null
                ? _playerActorAnimationMotionSet.GetMotionImpactCatalog(
                    _playerEquipment != null ? _playerEquipment.GetMainWeaponType() : WeaponType.NoWeapon, key)
                : null;

        /// <summary>액터 상태 머신 없이 모델을 보여주는 화면에서 대기 모션을 재생한다.</summary>
        public bool TryPlayPresentationIdle()
        {
            if (!HasMotion(MotionTags.Idle))
                return false;

            AnimancerState state = PlayMotion(MotionTags.Idle);
            if (state == null || _animator == null)
                return false;

            // PlayableGraph의 정규 업데이트를 기다리면 새 모델이 한 프레임 T Pose로 노출된다.
            // 선택 화면에 넘기기 전에 시작 포즈를 즉시 스킨에 반영한다.
            _animator.Evaluate(0f);
            return true;
        }

        private WeaponType GetActiveWeaponTypeForMotion(GameplayTag slot)
        {
            if (_playerEquipment == null)
                return WeaponType.NoWeapon;

            // 이동 방향을 매 프레임 조회하므로 접두사를 매번 합성하지 않는다.
            if (slot == MotionTags.Equipment ||
                slot.TagName?.StartsWith(EquipmentPrefix, System.StringComparison.Ordinal) == true)
                return _playerEquipment.GetMainWeaponType();

            return _playerEquipment.IsMainWeaponEquipped
                ? _playerEquipment.GetMainWeaponType()
                : WeaponType.NoWeapon;
        }

    }

    public partial class PlayerActorAnimator : ActorAnimator
    {
        /// <summary>
        /// 애니메이션 이벤트: 히트 판정 실행
        /// 각 공격 애니메이션의 무기가 적에게 닿는 프레임에 호출됨
        /// </summary>
        private void OnAnimationEvent_HitCheck()
        {
            if (_playerCombat == null)
            {
                Debug.LogWarning("[PlayerActorAnimator] PlayerCombat이 없습니다!");
                return;
            }
            
            _playerCombat.PerformHitDetection();
            
            Debug.Log($"[PlayerActorAnimator] 히트 판정 실행: {Time.frameCount} 프레임");
        }
    }
}
