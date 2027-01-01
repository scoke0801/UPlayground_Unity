using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Data;
using UPlayGround.Data.Config;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Path;
using UPlayGround.Manager;

namespace UPlayGround.CameraSystem
{
    public readonly struct CombatCameraAttackContext
    {
        public readonly Transform Attacker;
        public readonly Transform Victim;
        public readonly Vector3 HitPoint;
        public readonly Vector3 AttackDirection;
        public readonly AttackKind AttackKind;
        public readonly AttackReactionType ReactionType;

        public CombatCameraAttackContext(
            Transform attacker,
            Transform victim,
            Vector3 hitPoint,
            Vector3 attackDirection,
            AttackKind attackKind,
            AttackReactionType reactionType)
        {
            Attacker = attacker;
            Victim = victim;
            HitPoint = hitPoint;
            AttackDirection = attackDirection;
            AttackKind = attackKind;
            ReactionType = reactionType;
        }
    }

    /// <summary>
    /// 전투 결과를 카메라 의도로 변환하고 CameraManager API 호출을 한곳에 모은다.
    /// P1 단계에서는 기존 PlayerAttackHitFeedbackProfile을 재사용해 회귀 범위를 줄인다.
    /// </summary>
    public sealed class CombatCameraEventRouter
    {
        private readonly CameraManager _cameraManager;
        private CombatCameraProfileDatabaseSO _profileDatabase;
        private FOVCameraEffectData _perfectGuardFovData;

        public CombatCameraEventRouter(CameraManager cameraManager)
        {
            _cameraManager = cameraManager;
        }

        public void SetProfileDatabase(CombatCameraProfileDatabaseSO profileDatabase)
        {
            _profileDatabase = profileDatabase;
        }

        public void SetPerfectGuardFovData(FOVCameraEffectData data)
        {
            _perfectGuardFovData = data;
        }

        public void Play(in CombatCameraIntent intent) => Play(intent, 1f, 0f);

        private void Play(in CombatCameraIntent intent, float gain, float downward, float? focusDegrees = null)
        {
            if (_cameraManager == null)
                return;

            CombatCameraProfileSO profile = _profileDatabase != null
                ? _profileDatabase.GetProfile(intent.Type, intent.Attacker, intent.Victim)
                : null;

            if (profile != null)
            {
                if (!RollTriggerChance(profile))
                    return;

                PlayProfile(intent, profile, gain, downward, focusDegrees.HasValue);
            }
            else
                PlayFallback(intent, gain, downward);

            if (focusDegrees > 0f)
                _cameraManager.PlayHitFocus(focusDegrees.Value * GetSequenceIntensity()
                    * Mathf.Clamp01(GetShakeScale()) * gain, intent.PunchDuration);
        }

        public bool TryPlayKill(Transform victim)
        {
            if (_cameraManager == null)
                return false;

            CombatCameraIntent intent = new CombatCameraIntent(
                CombatCameraIntentType.Kill,
                _cameraManager.GetTarget(),
                victim,
                victim != null ? victim.position : Vector3.zero,
                Vector3.zero,
                AttackKind.FinishAttack,
                AttackReactionType.Knockdown,
                CameraShakeIdType.KillCam);

            CombatCameraProfileSO profile = _profileDatabase != null
                ? _profileDatabase.GetProfile(CombatCameraIntentType.Kill, intent.Attacker, intent.Victim)
                : null;

            if (profile != null && HasPlayableProfile(profile))
            {
                bool usesSnapshotSequence = ProfileUsesSnapshotSequence(profile);
                if (!usesSnapshotSequence && !_cameraManager.CanStartKillCamWithoutChance(victim))
                    return false;

                if (!RollTriggerChance(profile))
                    return false;

                PlayProfile(intent, profile);
                if (usesSnapshotSequence)
                    return true;

                return _cameraManager.TryKillCamWithoutChance(victim);
            }

            return _cameraManager.TryKillCam(victim);
        }

