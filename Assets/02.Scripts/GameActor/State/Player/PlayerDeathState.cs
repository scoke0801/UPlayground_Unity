using System.Collections;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Path;
using UPlayGround.Manager;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>
    /// 쓰러진 채 구조를 기다리며 파티 전멸 때만 부활 화면을 연다.
    /// </summary>
    public class PlayerDeathState : PlayerActorState
    {
        public override ActorStateId StateId => ActorStateId.Death;

        public override bool BlocksExitTo(GameActorState newState)
            => playerActor != null
               && !playerActor.IsAlive()
               && newState?.StateId != ActorStateId.Death;
        
        public PlayerDeathState(ActorMovementController controller) : base(controller)
        {
        }

        public override bool CanTransitionState(ActorStateId fromState)
        {
            return true;
        }

        private Vector3    _deathPosition;
        private Quaternion _deathRotation;
        private bool _shown;

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);
            gameActor.Abilities?.HandleOwnerDeath();
            controller.MotionWarp?.ClearTarget();
            _deathPosition = gameActor.transform.position;
            _deathRotation = gameActor.transform.rotation;
            _shown = false;
            var key = UPlayGround.Data.Actor.Animation.MotionTags.Knockdown;
            gameActor.Animator.PlayMotion(gameActor.Animator.HasMotion(key, true)
                ? key : UPlayGround.Data.Actor.Animation.MotionTags.Die);
        }

        private void ShowRespawnUI()
        {
            // 가장 가까운 포탈 위치 계산
            var portals    = UnityEngine.Object.FindObjectsByType<PortalActor>(FindObjectsSortMode.None);
            var portalPos  = _deathPosition;
            var portalRot  = _deathRotation;

            if (portals.Length > 0)
            {
                PortalActor nearest = null;
                float       minDist = float.MaxValue;

                foreach (var portal in portals)
                {
                    float dist = Vector3.Distance(_deathPosition, portal.transform.position);
                    if (dist < minDist) { minDist = dist; nearest = portal; }
                }

                if (nearest != null)
                    (portalPos, portalRot) = nearest.GetArrivalPoint();
            }

            var actor = playerActor ?? gameActor as PlayerActor;

            if (ActorSvc.UI == null)
            {
                actor?.Respawn(portalPos, portalRot, 1f);
                return;
            }

            ActorSvc.UI.ShowRespawn(
                spotHealPercent => actor?.Respawn(_deathPosition, _deathRotation, spotHealPercent),
                () => actor?.Respawn(portalPos, portalRot, 1f));
        }

        public override void UpdateState(float deltaTime)
        {
            if (_shown || (Svc.Party != null && !playerActor.PartyDefeated)) return;
            _shown = true;
            ShowRespawnUI();
        }
        
        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            // Idle 상태에서는 회전 유지 (또는 부드럽게 정면으로)
            currentRotation = currentRotation.normalized;
        }
        
        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            currentVelocity.x = 0;
            currentVelocity.z = 0;
        }
    }
}
