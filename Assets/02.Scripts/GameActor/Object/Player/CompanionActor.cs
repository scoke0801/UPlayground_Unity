using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;
using UPlayGround.Gameplay.Tag;
using UPlayGround.State;

namespace UPlayGround
{
    // 출전 모델을 빌려 쓰며 입력, 적 스폰, 전리품에 등록하지 않는다.
    public sealed partial class CompanionActor : GameActor
    {
        protected override bool UsesCameraProximityDither => false;

        private PlayerActor _leader;
        private PartyConfigSO.CompanionSettings _settings;
        private CharacterModelData _model;
        private PlayerEquipment _equipment;
        private bool _running;
        private bool _walking;
        private GameplayTag _moveMotion;
        private float _speed;
        private float _outsideTime;
        private bool _presented;
        private bool _placed;
        private readonly System.Collections.Generic.List<Behaviour> _cloth = new();
        private float _blocked;
        private CompanionSteering _steering;
        private CompanionLocomotion _locomotion;
        private CombatTurn _turn;
        private int _passageSide;
        private Camera _camera;
        private bool _distant;

        private bool Offscreen(Vector3 point)
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return false;
            var screen = _camera.WorldToViewportPoint(point + Vector3.up);
            return screen.z <= 0 || screen.x < 0 || screen.x > 1 || screen.y < 0 || screen.y > 1;
        }

        public void TakePlace(Pose pose)
        {
            transform.SetPositionAndRotation(pose.position, pose.rotation);
            ResetFollow();
            _placed = true;
        }

        public bool CanExchange(bool requireApproach = true)
        {
            if (!isActiveAndEnabled || !_placed || !IsAlive()) return false;
            Vector3 from = _leader.transform.position;
            Vector3 to = transform.position;
            if (requireApproach && _field != null)
            {
                _field.Observe(this, _leader, _settings);
                if (_field.InArea(to, _settings.bodyRadius)) return false;
            }
            return (!requireApproach || ((from - to).sqrMagnitude <= _settings.exchangeRange * _settings.exchangeRange
                && !Physics.Linecast(from + Vector3.up, to + Vector3.up, _settings.ground,
                    QueryTriggerInteraction.Ignore)))
                && TryGround(to, out var ground) && Mathf.Abs(ground.y - to.y) <= _settings.stopDistance
                && !Physics.CheckCapsule(to + Vector3.up * 0.4f, to + Vector3.up * 1.45f,
                    _settings.bodyRadius, _settings.ground, QueryTriggerInteraction.Ignore);
        }
        private Vector3 _destination;

        internal PlayerActor TechniqueLeader => _leader;
        internal PlayerEquipment TechniqueEquipment => _equipment;
        internal float TechniqueHealth => _maximum;

