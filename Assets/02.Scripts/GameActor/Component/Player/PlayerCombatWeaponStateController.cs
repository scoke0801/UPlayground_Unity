using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.EnumType;
using UPlayGround.State;

namespace UPlayGround.Components
{
    /// <summary>
    /// PlayerCombat의 전투 상태 변화에 맞춰 주 무기를 손/등 위치로 전환한다.
    /// 공격, 피격처럼 즉시 반응해야 하는 상태에서는 요청만 보관하고 안전 상태에서 처리한다.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class PlayerCombatWeaponStateController : PlayerActorComponent
    {
        private PlayerActor _player;
        private PlayerCombat _combat;
        private PlayerEquipment _equipment;
        private ActorAnimator _animator;

        private bool? _pendingDrawn;
        private bool _isSubscribed;
        private bool _isPlayingDrawMotion;
        private MotionSetAsset _returnMotion;

        private void Awake()
        {
            _player = GetComponent<PlayerActor>();
            RefreshReferences();
        }

        private void OnEnable()
        {
            RefreshReferences();
            SubscribeCombat();
        }

        private void OnDisable()
        {
            _returnMotion = null;
            _isPlayingDrawMotion = false;
            _pendingDrawn = null;
            UnsubscribeCombat();
        }

        private void Update()
        {
            if (_returnMotion != null)
            {
                // 이동이나 새 공격이 끼어들면 그 모션에 제어를 넘기고, 안전해질 때 다시 시도한다.
                if (!CanSheatheAtRest() || _animator.CurrentMotionAsset != _returnMotion)
                {
                    _returnMotion = null;
                    if (_combat != null && !_combat.IsInCombat) _pendingDrawn = false;
                }
                else if (!_animator.IsPlayingMotionSet)
                {
                    _equipment.FinishSheathedMotion(_returnMotion);
                    float blend = _returnMotion.motionSet.InternalBlendDuration;
                    _returnMotion = null;
                    PlayCurrentStateMotionIfSafe(blend);
                }
                else return;
            }
            if (_isPlayingDrawMotion && !IsSafeState())
            {
                _equipment?.CancelMainWeaponDrawMotionRequest();
                _isPlayingDrawMotion = false;
            }

            if (_pendingDrawn.HasValue && CanPlayNow())
            {
                bool drawn = _pendingDrawn.Value;
                _pendingDrawn = null;
                PlayDrawMotion(drawn);
            }
        }

        public void RefreshReferences()
        {
            UnsubscribeCombat();

            if (_player == null)
                _player = GetComponent<PlayerActor>();

            _combat = _player != null ? _player.GetCombat() : GetComponent<PlayerCombat>();
            _equipment = _player != null ? _player.GetPlayerEquipment() : GetComponentInChildren<PlayerEquipment>();
            _animator = _player != null ? _player.Animator : GetComponentInChildren<ActorAnimator>();

            if (isActiveAndEnabled)
                SubscribeCombat();
        }

        private void SubscribeCombat()
        {
            if (_isSubscribed || _combat == null)
                return;

            _combat.OnChangeCombatState += OnCombatStateChanged;
            _isSubscribed = true;
        }

        private void UnsubscribeCombat()
        {
            if (!_isSubscribed || _combat == null)
                return;

            _combat.OnChangeCombatState -= OnCombatStateChanged;
            _isSubscribed = false;
        }

        private void OnCombatStateChanged(bool isInCombat)
        {
            RequestDrawn(isInCombat);
        }

        private void RequestDrawn(bool drawn)
        {
            RefreshReferences();
            _pendingDrawn = null;
            if (drawn && _returnMotion != null)
            {
                if (_animator != null && _animator.CurrentMotionAsset == _returnMotion)
                    PlayCurrentStateMotionIfSafe();
                _returnMotion = null;
            }

            if (_equipment == null || !_equipment.CanToggleMainWeapon())
                return;

            if (!CanPlayNow())
            {
                _pendingDrawn = drawn;
                return;
            }

            PlayDrawMotion(drawn);
        }

        private void PlayDrawMotion(bool drawn)
        {
            if (_equipment == null || !_equipment.CanToggleMainWeapon())
                return;

            if (_equipment.IsMainWeaponEquipped == drawn)
                return;

            if (!drawn && _equipment.SheatheMotion is { } motion && _animator != null)
            {
                if (!CanSheatheAtRest())
                {
                    _pendingDrawn = false;
                    return;
                }
                if (_animator.PlayMotion(motion, motion.motionSet.InternalBlendDuration) != null)
                {
                    _returnMotion = motion;
                    return;
                }
            }

            _isPlayingDrawMotion = true;
            bool motionPlayed = _equipment.TryPlayMainWeaponDrawMotion(drawn, _animator, () =>
            {
                _isPlayingDrawMotion = false;
                PlayCurrentStateMotionIfSafe();
            });

            if (!motionPlayed)
                _isPlayingDrawMotion = false;
        }

        private bool CanSheatheAtRest()
        {
            return _player?.PlayerController?.CurrentState?.StateId == ActorStateId.Idle &&
                   _equipment != null && _equipment.IsMainWeaponEquipped && _animator != null;
        }

        private bool CanPlayNow()
        {
            return !_isPlayingDrawMotion && IsSafeState();
        }

        private bool IsSafeState()
        {
            if (_player == null || _player.PlayerController == null)
                return false;

            ActorStateId? stateId = _player.PlayerController.CurrentState?.StateId;
            return stateId is ActorStateId.Idle or ActorStateId.GroundMove
                or ActorStateId.Stop or ActorStateId.TurnInPlace;
        }

        private void PlayCurrentStateMotionIfSafe(float blend = 0.1f)
        {
            if (_animator == null || _player == null || _player.PlayerController == null)
                return;

            ActorStateId? stateId = _player.PlayerController.CurrentState?.StateId;
            switch (stateId)
            {
                case ActorStateId.Idle:
                    _animator.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Idle, blend);
                    break;
                case ActorStateId.GroundMove:
                    _animator.PlayMotion(GetMoveAnimKey(), blend);
                    break;
            }
        }

        private UPlayGround.Gameplay.Tag.GameplayTag GetMoveAnimKey()
        {
            return _player.MoveAnimType switch
            {
                BaseMoveAnimType.Walk => UPlayGround.Data.Actor.Animation.MotionTags.Walk,
                BaseMoveAnimType.Sprint => UPlayGround.Data.Actor.Animation.MotionTags.Sprint,
                _ => UPlayGround.Data.Actor.Animation.MotionTags.Run,
            };
        }
    }
}
