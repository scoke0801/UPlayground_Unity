using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Dialogue;
using UPlayGround.Manager;

namespace UPlayGround.Gameplay.Quest
{
    /// <summary>지정된 몬스터의 처치를 저장하고 퀘스트에 알린다.</summary>
    [RequireComponent(typeof(MonsterActor))]
    public sealed class QuestEncounterKillReporter : MonoBehaviour
    {
        [SerializeField] private string _defeatedFlag;
        [SerializeField] private string _questEventId;

        private MonsterActor _monster;
        private string _encounterCompletedFlag;
        private IReadOnlyList<string> _encounterMemberFlags;

        private void Awake() => _monster = GetComponent<MonsterActor>();
        private void OnEnable() => _monster.OnKilled += OnKilled;
        private void OnDisable() => _monster.OnKilled -= OnKilled;

        /// <summary>인접 생성된 지정 개체에 조우 배치의 처치 연결을 적용한다.</summary>
        public void Configure(string defeatedFlag, string questEventId,
            string encounterCompletedFlag, IReadOnlyList<string> encounterMemberFlags)
        {
            _defeatedFlag = defeatedFlag;
            _questEventId = questEventId;
            _encounterCompletedFlag = encounterCompletedFlag;
            _encounterMemberFlags = encounterMemberFlags;
        }

        private void OnKilled(MonsterActor monster, CombatKillContext context)
        {
            if (!context.GrantsPlayerRewards || string.IsNullOrEmpty(_defeatedFlag))
                return;

            var flags = GlobalFlagManager.Instance;
            flags?.SetFlag(_defeatedFlag, true);
            if (!string.IsNullOrEmpty(_encounterCompletedFlag)
                && !TryCompleteEncounter(flags, _encounterCompletedFlag, _encounterMemberFlags))
                return;

            QuestManager.Instance?.NotifyStoryEvent(_questEventId);
        }

        private static bool TryCompleteEncounter(IGlobalFlagService flags, string completionFlag,
            IReadOnlyList<string> memberFlags)
        {
            if (flags == null || flags.GetFlag(completionFlag) || memberFlags == null || memberFlags.Count == 0)
                return false;

            foreach (string memberFlag in memberFlags)
                if (!flags.GetFlag(memberFlag))
                    return false;

            flags.SetFlag(completionFlag, true);
            return true;
        }
    }
}
