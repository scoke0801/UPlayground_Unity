using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Ability.Core;
using UPlayGround.Ability.UPlayGround;
using UPlayGround.AI.BehaviorTree;
using UPlayGround.Animation;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Contracts.Ability;
using UPlayGround.Data;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;
using UPlayGround.Gameplay.Ability;
using UPlayGround.Manager;
using UPlayGround.State;

namespace UPlayGround
{
    // 일반 스킬 다음에는 기본 연계를 한 번 시도한다.
    public struct CompanionAttackRhythm
    {
        private bool _afterSkill;
        private bool _missed;

        public bool PreferSkill(int step, bool hasCombo)
            => step == 0 && (!_afterSkill || !hasCombo);

        public float ApproachRange(float reach, float stopDistance)
            => _missed && reach > stopDistance ? Mathf.Max(stopDistance, reach - stopDistance) : reach;

        public void Complete(AttackKind kind, bool hit)
        {
            _afterSkill = kind == AttackKind.SkillAttack;
            _missed = !hit;
        }
    }

    public sealed partial class CompanionActor : ICombatResolvable
    {
        private readonly Collider[] _nearby = new Collider[48];
        private Dictionary<CharacterActorType, CompanionActor> _party;

        private MonsterActor _target;
        private readonly List<MonsterActor> _candidates = new(16);
        private int _candidateFrame = -1;
        private readonly List<(MonsterActor enemy, float until)> _attackers = new(8);
        private MonsterActor _guardTarget;
        private ResidualPlayerCombat _combat;
        private CompanionMotionWarp _attackWarp;
        private PlayerCombatAbilityDataView _view;
        private bool _usesShots;
        internal Transform TechniqueTarget => _target != null ? _target.transform : null;
        internal AttackData TechniqueAttack => _attacking ? _combat.CurrentAttackData : null;
        internal AttackData CopyTechniquePhase(int index) =>
            _attacking ? _combat.CreateCompanionShot(index) : null;

        private float _releaseAt;
        private int _releaseIndex = -1;

        private bool BeginDraw()
        {
            var charge = _view.drawSettings;
            if (charge?.stance == null || _view.releaseAttacks.Count == 0 ||
                charge.consumeShield || charge.consumeFervor || (charge.consumeCells && !(Techniques?.Cells > 0))) return false;
            if (!Animator.TryResolveAbilityMotion(_view.chargeMotionKey, out var pose)) return false;
            int stage = charge.consumeCells ? Techniques.Cells : charge.stageThresholds.Count;
            _releaseIndex = Mathf.Clamp(stage, 0, _view.releaseAttacks.Count - 1);
            float duration = charge.readySeconds - Techniques.StartDraw(charge.readySeconds, out _);
            if (charge.consumeCells)
                duration = (Techniques.StartChant() ? charge.swiftCellSeconds : charge.cellSeconds) * stage;
            if (Techniques.UsesRotation && !Techniques.BeginRotation(_view.stanceAttack))
            {
                _releaseIndex = -1;
                return false;
            }
            _releaseAt = ActorTime + duration;
            _attacking = true;
            _step = 0;
            if (Animator.PlayMotion(pose, _view.chargeMotionKey, _settings.blend) != null) return true;
            Techniques?.EndRotation();
            _releaseIndex = -1;
            _attacking = false;
            return false;
        }

        private void ReleaseDraw()
        {
            bool spinning = Techniques?.Rotating == true;
            if (_releaseIndex < 0 || (ActorTime < _releaseAt && !(spinning && Techniques.Breath < 0.25f))) return;
            int index = spinning ? Techniques.EndRotation(true) - 1 : _releaseIndex;
            _releaseIndex = -1;
            _attacking = false;
            Animator.BreakAllInfiniteLoops();
            if (spinning && _target != null && _target.IsCombatAvailable && TryEquippedSkill()) return;
            if (_target != null && _target.IsCombatAvailable &&
                TryAttack(_view.chargeStageAbilities[index], AttackKind.ChargeAttack))
            {
                if (_view.drawSettings.consumeCells) Techniques?.Pour(index);
                return;
            }
            _nextAttack = Time.time + _settings.rest;
        }

        private bool IsFiring => _usesShots && _attacking;
        internal Data.Projectile.ProjectileDefinitionSO GetShotDefinition(int index) =>
            _combat.GetShotDefinition(index);
        private float ApproachReach => _usesShots
            ? Mathf.Max(_settings.reach, _settings.projectileReach)
            : _rhythm.ApproachRange(_settings.reach, _settings.stopDistance);

        private bool CanLaunch => _attacking && (_usesShots || Techniques != null);
        internal Transform ShotTarget => CanLaunch && _target != null && _target.CanTakeDamage()
            && CombatRelationUtility.CanTarget(this, _target) ? _target.transform : null;

        /// <summary>발사 시점의 동료 피해 배율과 히트 페이즈를 투사체에 복사한다.</summary>
        public AttackData CreateProjectileAttackData(int phase) =>
            CanLaunch ? _combat.CreateCompanionShot(phase) : null;
        private AbilityExecutionHandle _handle;
        private bool _attacking, _hasOrder, _drawn;
        private Vector3 _order;
        private Vector3? _chaseOffset;
        private int _step, _slot, _enemyMask;
        private CompanionAttackRhythm _rhythm;
        private MonsterActor _comboTarget;
        private CompanionFootwork _footwork;
        private AttackKind _activeKind;
        private float _windupTravel;
        private bool _returning;
        private static readonly ComboInputToken[] HeavyInput = { ComboInputToken.HeavyAttack };
        private float _nextAttack, _evadingUntil, _nextDodge;
        private float _reengageUntil;
        private MonsterActor _linkTarget;
        private ulong _linkSequence;
        private GameplayAbilitySO _linkAbility;
        private AbilityAttackInfo _linkInfo;
        private MotionSetAsset _linkMotion;
        private float _linkTime, _dashTime, _dashDuration, _releaseTime;
        private Vector3 _shotPosition;
        private bool _shotReleased;
        private ParticleSystem _linkTrail;
        private IParticleEffectService _linkPool;
        private bool _linkStriking, _linkHit;
        public bool Linking => !ReferenceEquals(_linkTarget, null);

        // 전용 세트에서 현재 무기의 첫 타격과 같은 모션을 사용하는 단발 연계를 찾는다.
        private bool ResolveLink()
        {
            if (_linkMotion != null) return true;
            if (!_settings.breakLinkSet || !EnsureAttackView() || _view.liteComboAttackList.Count == 0) return false;
            var key = _view.liteComboAttackList[0].motionKey;
            foreach (var ability in _settings.breakLinkSet.additionalAbilities)
            {
                if (!ability || ability.variants.Count != 1 ||
                    !UPlayGroundAbilityPayloadResolver.TryResolveAttackInfo(ability.variants[0], out var info) ||
                    !info.motionKey.Equals(key) || info.baseInfo?.HasHitPhases != true ||
                    !ActorAbilityMotionResolver.TryResolve(this, info, out var motion)) continue;
                _linkAbility = ability;
                _linkInfo = info;
                _linkMotion = motion;
                _releaseTime = LinkReleaseTime(motion);
                return true;
            }
            return false;
        }

