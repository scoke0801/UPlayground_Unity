using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;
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
        private bool _canWalk;
        private float _speed;
        private float _outsideTime;
        private bool _presented;
        private bool _placed;
        private readonly System.Collections.Generic.List<Behaviour> _cloth = new();
        private float _blocked;
        private CompanionSteering _steering;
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

        public bool CanExchange()
        {
            if (!isActiveAndEnabled || !_placed || !IsAlive()) return false;
            Vector3 from = _leader.transform.position;
            Vector3 to = transform.position;
            return (from - to).sqrMagnitude <= _settings.exchangeRange * _settings.exchangeRange
                && TryGround(to, out var ground) && Mathf.Abs(ground.y - to.y) <= _settings.stopDistance
                && !Physics.Linecast(from + Vector3.up, to + Vector3.up, _settings.ground,
                    QueryTriggerInteraction.Ignore)
                && !Physics.CheckCapsule(to + Vector3.up * 0.4f, to + Vector3.up * 1.45f,
                    _settings.bodyRadius, _settings.ground, QueryTriggerInteraction.Ignore);
        }
        private Vector3 _destination;

        public void Prepare(PlayerActor leader, PlayerCharacterDefinitionSO definition,
            GameObject prefab, PartyConfigSO.CompanionSettings settings)
        {
            _leader = leader;
            _settings = settings;
            _actorType = ActorType.Companion | ActorType.Combat;
            _characterActorType = definition.characterType;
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
            _canWalk = Animator.HasMotion(MotionTags.Walk, true);
            PrepareTravel();
        }

        public void Follow(int index, float delta, bool confined, CompanionTrail trail)
        {
            bool residual = SwapResidualAttackRunner.TryGetActivePose(CharacterType, out var pose);
            if (residual) TakePlace(pose);
            var state = _leader.PlayerController?.CurrentState?.StateId;
            bool visible = (!confined || !IsAlive()) && _leader.gameObject.activeInHierarchy && state != null &&
                state is not (ActorStateId.Swim or ActorStateId.SuperJumpGliding or ActorStateId.Dialogue
                    or ActorStateId.Ultimate)
                && !residual;
            if (visible != gameObject.activeSelf)
            {
                if (!visible) StopAttack();
                gameObject.SetActive(visible);
                ResetFollow();
            }
            if (!visible || delta <= 0f) return;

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
            if (!_placed || (stuck && IsAlive() && !_attacking && Offscreen(transform.position)))
            {
                // 처음 합류하거나 화면 밖에서 복귀하는 경우에만 편성 순번을 사용한다.
                Vector3 right = Vector3.Cross(Vector3.up, trail.Forward);
                float flank = index < 2 ? (index == 0 ? -1 : 1) : 0;
                float depth = index < 2 ? _settings.resumeDistance : _settings.departureRange.x;
                var target = leader.position + right * flank * _settings.spacing - trail.Forward * depth;
                if ((!_placed || Offscreen(target)) && TryGround(target, out var spawn) &&
                    !Physics.CheckSphere(spawn + Vector3.up, _settings.bodyRadius, _settings.ground,
                        QueryTriggerInteraction.Ignore))
                    TakePlace(new Pose(spawn, leader.rotation));
                if (!_placed) return;
            }
            ShowDown(!IsAlive());
            bool holding = IsLeaderFinishing;
            if (holding)
            {
                // 진행 중인 타격도 끊는다. 처형 대상이 동료 판정에 먼저 맞으면 안 된다.
                StopAttack();
                _hasOrder = false;
            }
            if (_attacking || _down || Time.time < _riseUntil)
            {
                ResetFollow();
                if (_attacking && !_down) YieldDuringAttack(index, delta);
                return;
            }
            if (holding)
            {
                StandBy();
                return;
            }
            if (_hasOrder)
            {
                _destination = _order;
                _hasRestAnchor = false;
                _gaze?.Release();
            }
            else PlanTravel(trail, delta);
            Move(index, delta, trail);
        }

        private bool IsLeaderFinishing =>
            _leader.PlayerController?.CurrentState?.StateId == ActorStateId.FinishAttack;

        private void StandBy()
        {
            if (_presented && !_running) return;
            ResetFollow();
            _running = _walking = false;
            _presented = true;
            Animator?.PlayMotion(MotionTags.Idle, _settings.followBlend);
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
            _steering = default;
            _blocked = 0;
            _hasRestAnchor = _presented = false;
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

        private bool TryAdvance(int index, Vector3 origin, Vector3 step, float delta, out bool straight)
        {
            straight = false;
            bool joining = !_hasOrder && _travel == Travel.Joining;
            bool approaching = _hasOrder && _target != null && Time.time >= _evadingUntil && RescueTarget == null;
            Vector3 path = step;
            if (joining || approaching)
            {
                float gap = joining ? _settings.meleeSpacing : _settings.shoulderRoom;
                foreach (var ally in _party.Values)
                    if (ally != this && ally.isActiveAndEnabled && ally.IsAlive())
                        path = CompanionSteering.Avoid(origin, path, ally.transform.position, gap);
                path = CompanionSteering.Avoid(origin, path, _leader.transform.position, _settings.meleeSpacing);
            }
            // 전투 접근과 구조는 막힌 지점을 우회하되 짧은 회피와 마지막 보폭은 방향을 바꾸지 않는다.
            bool detour = joining || approaching || (_hasOrder && RescueTarget != null);
            if (!_steering.TryStep(origin, path, step.magnitude, index, detour, _settings, out var landing))
                return false;
            if ((joining || approaching) && !HasRoom(origin, landing - origin, _settings.bodyRadius * 2))
                return false;
            var heading = Vector3.ProjectOnPlane(landing - origin, Vector3.up);
            transform.SetPositionAndRotation(landing, Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(heading), delta * _settings.turnSpeed));
            straight = !_steering.Sliding && path == step;
            return true;
        }

        private void Move(int index, float delta, CompanionTrail trail)
        {
            Vector3 origin = transform.position;
            Vector3 direction = Vector3.ProjectOnPlane(_destination - origin, Vector3.up);
            float distance = direction.magnitude;
            bool moving = distance > _settings.stopDistance && (_hasOrder || _travel != Travel.Waiting);
            if (!_hasOrder && !moving && _travel != Travel.Waiting) PauseHere(_leader.transform.position);
            _speed = moving && !_hasOrder
                ? Mathf.MoveTowards(_speed, TravelSpeed(distance, trail), _settings.acceleration * delta)
                : 0;
            if (moving)
            {
                float remaining = distance - _settings.stopDistance;
                float travel = _hasOrder ? delta * _settings.runSpeed : Mathf.Min(delta * _speed, remaining);
                Vector3 step = Vector3.ClampMagnitude(direction, travel);
                bool finishing = !_hasOrder && _travel != Travel.Joining;
                if (finishing && !HasRoom(origin, step, _settings.meleeSpacing))
                {
                    PauseHere(_leader.transform.position);
                    moving = false;
                }
                else if (TryAdvance(index, origin, step, delta, out bool straight))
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
                    _blocked += delta;
                    if (finishing) PauseHere(_leader.transform.position);
                    moving = false;
                }
            }
            if (!moving) _steering = default;
            if (moving || direction.sqrMagnitude <= _settings.stopDistance * _settings.stopDistance) _blocked = 0;
            bool walk = moving && !_hasOrder && _canWalk &&
                _speed < Mathf.Lerp(_settings.walkSpeed, _settings.runSpeed, _walking ? 0.6f : 0.3f);
            if (_presented && moving == _running && walk == _walking) return;
            _walking = walk;
            _running = moving;
            _presented = true;
            Animator?.PlayMotion(!moving ? MotionTags.Idle : walk ? MotionTags.Walk : MotionTags.Run,
                _hasOrder ? _settings.blend : _settings.followBlend);
        }
    }
}
