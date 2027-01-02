using UnityEngine;
using UPlayGround.CameraSystem;
using UPlayGround.Components;
using UPlayGround.Data;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Path;
using UPlayGround.Manager;
using UPlayGround.Data.Sound;
using UPlayGround.UI;

namespace UPlayGround.Combat
{
    public static class CombatFeedbackDispatcher
    {
        // 매니저 참조 캐싱 — 반복 레지스트리/Instance 조회 방지.
        // 인터페이스 캐시는 파괴된 매니저(fake-null)를 C# null 체크로 감지하지 못하므로,
        // 도메인 리로드 비활성화 환경에서 세션 간 stale 참조가 남지 않도록
        // ResetStaticCaches()가 매 플레이 진입 시(SubsystemRegistration) 캐시를 비운다.
        private static IActorCombatService _cachedGameCombatManager;
        private static IActorCombatService GameCombatMgr => _cachedGameCombatManager ??= ActorSvc.Combat;
        private static CameraManager _cachedCameraManager;
        private static CameraManager CameraMgr => _cachedCameraManager != null ? _cachedCameraManager : (_cachedCameraManager = CameraManager.Instance);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCaches()
        {
            _cachedGameCombatManager = null;
            _cachedCameraManager = null;
        }

        private static CombatCameraAttackContext ToCameraContext(AttackData attackData)
        {
            return new CombatCameraAttackContext(
                attackData?.attacker != null ? attackData.attacker.transform : null,
                attackData?.hitTarget != null ? attackData.hitTarget.transform : null,
                attackData?.hitPoint ?? Vector3.zero,
                attackData?.attackDirection ?? Vector3.zero,
                attackData?.attackKind ?? AttackKind.NormalAttack,
                attackData?.reactionType ?? AttackReactionType.Hit);
        }

        // 플레이어 공격 적중 시 피격자(적)는 항상 풀프리즈하고 공격자(플레이어)만 reactionData의 약한 스케일로 멈춘다.
        // 사람 눈은 0%↔10% 차이는 잘 못 느끼지만, 공격자 쪽 루트모션/카메라가 미세하게 진행되어 조작감이 끊기지 않는다.
        private const float VictimFreezeScale = 0f; // 액터 정지 처리기가 허용하는 최저 속도로 정지

        public static void ShowDamageFloater(in CombatFeedbackContext context)
        {
            ActorSvc.UI.ShowDamageFloater(
                context.HitPoint,
                context.DamageAmount,
                context.FloaterStyle);
        }

        /// <summary>판정이 확정된 동료 교전의 접촉 효과만 재생한다.</summary>
        internal static void ShowCompanionContact(in CombatResult result)
        {
            var hit = result.Hit;
            string key = ResolveContactFx(result.DefenseOutcome, result.DamageApplied, hit.HitParticleName);
            if (key == null) return;
            var point = hit.HitPoint == Vector3.zero ? hit.Victim.transform.position : hit.HitPoint;
            if (hit.Attacker is CompanionActor ally && hit.ContactFeedback != null && IsDamageContact(result))
            {
                // 같은 효과 묶음을 쓰므로 절반만 빌려 조작 인물의 몫을 남긴다.
                ShowContact(CombatFeedbackContext.FromCombatResult(result, point, key), ally.ContactScale,
                    Mathf.Max(1, hit.ContactFeedback.capacity / 2));
                return;
            }
            ShowHitFx(key, point, hit.AttackDirection);
        }

        /// <summary>방어 성공은 피해량과 무관하게 방어 전용 효과를 사용한다.</summary>
        public static string ResolveContactFx(DefenseOutcome outcome, bool appliesDamage, string particle)
        {
            return outcome switch
            {
                DefenseOutcome.Block => FXKeyType.playerGuardFX.ToKey(),
                DefenseOutcome.PerfectGuard or DefenseOutcome.AttackClash => FXKeyType.ParryFX.ToKey(),
                DefenseOutcome.Invincible or DefenseOutcome.PerfectDodge => null,
                _ when !appliesDamage => null,
                _ => string.IsNullOrWhiteSpace(particle) ? FXKeyType.DefaultCombatHit.ToKey() : particle
            };
        }