        public void Prepare(PlayerActor leader, PlayerCharacterDefinitionSO definition,
            GameObject prefab, PartyConfigSO.CompanionSettings settings)
        {
            _leader = leader;
            _settings = settings;
            _actorType = ActorType.Companion | ActorType.Combat;
            _characterActorType = definition.characterType;
            BindTechniques(definition.guardRules, leader);
            var view = Instantiate(prefab, transform, false);
            _model = view.GetComponentInChildren<CharacterModelData>(true);
            _model.AssignDefinition(definition);
            _equipment = view.GetComponentInChildren<PlayerEquipment>(true);
            foreach (var collider in view.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            view.SetActive(true);
            // 액터 모듈에서 선택 설치 플러그인에 직접 의존하지 않는다.
            foreach (var behaviour in view.GetComponentsInChildren<Behaviour>(true))
                if (behaviour != null && behaviour.enabled && behaviour.GetType().FullName == "MagicaCloth2.MagicaCloth")
                    _cloth.Add(behaviour);
            PrepareCombat(view);
            gameObject.SetActive(true);
            _equipment?.SetWeaponType(definition.defaultWeaponType);
            _equipment?.ForceSyncMainWeaponState(false);
            Abilities.SetAbilitySet(definition.abilitySet);
            Abilities.SetResourceRules(definition.abilityResourceRules);
            _combat.BindCompanion(this);
            PrepareHealth();
            PrepareTravel();
        }

        protected override void OnDestroy()
        {
            // 잔류 공격이나 좁은 실내에서는 모델만 잠시 숨긴다. 실제 퇴장 때 소유권을 정리한다.
            if (Techniques?.Owner == this) Techniques.Detach();
            base.OnDestroy();
        }

        public void Follow(int index, float delta, bool confined, CompanionTrail trail)
        {
            bool residual = SwapResidualAttackRunner.TryGetActivePose(CharacterType, out var pose);
            if (residual) TakePlace(pose);
            var state = _leader.PlayerController?.CurrentState?.StateId;
            bool visible = (!confined || !IsAlive()) && _leader.gameObject.activeInHierarchy && state != null &&
                state is not (ActorStateId.Swim or ActorStateId.SuperJumpGliding or ActorStateId.Dialogue)
                && !residual;
            // 첫 배치는 시간 진행과 분리한다. 발판이 없는 동안 리더 위치에서 보이거나 맞지 않는다.
            if (visible && !_placed) visible = TryFormationPlace(index, trail);
            if (visible != gameObject.activeSelf)
            {
                _returning = false;
                if (!visible) StopAttack();
                gameObject.SetActive(visible);
                ResetFollow();
            }
            if (!visible)
            {
                if (_leader.gameObject.activeInHierarchy && IsAlive()) Techniques?.TickHidden(delta);
                return;
            }

            if (Linking)
            {
                TickLink(delta);
                return;
            }
            bool holding = IsHoldingForLeader;
            if (holding)
            {
                // 진행 중인 타격도 끊는다. 연출 대상이 동료 판정에 먼저 맞으면 안 된다.
                // 연출이 시간을 멈춰도 열린 판정이 남지 않도록 delta 검사보다 먼저 처리한다.
                StopAttack();
                ResetAttackChain();
                _returning = false;
                _guardTarget = null;
                _hasOrder = false;
            }
            if (delta <= 0f) return;
            if (_evadingUntil > 0f)
                CompanionFootwork.FinishDodge(Time.time, transform.position, ref _evadingUntil, ref _order);

            Transform leader = _leader.transform;
            float distanceSq = (transform.position - leader.position).sqrMagnitude;
            bool distant = distanceSq > _settings.clothDistance * _settings.clothDistance;
            if (distant != _distant)
            {
                _distant = distant;
                foreach (var cloth in _cloth)
                    if (cloth != null) cloth.enabled = !distant;
            }
            bool stuck = _blocked >= _settings.stuckSeconds ||
                distanceSq > _settings.regroupDistance * _settings.regroupDistance;
            if (stuck && IsAlive() && !_attacking && Offscreen(transform.position))
                TryFormationPlace(index, trail);
            ShowDown(!IsAlive());
            // 빗나간 채 남은 모션과 마지막 이동 명령을 다음 BT 판단까지 끌고 가지 않는다.
            if ((_attacking || (_hasOrder && !_returning && RescueTarget == null && Time.time >= _evadingUntil))
                && (_target == null || !_target.IsCombatAvailable))
            {
                StopAttack();
                FollowLeader();
                PauseHere(leader.position);
            }
            if (_down) StopAttack();
            else if (_releaseIndex >= 0) ReleaseDraw();
            else if (_attacking && Techniques?.ReversalStep >= 0) ContinueReversal();
            if (_attacking || _down || Time.time < _riseUntil)
            {
                ResetFollow();
                if (_attacking && !_down && (_releaseIndex < 0 || Techniques?.Rotating == true)) AdjustAttackPosition(index, delta);
                return;
            }
            if (holding)
            {
                StandBy();
                return;
            }
            if (_hasOrder)
            {
                // BT는 접근할 자리를 정하고 두 판단 사이의 표적 이동은 매 프레임 반영한다.
                _destination = _chaseOffset.HasValue && _target != null
                    ? _target.transform.position + _chaseOffset.Value : _order;
                _hasRestAnchor = false;
                _gaze?.Release();
            }
            else PlanTravel(trail, delta);
            Move(index, delta, trail);
        }

        /// <summary>처형·궁극기처럼 조작 캐릭터의 연출이 진행 중인지 여부.</summary>
        private bool IsHoldingForLeader =>
            _leader.PlayerController?.CurrentState?.StateId is ActorStateId.FinishAttack or ActorStateId.Ultimate;

        // 동료 갱신 뒤 조작권을 넘겨받은 프레임에도 바인드 자세가 노출되지 않게 한다.
        public void ShowHandoffPose()
        {
            if (Animator is Animation.PlayerActorAnimator animator && animator.TryPlayPresentationIdle())
            {
                _presented = true;
                _moveMotion = MotionTags.Idle;
            }
        }

        private void StandBy()
        {
            if (_presented && !_running) return;
            ResetFollow();
            _running = _walking = false;
            _presented = true;
            _moveMotion = MotionTags.Idle;
            Animator?.PlayMotion(MotionTags.Idle, _settings.followBlend);
        }

        private bool TryFormationPlace(int index, CompanionTrail trail)
        {
            var leader = _leader.transform;
            var target = leader.position + CompanionSteering.FormationOffset(
                _settings, index, trail.Forward, leader.forward);
            if ((_placed && !Offscreen(target)) || !TryGround(target, out var spawn) ||
                Physics.CheckSphere(spawn + Vector3.up, _settings.bodyRadius, _settings.ground,
                    QueryTriggerInteraction.Ignore)) return false;
            TakePlace(new Pose(spawn, leader.rotation));
            return true;
        }

        private bool TryGround(Vector3 point, out Vector3 result)
        {
            result = point;
            if (!Physics.Raycast(point + Vector3.up * _settings.spacing, Vector3.down, out var hit,
                    _settings.spacing * 2f, _settings.ground, QueryTriggerInteraction.Ignore)
                || hit.normal.y < 0.65f) return false;
            result = hit.point;
            return true;
        }

        private void ResetFollow()
        {
            _locomotion = default;
            _turn = default;
            _passageSide = 0;
            _steering = default;
            _blocked = 0;
            _hasRestAnchor = _presented = false;
            _walking = _running = false;
            _moveMotion = default;
            _gaze?.Release();
            _speed = _outsideTime = 0;
        }

        private bool HasRoom(Vector3 origin, Vector3 step, float clearance)
        {
            if (!CompanionSteering.CanFinishStride(origin, step, _leader.transform.position, clearance)) return false;
            foreach (var ally in _party.Values)
                if (ally != this && ally.isActiveAndEnabled && ally.IsAlive() &&
                    !CompanionSteering.CanFinishStride(origin, step, ally.transform.position, clearance))
                    return false;
            return true;
        }

        private bool TryFindLanding(int index, Vector3 origin, Vector3 step, bool joining, bool approaching,
            out Vector3 landing, out bool straight)
        {
            landing = origin;
            straight = false;
            Vector3 path = step;
            bool avoidParty = joining || approaching || (_hasOrder && Time.time < _evadingUntil);
            if (avoidParty)
            {
                float gap = joining ? _settings.meleeSpacing : _settings.shoulderRoom;
                float diameter = _settings.bodyRadius * 2;
                var passage = new CompanionPassage(step);
                var tight = new CompanionPassage(step);
                passage.Include(origin, _leader.transform.position, _settings.meleeSpacing);
                tight.Include(origin, _leader.transform.position, _settings.meleeSpacing);
                foreach (var ally in _party.Values)
                {
                    if (ally == this || !ally.isActiveAndEnabled || !ally.IsAlive()) continue;
                    var other = ally.transform.position;
                    passage.Include(origin, other, gap);
                    tight.Include(origin, other, diameter);
                }
                // 적을 가로지르는 접근도 후보 단계에서 제외해야 다른 쪽으로 돌아갈 수 있다.
                if (approaching)
                {
                    var enemy = _target.transform.position;
                    passage.Include(origin, enemy, diameter);
                    tight.Include(origin, enemy, diameter);
                }
                path = passage.ResolveWithClearance(ref _passageSide, tight);
                if (path == Vector3.zero) return false;
            }
            // 전투 접근과 구조는 막힌 지점을 우회하되 짧은 회피와 마지막 보폭은 방향을 바꾸지 않는다.
            bool detour = joining || approaching || (_hasOrder && RescueTarget != null);
            if (!_steering.TryStep(origin, path, step.magnitude, index, detour, _settings, out landing))
                return false;
            if (avoidParty && !HasRoom(origin, landing - origin, _settings.bodyRadius * 2))
                return false;
            if (approaching && !CompanionSteering.CanFinishStride(origin, landing - origin,
                    _target.transform.position, _settings.bodyRadius * 2)) return false;
            if ((approaching || RescueTarget) && _field != null &&
                !_field.InArea(origin, _settings.bodyRadius) && _field.InArea(landing, _settings.bodyRadius))
                return false;
            if (approaching && _footwork.FlankChosen && !_chaseOffset.HasValue &&
                !CompanionSteering.ClosesGap(origin, landing, _destination)) return false;
            straight = !_steering.Sliding && path == step;
            return true;
        }

        private bool TryAdvance(int index, Vector3 origin, Vector3 step, float delta, out bool straight,
            out GameplayTag motion)
        {
            motion = MotionTags.Run;
            bool joining = _returning || (!_hasOrder && _travel == Travel.Joining);
            bool approaching = _hasOrder && _target != null && Time.time >= _evadingUntil && RescueTarget == null;
            if (_blocked >= _settings.blend) _passageSide = -_passageSide;

            // 긴 프레임에서 뒤쪽 구간이 막혀도 앞서 확보한 이동은 버리지 않는다.
            // 회전과 모션은 최종 변위로 한 번만 갱신한다.
            float distance = step.magnitude;
            int count = CompanionSteering.StrideCount(distance, _settings.bodyRadius);
            float strideLength = distance / count;
            var landing = origin;
            straight = true;
            for (int i = 0; i < count; i++)
            {
                var stride = i == 0 ? step / count :
                    Vector3.ClampMagnitude(Vector3.ProjectOnPlane(_destination - landing, Vector3.up), strideLength);
                if (!TryFindLanding(index, landing, stride, joining, approaching, out var next, out bool direct))
                {
                    straight = false;
                    break;
                }
                straight &= direct;
                landing = next;
                // 접근 자리가 적 너머에 있더라도 타격 거리 안으로 들어오면 다음 판단까지 멈춘다.
                if (approaching && _chaseOffset.HasValue)
                {
                    var toward = Vector3.ProjectOnPlane(_target.transform.position - landing, Vector3.up);
                    float reach = ApproachReach;
                    if (_footwork.HasArrived(toward.magnitude, reach, _settings))
                    {
                        _chaseOffset = null;
                        _order = landing;
                        break;
                    }
                }
            }
            var heading = Vector3.ProjectOnPlane(landing - origin, Vector3.up);
            if (heading == Vector3.zero) return false;
            var threat = _returning ? _guardTarget : _target;
            // 마지막 보폭에서 먼저 공격 방향을 잡아 도착 뒤 몸을 따로 돌리지 않는다.
            if (approaching && _evadingUntil <= 0f && !_escapingArea)
            {
                var toward = Vector3.ProjectOnPlane(_target.transform.position - landing, Vector3.up);
                if (toward.sqrMagnitude > 0.001f && toward.sqrMagnitude <= _settings.brakeDistance * _settings.brakeDistance)
                    heading = toward;
            }
            // 회피는 시작 때 정한 방향을 유지한다. 적이 옆을 스쳐도 도중에 달리기로 바꾸지 않는다.
            if (!_escapingArea && _hasOrder && Time.time < _evadingUntil &&
                Animator != null && Animator.HasMoveClip(MotionTags.Dodge_B))
            {
                heading = -heading;
                motion = MotionTags.Dodge_B;
            }
            else if (!_escapingArea && _hasOrder && threat != null && (_returning || Time.time < _evadingUntil)
                && Animator != null && Animator.HasMoveClip(MotionTags.Run_B)
                && CompanionSteering.ShouldBackpedal(heading, threat.transform.position - origin, _settings))
            {
                heading = -heading;
                motion = MotionTags.Run_B;
            }
            transform.SetPositionAndRotation(landing, Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(heading), delta * _settings.turnSpeed));
            return true;
        }

