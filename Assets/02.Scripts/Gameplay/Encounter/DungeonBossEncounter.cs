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
        [SerializeField] private bool _roundArena;
        [SerializeField] private string[] _protectionFlags;
        [SerializeField] private GameObject _protectionVisual;
        [SerializeField] private float _protectionHeight;
        [Min(.05f), SerializeField] private float _checkInterval = .25f;
        [Tooltip("보스 피벗과 도약을 허용하는 전장 경계 여유(로컬 단위)")]
        [Min(0f), SerializeField] private float _bossBoundaryMargin = 3f;

        private IGlobalFlagService _flags;
        private MonsterActor _boss;
        private bool _protected;

        /// <summary>이 전장에 소환된 개체. 이탈하거나 다시 불러오면 연결이 끊긴다.</summary>
        public MonsterActor CurrentActor => _boss;
        public string DefeatedFlag => _defeatedFlag;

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
                _protected = false;
                _boss.Detection?.SetChaseDistanceFromAnchor(_arena.bounds.size.magnitude);
            }

            if (_protectionFlags != null && _protectionFlags.Length > 0)
            {
                if (_protectionVisual != null)
                    _protectionVisual.transform.position = _boss.transform.position + _boss.transform.up * _protectionHeight;
                bool guarded = false;
                foreach (string flag in _protectionFlags)
                    guarded |= !_flags.GetFlag(flag);
                if (guarded != _protected || (_protectionVisual != null && _protectionVisual.activeSelf != guarded))
                {
                    _protected = guarded;
                    _boss.SetInvincible(guarded);
                    if (_protectionVisual != null) _protectionVisual.SetActive(guarded);
                }
            }
            var detection = _boss.Detection;
            if (detection != null && !detection.HasTarget)
                detection.AcquireEncounterTarget(player.Transform);
        }

        private bool IsInside(Vector3 position, float margin = 0f)
        {
            Vector3 local = _arena.transform.InverseTransformPoint(position) - _arena.center;
            Vector3 halfSize = _arena.size * .5f + Vector3.one * margin;
            if (_roundArena)
                return Mathf.Abs(local.y) <= halfSize.y && local.x * local.x + local.z * local.z <= halfSize.x * halfSize.x;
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
            _protected = false;
            if (_protectionVisual != null) _protectionVisual.SetActive(false);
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
