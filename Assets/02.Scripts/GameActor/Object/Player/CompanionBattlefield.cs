using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data.Party;
using UPlayGround.Manager;

namespace UPlayGround
{
    /// <summary>같은 파티가 한 프레임에 관찰한 교전 상대와 지면 예고를 공유한다.</summary>
    public sealed class CompanionBattlefield
    {
        private readonly Collider[] _nearby = new Collider[48];
        internal readonly List<MonsterActor> Enemies = new(48);
        internal readonly List<(EnemyAttackThreat hit, float start)> Areas = new(16);
        private int _frame = -1;
        private int _enemyLayer;
        private MonsterActor _reply;
        private float _replyUntil, _replySeconds, _replyReady;
        private float _lightImpact = float.NegativeInfinity, _heavyImpact = float.NegativeInfinity;

        /// <summary>방금 공격을 막아 낸 상대를 잠깐 협공 대상으로 연다. 재사용 대기 중이면 열지 않는다.</summary>
        public bool OpenReply(MonsterActor enemy, float now, float seconds)
        {
            if (!enemy || seconds <= 0f || now < _replyReady) return false;
            _reply = enemy;
            _replySeconds = seconds;
            _replyUntil = now + seconds;
            return true;
        }

        /// <summary>협공을 부를 수 있는 상대와 남은 시간 비율을 읽는다.</summary>
        public bool TryGetReply(float now, out MonsterActor enemy, out float remaining)
        {
            bool open = _reply && now < _replyUntil;
            enemy = open ? _reply : null;
            remaining = open ? Mathf.Clamp01((_replyUntil - now) / _replySeconds) : 0f;
            return open;
        }

        /// <summary>열린 기회를 한 번만 쓰고 재사용 대기를 시작한다.</summary>
        public bool TakeReply(MonsterActor enemy, float now, float cooldown)
        {
            if (!TryGetReply(now, out var open, out _) || open != enemy) return false;
            _reply = null;
            _replyReady = now + cooldown;
            return true;
        }

        /// <summary>동료 여럿이 한꺼번에 맞혀도 충돌음이 뭉치지 않게 한 번씩만 허용한다.</summary>
        public bool TryTakeImpact(float now, bool heavy, float interval)
        {
            if (now - _heavyImpact < interval || (!heavy && now - _lightImpact < interval)) return false;
            if (heavy) _heavyImpact = now;
            else _lightImpact = now;
            return true;
        }

        /// <summary>조작권이 넘어간 프레임에는 이동한 자리에서 다시 탐색한다.</summary>
        public void Clear()
        {
            _frame = -1;
            Enemies.Clear();
            Areas.Clear();
        }

        internal void Observe(CompanionActor observer, PlayerActor leader, PartyConfigSO.CompanionSettings rules)
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            Enemies.Clear();
            Areas.Clear();
            var center = leader.transform.position;
            if (_enemyLayer == 0) _enemyLayer = LayerMask.GetMask("Enemy");
            int count = Physics.OverlapSphereNonAlloc(center, rules.radius, _nearby, _enemyLayer,
                QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is MonsterActor enemy &&
                    enemy && enemy.CanTakeDamage() && enemy.Detection != null && !Enemies.Contains(enemy) &&
                    (enemy.transform.position - center).sqrMagnitude <= rules.radius * rules.radius &&
                    CombatRelationUtility.CanTarget(observer, enemy))
                    Enemies.Add(enemy);
                _nearby[i] = null;
            }

            // 시전자가 추격 반경 밖에 있어도 파티 발밑의 예고는 보인다.
            if (!Services.TryGet<IActorQueryService>(out var query) ||
                query.AllActors is not IReadOnlyList<IWorldActor> actors) return;
            for (int i = 0; i < actors.Count; i++)
                if (actors[i] is MonsterActor enemy && enemy && enemy.isActiveAndEnabled && enemy.Combat &&
                    enemy.Combat.TryReadAreaWarning(out var hit, out float start) &&
                    CombatRelationUtility.CanTarget(observer, enemy))
                    Areas.Add((hit, start));
        }

        internal bool InArea(Vector3 point, float bodyRadius)
        {
            foreach (var area in Areas)
                if (Contains(area.hit, point, bodyRadius)) return true;
            return false;
        }

        internal static bool Contains(in EnemyAttackThreat hit, Vector3 point, float padding)
        {
            Vector3 d = point - hit.Position;
            float r = hit.Radius + padding;
            return d.x * d.x + d.z * d.z <= r * r;
        }

        /// <summary>이동 중 각 장판이 터질 때 실제로 지나게 될 위치와 최종 정지 위치를 검사한다.</summary>
        internal bool SafePath(Vector3 from, Vector3 to, float speed, float radius)
        {
            foreach (var area in Areas)
            {
                if (!ClearsWarning(area.hit, from, to, speed, radius)) return false;
            }
            return true;
        }

        /// <summary>폭발 순간과 멈출 위치가 둘 다 안전할 때만 진입한다.</summary>
        public static bool ClearsWarning(in EnemyAttackThreat hit, Vector3 from, Vector3 to, float speed, float radius)
        {
            Vector3 atImpact = Vector3.MoveTowards(from, to, speed * Mathf.Max(0f, hit.TimeToHit));
            return !Contains(hit, atImpact, radius) && !Contains(hit, to, radius);
        }
    }
}