        public void PlayPlayerDamaged(bool isHeavyReaction, CameraShakeIdType lightShakeKey, CameraShakeIdType heavyShakeKey)
        {
            Play(new CombatCameraIntent(
                isHeavyReaction ? CombatCameraIntentType.PlayerHeavyDamaged : CombatCameraIntentType.PlayerDamaged,
                null,
                _cameraManager != null ? _cameraManager.GetTarget() : null,
                Vector3.zero,
                Vector3.zero,
                AttackKind.NormalAttack,
                isHeavyReaction ? AttackReactionType.Heavy : AttackReactionType.Hit,
                isHeavyReaction ? heavyShakeKey : lightShakeKey));
        }

        public void PlayPlayerDeath(CameraShakeIdType deathShakeKey)
        {
            Play(new CombatCameraIntent(
                CombatCameraIntentType.PlayerDeath,
                null,
                _cameraManager != null ? _cameraManager.GetTarget() : null,
                Vector3.zero,
                Vector3.zero,
                AttackKind.NormalAttack,
                AttackReactionType.Knockdown,
                deathShakeKey));
        }

        public void PlayPerfectGuard(in CombatCameraAttackContext incomingAttack, CameraShakeIdType shakeKey)
        {
            Play(CreateDefenseIntent(
                CombatCameraIntentType.PerfectGuard,
                incomingAttack,
                shakeKey,
                0.15f,
                0.2f));
        }

        public void PlayPerfectDodge(in CombatCameraAttackContext incomingAttack, CameraShakeIdType shakeKey)
        {
            Play(CreateDefenseIntent(
                CombatCameraIntentType.PerfectDodge,
                incomingAttack,
                shakeKey,
                0.06f,
                0.1f));
        }

        public void PlayDodgeCounter(Transform target, CameraShakeIdType shakeKey)
        {
            Transform playerTarget = _cameraManager != null ? _cameraManager.GetTarget() : null;
            Vector3 hitDirection = Vector3.zero;
            if (playerTarget != null && target != null)
            {
                hitDirection = target.position - playerTarget.position;
                hitDirection.y = 0f;
            }

            Play(new CombatCameraIntent(
                CombatCameraIntentType.DodgeCounter,
                playerTarget,
                target,
                target != null ? target.position : Vector3.zero,
                hitDirection.sqrMagnitude > 0.0001f ? hitDirection.normalized : Vector3.zero,
                AttackKind.NormalAttack,
                AttackReactionType.Hit,
                shakeKey,
                0.12f,
                0.12f));
        }

        public void PlayPlayerAttackHit(
            in CombatCameraAttackContext attackData,
            in PlayerAttackHitFeedbackProfile profile, float gain = 1f, float downward = 0f, float? focusDegrees = null)
        {
            CombatCameraIntent intent = CreatePlayerAttackHitIntent(attackData, profile);
            Play(intent, gain, downward, focusDegrees);
        }

        public static CombatCameraIntent CreatePlayerAttackHitIntent(
            in CombatCameraAttackContext attackData,
            in PlayerAttackHitFeedbackProfile profile)
        {
            AttackKind kind = attackData.AttackKind;
            CombatCameraIntentType intentType = ResolveIntentType(kind);

            CameraShakeIdType shakeKey = intentType is CombatCameraIntentType.SkillHit
                                         or CombatCameraIntentType.ChargeHit
                                         or CombatCameraIntentType.HeavyHit
                                         or CombatCameraIntentType.DashHit
                ? profile.ShakeKeyHeavy
                : profile.ShakeKeyLight;

            float punchStrength;
            float punchDuration;
            switch (intentType)
            {
                case CombatCameraIntentType.SkillHit:
                case CombatCameraIntentType.ChargeHit:
                    punchStrength = profile.PunchStrengthSkill;
                    punchDuration = profile.PunchDurationSkill;
                    break;
                case CombatCameraIntentType.HeavyHit:
                case CombatCameraIntentType.DashHit:
                    punchStrength = profile.PunchStrengthHeavy;
                    punchDuration = profile.PunchDurationHeavy;
                    break;
                default:
                    punchStrength = profile.PunchStrengthLight;
                    punchDuration = profile.PunchDurationLight;
                    break;
            }

            return new CombatCameraIntent(
                intentType,
                attackData.Attacker,
                attackData.Victim,
                attackData.HitPoint,
                attackData.AttackDirection,
                kind,
                attackData.ReactionType,
                shakeKey,
                punchStrength,
                punchDuration);
        }

