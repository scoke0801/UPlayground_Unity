using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Dialogue;
using UPlayGround.Manager;

namespace UPlayGround.Gameplay.Quest
{
    /// <summary>지정된 씬 몬스터의 처치를 저장하고 퀘스트에 알린다.</summary>
    [RequireComponent(typeof(MonsterActor))]
    public sealed class QuestEncounterKillReporter : MonoBehaviour
    {
        [SerializeField] private string _defeatedFlag;
        [SerializeField] private string _questEventId;

        private MonsterActor _monster;

        private void Awake() => _monster = GetComponent<MonsterActor>();
        private void OnEnable() => _monster.OnKilled += OnKilled;
        private void OnDisable() => _monster.OnKilled -= OnKilled;

        private void OnKilled(MonsterActor monster, CombatKillContext context)
        {
            if (!context.GrantsPlayerRewards || string.IsNullOrEmpty(_defeatedFlag))
                return;

            GlobalFlagManager.Instance?.SetFlag(_defeatedFlag, true);
            QuestManager.Instance?.NotifyStoryEvent(_questEventId);
        }
    }
}