        public static float ContactGain(in HitContext hit)
        {
            if (hit.Attacker is not PlayerActor || Svc.Party?.ExecutionPolicy is not { } policy) return 1f;
            var tier = policy.ResolveContact(hit.AttackKind, hit.IsCounterAttack || hit.UseCounterHitFeedback,
                hit.ImpactRole, false);
            var reaction = hit.ReactionData;
            return policy.ContactGain(tier.StopDuration(reaction?.hasExplicitHitStop == true, false,
                reaction?.hitStopDuration ?? 0f));
        }

        public static void ShowHitFx(in CombatFeedbackContext context)
            => ShowContact(context, ContactGain(context.Hit),
                context.Hit.ContactFeedback != null ? context.Hit.ContactFeedback.capacity : 0);

        private static void ShowContact(in CombatFeedbackContext context, float scale, int capacity)
        {
            var profile = context.Hit.ContactFeedback;
            var prefab = profile != null ? profile.ParticlesAt(context.Hit.IsHaftContact) : null;
            if (prefab != null && Services.TryGet<IParticleEffectService>(out var pool))
            {
                var particles = pool.RentParticles(prefab, capacity);
                // 풀 상한에 걸렸을 때 일반 FX를 추가 생성하지 않는다.
                if (particles == null) return;
                particles.transform.localScale = prefab.transform.localScale
                    * (profile.particleScale * scale);
                var point = context.HitPoint;
                var direction = context.AttackDirection;
                if (profile.faceCamera && CameraMgr?.GetMainCamera() is { } camera)
                    direction = camera.transform.forward;
                if (profile.groundImpact)
                {
                    direction.y = 0f;
                    if (!context.Hit.WasAirborne && context.Hit.Victim != null)
                        point.y = context.Hit.Victim.transform.position.y;
                }
                var rotation = ResolveHitFxRotation(direction);
                particles.transform.SetPositionAndRotation(point,
                    rotation == default ? Quaternion.identity : rotation);
                // 0초 버스트를 먼저 방출하고, 꼬리 입자만 자연 소멸시킨다.
                particles.Simulate(0.001f, true, true, false);
                particles.Play(true); // Simulate가 남긴 일시 정지를 풀어 잔여 입자가 사라지게 한다.
                pool.ReturnParticles(particles, false);
                return;
            }
            ShowHitFx(context.HitFxKey, context.HitPoint, context.AttackDirection);
        }

        public static void ShowHitFx(string hitFxKey, Vector3 hitPoint)
        {
            ShowHitFx(hitFxKey, hitPoint, Vector3.zero);
        }

        /// <summary>
        /// 타격 방향으로 정렬한 히트 FX를 표시한다.
        /// attackDirection이 유효하지 않으면 회전을 지정하지 않아 프리팹 자체 회전이 유지된다.
        /// </summary>
        public static void ShowHitFx(string hitFxKey, Vector3 hitPoint, Vector3 attackDirection)
        {
            if (string.IsNullOrWhiteSpace(hitFxKey))
                return;

            ActorSvc.Objects.ShowFX(hitFxKey, hitPoint, ResolveHitFxRotation(attackDirection));
        }

        /// <summary>
        /// GameObjectManager.ShowFX는 default(zero quaternion)를 "프리팹 회전 유지"로 해석하고,
        /// 유효한 회전이 오면 "지정 회전 * 프리팹 회전"으로 합성한다. 그 계약에 맞춰 값을 만든다.
        /// </summary>
        private static Quaternion ResolveHitFxRotation(Vector3 attackDirection)
        {
            if (attackDirection.sqrMagnitude <= 0.000001f)
                return default;

            Vector3 forward = attackDirection.normalized;

            // 거의 수직인 타격(내려찍기 등)에서 up 힌트가 forward와 평행해지면
            // LookRotation이 퇴화한다. 그 경우에만 힌트 축을 바꾼다.
            Vector3 upHint = Mathf.Abs(Vector3.Dot(forward, Vector3.up)) > 0.999f
                ? Vector3.forward
                : Vector3.up;

            return Quaternion.LookRotation(forward, upHint);
        }