        private CombatCameraIntent CreateDefenseIntent(
            CombatCameraIntentType intentType,
            in CombatCameraAttackContext incomingAttack,
            CameraShakeIdType shakeKey,
            float punchStrength,
            float punchDuration)
        {
            Vector3 attackDirection = incomingAttack.AttackDirection;
            Transform playerTarget = _cameraManager != null ? _cameraManager.GetTarget() : null;

            return new CombatCameraIntent(
                intentType,
                incomingAttack.Attacker,
                playerTarget,
                incomingAttack.HitPoint,
                attackDirection.sqrMagnitude > 0.0001f ? -attackDirection.normalized : Vector3.zero,
                incomingAttack.AttackKind,
                incomingAttack.ReactionType,
                shakeKey,
                punchStrength,
                punchDuration);
        }

        private static CombatCameraIntentType ResolveIntentType(AttackKind kind)
        {
            return kind switch
            {
                AttackKind.ChargeAttack => CombatCameraIntentType.ChargeHit,
                AttackKind.SkillAttack => CombatCameraIntentType.SkillHit,
                AttackKind.HeavyAttack => CombatCameraIntentType.HeavyHit,
                AttackKind.DashAttack => CombatCameraIntentType.DashHit,
                AttackKind.JumpAttack => CombatCameraIntentType.DashHit,
                _ => CombatCameraIntentType.LightHit
            };
        }

        public void PlaySoftTargetAssist(
            Transform target,
            float yawStrength,
            float maxAngle,
            float duration = 0.12f,
            float manualInputSuppressDuration = 0.35f,
            Vector3? focus = null)
        {
            if (_cameraManager == null || target == null)
                return;
            float strength = Mathf.Clamp01(yawStrength) * GetAutoCorrectionScale();
            if (strength <= 0f)
                return;
            _cameraManager.RequestHitCameraAssist(new CameraHitAssist.Request(
                target, focus ?? target.position, strength, maxAngle, duration, manualInputSuppressDuration));
        }

        private static Vector3 PunchDirection(Vector3 direction, float downward)
            => downward > 0f ? Vector3.Lerp(direction.normalized, Vector3.down, downward).normalized : direction;

        private void PlayFallback(in CombatCameraIntent intent, float gain, float downward)
        {
            if (intent.Type == CombatCameraIntentType.PerfectGuard && _perfectGuardFovData != null)
                _cameraManager.PlayEffect(_perfectGuardFovData);

            float shakeScale = GetShakeScale() * gain;
            if (intent.PunchStrength > 0f && intent.HitDirection.sqrMagnitude > 0.0001f)
                _cameraManager.Punch(
                    PunchDirection(intent.HitDirection, downward),
                    intent.PunchStrength * shakeScale,
                    intent.PunchDuration);

            if (shakeScale > 0f && intent.ShakeKey != CameraShakeIdType.None)
                _cameraManager.StartShake(
                    intent.ShakeKey,
                    intent.HitDirection,
                    shakeScale * GetCadenceScale(intent.Type),
                    intent.HitPoint);
        }

