using System.Collections;
using UnityEngine;
using UPlayGround.Manager;

namespace UPlayGround.Gameplay.Encounter
{
    /// <summary>선행 봉인을 해제한 플레이어가 투기장에 들어오면 보스를 부르고 실제 처치를 저장한다.</summary>
    [DisallowMultipleComponent]
    public sealed class DungeonBossEncounter : MonoBehaviour
    {
        [SerializeField] private string _actorId;
        [SerializeField] private string _requiredFlag;
        [SerializeField] private string _defeatedFlag;
        [SerializeField] private Transform _bossStart;
        [SerializeField] private BoxCollider _arena;
        [Min(.05f), SerializeField] private float _checkInterval = .25f;
        [Tooltip("보스 피벗과 도약을 허용하는 전장 경계 여유(로컬 단위)")]
        [Min(0f), SerializeField] private float _bossBoundaryMargin = 3f;

        private IGlobalFlagService _flags;
        private MonsterActor _boss;

        private void OnEnable() => StartCoroutine(Run());

        private IEnumerator Run()
        {
            if (_bossStart == null || _arena == null || string.IsNullOrWhiteSpace(_actorId)
                || string.IsNullOrWhiteSpace(_requiredFlag) || string.IsNullOrWhiteSpace(_defeatedFlag))
                yield break;

            while (!Services.TryGet(out _flags))
                yield return null;

            _flags.OnFlagsReloaded += RemoveBoss;
            var wait = new WaitForSeconds(_checkInterval);
            while (isActiveAndEnabled)
            {
                TickEncounter();
                yield return wait;
            }
        }

        private void TickEncounter()
        {
            // 처치한 개체의 사망 모션과 보상 처리는 몬스터가 끝낸다.
            if (_flags.GetFlag(_defeatedFlag)) return;

            var player = Svc.ActorQuery?.Player;
            if (player == null || !player.IsAlive || !_flags.GetFlag(_requiredFlag)
                || !IsInside(player.Transform.position))
            {
                RemoveBoss();
                return;
            }

            // 처치 공로가 없는 사망도 시체 정리가 끝난 뒤에만 다음 개체를 소환한다.
            if (_boss != null && !_boss.IsAlive()) return;
            if (_boss != null && !IsInside(_boss.transform.position, _bossBoundaryMargin))
            {
                RemoveBoss();
                return;
            }

            if (_boss == null)
            {
                if (!Services.TryGet<IActorSpawnService>(out var spawn) || !spawn.IsReady) return;
                _boss = spawn.SpawnActor(_actorId, _bossStart.position, _bossStart.rotation) as MonsterActor;
                if (_boss == null) return;

                _boss.OnDied += OnBossDied;
                _boss.Detection?.SetChaseDistanceFromAnchor(_arena.bounds.size.magnitude);
            }

            var detection = _boss.Detection;
            if (detection != null && !detection.HasTarget)
                detection.AcquireEncounterTarget(player.Transform);
        }

        private bool IsInside(Vector3 position, float margin = 0f)
        {
            Vector3 local = _arena.transform.InverseTransformPoint(position) - _arena.center;
            Vector3 halfSize = _arena.size * .5f + Vector3.one * margin;
            return Mathf.Abs(local.x) <= halfSize.x && Mathf.Abs(local.y) <= halfSize.y
                && Mathf.Abs(local.z) <= halfSize.z;
        }

        private void OnBossDied(MonsterActor actor)
        {
            if (actor != _boss) return;
            actor.OnDied -= OnBossDied;
            if (actor.LastKillContext.GrantsPlayerRewards)
                _flags.SetFlag(_defeatedFlag, true);
        }

        private void RemoveBoss()
        {
            if (_boss == null) return;
            _boss.OnDied -= OnBossDied;
            if (Services.TryGet<IProjectileService>(out var projectiles))
                projectiles.CancelOwnedBy(_boss.gameObject);
            _boss.gameObject.SetActive(false);
            Destroy(_boss.gameObject);
            _boss = null;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (_flags != null) _flags.OnFlagsReloaded -= RemoveBoss;
            RemoveBoss();
            _flags = null;
        }
    }
}