        public static void ApplyColorHit(ActorColorChanger colorChanger)
        {
            colorChanger?.OnHit();
        }

        /// <summary>
        /// 실제 피해가 적용된 순간에 재생하는 충돌음.
        /// 공격 모션의 휘두르기음과 분리해 헛스윙에는 재생하지 않는다.
        /// </summary>
        public static void PlayDamageImpact(in HitContext hit)
        {
            PlayDamageImpact(hit, false);
        }

        /// <summary>
        /// 피해가 적용된 순간의 충돌음. 소유권은 <b>피격자</b>에 있다
        /// (투사체·잔류 판정·환경 피해까지 한 지점에서 덮이도록 공격자측에서 부르지 않는다).
        /// </summary>
        public static void PlayDamageImpact(in CombatResult result)
        {
            if (IsDamageContact(result))
                PlayDamageImpact(result.Hit, result.Damage.IsCritical, result.Hit.ImpactRole,
                    result.DefenseOutcome == DefenseOutcome.GuardBreak);
        }

        public static bool IsDamageContact(in CombatResult result) =>
            result.DamageApplied && result.FinalDamage > 0f &&
            result.DefenseOutcome is DefenseOutcome.None or DefenseOutcome.UnblockableHit or DefenseOutcome.GuardBreak;

        public static void PlayDamageImpact(in HitContext hit, bool isCritical,
            PlayerImpactRole role = PlayerImpactRole.Default, bool exposed = false)
        {
            Vector3 position = hit.HitPoint;
            if (position == Vector3.zero && hit.Victim != null)
                position = hit.Victim.transform.position;
            if (hit.Attacker is CompanionActor ally)
            {
                PlayCompanionImpact(ally, hit, isCritical, role, position);
                return;
            }
            if (hit.Victim is CompanionActor hurt)
            {
                Svc.Sound?.PlaySfx(ResolveImpactSoundKey(hit, false), position, hurt.HurtVolume);
                return;
            }

            if (hit.Attacker is PlayerActor && hit.Victim is not PlayerActor && Svc.Party?.ExecutionPolicy is { } policy)
            {
                var tier = policy.ResolveContact(hit.AttackKind, hit.IsCounterAttack || hit.UseCounterHitFeedback, role, exposed);
                if (tier.maxDuration > 0f)
                {
                    var profile = hit.ContactFeedback;
                    bool haft = hit.IsHaftContact;
                    string dedicated = profile != null && !exposed ? profile.SoundAt(hit.SpentCells, haft) : null;
                    string sound = ContactSound(Svc.Sound, dedicated, tier.sound, isCritical && !exposed);
                    bool useDedicated = sound != null && sound == dedicated;
                    float volume = useDedicated && (hit.HitPhaseIndex & 1) != 0 ? profile.offbeatVolume : 1f;
                    Svc.Sound?.PlaySfx(HasSound(sound) ? sound : ResolveImpactSoundKey(hit, isCritical), position, volume);
                    if (!haft && profile != null && profile.accentVolume > 0f
                        && (role == PlayerImpactRole.Heavy || exposed || (isCritical && role != PlayerImpactRole.Flurry))
                        && !string.IsNullOrEmpty(profile.accentSound) && sound != profile.accentSound
                        && HasSound(profile.accentSound))
                        Svc.Sound?.PlaySfx(profile.accentSound, position, volume * profile.accentVolume);
                    if (tier.hapticDuration > 0f)
                        Svc.Input?.PlayCombatHaptic(tier.lowMotor, tier.highMotor, tier.hapticDuration);
                    return;
                }
            }
            Svc.Sound?.PlaySfx(ResolveImpactSoundKey(hit, isCritical), position);
            PlayImpactHaptic(hit, isCritical);
        }