        private void PlayProfile(in CombatCameraIntent intent, CombatCameraProfileSO profile,
            float gain = 1f, float downward = 0f, bool useContactFocus = false)
        {
            float sequenceScale = GetSequenceIntensity();

            if (profile.effects != null && sequenceScale > 0f)
            {
                foreach (CameraEffectData effect in profile.effects)
                {
                    // 명중 등급이 정한 확대와 공격 종류별 거리·시야각 보간이 서로 밀어내지 않게 한다.
                    if (useContactFocus && effect is (FOVCameraEffectData or ZoomCameraEffectData)) continue;
                    if (effect != null)
                        _cameraManager.PlayEffect(effect);
                }
            }

            float shakeScale = GetShakeScale() * gain;
            if (profile.usePunch && shakeScale > 0f && intent.HitDirection.sqrMagnitude > 0.0001f)
                _cameraManager.Punch(
                    PunchDirection(intent.HitDirection, downward),
                    profile.punchStrength * shakeScale,
                    profile.punchDuration);

            if (shakeScale > 0f && profile.shakeKey != CameraShakeIdType.None)
                _cameraManager.StartShake(
                    profile.shakeKey,
                    intent.HitDirection,
                    shakeScale * GetCadenceScale(intent.Type),
                    intent.HitPoint);

            if (profile.useSnapshotSequence && profile.snapshotProfile != null && sequenceScale > 0f)
                _cameraManager.PushCameraSnapshotSequence(profile.snapshotProfile);

            if (profile.enableSoftTargetAssist && intent.Victim != null)
                PlaySoftTargetAssist(
                    intent.Victim,
                    profile.softTargetYawStrength,
                    profile.softTargetMaxAngle,
                    profile.softTargetYawDuration,
                    profile.manualInputSuppressDuration,
                    intent.HitPoint);
        }

        private static bool HasPlayableProfile(CombatCameraProfileSO profile)
        {
            if (profile == null)
                return false;

            bool hasEffects = profile.effects != null && profile.effects.Exists(e => e != null);
            return hasEffects
                   || profile.shakeKey != CameraShakeIdType.None
                   || profile.usePunch
                   || (profile.useSnapshotSequence && profile.snapshotProfile != null)
                   || profile.enableSoftTargetAssist;
        }

        private static bool ProfileUsesSnapshotSequence(CombatCameraProfileSO profile)
        {
            return profile != null && profile.useSnapshotSequence && profile.snapshotProfile != null;
        }

        private static bool RollTriggerChance(CombatCameraProfileSO profile)
        {
            return profile == null || profile.triggerChance >= 1f || Random.value <= profile.triggerChance;
        }

        /// <summary>
        /// 카덴스(Tier 3-G): 타입별 막타 강조. 가산형 보이스의 콤보 누적 위에 얹어
        /// 스킬/마무리/처치를 더 도드라지게 한다. (콤보 인덱스 기반 곡선은 후속 과제)
        /// </summary>
        private static float GetCadenceScale(CombatCameraIntentType type)
        {
            return type switch
            {
                CombatCameraIntentType.Kill        => 1.15f,
                CombatCameraIntentType.SkillHit     => 1.15f,
                CombatCameraIntentType.ChargeHit    => 1.15f,
                CombatCameraIntentType.HeavyHit     => 1.05f,
                CombatCameraIntentType.DashHit      => 1.05f,
                CombatCameraIntentType.PerfectGuard => 1.05f,
                CombatCameraIntentType.DodgeCounter => 1.05f,
                _                                   => 1.0f,
            };
        }

        private float GetShakeScale()
        {
            CameraUserPreferences preferences = CameraRuntimeServices.Adapter.UserPreferences;
            if (!preferences.ScreenShakeEnabled)
                return 0f;

            float settingsScale = _cameraManager != null ? _cameraManager.SettingsCombatCameraShakeScale : 1f;
            return Mathf.Max(0f, settingsScale * preferences.CameraShakeScale);
        }

        private float GetAutoCorrectionScale()
        {
            CameraUserPreferences preferences = CameraRuntimeServices.Adapter.UserPreferences;
            if (!preferences.HitAssistEnabled)
                return 0f;

            float settingsScale = _cameraManager != null ? _cameraManager.SettingsCombatCameraAutoCorrectionScale : 1f;
            return Mathf.Clamp01(settingsScale * preferences.AutoCorrectionScale);
        }

        private float GetSequenceIntensity()
        {
            CameraUserPreferences preferences = CameraRuntimeServices.Adapter.UserPreferences;
            float settingsScale = _cameraManager != null ? _cameraManager.SettingsCombatCameraSequenceIntensity : 1f;
            return Mathf.Clamp01(settingsScale * preferences.SequenceIntensity);
        }
    }
}