        /// <summary>근접 충돌 없이 직접 사격하는 모션의 첫 발사 시점을 읽는다.</summary>
        public static float LinkReleaseTime(MotionSetAsset motion)
        {
            if (!IsShotMotion(motion)) return -1f;
            float first = float.PositiveInfinity;
            foreach (var part in motion.motionSet.motions)
            {
                if (part?.events == null) continue;
                foreach (var evt in part.events)
                    if (evt is Data.Event.SpawnProjectileEvent shot && shot.IsCompanionShot)
                        first = Mathf.Min(first, shot.globalStartTimeOffset + shot.startTime);
            }
            return first;
        }

        // 직선 통로의 장애물과 발판을 모두 확인한다. 공중을 가로질러 절벽을 건너지 않는다.
        private bool LinkPath(Vector3 from, Vector3 to)
        {
            if (!CompanionTrail.ClearPath(from, to, _settings)) return false;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / _settings.bodyRadius));
            Vector3 last = from;
            for (int i = 1; i <= steps; i++)
            {
                if (!TryGround(Vector3.Lerp(from, to, (float)i / steps), out var ground) ||
                    Mathf.Abs(ground.y - last.y) > _settings.stopDistance) return false;
                last = ground;
            }
            return Mathf.Abs(last.y - to.y) <= _settings.stopDistance;
        }

        /// <summary>평소 공격 대기, 회피, 재사용 시간과 무관하게 호출 가능한지 확인한다.</summary>
        public bool CanCallLink(MonsterActor enemy)
        {
            if (Linking || !_placed || _down || !CanTakeDamage() || !_leader.IsAlive() || IsHoldingForLeader
                || _leader.CharacterType == CharacterType || RescueTarget != null || !enemy ||
                !enemy.BreakGauge || !enemy.BreakGauge.CanCallCompanion || !enemy.CanTakeDamage()
                || !CombatRelationUtility.CanTarget(this, enemy)) return false;
            Vector3 point = enemy.transform.position;
            return (point - transform.position).sqrMagnitude <= _settings.linkRange * _settings.linkRange
                && ResolveLink() && (_releaseTime >= 0f
                    ? CompanionTrail.ClearPath(transform.position, point, _settings)
                    : LinkPath(transform.position, point));
        }

        /// <summary>표시한 노출과 동료가 여전히 유효한 경우에만 일반 행동을 인계받는다.</summary>
        public bool TryCallLink(MonsterActor enemy, ulong sequence)
        {
            if (!CanCallLink(enemy) || !enemy.BreakGauge.TryBeginLink(sequence, _settings.linkPauseSeconds))
                return false;
            _linkTarget = enemy;
            _linkSequence = sequence;
            float next = _nextAttack;
            if (_attacking) StopAttack();
            _nextAttack = next;
            ResetAttackChain();
            ResetFollow();
            _evadingUntil = _riseUntil = 0f;
            _returning = _hasOrder = false;
            _target = enemy;
            if (!_drawn) _equipment?.ForceSyncMainWeaponState(true);
            _drawn = true;
            _sheatheAt = Time.time + _settings.sheatheDelay;
            Animator.FlushRootMotion();
            _linkTime = _dashTime = 0f;
            _linkStriking = _linkHit = _shotReleased = false;
            Services.TryGet<IParticleEffectService>(out _linkPool);
            var flat = Vector3.ProjectOnPlane(enemy.transform.position - transform.position, Vector3.up);
            _dashDuration = _releaseTime >= 0f ? 0f : _settings.LinkDashDuration(flat.magnitude);
            if (_dashDuration > 0f)
            {
                transform.rotation = Quaternion.LookRotation(flat);
                var key = Animator.HasMotion(MotionTags.Dash_F) ? MotionTags.Dash_F :
                    Animator.HasMotion(MotionTags.Dash) ? MotionTags.Dash : MotionTags.Run;
                Animator.PlayMotion(key, _settings.blend);
                _linkTrail = PlayLinkFx(_settings.linkDashFx, transform.position + Vector3.up, true);
            }
            TickLink(0f);
            return true;
        }

        private void TickLink(float delta)
        {
            var enemy = _linkTarget;
            if (!enemy || !enemy.isActiveAndEnabled || !enemy.IsAlive() || !enemy.BreakGauge
                || !enemy.BreakGauge.IsExposed || enemy.BreakGauge.ExposureSequence != _linkSequence
                || !CanTakeDamage() || !_leader.IsAlive() || _leader.CharacterType == CharacterType
                || RescueTarget != null || IsHoldingForLeader)
            {
                EndLink();
                return;
            }

            Vector3 point = enemy.transform.position;
            Vector3 flat = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            if (flat.sqrMagnitude > .0001f) transform.rotation = Quaternion.LookRotation(flat);
            if (!_linkHit && _releaseTime < 0f && flat.magnitude > _settings.linkReach)
            {
                Vector3 goal = point - flat.normalized * _settings.linkReach;
                float remaining = Mathf.Max(0f, _dashDuration - _dashTime);
                _dashTime += delta;
                // 남은 변위에 가감속을 적용해 표적이 움직여도 끝점이 이어진다.
                float progress = remaining > 0f
                    ? Mathf.InverseLerp(Mathf.SmoothStep(0, 1, 1 - remaining / _dashDuration), 1,
                        Mathf.SmoothStep(0, 1, _dashTime / _dashDuration))
                    : 1f;
                var step = Vector3.MoveTowards(transform.position, Vector3.Lerp(transform.position, goal, progress),
                    _settings.linkSpeed * 1.5f * delta);
                if (!TryGround(step, out var floor) || !LinkPath(transform.position, floor))
                {
                    EndLink();
                    return;
                }
                transform.position = floor;
                if (_linkTrail) _linkTrail.transform.position = floor + Vector3.up;
                if ((step - goal).sqrMagnitude > .0001f) return;
            }
            if (!_linkStriking)
            {
                StopLinkTrail(false);
                _linkStriking = true;
                Animator.PlayMotion(_linkMotion, _linkInfo.motionKey, _settings.blend);
                return;
            }
            _linkTime += delta;
            if (_linkHit)
            {
                if (_linkTime >= _settings.linkRecovery) EndLink();
                return;
            }

            if (_releaseTime >= 0f)
            {
                if (_linkTime < _releaseTime) return;
                if (!_shotReleased)
                {
                    _shotReleased = true;
                    _shotPosition = transform.position + Vector3.up;
                    PlayLinkFx(_settings.linkLaunchFx, _shotPosition);
                    _linkTrail = PlayLinkFx(_settings.linkShotFx, _shotPosition, true);
                    return;
                }
                // 일반 투사체 판정은 열지 않는다. 탄두와 확정 타격이 같은 위치에서 끝난다.
                var aim = point + Vector3.up;
                _shotPosition = Vector3.MoveTowards(_shotPosition, aim, _settings.linkShotSpeed * delta);
                if (_linkTrail) _linkTrail.transform.position = _shotPosition;
                if (_shotPosition != aim) return;
            }
            else if (_linkTime < _settings.linkStrikeDelay) return;

            // 일시 무적이 풀릴 때까지 기다리되 노출 정지 한도를 연장하지 않는다.
            if (!enemy.CanTakeDamage()) return;
            _linkTime = 0f;
            StopLinkTrail(false);
            StrikeLink();
        }

        private ParticleSystem PlayLinkFx(GameObject prefab, Vector3 at, bool moving = false)
        {
            if (!prefab || _linkPool == null) return null;
            var fx = _linkPool.RentParticles(prefab, _settings.linkFxCapacity);
            if (!fx) return null;
            fx.transform.SetPositionAndRotation(at, transform.rotation);
            fx.Play(true);
            if (!moving) _linkPool.ReturnAfterPlayback(fx);
            return fx;
        }

        private void StopLinkTrail(bool clear)
        {
            if (_linkTrail) _linkPool.ReturnParticles(_linkTrail, clear);
            _linkTrail = null;
        }

        // 일반 충돌과 발사체를 중복 생성하지 않고 선택한 대상에만 적중시킨다.
        private void StrikeLink()
        {
            _linkHit = true;
            var enemy = _linkTarget;
            var data = PlayerAttackController.CreateFromAbility(_linkInfo, AttackKind.SkillAttack, 0, this);
            data.attacker = this;
            data.abilityId = _linkAbility.abilityId;
            data.hitTarget = enemy.gameObject;
            data.hitPoint = enemy.transform.position + Vector3.up;
            data.attackDirection = transform.forward;
            PlayLinkFx(_settings.linkImpactFx, data.hitPoint);
            enemy.SetExternalHitReactionSuppressed(true);
            try { enemy.ReceiveHit(HitRequest.FromCompanionLink(data)); }
            finally { if (enemy) enemy.SetExternalHitReactionSuppressed(false); }
        }

        private void EndLink()
        {
            if (!Linking) return;
            StopLinkTrail(true);
            _linkPool = null;
            if (_linkTarget && _linkTarget.BreakGauge) _linkTarget.BreakGauge.EndLink(_linkSequence);
            _linkTarget = null;
            _target = null;
            ResetFollow();
            if (isActiveAndEnabled && IsAlive()) StandBy();
        }

        private void OnDisable() => EndLink();

        public Transform RescueTarget { get; private set; }
        private float _maximum, _riseUntil;
        private bool _down;
        public event System.Action HealthChanged;

        private bool Rescue()
        {
            RescueTarget = null;
            if (!_leader.IsAlive()) RescueTarget = _leader.transform;
            else
            {
                float best = _settings.radius * _settings.radius;
                foreach (var ally in _party.Values)
                {
                    if (ally == this || ally.IsAlive() || !ally.isActiveAndEnabled) continue;
                    float distance = (ally.transform.position - transform.position).sqrMagnitude;
                    if (distance >= best) continue;
                    best = distance;
                    RescueTarget = ally.transform;
                }
            }
            if (RescueTarget == null) return false;
            _chaseOffset = null;
            _guardTarget = null;
            _returning = false;
            _hasOrder = true;
            _order = RescueTarget.position;
            if ((_order - transform.position).sqrMagnitude <= _settings.rescueRange * _settings.rescueRange)
                _order = transform.position;
            return true;
        }

        private void ShowDown(bool down)
        {
            if (down == _down) return;
            ResetAttackChain();
            _down = down;
            _guardTarget = null;
            _running = true;
            RescueTarget = null;
            _hasOrder = false;
            var key = down ? Data.Actor.Animation.MotionTags.Knockdown : Data.Actor.Animation.MotionTags.Knockdown_Getup;
            if (Animator.HasMotion(key, true))
            {
                var state = Animator.PlayMotion(key, _settings.blend);
                if (!down && state != null) _riseUntil = Time.time + state.Length;
            }
        }
        private float _sheatheAt;
        public bool CanLinkWith(PlayerActor leader) => _leader == leader && CanTakeDamage() && !_down;
        public float LinkBonus => _settings.linkBonus;
        public float ThreatScale => _settings.threatScale;

        private void PrepareHealth()
        {
            AbilitySystem.InitializeDefaultAttributes();
            var saved = _leader.GetAbilitySystemForCharacter(CharacterType);
            if (saved != null) Abilities.RestoreAbilitySystemStateForCharacter(saved);
            var stats = Data.Party.CharacterEffectiveStatCalculator.Calculate(CharacterType);
            if (stats != null) AbilitySystem.SetAttributeBases(stats);
            _maximum = _leader.GetMaxHealthForCharacter(CharacterType);
            SetHealth(_leader.GetHealthForCharacter(CharacterType));
            gameObject.layer = LayerMask.NameToLayer("Player");
            var body = gameObject.AddComponent<CapsuleCollider>();
            body.isTrigger = true;
            body.center = Vector3.up * 0.9f;
            body.height = 1.8f;
            body.radius = _settings.bodyRadius;
            gameObject.AddComponent<CompanionCameraVisibility>().Bind(body);
        }

        /// <summary>대기 중 레벨이나 트리가 바뀌면 교대용 GAS 스냅샷도 새 최대치로 갱신한다.</summary>
        public void RefreshGrowthStats()
        {
            if (!_leader || _leader.CharacterType == CharacterType || AbilitySystem == null) return;
            float hp = _leader.GetHealthForCharacter(CharacterType);
            var stats = Data.Party.CharacterEffectiveStatCalculator.Calculate(CharacterType);
            if (stats == null) return;
            foreach (var pair in stats)
                if (pair.Key == Data.Party.GrowthAttributeCatalog.Health ||
                    pair.Key == Data.Party.GrowthAttributeCatalog.AttackPower ||
                    pair.Key == Data.Party.GrowthAttributeCatalog.Critical ||
                    pair.Key == Data.Party.GrowthAttributeCatalog.Defense ||
                    pair.Key == Data.Party.GrowthAttributeCatalog.Stamina)
                    AbilitySystem.Attributes.SetBase(pair.Key, pair.Value);
            _maximum = stats[Data.Party.GrowthAttributeCatalog.Health];
            SetHealth(hp);
        }

        private void SetHealth(float hp)
        {
            hp = Mathf.Clamp(hp, 0, _maximum);
            AbilitySystem.Attributes.SetBase(Data.Stat.Attributes.Vital.Health, hp);
            _leader.SetCompanionHealth(CharacterType, hp);
            HealthChanged?.Invoke();
        }

        public bool IsAlive() => _leader != null && GetCurrentHealth() > 0;
        public bool CanTakeDamage() => isActiveAndEnabled && IsAlive() && !IsCombatExcluded;
        public float GetCurrentHealth() => _leader.GetHealthForCharacter(CharacterType);
        public float GetHealthPercent() => GetCurrentHealth() / Mathf.Max(1, _maximum);
        public void ApplyHealingEffect(float amount)
        {
            if (IsAlive() && amount > 0) SetHealth(GetCurrentHealth() + amount);
        }
        public Transform GetTransform() => transform;
        public void LockOn() { }
        public void UnLockOn() { }
        // 연출 중에는 회피할 수 없으므로 맞지 않는다. 합동 궁극기 참여 판정이 쓰는 CanTakeDamage에는 넣지 않는다.
        public bool CanResolveHit(in HitRequest request) => CanTakeDamage() && !IsHoldingForLeader && Techniques?.WheelSafe != true;
        public CombatResult ReceiveHit(in HitRequest request) => CombatResolutionPipeline.Execute(this, request);
        public CombatResult ResolveHit(in HitRequest request)
        {
            var hit = HitContext.Create(request, this);
            if (_attacking && Techniques?.CanCatch(hit) == true)
                return CombatResult.Build(hit, new DefenseResult(DefenseOutcome.PerfectGuard, false),
                    default, ReactionDecision.None, ResourceChangeSet.Empty);
            var damage = DamageResolver.ResolvePlayerDamage(this, hit);
            var defense = DefenseResult.None;
            if (hit.DefenseType != AttackDefenseType.Unblockable && Techniques is { WardCapacity: > 0f } shield)
            {
                defense = defense.WithWard(damage.FinalDamage, shield.WardCapacity);
                if (!defense.ShouldApplyDamage)
                    return CombatResult.Build(hit, defense, default, ReactionDecision.None, ResourceChangeSet.Empty);
                if (damage.FinalDamage > 0)
                    damage = DamageResolver.ResolvePlayerDamage(this, hit,
                        damageScale: 1f - defense.WardAbsorbed / damage.FinalDamage);
            }
            return CombatResult.Build(hit, defense, damage, ReactionDecision.None, ResourceChangeSet.Empty);
        }
        public CombatResult ApplyResolvedHit(in HitRequest request, in CombatResult resolved)
        {
            if (Techniques?.TryRepel(resolved.Hit) == true)
                return CombatResult.Build(resolved.Hit, new DefenseResult(DefenseOutcome.Invincible, false),
                    default, ReactionDecision.None, ResourceChangeSet.Empty);
            if (resolved.DefenseOutcome == DefenseOutcome.PerfectGuard && resolved.Attacker is MonsterActor foe)
            {
                Techniques.Catch(foe);
                _target = foe;
                return resolved;
            }
            Techniques?.ConsumeWard(resolved.Defense.WardAbsorbed);
            if (resolved.DefenseOutcome == DefenseOutcome.Ward) return resolved;
            var traits = Svc.Party?.GetGrowthCombat(CharacterType);
            float before = GetHealthPercent();
            float damage = resolved.FinalDamage * (traits?.Taken(Time.time) ?? 1f);
            SetHealth(GetCurrentHealth() - (Techniques?.TakeDamage(damage, false, resolved.Hit.DefenseType) ?? damage));
            traits?.Hurt(before, GetHealthPercent(), Time.time);
            if (!IsAlive())
            {
                Techniques?.Clear();
                _attackers.Clear();
                EndLink();
                StopAttack();
            }
            else if (resolved.FinalDamage > 0f && resolved.Hit.Attacker is MonsterActor attacker)
            {
                for (int i = _attackers.Count - 1; i >= 0; i--)
                    if (_attackers[i].enemy == attacker || _attackers[i].until <= Time.time)
                        _attackers.RemoveAt(i);
                _attackers.Add((attacker, Time.time + _settings.retaliationSeconds));
            }
            return resolved;
        }

        public void StoreForSwap()
        {
            if (_leader == null || _leader.CharacterType == CharacterType) return;
            AbilitySystem.Attributes.SetBase(Data.Stat.Attributes.Vital.Health, GetCurrentHealth());
            // 대기 중 충전과 합동 소모는 리더가 보관한 게이지가 정본이다.
            AbilitySystem.Attributes.SetBase(Data.Stat.Attributes.Resource.UltimateEnergy,
                _leader.GetSkillGaugeForCharacter(CharacterType));
            _leader.RestoreCharacterAbilitySystem(CharacterType, Abilities.CaptureAbilitySystemStateForCharacter());
        }

        private void PrepareCombat(GameObject view)
        {
            _enemyMask = LayerMask.GetMask("Enemy");
            _combat = gameObject.AddComponent<ResidualPlayerCombat>();
            _attackWarp = gameObject.AddComponent<CompanionMotionWarp>();
            _attackWarp.Initialize();
            foreach (var executor in view.GetComponentsInChildren<MotionEventExecutor>(true))
            {
                executor.SetTargetObject(gameObject);
                // 동료도 타격 방향이 보이도록 독립 재생되는 무기 주효과만 허용한다.
                // 합동 공격은 자체 연출을 쓰며 전역 시간·카메라·입력 이벤트는 공유하지 않는다.
                executor.EventFilter = evt => !Linking && (evt is Data.Event.BeginCollisionEvent
                    or Data.Event.BeginParticleEvent { replacesWeaponTrail: true, attachToTarget: false,
                        destroyOnFinish: false, poolCapacity: > 0, preparedWindup: null }
                    or Data.Event.DisableCollisionEvent or Data.Event.WeaponGripOffsetEvent
                    or Data.Event.MotionEvent_MotionWarp or Data.Event.WeaponTechniqueEvent
                    or Data.Event.AttackExcursionEvent { DirectApproach: true }
                    || evt is Data.Event.SpawnProjectileEvent shot && shot.IsCompanionShot);
            }
            if (_settings.behaviorTree is BehaviorTreeAsset asset)
                gameObject.AddComponent<BehaviorTreeRunner>().SetTreeAsset(asset);
        }

        /// <summary>동료들이 현재 맡은 상대를 확인할 수 있도록 파티를 연결한다.</summary>
        public void SetParty(Dictionary<CharacterActorType, CompanionActor> party) => _party = party;

        internal bool Decide(CompanionAction action)
        {
            if (_evadingUntil > 0f)
                CompanionFootwork.FinishDodge(Time.time, transform.position, ref _evadingUntil, ref _order);
            // 처형·궁극기는 플레이어의 것이다. BT가 따로 돌아도 새 공격·이동을 시작하지 않는다.
            if (Linking || IsHoldingForLeader) return action == CompanionAction.Hold;
            switch (action)
            {
                case CompanionAction.Hold:
                    return !IsAlive() || Time.time < _riseUntil || _attacking || Time.time < _evadingUntil
                        || (_settings.prioritizeAreaEvade && TryEvadeArea());
                case CompanionAction.Rescue:
                    return Rescue();
                case CompanionAction.Return:
                    if (_returning) return FollowLeader();
                    _returning = false;
                    if ((_leader.IsInCombat || _target != null || _guardTarget != null) &&
                        (_leader.transform.position - transform.position).sqrMagnitude
                        < _settings.radius * _settings.radius) return false;
                    return FollowLeader();
                case CompanionAction.Dodge:
                    if (!_settings.prioritizeAreaEvade && TryEvadeArea()) return true;
                    _chaseOffset = null;
                    if (Time.time < _nextDodge || !TryFindIncomingAttack(out var source)) return false;
                    _nextDodge = Time.time + _settings.rest;
                    if (Random.value >= _settings.dodgeChance) return false;
                    _passageSide = 0;
                    _footwork = default;
                    if (TryReadyReversal(source)) return true;
                    _order = transform.position + (transform.position - source.transform.position).normalized
                        * _settings.dodgeDistance;
                    _evadingUntil = Time.time + _settings.dodgeDistance / Mathf.Max(0.01f, _settings.runSpeed);
                    _hasOrder = true;
                    return true;
                case CompanionAction.Attack:
                    _target = SelectEnemy();
                    if (_target != null) _guardTarget = _target;
                    if (_target == null) return false;
                    Engage();
                    return true;
                case CompanionAction.Follow:
                    return FollowLeader();
                default:
                    return false;
            }
        }

        private EnemyCombat _areaSource;
        private float _areaStarted;
        private bool _escapingArea;

        private bool TryEvadeArea()
        {
            _escapingArea = false;
            var origin = transform.position;
            if (!Services.TryGet<IActorQueryService>(out var query) ||
                query.AllActors is not IReadOnlyList<IWorldActor> actors) return false;
            EnemyAttackThreat nearest = default;
            float started = 0;
            for (int i = 0; i < actors.Count; i++)
            {
                if (actors[i] is not MonsterActor enemy || enemy == null || !enemy.isActiveAndEnabled ||
                    enemy.Combat == null || !enemy.Combat.TryReadAreaWarning(origin, _settings.bodyRadius,
                        out var threat, out float start) || !CombatRelationUtility.CanTarget(this, enemy) ||
                    !CompanionSteering.CanReactToArea(Time.time - start, threat.TimeToHit, _settings) ||
                    (nearest.Source != null && threat.TimeToHit >= nearest.TimeToHit)) continue;
                nearest = threat;
                started = start;
            }
            if (nearest.Source == null || (_areaSource == nearest.Combat && _areaStarted == started)) return false;
            _areaSource = nearest.Combat;
            _areaStarted = started;
            if (Random.value >= _settings.areaEvadeChance) return false;

            Vector3 radial = Vector3.ProjectOnPlane(origin - nearest.Position, Vector3.up);
            Vector3 outward = radial.sqrMagnitude > 0f ? radial.normalized : -transform.forward;
            float distance = nearest.Radius + _settings.stopDistance + _settings.restartMargin;
            Vector3 center = origin - radial;
            float available = nearest.TimeToHit * _settings.runSpeed;
            bool shortDodge = distance - radial.magnitude - _settings.stopDistance > available;
            for (int i = shortDodge ? 5 : 0; i < 10; i++)
            {
                // 탈출 경로가 막히거나 시간이 짧으면 기존 후방 회피 거리 안에서 최대한 벗어난다.
                int side = i % 5;
                float turn = ((side + 1) / 2) * (side % 2 == 0 ? -1 : 1) * _settings.approachAngle;
                Vector3 direction = Quaternion.AngleAxis(turn, Vector3.up) * outward;
                Vector3 goal = i < 5 ? center + direction * distance
                    : origin + direction * (Mathf.Min(available, _settings.dodgeDistance) + _settings.stopDistance);
                if (Vector3.Dot(goal - origin, outward) <= 0f) continue;
                if (!TryGround(goal, out var landing) || !CompanionTrail.ClearPath(origin, landing, _settings)
                    || !HasRoom(origin, landing - origin, _settings.shoulderRoom)) continue;
                ResetAttackChain();
                RescueTarget = null;
                _returning = false;
                _order = landing;
                _hasOrder = true;
                _escapingArea = i < 5;
                _evadingUntil = Time.time + nearest.TimeToHit;
                return true;
            }
            return false;
        }

        private bool FollowLeader()
        {
            if (_returning || _drawn || _comboTarget != null)
                _returning = CompanionSteering.NeedsCombatReturn(_settings,
                        (_leader.transform.position - transform.position).sqrMagnitude, _returning, true);
            ResetAttackChain();
            _hasOrder = _returning;
            if (_returning) _order = _leader.transform.position;
            _target = null;
            // 추격을 포기해도 방금 교전한 적이 근처에 있는 동안은 시선을 둔다.
            if (_guardTarget != null && (!_guardTarget.IsCombatAvailable || _guardTarget.Detection == null
                || !_guardTarget.Detection.HasTarget || !CombatRelationUtility.CanTarget(this, _guardTarget)
                || (_guardTarget.transform.position - _leader.transform.position).sqrMagnitude > _settings.radius * _settings.radius
                || (_leader.transform.position - transform.position).sqrMagnitude >= _settings.radius * _settings.radius))
                _guardTarget = null;
            if (_drawn && (Time.time < _sheatheAt || _guardTarget != null)) return true;
            if (_drawn) _equipment?.ForceSyncMainWeaponState(false);
            _drawn = false;
            return true;
        }

        private bool CanContinueExchange(MonsterActor enemy)
        {
            if (enemy == null || enemy != _comboTarget) return false;
            var leader = _leader.transform.position;
            var ally = transform.position;
            var target = enemy.transform.position;
            return CompanionSteering.CanContinueExchange(_settings, (leader - ally).sqrMagnitude,
                (leader - target).sqrMagnitude, (ally - target).sqrMagnitude, Time.time < _reengageUntil);
        }

        private void GatherEnemies()
        {
            if (_candidateFrame == Time.frameCount) return;
            _candidateFrame = Time.frameCount;
            _candidates.Clear();
            var center = _leader.transform.position;
            int count = Physics.OverlapSphereNonAlloc(center, _settings.radius, _nearby, _enemyMask,
                QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor enemy ||
                    enemy == null || !enemy.CanTakeDamage() || enemy.Detection == null ||
                    !CombatRelationUtility.CanTarget(this, enemy) ||
                    (enemy.transform.position - center).sqrMagnitude > _settings.radius * _settings.radius) continue;
                if (!_candidates.Contains(enemy)) _candidates.Add(enemy);
            }
        }

        private bool TryFindIncomingAttack(out MonsterActor source)
        {
            GatherEnemies();
            source = null;
            float earliest = float.PositiveInfinity;
            foreach (var enemy in _candidates)
            {
                if (enemy.Combat == null || enemy.Combat.UsesCircularWarning ||
                    !enemy.Combat.TryGetSwapEvadeThreat(transform.position, _settings.warning, 0,
                        _settings.stopDistance, out var threat) || threat.TimeToHit >= earliest) continue;
                earliest = threat.TimeToHit;
                source = enemy;
            }
            return source != null;
        }

        private MonsterActor SelectEnemy()
        {
            GatherEnemies();
            var center = _leader.transform.position;
            MonsterActor best = null;
            float highest = float.NegativeInfinity;
            int fighting = 0;
            foreach (var enemy in _candidates)
                if (enemy.Detection.HasTarget) fighting++;

            foreach (var enemy in _candidates)
            {

                if (!enemy.Detection.HasTarget) continue;
                // 자율 교전 중에는 리더 이동으로 콤보를 바꾸지 않는다.
                if (CanContinueExchange(enemy)) return enemy;
                float distanceSq = (enemy.transform.position - transform.position).sqrMagnitude;
                if (!CompanionSteering.CanEngage(_settings, (enemy.transform.position - center).sqrMagnitude,
                        distanceSq, enemy == _target)) continue;
                int engaged = 0;
                foreach (var member in _party.Values)
                    if (member != null && member != this && member.IsCombatAvailable && member._target == enemy)
                        engaged++;
                float remaining = 0f;
                foreach (var hit in _attackers)
                    if (hit.enemy == enemy) remaining = hit.until - Time.time;
                float score = ScoreEnemy(_settings, Mathf.Sqrt(distanceSq), enemy == _target,
                    enemy.Detection.CurrentTarget == _leader.transform, remaining, fighting, engaged);
                if (score <= highest) continue;
                highest = score;
                best = enemy;
            }
            return best;
        }

        /// <summary>피격 직후 반격 의지는 시간이 지나면서 줄고, 교전 중인 상대에는 유지 가점을 준다.</summary>
        public static float ScoreEnemy(PartyConfigSO.CompanionSettings settings, float distance,
            bool current, bool threatensLeader, float remaining, int fighting, int engaged)
        {
            float retaliation = settings.retaliationSeconds > 0f
                ? Mathf.Clamp01(remaining / settings.retaliationSeconds) * settings.retaliationBonus : 0f;
            return -distance + retaliation + (current ? settings.targetRetention : 0f)
                + (threatensLeader ? settings.focusBonus : 0f)
                - EnemyAggroPolicy.CrowdCost(fighting, settings.spreadFrom, engaged, settings.spreadPenalty);
        }

        private bool IsCrowded(Vector3 point)
        {
            float gap = _settings.meleeSpacing * _settings.meleeSpacing;
            if (CompanionSteering.InApproach(_leader.transform.position, _target.transform.position, point,
                    _settings.meleeSpacing)) return true;
            foreach (var ally in _party.Values)
            {
                if (ally == this || !ally.isActiveAndEnabled || !ally.IsAlive()) continue;
                // 먼저 공격한 동료가 자리를 지킨다. 동시 접근 시 한 사람만 양보한다.
                if (!ally._attacking && (int)ally.CharacterType > (int)CharacterType) continue;
                if ((ally.transform.position - point).sqrMagnitude < gap) return true;
            }
            return false;
        }

        private void AdjustAttackPosition(int index, float delta)
        {
            Vector3 origin = transform.position;
            // 구간 밖의 루트 이동을 다음 워프에 합산하지 않는다.
            Animator.ConsumePendingRootMotion(out var root, out _);
            // 어깨 너머로 상대를 넘기는 동안 조작 캐릭터와 같은 대상으로 몸을 돌린다.
            // 착지 후에도 정면과 거리 판정은 찍기 시점에 다시 확인한다.
            if (Techniques?.UsesRotation == true)
            {
                Vector3 speed = Techniques.SpinVelocity;
                if (Techniques.Rotating || Techniques.BladeMotion(out speed))
                {
                    Vector3 offset = speed * delta;
                    if (_steering.TryStep(origin, offset, offset.magnitude, index, false, _settings, out var bladePoint)
                        && HasRoom(origin, bladePoint - origin, _settings.shoulderRoom)) transform.position = bladePoint;
                    return;
                }
            }
            var captured = Techniques?.ReversalTarget;
            if (captured != null)
            {
                var facing = Vector3.ProjectOnPlane(captured.position - origin, Vector3.up);
                if (facing.sqrMagnitude > Mathf.Epsilon)
                    transform.rotation = Quaternion.LookRotation(facing, Vector3.up);
            }
            if (Techniques != null && (Techniques.TurnVelocity(delta, out var velocity) || Techniques.WheelMotion))
            {
                var travel = (Techniques.WheelMotion ? Techniques.WheelVelocity : velocity) * delta;
                if (_steering.TryStep(origin, travel, travel.magnitude, index, false, _settings, out var point)
                    && HasRoom(origin, point - origin, _settings.shoulderRoom))
                    transform.position = point;
                return;
            }
            if (_attackWarp.TryStep(root, delta, out var step))
            {
                if (_steering.TryStep(origin, step, step.magnitude, index, false, _settings, out var landing)
                    && HasRoom(origin, landing - origin, _settings.shoulderRoom))
                    transform.position = landing;
                _attackWarp.CompleteStep();
                return;
            }
            var player = _leader.transform;
            Vector3 shift = CompanionSteering.GiveWay(origin, player.position, player.forward,
                _settings.meleeSpacing);
            bool yielding = shift.sqrMagnitude > 0.000001f;
            if (!_combat.StartedContact && _target != null)
            {
                Vector3 toward = _target.transform.position - origin;
                toward.y = 0f;
                if (Vector3.Dot(transform.forward, toward) > 0f)
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(toward), delta * _settings.turnSpeed);
                    if (!yielding && !IsFiring)
                        shift = CompanionSteering.WindupStep(transform.forward, toward, _settings.reach,
                            _windupTravel);
                }
            }
            if (shift.sqrMagnitude < 0.000001f) return;
            // 판정과 모션은 유지한다. 후퇴하다 절벽이나 동료를 밀지 않는다.
            if (!_steering.TryStep(origin, shift, delta * _settings.walkSpeed, index, false, _settings, out var next))
                return;
            if (!HasRoom(origin, next - origin, _settings.shoulderRoom)) return;
            if (!yielding)
            {
                if (IsCrowded(next)) return;
                _windupTravel = Mathf.Max(0f, _windupTravel - Vector3.Distance(origin, next));
            }
            transform.position = next;
        }

        private void ResetAttackChain()
        {
            _passageSide = 0;
            _chaseOffset = null;
            _comboTarget = null;
            _reengageUntil = 0f;
            _footwork = default;
            _step = 0;
            _rhythm = default;
        }

        private void Engage()
        {
            if (!CanContinueExchange(_target) &&
                CompanionSteering.NeedsCombatReturn(_settings,
                (_leader.transform.position - transform.position).sqrMagnitude, false, false))
            {
                _returning = true;
                FollowLeader();
                return;
            }
            if (_comboTarget != _target)
            {
                ResetAttackChain();
                _comboTarget = _target;
            }
            if (!_drawn) _equipment?.ForceSyncMainWeaponState(true);
            _drawn = true;
            _sheatheAt = Time.time + _settings.sheatheDelay;
            Vector3 direction = Vector3.ProjectOnPlane(_target.transform.position - transform.position, Vector3.up);
            _hasOrder = true;
            // 회복 중에는 빗나간 공격의 짧아진 재진입 거리나 측면 자리로 곧장 달리지 않는다.
            _chaseOffset = null;
            bool recovering = Time.time < _nextAttack;
            if (_footwork.Hold(direction.sqrMagnitude, recovering, _settings))
            {
                _order = transform.position;
                return;
            }
            if (!EnsureAttackView()) return;
            float reach = ApproachReach;
            bool closing = _footwork.Approach(direction.magnitude, reach, Time.time, _settings);
            if (_footwork.ContinueFlank(transform.position, _target.transform.position,
                    reach, _settings.stopDistance, out var flank) && !IsCrowded(flank)
                && CompanionTrail.ClearPath(transform.position, flank, _settings))
            {
                _order = flank;
                return;
            }
            _footwork.Settle();
            // 같은 적을 고른 인원만 부채꼴로 분산한다. 거리 순으로 정렬하면 자리 교환이 반복된다.
            int rank = 0, count = 1;
            foreach (var ally in _party.Values)
            {
                if (ally == this || ally._target != _target || !ally.isActiveAndEnabled || !ally.IsAlive()) continue;
                count++;
                if ((int)ally.CharacterType < (int)CharacterType) rank++;
            }
            var towardLeader = Vector3.ProjectOnPlane(_leader.transform.position - _target.transform.position, Vector3.up);
            if (count == 1 || towardLeader.sqrMagnitude < 0.001f) towardLeader = -direction;
            float angle = (rank - (count - 1) * 0.5f) * _settings.approachAngle;
            _order = _target.transform.position + Quaternion.AngleAxis(angle, Vector3.up) *
                towardLeader.normalized * Mathf.Max(0, reach - _settings.stopDistance);
            // 도착 허용 반경 끝에서 멈춰도 타격 거리 안에 들게 한다.
            if (closing)
            {
                if (Vector3.ProjectOnPlane(_order - transform.position, Vector3.up).sqrMagnitude
                    <= _settings.stopDistance * _settings.stopDistance)
                    _order = _target.transform.position;
                _chaseOffset = Vector3.MoveTowards(_order - _target.transform.position, Vector3.zero, _settings.bodyRadius);
                return;
            }
            if (direction.sqrMagnitude > reach * reach)
            {
                _order = transform.position;
                return;
            }
            if (!_usesShots && !_footwork.FlankChosen && IsCrowded(transform.position))
            {
                // 목표 슬롯까지 막혔으면 적을 가로지르지 않고 가까운 빈 측면부터 찾는다.
                var radial = direction.sqrMagnitude > 0.001f ? -direction.normalized : transform.forward;
                for (int i = 1; i <= 4; i++)
                {
                    float turn = ((i + 1) / 2) * (i % 2 == 0 ? -1 : 1) * _settings.approachAngle;
                    var slot = _target.transform.position + Quaternion.AngleAxis(turn, Vector3.up) *
                        radial * (reach - _settings.stopDistance);
                    if (IsCrowded(slot) || !CompanionTrail.ClearPath(transform.position, slot, _settings)) continue;
                    if (Vector3.ProjectOnPlane(slot - transform.position, Vector3.up).sqrMagnitude
                        <= _settings.stopDistance * _settings.stopDistance) continue;
                    _footwork.ChooseFlank(slot);
                    _order = slot;
                    return;
                }
                // 빈 측면이 없으면 제자리에서 공격한다. 양보 이동은 타격 중에도 동작한다.
            }
            _order = transform.position;
            if (Time.time < _nextAttack) return;
            if (!CompanionSteering.CanFaceThisFrame(transform.forward, direction, CombatTurn.ForwardCone))
                return;
            // 마지막 각도 보정도 AdjustAttackPosition에서만 한다. 판단과 이동의 회전량을 더하지 않는다.
            int comboLength = Mathf.Min(_settings.comboLength, _view.liteComboAbilities.Count);
            if (Techniques != null && _step >= comboLength && comboLength > 0 && (_usesShots || _view.drawSettings?.stance != null))
            {
                if (TryEquippedSkill() || BeginDraw()) return;
                if (_usesShots) _step = 0;
            }
            if (_usesShots && comboLength > 0)
            {
                if (_step >= comboLength) _step = 0;
                if (TryAttack(_view.liteComboAbilities[_step], AttackKind.NormalAttack))
                    _step = Techniques != null ? _step + 1 : (_step + 1) % comboLength;
                else
                {
                    _step = 0;
                    _nextAttack = Time.time + _settings.rest;
                }
                return;
            }
            bool skillFirst = _rhythm.PreferSkill(_step, comboLength > 0);
            if (skillFirst && TryEquippedSkill()) return;
            if (_step < comboLength &&
                TryAttack(_view.liteComboAbilities[_step], AttackKind.NormalAttack))
            {
                _step++;
                return;
            }
            if (_step > 0)
            {
                var source = _view.liteComboAttackList[_step - 1];
                _step = 0;
                var finish = ComboRouteResolver.Resolve(HeavyInput, _view.comboRoutes, null, true,
                    context: new ComboRouteContext(source.motionKey));
                if (finish != null && TryAttack(finish.ability, AttackKind.HeavyAttack, finish.routeBreakMultiplier))
                    return;
            }
            if (_view.heavyComboAbilities.Count > 0 &&
                TryAttack(_view.heavyComboAbilities[0], AttackKind.HeavyAttack)) return;
            // 슬롯은 있어도 직접 충돌 모션이 없을 수 있다. 실행 가능한 스킬까지 계속 막지 않는다.
            if (!skillFirst && TryEquippedSkill()) return;
            _nextAttack = Time.time + _settings.rest;
        }

        private bool EnsureAttackView()
        {
            if (_view == null)
            {
                _view = PlayerCombatAbilityDataView.Build(Abilities.AbilitySet, Abilities);
                if (_view == null) return false;
                _usesShots = _view.liteComboAttackList.Count > 0 &&
                    ActorAbilityMotionResolver.TryResolve(this, _view.liteComboAttackList[0], out var first) &&
                    IsShotMotion(first);
            }
            return true;
        }

        private bool TryReadyReversal(MonsterActor source)
        {
            if (Techniques?.UsesShield != true || Techniques.ShieldAway || !source ||
                source.ResolveDefenseType(source.Combat.CurrentSkill) == AttackDefenseType.Unblockable ||
                Vector3.Dot(transform.forward, source.transform.position - transform.position) < 0f ||
                !EnsureAttackView())
                return false;
            var previous = _target;
            _target = source;
            if (TryEquippedSkill(true)) return true;
            _target = previous;
            return false;
        }

        private bool TryEquippedSkill(bool responding = false)
        {
            if (Svc.Party == null) return false;
            if (Techniques?.UsesRotation == true)
            {
                int tried = 0;
                for (int attempt = 0; attempt < PlayerSkillLayout.EquippedCount; attempt++)
                {
                    GameplayAbilitySO best = null;
                    int chosen = -1;
                    for (int i = 0; i < PlayerSkillLayout.EquippedCount; i++)
                    {
                        if ((tried & (1 << i)) != 0) continue;
                        var candidate = Svc.Party.ResolveSkill(CharacterType, Abilities.AbilitySet, PlayerSkillLayout.At(i));
                        if (!candidate || best && best.cooldown.durationSeconds >= candidate.cooldown.durationSeconds) continue;
                        best = candidate;
                        chosen = i;
                    }
                    if (!best) break;
                    tried |= 1 << chosen;
                    if (!TryAttack(best, AttackKind.SkillAttack, responding: responding)) continue;
                    _step = 0;
                    return true;
                }
                return false;
            }
            for (int i = 0; i < PlayerSkillLayout.EquippedCount; i++)
            {
                var slot = PlayerSkillLayout.At(_slot);
                _slot = (_slot + 1) % PlayerSkillLayout.EquippedCount;
                if (!TryAttack(Svc.Party.ResolveSkill(CharacterType, Abilities.AbilitySet, slot),
                        AttackKind.SkillAttack, responding: responding)) continue;
                _step = 0;
                return true;
            }
            return false;
        }

        internal bool IsLeaderTarget(MonsterActor foe) =>
            _leader && _leader.AimLockTarget && _leader.AimLockTarget.GetComponentInParent<MonsterActor>() == foe;

        private bool CanUseMotion(MotionSetAsset motion, bool responding)
        {
            if (Techniques != null && motion?.motionSet?.motions != null)
            {
                foreach (var part in motion.motionSet.motions)
                {
                    if (part?.events == null) continue;
                    foreach (var evt in part.events)
                        if (evt is Data.Event.WeaponTechniqueEvent technique)
                        {
                            if (Techniques.UsesRotation && technique.technique >= Data.Event.WeaponTechniqueEvent.Kind.PrimeRotation)
                            {
                                if (technique.technique == Data.Event.WeaponTechniqueEvent.Kind.LoadRotation) continue;
                                return !responding && Techniques.WantsBlade(technique.technique, _target, IsLeaderTarget(_target));
                            }
                            if (technique.technique == Data.Event.WeaponTechniqueEvent.Kind.Reversal)
                                return responding;
                            return !responding && (technique.technique != Data.Event.WeaponTechniqueEvent.Kind.Cover ||
                                Techniques.Cells > 0);
                        }
                }
                if (responding) return false;
                if (HasDirectHit(motion)) return true;
            }
            return !responding && (_usesShots ? IsShotMotion(motion) : HasDirectHit(motion));
        }

        private static bool IsShotMotion(MotionSetAsset motion)
        {
            var parts = motion?.motionSet?.motions;
            if (parts == null || HasDirectHit(motion)) return false;
            foreach (var part in parts)
            {
                if (part?.events == null) continue;
                foreach (var evt in part.events)
                    if (evt is Data.Event.SpawnProjectileEvent shot && shot.IsCompanionShot) return true;
            }
            return false;
        }

        private static bool HasDirectHit(MotionSetAsset motion)
        {
            var parts = motion?.motionSet?.motions;
            if (parts == null) return false;
            foreach (var part in parts)
            {
                if (part?.events == null) continue;
                foreach (var evt in part.events)
                    if (evt is Data.Event.BeginCollisionEvent) return true;
            }
            return false;
        }

        private bool TryAttack(GameplayAbilitySO ability, AttackKind kind, float breakScale = 1f, bool responding = false)
        {
            if (ability == null || Abilities.TryPrepareAbility(ability, true, _target, out _handle, out var variant)
                != AbilityActivationResult.Success) return false;
            if (!UPlayGroundAbilityPayloadResolver.TryResolveAttackInfo(variant, out var info))
            {
                Abilities.EndAbility(_handle, false);
                return false;
            }
            if (kind == AttackKind.NormalAttack && Techniques != null)
            {
                int index = Techniques.LightIndex(_step, _view.liteComboAbilities.Count);
                if ((uint)index < _view.empoweredLight.Count)
                    info = _view.empoweredLight[index];
            }
            if (!ActorAbilityMotionResolver.TryResolve(this, info, out var motion) ||
                !CanUseMotion(motion, responding) ||
                Abilities.Commit(_handle) != AbilityActivationResult.Success)
            {
                Abilities.EndAbility(_handle, false);
                return false;
            }
            return PlayAttack(ability.abilityId, info, motion, kind, breakScale);
        }

        // 되치기의 잡기와 찍기는 최초 기술 비용·재사용을 적용한 한 번의 시전이다.
        private bool PlayAttack(string abilityId, AbilityAttackInfo info, MotionSetAsset motion, AttackKind kind,
            float breakScale)
        {
            var data = PlayerAttackController.CreateFromAbility(info, kind, 0, this);
            data.abilityId = abilityId;
            float scale = _settings.damageShare / Mathf.Max(1, _party.Count);
            data.damageMultiplier = scale * (Svc.Party?.GetAbilityScalar(
                CharacterType, abilityId, AbilityScalarKind.Damage) ?? 1f);
            data.poiseMultiplier = scale;
            data.breakDamageMultiplier = breakScale * (Svc.Party?.GetAbilityScalar(
                CharacterType, abilityId, AbilityScalarKind.BreakDamage) ?? 1f);
            PlayerAttackController.ApplyHitPhase(data, info.baseInfo.GetHitPhase(0), 0);
            _activeKind = kind;
            _windupTravel = _settings.stopDistance;
            _combat.PrepareCompanionAttack(info, data);
            Animator.FlushRootMotion();
            _attackWarp.BeginAttack(_target.transform, Animator, Techniques != null);
            _footwork = default;
            Techniques?.StartAttack();
            _attacking = true;
            if (Animator.PlayMotion(motion, info.motionKey, _settings.blend) == null)
            {
                StopAttack();
                return false;
            }
            Animator.OnMotionSetCompleted += CompleteAttack;
            return true;
        }

        private void CompleteAttack() => StopAttack(true);

        private void ContinueReversal()
        {
            int index = Techniques.TakeReversalStep();
            if (index < 0 || _view == null || index >= _view.reversalFollowUp.Count ||
                !ActorAbilityMotionResolver.TryResolve(this, _view.reversalFollowUp[index], out var motion))
            {
                StopAttack();
                return;
            }
            Animator.OnMotionSetCompleted -= CompleteAttack;
            _attackWarp.EndAttack();
            PlayAttack(_combat.CurrentAttackData.abilityId, _view.reversalFollowUp[index], motion,
                AttackKind.SkillAttack, 1f);
        }

        private void StopAttack(bool completed = false)
        {
            if (!completed) Techniques?.Interrupt();
            Techniques?.FinishBlade();
            if (_releaseIndex >= 0)
            {
                Techniques?.EndRotation();
                _releaseIndex = -1;
                _attacking = false;
                Animator.BreakAllInfiniteLoops();
                ResetAttackChain();
                return;
            }
            if (!_attacking) return;
            Animator.OnMotionSetCompleted -= CompleteAttack;
            _attackWarp.EndAttack();
            if (completed)
            {
                _rhythm.Complete(_activeKind, _combat.CompanionHit);
                // 타격 중 적이 밀려난 경우 다음 공격을 준비하는 동안 거리를 다시 좁힐 기회를 준다.
                _reengageUntil = Time.time + _settings.rest + _settings.linkDelay;
            }
            else ResetAttackChain();
            Techniques?.EndStorm();
            Techniques?.EndReversal();
            Techniques?.EndThrust();
            Techniques?.StopWheel();
            _combat.PrepareCompanionAttack(null, null);
            Abilities.EndAbility(_handle, completed);
            _nextAttack = Time.time + (_step == 0 ? _settings.rest : _settings.linkDelay);
            _attacking = false;
            _order = transform.position;
            _running = true;
        }
    }
}