        // 동료의 충돌음은 조작 인물의 손맛을 가리지 않는 크기로만 내고 진동은 쓰지 않는다.
        private static void PlayCompanionImpact(CompanionActor ally, in HitContext hit, bool isCritical,
            PlayerImpactRole role, Vector3 position)
        {
            bool heavy = role == PlayerImpactRole.Heavy || (role != PlayerImpactRole.Flurry && IsHeavyImpact(hit));
            float volume = ally.MixImpact(hit, heavy);
            if (volume <= 0f) return;
            var profile = hit.ContactFeedback;
            string sound = profile != null ? profile.SoundAt(hit.SpentCells, hit.IsHaftContact) : null;
            Svc.Sound?.PlaySfx(HasSound(sound) ? sound : ResolveImpactSoundKey(hit, isCritical), position, volume);
        }

        /// <summary>
        /// 충돌 결과를 저주파(무게)와 고주파(날카로움) 두 축으로 번역한다.
        /// 진동의 수명과 연타 합성은 IInputService가 담당하므로 여기서는 의미만 결정한다.
        /// </summary>
        private static void PlayImpactHaptic(in HitContext hit, bool isCritical)
        {
            if (hit.Victim is PlayerActor)
            {
                if (IsHeavyImpact(hit))
                    Svc.Input?.PlayCombatHaptic(0.58f, 0.76f, 0.11f);
                else
                    Svc.Input?.PlayCombatHaptic(0.34f, 0.5f, 0.075f);
                return;
            }

            if (hit.Attacker is not PlayerActor)
                return;

            if (isCritical || IsBreakImpact(hit))
            {
                Svc.Input?.PlayCombatHaptic(0.68f, 1f, 0.12f);
                return;
            }

            if (hit.IsCounterAttack || hit.UseCounterHitFeedback)
            {
                Svc.Input?.PlayCombatHaptic(0.55f, 0.86f, 0.095f);
                return;
            }

            if (IsHeavyImpact(hit))
                Svc.Input?.PlayCombatHaptic(0.38f, 0.68f, 0.08f);
            else
                Svc.Input?.PlayCombatHaptic(0.14f, 0.3f, 0.05f);
        }

        /// <summary>
        /// 임팩트 티어를 해석한다. 상위 티어 키가 아직 저작되지 않았으면 Heavy/Light로 폴백해
        /// 사운드 데이터가 없는 동안에도 충돌음이 사라지지 않게 한다.
        /// </summary>
        private static string ResolveImpactSoundKey(in HitContext hit, bool isCritical)
        {
            if (hit.Attacker is PlayerActor && Svc.Party?.ExecutionPolicy is { } policy)
            {
                string key = policy.Resolve(hit.AttackKind, hit.IsCounterAttack).sound;
                if (HasSound(key) && (hit.IsCounterAttack || hit.AttackKind == AttackKind.ChargeAttack
                    || (!isCritical && !IsBreakImpact(hit)))) return key;
            }
            if (isCritical && HasSound(GameSoundKey.CombatHitCritical))
                return GameSoundKey.CombatHitCritical;

            if (IsBreakImpact(hit) && HasSound(GameSoundKey.CombatHitBreak))
                return GameSoundKey.CombatHitBreak;

            return IsHeavyImpact(hit)
                ? GameSoundKey.CombatHitHeavy
                : GameSoundKey.CombatHitLight;
        }

        /// <summary>전용 클립을 잃어도 같은 접촉의 일반 충돌음은 남긴다.</summary>
        public static string ContactSound(ISoundService service, string dedicated, string fallback, bool critical)
        {
            if (!string.IsNullOrEmpty(dedicated) && service?.HasSound(dedicated) == true) return dedicated;
            return critical && service?.HasSound(GameSoundKey.CombatHitCritical) == true
                ? GameSoundKey.CombatHitCritical : fallback;
        }