        private void Move(int index, float delta, CompanionTrail trail)
        {
            Vector3 origin = transform.position;
            Vector3 direction = Vector3.ProjectOnPlane(_destination - origin, Vector3.up);
            float distance = direction.magnitude;
            bool closing = _hasOrder && !_returning && _target != null && RescueTarget == null
                && Time.time >= _evadingUntil;
            var motion = MotionTags.Run;
            bool blocked = false;
            bool moving = _locomotion.CanStep(distance, delta, Time.time < _evadingUntil, _settings)
                && (_hasOrder || _travel != Travel.Waiting);
            if (!_hasOrder && !moving && _travel != Travel.Waiting) PauseHere(_leader.transform.position);
            _speed = moving && !_hasOrder
                ? Mathf.MoveTowards(_speed, TravelSpeed(distance, trail), _settings.acceleration * delta)
                : 0;
            if (moving)
            {
                float remaining = distance - _settings.stopDistance;
                float travel = _hasOrder ? delta * _settings.runSpeed : Mathf.Min(delta * _speed, remaining);
                if (closing)
                {
                    float speed = Mathf.Lerp(_settings.walkSpeed, _settings.runSpeed,
                        Mathf.InverseLerp(_settings.stopDistance, _settings.brakeDistance, distance));
                    travel = Mathf.Min(speed * delta, remaining);
                }
                Vector3 step = Vector3.ClampMagnitude(direction, travel);
                bool finishing = !_hasOrder && _travel != Travel.Joining;
                if (finishing && !HasRoom(origin, step, _settings.meleeSpacing))
                {
                    PauseHere(_leader.transform.position);
                    moving = false;
                }
                else if (TryAdvance(index, origin, step, delta, out bool straight, out motion))
                {
                    // 최종 보폭에서 멈춘다. 큰 월드 좌표의 반올림으로 다시 출발하지 않는다.
                    if (!_hasOrder && travel >= remaining && straight)
                    {
                        PauseHere(_leader.transform.position);
                        moving = false;
                    }
                }
                else
                {
                    if (_footwork.FlankChosen && !_chaseOffset.HasValue)
                    {
                        _footwork.Settle();
                        _order = origin;
                    }
                    blocked = true;
                    _blocked += delta;
                    if (finishing) PauseHere(_leader.transform.position);
                    moving = false;
                }
            }
            if (!moving) _steering = default;
            var facing = _hasOrder ? _target : _guardTarget;
            if (!moving && !_returning && RescueTarget == null && Time.time >= _evadingUntil
                && facing != null && facing.IsCombatAvailable)
            {
                var toward = Vector3.ProjectOnPlane(facing.transform.position - origin, Vector3.up);
                if (_turn.Update(Animator, transform, toward, _settings.blend))
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(toward), delta * Mathf.Min(_settings.turnSpeed, _turn.DegreesPerSecond));
                    _presented = false;
                    _locomotion = default;
                    return;
                }
            }
            _turn = default;
            if (moving || direction.sqrMagnitude <= _settings.stopDistance * _settings.stopDistance) _blocked = 0;
            var velocity = Vector3.ProjectOnPlane(transform.position - origin, Vector3.up) / delta;
            float actualSpeed = velocity.magnitude;
            moving = _locomotion.UpdateMotion(actualSpeed, delta, _settings, closing);
            if (moving && actualSpeed <= _settings.motionStopSpeed)
            {
                if (_moveMotion != MotionTags.Dodge_B)
                {
                    // 경로가 막히면 대기 전환 유예 중에 재생이 멎지 않게 한다. 자발적인 감속만 속도를 맞춘다.
                    if (!blocked && _running && _moveMotion != MotionTags.Idle) Animator?.MatchStride(_moveMotion, actualSpeed,
                        _walking ? _settings.walkSpeed : _settings.runSpeed);
                    return;
                }
                moving = false;
            }
            // 출전 준비 시점에는 납도 상태다. 실제 발도 상태에서 해석되는 슬롯으로 매번 결정한다.
            float threshold = Mathf.Lerp(_settings.walkSpeed, _settings.runSpeed, _walking ? 0.6f : 0.3f);
            if (moving && motion == MotionTags.Run && Animator != null &&
                Animator.TryGetStridePace(MotionTags.Walk, out float pace, out float limit) && limit > 0f)
                threshold = Mathf.Min(threshold, _walking ? pace * limit : pace);
            bool walk = moving && motion == MotionTags.Run && Animator != null && Animator.HasMoveClip(MotionTags.Walk) &&
                (!Animator.HasMoveClip(MotionTags.Run) || ((!_hasOrder || closing) && actualSpeed < threshold));
            if (!moving) motion = MotionTags.Idle;
            else if (motion == MotionTags.Run && Animator != null)
                motion = EnemyLocomotionHelper.ResolveDirection(Animator, velocity, transform,
                    walk ? EnemyLocomotionHelper.LocoStyle.Walk : EnemyLocomotionHelper.LocoStyle.Run, _moveMotion);
            if (moving && Animator != null && !Animator.HasMoveClip(motion))
            {
                motion = walk ? MotionTags.Walk : MotionTags.Run;
                if (!Animator.HasMoveClip(motion)) motion = MotionTags.Idle;
            }
            if (motion == MotionTags.Run && Animator != null && Animator.UseLongerStride(actualSpeed, velocity))
                motion = MotionTags.Sprint;
            bool changedSource = motion != MotionTags.Dodge_B &&
                Animator is global::UPlayGround.Animation.PlayerActorAnimator player &&
                !player.IsPlayingMoveSource(motion);
            if (!_presented || moving != _running || motion != _moveMotion || changedSource)
            {
                _moveMotion = motion;
                _walking = walk;
                _running = moving;
                _presented = true;
                Animator?.PlayMotion(motion, _hasOrder ? _settings.blend : _settings.followBlend);
            }
            if (moving && motion != MotionTags.Dodge_B && motion != MotionTags.Idle)
                Animator?.MatchStride(motion, actualSpeed, walk ? _settings.walkSpeed : _settings.runSpeed);
        }
    }
}
