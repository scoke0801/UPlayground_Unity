using UnityEngine;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Cinematic;
using UPlayGround.Manager;
using UPlayGround.State;
using UPlayGround.UI;

namespace UPlayGround
{
    public partial class PlayerActor
    {
        private bool _isRecoveringFromFall;

        /// <summary>복귀 연출 중에는 떨어진 자리를 안전 지점으로 기록하지 않는다.</summary>
        public bool IsRecoveringFromFall => _isRecoveringFromFall;

        /// <summary>지금 스태미나가 떨어지면 낙하 피해를 받는 활공 중인지.</summary>
        public bool IsGlideFallWarning
        {
            get
            {
                var controller = PlayerMovementPlayerController;
                return controller != null && controller.FallSettings != null && Stamina != null
                    && Stamina.Ratio <= controller.FallSettings.glideWarningStaminaRatio
                    && controller.IsGlidingAtFallRisk();
            }
        }

        /// <summary>착지 피해는 그 자리에서 적용하고, 맵을 벗어난 추락만 안전 지점으로 되돌린다.</summary>
        private void UpdateFalling()
        {
            var controller = PlayerMovementPlayerController;
            if (controller == null
                || !controller.TryConsumeFall(out FallSeverity severity, out float height, out bool isVoidFall)
                || _isRecoveringFromFall || !IsAlive())
                return;

            PlayerFallSettingsSO settings = controller.FallSettings;
            if (isVoidFall)
                BeginFallRecovery(settings, settings.voidReturnDamageRatio);
            else
                ApplyFallDamage(settings, severity == FallSeverity.Fatal
                    ? settings.fatalDamageRatio
                    : PlayerFallRules.ResolveDamageRatio(height, settings.safeHeight,
                        settings.lethalHeight, settings.minDamageRatio, settings.maxDamageRatio));
        }

        /// <summary>화면을 가린 뒤 안전 지점으로 되돌린다. 피해는 복귀한 자리에서 적용해 사망해도 부활 위치가 유효하다.</summary>
        private void BeginFallRecovery(PlayerFallSettingsSO settings, float damageRatio)
        {
            _isRecoveringFromFall = true;
            // 암전이 덮이기 전에 착지 동작이 끝날 수 있으므로 복귀 지점은 지금 확정한다.
            bool hasSafePose = PlayerMovementPlayerController.TryGetSafePose(
                out Vector3 position, out Quaternion rotation);

            void Recover()
            {
                if (this == null) return;
                var controller = PlayerMovementPlayerController;
                if (hasSafePose)
                {
                    TeleportTo(position, rotation);
                    controller.Motor.BaseVelocity = Vector3.zero;
                }
                controller.ResetFallTracking();
                ApplyFallDamage(settings, damageRatio);
            }

            void Finish() => _isRecoveringFromFall = false;

            var request = new ScreenCoverRequest(CinematicStageTransitionType.Fade,
                settings.coverSeconds, settings.holdSeconds, settings.revealSeconds, Recover, Finish);
            if (Services.TryGet<ICinematicStageService>(out var cinematic) && cinematic.TryPlayScreenCover(request))
                return;

            Recover();
            Finish();
        }

        /// <summary>
        /// 환경 피해이므로 방어·회피 무적을 거치지 않는다. 훈련장·시험 무적 설정만 따른다.
        /// </summary>
        private void ApplyFallDamage(PlayerFallSettingsSO settings, float maxHealthRatio)
        {
            if (!IsAlive() || maxHealthRatio <= 0f || IsTrainingInvincible) return;
#if UNITY_EDITOR
            if (IsCombatTestInvincible) return;
#endif
            float damage = _maxHealth * maxHealthRatio;
            AbilitySystem.ApplyResolvedDamage(damage);
            OnHpChanged?.Invoke(_currentHealth, _maxHealth);
            ActorSvc.UI?.ShowDamageFloater(transform.position, damage, FloatStyle.PlayerDamage);
            CameraMgr?.StartShake(settings.damageShakeKey);

            if (_currentHealth <= 0f)
            {
                if (SafeFooting is Pose pose)
                    ActorController?.Motor?.SetPositionAndRotation(pose.position, pose.rotation);
                OnDeath(null);
            }
        }
    }
}