        private static bool HasSound(string key) => Svc.Sound?.HasSound(key) == true;

        // 행동 불능으로 몰아넣는 리액션은 일반 강타와 다른 큐를 준다.
        private static bool IsBreakImpact(in HitContext hit)
            => hit.ReactionType is AttackReactionType.Stun
                or AttackReactionType.Knockdown
                or AttackReactionType.Grab;

        public static void ApplyPlayerDamagedCamera(
            bool isHeavyReaction,
            UPlayGround.Data.Path.CameraShakeIdType lightShakeKey,
            UPlayGround.Data.Path.CameraShakeIdType heavyShakeKey)
        {
            CameraMgr?.CombatCamera?.PlayPlayerDamaged(isHeavyReaction, lightShakeKey, heavyShakeKey);
        }

        public static void ApplyPlayerDamagedHitStop(AttackData incomingAttack, GameActor victim)
        {
            if (incomingAttack == null || GameCombatMgr == null)
                return;

            ResolveIncomingHitStop(incomingAttack, out float duration, out float localScale, out float globalDuration, out float globalScale);
            if (duration <= 0f)
                return;

            // 다인 전투 누수 차단: 플레이어가 이미 피격 히트스톱 중이면 피해자 freeze만 재시작하지 않는다.
            // 공격자 히트스톱과 global pulse는 타격 피드백이므로 유지한다.
            if (victim != null && GameCombatMgr?.IsActorHitStopping(victim) == true)
            {
                if (incomingAttack.attacker != null)
                    GameCombatMgr?.ExecuteActorHitStop(incomingAttack.attacker, duration, localScale);

                if (globalDuration > 0f)
                    GameCombatMgr?.ExecuteHitStop(globalDuration, globalScale);

                return;
            }

            GameCombatMgr?.ExecuteLocalImpact(
                incomingAttack.attacker,
                victim,
                duration,
                localScale,
                includeAttacker: true);

            if (globalDuration > 0f)
                GameCombatMgr?.ExecuteHitStop(globalDuration, globalScale);
        }

        public static void ApplyPlayerDeathFeedback(UPlayGround.Data.Path.CameraShakeIdType deathShakeKey)
        {
            GameCombatMgr?.ExecutePlayerDeathHitStop();
            CameraMgr?.CombatCamera?.PlayPlayerDeath(deathShakeKey);
        }

        public static FloatStyle GetPlayerAttackFloaterStyle(AttackKind attackKind)
        {
            return attackKind is AttackKind.HeavyAttack
                                or AttackKind.SkillAttack
                                or AttackKind.FinishAttack
                                or AttackKind.ChargeAttack
                ? FloatStyle.Critical
                : FloatStyle.Normal;
        }

        /// <summary>회복 기회는 충격 표현의 중복 제한과 독립적으로 판정한다.</summary>
        public static void TrySpawnRecovery(AttackData attack, Vector3 point)
        {
            var trigger = attack.attackKind is AttackKind.HeavyAttack or AttackKind.ChargeAttack
                ? VitalOrbTrigger.HeavyAttackHit : VitalOrbTrigger.LightAttackHit;
            if (attack.attacker is not PlayerActor player || !player.TrySpawnWeightRecovery(point, trigger, false))
                GameCombatMgr?.TrySpawnVitalOrb(trigger, point);
        }

