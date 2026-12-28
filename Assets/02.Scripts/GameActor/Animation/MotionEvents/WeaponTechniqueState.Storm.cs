using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data;
using UPlayGround.Data.Event;

namespace UPlayGround
{
    internal sealed partial class WeaponTechniqueState
    {
        private WeaponTechniqueEvent _storm, _gather, _hop, _landing;
        private readonly HashSet<MonsterActor> _vortexVictims = new();
        private AttackData _graze;
        private float _spinAt, _beatAt, _floor;
        internal float StormResistance { get; private set; }
        internal bool Leaping => _hop != null && _player != null;
        internal bool LeapSafe => _hop?.invulnerable == true && _landing == null;
        internal bool FrameLanding => Leaping && _hop.frameLanding;
        internal Vector3 LandingOffset(Vector3 up) => up * (_floor - Vector3.Dot(_player.transform.position, up));

        internal void EndStorm()
        {
            StopLeap();
            _storm = _gather = null;
            _graze = null;
            _vortexVictims.Clear();
            StormResistance = 0;
        }

        private void StartStorm(WeaponTechniqueEvent e)
        {
            _graze = Snapshot(e.firstPhase);
            if (_graze == null) return;
            _storm = e;
            _spinAt = _beatAt = Now;
            TickStorm();
        }

        private void GatherStorm(WeaponTechniqueEvent e)
        {
            if (_storm == null) return;
            _gather = e;
            StormResistance = 0;
        }

        private void TickStorm()
        {
            var e = _storm;
            var origin = _actor.transform.position;
            float dt = _actor.DeltaTime;
            if (dt <= 0f) return;
            float elapsed = Now - _spinAt;
            bool beat = _gather == null && Now >= _beatAt;
            if (beat) _beatAt = Now + e.interval;
            int count = Physics.OverlapSphereNonAlloc(origin + Vector3.up, e.radius,
                _nearby, _mask, QueryTriggerInteraction.Collide);
            _hits.Clear();
            for (int i = 0; i < count; ++i)
            {
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor foe ||
                    !_hits.Add(foe) || !foe.CanTakeDamage() || !CombatRelationUtility.CanTarget(_actor, foe) ||
                    Blocked(foe)) continue;
                if (beat)
                {
                    if (!Strike(foe, _graze)) { _vortexVictims.Remove(foe); continue; }
                    if (!SolidTarget(foe) && foe.IsAlive()) _vortexVictims.Add(foe);
                }
                // 방패로 버티거나 범위에서 빠져나간 대상은 다음 유효타 전까지 옮기지 않는다.
                if (!_vortexVictims.Contains(foe) || foe.ActorController == null) continue;
                var body = foe.ActorController;
                Vector3 offset = foe.transform.position - origin;
                Vector3 axis = Vector3.ProjectOnPlane(offset, Vector3.up);
                if (axis.sqrMagnitude < Mathf.Epsilon) axis = _actor.transform.forward;
                Vector3 point;
                if (_gather != null)
                {
                    float down = Mathf.InverseLerp(_gather.descendAt, _gather.peakAt,
                        _actor.Animator.CurrentEvaluatedMotionSetTime);
                    point = _actor.transform.forward * _gather.near + Vector3.up * (_gather.lift * (1f - down * down));
                    point = Vector3.Lerp(offset, point, 1f - Mathf.Exp(-_gather.pullSpeed * dt));
                }
                else
                {
                    var turn = Quaternion.AngleAxis(e.spin * Mathf.Rad2Deg * dt * Mathf.Clamp01(elapsed * e.ratio), Vector3.up);
                    float radius = Mathf.Lerp(axis.magnitude, e.near, 1f - Mathf.Exp(-e.pullSpeed * dt));
                    point = turn * axis.normalized * radius + Vector3.up * Mathf.Lerp(offset.y, e.lift,
                        1f - Mathf.Exp(-e.followRate * dt));
                }
                Vector3 desired = Vector3.ClampMagnitude((point - offset) / dt, e.returnSpeed);
                body.QueueVelocityChange(desired - body.PredictedVelocity);
            }
            _vortexVictims.IntersectWith(_hits);
        }

        private void SmashStorm(WeaponTechniqueEvent e)
        {
            if (_storm == null) return;
            EndStorm();
            Slam(e);
            Gain(_rules.maxResource * _rules.hitsPerCell);
        }

        private void StartLeap(WeaponTechniqueEvent e)
        {
            var motor = _player?.ActorController?.Motor;
            if (motor != null)
            {
                _floor = Vector3.Dot(motor.TransientPosition, motor.CharacterUp);
                motor.ForceUnground();
            }
            _hop = e;
            if (!string.IsNullOrEmpty(e.burstKey)) Manager.ActorSvc.Objects?.ShowFX(e.burstKey, _actor.transform.position);
        }

        // 1개 클립의 원본 접촉 시각을 MotionSet 시각으로 바꾼 이벤트를 따른다.
        // 수직 이동은 KCC만 담당하게 해 천장과 경사면을 건너뛰지 않는다.
        internal float LeapSpeed(float dt)
        {
            var motor = _player.ActorController.Motor;
            var anim = _actor.Animator;
            float time = anim.CurrentEvaluatedMotionSetTime + dt * anim.EffectiveMotionTimelineRate;
            float target = _floor + _hop.LeapHeight(time);
            float height = Vector3.Dot(motor.TransientPosition, motor.CharacterUp);
            if (time >= _hop.endTime) target = Mathf.Min(target, height) - motor.MaxStepHeight;
            return (target - height) / dt;
        }

        private void StopLeap()
        {
            if (Leaping && _player.ActorController?.Motor is { } motor)
                motor.BaseVelocity = Vector3.ProjectOnPlane(motor.BaseVelocity, motor.CharacterUp);
            _hop = _landing = null;
        }

        private void RequestLanding(WeaponTechniqueEvent e)
        {
            if (_hop == null) return;
            _landing = e;
            LandLeap();
        }

        private void LandLeap()
        {
            if (Leaping && _player.ActorController?.Motor?.GroundingStatus.IsStableOnGround != true) return;
            var e = _landing;
            StopLeap();
            Slam(e);
        }

        private void Slam(WeaponTechniqueEvent e)
        {
            var point = _actor.transform.position + _actor.transform.forward * e.near;
            if (!string.IsNullOrEmpty(e.burstKey)) Manager.ActorSvc.Objects?.ShowFX(e.burstKey, point);
            var center = point + Vector3.up;
            Sweep(center, center, e.radius, Snapshot(e.firstPhase), _hits);
            if (e.aftershocks == null) return;
            for (int i = 0; i < e.aftershocks.Length; ++i)
            {
                Vector2 ring = e.aftershocks[i];
                float at = Now + ring.x;
                _fields.Add(new Field { Center = center, Next = at, Until = at, Radius = ring.y,
                    First = Snapshot(e.firstPhase + 1 + i), Source = e });
            }
        }
    }
}
