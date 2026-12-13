using System.Collections;
using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Data;
using UPlayGround.Data.EnumType;
using UPlayGround.Gameplay.Encounter;
using UPlayGround.Manager;
using UPlayGround.State;

namespace UPlayGround.Gameplay.World
{
    /// <summary>보스전 동안 바닥의 두 광선이 만나는 한 지점만 타격한다.</summary>
    public sealed class SealHallCrossing : MonoBehaviour
    {
        [SerializeField] private DungeonBossEncounter _encounter;
        [SerializeField] private SealHallSettingsSO _settings;
        [SerializeField] private Transform _mark;
        [SerializeField] private Transform[] _rays;
        [SerializeField] private Transform _burst;

        private void OnEnable() => StartCoroutine(Watch());

        private void OnDisable()
        {
            StopAllCoroutines();
            _mark.gameObject.SetActive(false);
        }

        private bool Active(MonsterActor owner) => owner != null && owner == _encounter.CurrentActor
            && owner.IsAlive() && owner.BreakGauge?.IsExposed != true;

        private IEnumerator Watch()
        {
            var poll = new WaitForSeconds(_settings.pollSeconds);
            var cooldown = new WaitForSeconds(_settings.crossInterval);
            var flash = new WaitForSeconds(_settings.flashSeconds);
            while (isActiveAndEnabled)
            {
                while (!Active(_encounter.CurrentActor)) yield return poll;
                var owner = _encounter.CurrentActor;
                yield return cooldown;
                if (!Active(owner) || Svc.ActorQuery?.Player is not PlayerActor target || !target.IsAlive()) continue;
                var offset = target.transform.position - transform.position;
                offset.y = 0;
                float radius = _settings.crossRadius;
                _mark.position = transform.position + Vector3.ClampMagnitude(offset, _settings.arenaRadius - radius);
                _mark.gameObject.SetActive(true);
                _burst.gameObject.SetActive(false);
                _settings.feedback.Engage(_mark.position);
                for (float t = 0; t < 1 && Active(owner); t += Time.deltaTime / _settings.warningSeconds)
                {
                    foreach (var ray in _rays)
                        ray.localScale = new Vector3(_settings.rayLength, _settings.rayThickness,
                            Mathf.Lerp(_settings.rayThickness, _settings.rayWidth, t));
                    yield return null;
                }
                if (Active(owner) && target != null && target.IsAlive() && target == Svc.ActorQuery?.Player)
                {
                    _burst.gameObject.SetActive(true);
                    _settings.feedback.Latch(_mark.position);
                    var delta = target.transform.position - _mark.position;
                    delta.y = 0;
                    if (delta.sqrMagnitude <= radius * radius)
                    {
                        var attack = new AttackData
                        {
                            attacker = owner, damage = _settings.crossDamage, abilityId = "SealHalls.Crossing",
                            attackKind = AttackKind.SkillAttack, defenseType = AttackDefenseType.Unblockable,
                            attackDirection = delta.sqrMagnitude > .001f ? delta.normalized : owner.transform.forward,
                            hitPoint = target.transform.position, poiseDamage = _settings.poiseDamage
                        };
                        target.ReceiveHit(HitRequest.FromAttackData(attack));
                    }
                    var motor = owner.ActorController;
                    if (motor != null && Active(owner))
                        motor.TryTransitionToState(new EnemyStunState(motor,_settings.recoverySeconds,true));
                    yield return flash;
                }
                _mark.gameObject.SetActive(false);
            }
        }
    }
}