        public static void ApplyPlayerAttackHitFeedback(
            AttackData attack, in PlayerAttackHitFeedbackProfile profile, GameActor victim,
            bool killed, bool exposed, bool external, bool victimOnly = false, PlayerImpactRole? contactRole = null)
        {
            if (attack == null) return;
            if (victimOnly && (victim == null || killed || GameCombatMgr == null
                || GameCombatMgr.IsActorHitStopping(victim))) return;
            bool counter = attack.isCounterAttack || attack.useCounterHitFeedback;
            var policy = Svc.Party?.ExecutionPolicy;
            var camera = profile;
            bool skipCamera = killed || external || victimOnly;
            var reaction = attack.ResolveReactionData();
            float duration, scale, pulse, victimDuration;
            float gain = 1f, slowDuration = 0f, slowScale = 1f;
            float? focusDegrees = null;
            float downward = attack.contactFeedback != null ? attack.contactFeedback.downwardKick : 0f;
            if (policy != null)
            {
                var tier = policy.ResolveContact(attack.attackKind, counter, contactRole ?? attack.impactRole, exposed);
                camera = new PlayerAttackHitFeedbackProfile(tier.punch, tier.punch, tier.punch,
                    tier.punchDuration, tier.punchDuration, tier.punchDuration, tier.shake, tier.shake);
                skipCamera |= tier.skipCamera;
                bool manual = attack.HasExplicitHitStop;
                duration = tier.StopDuration(manual, attack.HasMotionImpact, reaction?.hitStopDuration ?? 0f);
                // 연타의 짧은 정지로 붕괴 보상이 사라지지 않게 한다. 명시적인 무정지는 유지한다.
                if (exposed && duration > 0f) duration = Mathf.Max(duration, tier.duration);
                scale = (manual || attack.HasMotionImpact) && reaction != null ? reaction.hitStopScale : tier.timeScale;
                pulse = tier.pulse;
                victimDuration = tier.VictimDuration(duration);
                gain = policy.ContactGain(duration);
                if (tier.maxDuration > 0f)
                    focusDegrees = duration > 0f ? tier.focusDegrees : 0f;
                if (!skipCamera && (contactRole ?? attack.impactRole) == PlayerImpactRole.Heavy
                    && policy.decisiveThreshold > 0f && duration >= policy.decisiveThreshold)
                {
                    slowDuration = policy.decisiveSlowDuration;
                    slowScale = policy.decisiveSlowScale;
                }
            }
            else
            {
                (duration, scale, pulse) = (counter, attack.attackKind) switch
                {
                    (true, _) => (0.14f, 0.01f, 0.045f),
                    (_, AttackKind.ChargeAttack or AttackKind.SkillAttack) => (0.13f, 0.01f, 0.04f),
                    (_, AttackKind.HeavyAttack or AttackKind.DashAttack or AttackKind.JumpAttack) => (0.10f, 0.015f, 0.035f),
                    _ => (0.06f, 0.03f, 0.025f)
                };
                if (TryGetReactionHitStop(reaction, out float seconds, out float speed))
                    (duration, scale) = (seconds, speed);
                victimDuration = duration;
            }

            if (State.ComboRouteRunner.DebugLog && !victimOnly)
                Diagnostics.RuntimeLog.Trace(Diagnostics.RuntimeLogCategory.Combat,
                    $"[대표 타격] 모션={attack.motionKey} 단계={attack.hitPhaseIndex} 역할={contactRole ?? attack.impactRole} " +
                    $"노출={exposed} 운동표본={attack.HasMotionImpact} 정지요청={duration:F4} 시각={Time.unscaledTime:F4}",
                    attack.attacker);
            if (!skipCamera)
                CameraMgr?.CombatCamera?.PlayPlayerAttackHit(ToCameraContext(attack), camera, gain, downward, focusDegrees);
            if (killed && !external && attack.hitTarget != null)
                CameraMgr?.CombatCamera?.TryPlayKill(attack.hitTarget.transform);
            ApplyPlayerAttackLocalHitStop(attack, victim, duration, victimDuration, scale, pulse,
                external || victimOnly, slowDuration, slowScale);
        }

        public static void PlayExecutionImpact(GameActor attacker, GameActor victim)
        {
            if (Svc.Party?.ExecutionPolicy is not { } policy) return;
            var tier = policy.decisive;
            Svc.Sound?.PlaySfx(tier.sound, victim.transform.position);
            ApplyPlayerSpecialBreakImpactFeedback(attacker, victim, victim.transform.position,
                tier.duration, tier.timeScale, tier.pulse, tier.timeScale, tier.shake, tier.punch, tier.punchDuration);
        }

        public static void ApplyPlayerSpecialBreakHitStop(
            GameActor attacker,
            GameActor victim,
            float duration)
        {
            ApplyPlayerSpecialBreakImpactFeedback(
                attacker,
                victim,
                victim != null ? victim.transform.position : Vector3.zero,
                duration,
                0.01f,
                Mathf.Min(duration, 0.05f),
                0.02f,
                CameraShakeIdType.CriticalHit,
                0.26f,
                0.16f);
        }

        public static void ApplyPlayerSpecialBreakImpactFeedback(
            GameActor attacker,
            GameActor victim,
            Vector3 hitPoint,
            float duration,
            float localTimeScale,
            float globalPulseDuration,
            float globalPulseScale,
            CameraShakeIdType cameraShakeKey,
            float cameraPunchStrength,
            float cameraPunchDuration)
        {
            if (GameCombatMgr == null)
                return;

            duration = Mathf.Max(0f, duration);
            localTimeScale = Mathf.Clamp(localTimeScale, 0.001f, 1f);
            if (duration > 0f)
            {
                GameCombatMgr.ExecuteLocalImpact(
                    attacker,
                    victim,
                    duration,
                    localTimeScale,
                    includeAttacker: true);
            }

            globalPulseDuration = Mathf.Max(0f, globalPulseDuration);
            if (globalPulseDuration > 0f)
            {
                GameCombatMgr.ExecuteHitStop(
                    globalPulseDuration,
                    Mathf.Clamp(globalPulseScale, 0.001f, 1f));
            }

            Vector3 hitDirection = ResolveHitDirection(attacker, victim);
            CameraMgr?.CombatCamera?.Play(new CombatCameraIntent(
                CombatCameraIntentType.SkillHit,
                attacker != null ? attacker.transform : null,
                victim != null ? victim.transform : null,
                hitPoint,
                hitDirection,
                AttackKind.SkillAttack,
                AttackReactionType.Knockdown,
                cameraShakeKey,
                Mathf.Max(0f, cameraPunchStrength),
                Mathf.Max(0f, cameraPunchDuration)));
        }

        private static void ApplyPlayerAttackLocalHitStop(AttackData attackData, GameActor victim,
            float duration, float victimDuration, float timeScale, float globalPulseDuration,
            bool external, float slowDuration, float slowScale)
        {
            if (GameCombatMgr == null || duration <= 0f) return;
            if (!external && (attackData.isCounterAttack || attackData.useCounterHitFeedback))
                GameCombatMgr.StopDefenseFeedbackForCounterAttack(attackData.attacker);

            // 뒤늦은 착탄이 교대 후의 조작자나 새 행동을 멈추지 않게 한다.
            bool includeAttacker = !external && attackData.attacker != null
                && !GameCombatMgr.IsActorHitStopping(attackData.attacker);
            if (victim != null && victim != attackData.attacker)
                GameCombatMgr.ExecuteActorHitStop(victim, victimDuration, VictimFreezeScale);
            if (!includeAttacker) return;
            GameCombatMgr.ResetActorHitStop();
            GameCombatMgr.ExecuteActorHitStop(attackData.attacker, duration, Mathf.Clamp(timeScale, 0.001f, 1f));
            if (slowDuration > 0f)
            {
                GameCombatMgr.ExecuteHitStop(slowDuration, slowScale);
                return;
            }
            if (globalPulseDuration <= 0f) return;
            ResolvePlayerAttackGlobalPulse(
                attackData,
                duration,
                timeScale,
                globalPulseDuration,
                out float pulseDuration,
                out float pulseScale);

            if (pulseDuration > 0f)
                GameCombatMgr.ExecuteHitStop(pulseDuration, pulseScale);
        }

        private static bool TryGetReactionHitStop(
            AttackReactionData reactionData,
            out float duration,
            out float timeScale)
        {
            duration = 0f;
            timeScale = 1f;

            if (reactionData == null || (reactionData.hitStopDuration <= 0f && !reactionData.hasExplicitHitStop))
                return false;

            duration = Mathf.Max(0f, reactionData.hitStopDuration);
            timeScale = Mathf.Clamp(reactionData.hitStopScale, 0.001f, 1f);
            return true;
        }

        private static bool IsHeavyImpact(in HitContext hit)
        {
            if (hit.AttackKind is AttackKind.HeavyAttack
                or AttackKind.ChargeAttack
                or AttackKind.SkillAttack
                or AttackKind.FinishAttack
                or AttackKind.DashAttack
                or AttackKind.JumpAttack)
                return true;

            return hit.ReactionType is AttackReactionType.Heavy
                or AttackReactionType.KnockBack
                or AttackReactionType.Airborne
                or AttackReactionType.Knockdown
                or AttackReactionType.Stun
                or AttackReactionType.Grab;
        }

        private static void ResolvePlayerAttackGlobalPulse(
            AttackData attackData,
            float localDuration,
            float localScale,
            float fallbackGlobalDuration,
            out float pulseDuration,
            out float pulseScale)
        {
            pulseDuration = fallbackGlobalDuration;
            pulseScale = 0.05f;

            if (attackData == null)
                return;

            switch (attackData.reactionType)
            {
                case AttackReactionType.Heavy:
                case AttackReactionType.KnockBack:
                case AttackReactionType.Airborne:
                case AttackReactionType.Knockdown:
                case AttackReactionType.Stun:
                case AttackReactionType.Grab:
                    pulseDuration = Mathf.Max(pulseDuration, Mathf.Min(localDuration * 0.45f, 0.055f));
                    pulseScale = Mathf.Min(0.02f, localScale);
                    break;

                case AttackReactionType.Light:
                case AttackReactionType.Hit:
                    pulseDuration = Mathf.Min(pulseDuration, 0.025f);
                    pulseScale = Mathf.Min(0.08f, Mathf.Max(localScale, 0.03f));
                    break;

                default:
                    pulseDuration = 0f;
                    pulseScale = 1f;
                    break;
            }
        }

        private static void ResolveIncomingHitStop(
            AttackData attackData,
            out float duration,
            out float localScale,
            out float globalDuration,
            out float globalScale)
        {
            if (TryGetReactionHitStop(attackData.ResolveReactionData(), out duration, out localScale))
            {
                ResolvePlayerAttackGlobalPulse(
                    attackData,
                    duration,
                    localScale,
                    0.02f,
                    out globalDuration,
                    out globalScale);
                return;
            }

            switch (attackData.reactionType)
            {
                case AttackReactionType.Heavy:
                case AttackReactionType.KnockBack:
                case AttackReactionType.Airborne:
                case AttackReactionType.Knockdown:
                case AttackReactionType.Stun:
                case AttackReactionType.Grab:
                    duration = 0.09f;
                    localScale = 0.015f;
                    globalDuration = 0.04f;
                    globalScale = 0.03f;
                    break;

                case AttackReactionType.Light:
                    duration = 0.04f;
                    localScale = 0.08f;
                    globalDuration = 0.015f;
                    globalScale = 0.12f;
                    break;

                case AttackReactionType.Hit:
                    duration = 0.06f;
                    localScale = 0.05f;
                    globalDuration = 0.02f;
                    globalScale = 0.08f;
                    break;

                default:
                    duration = 0f;
                    localScale = 1f;
                    globalDuration = 0f;
                    globalScale = 1f;
                    break;
            }
        }

        private static Vector3 ResolveHitDirection(GameActor attacker, GameActor victim)
        {
            if (attacker != null && victim != null)
            {
                Vector3 direction = victim.transform.position - attacker.transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.0001f)
                    return direction.normalized;
            }

            if (attacker != null)
                return attacker.transform.forward;

            return Vector3.forward;
        }
    }
}
