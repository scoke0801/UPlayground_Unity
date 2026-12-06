using System;
using System.Collections.Generic;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Quest;

namespace UPlayGround.Manager
{
    /// <summary>장비·합류처럼 이미 성립한 상태와 건너뛴 앞 단계를 퀘스트 진행에 반영한다.</summary>
    public partial class QuestManager
    {
        private InventoryManager _factInventory;
        private PartyManager _factParty;

        private void SubscribeWorldFacts()
        {
            _factInventory = InventoryManager.Instance;
            _factParty = PartyManager.Instance;
            if (_factInventory != null) _factInventory.OnPartyEquipmentChanged += ResolveAllImpliedObjectives;
            if (_factParty != null) _factParty.OnRosterChanged += ResolveAllImpliedObjectives;
        }

        private void UnsubscribeWorldFacts()
        {
            if (_factInventory != null) _factInventory.OnPartyEquipmentChanged -= ResolveAllImpliedObjectives;
            if (_factParty != null) _factParty.OnRosterChanged -= ResolveAllImpliedObjectives;
            _factInventory = null;
            _factParty = null;
        }

        private void ResolveAllImpliedObjectives()
        {
            if (!IsDBLoaded || _activeQuests.Count == 0) return;
            foreach (QuestRuntimeData runtime in new List<QuestRuntimeData>(_activeQuests.Values))
                ResolveImpliedObjectives(runtime);
        }

        private void ResolveImpliedObjectives(QuestRuntimeData runtime)
        {
            if (ApplyImpliedObjectives(runtime))
                TryAutoComplete(runtime);
        }

        private bool ApplyImpliedObjectives(QuestRuntimeData runtime)
        {
            if (runtime == null || !_activeQuests.ContainsKey(runtime.QuestSO.questId)) return false;
            var changed = new List<QuestObjectiveData>();
            QuestImpliedObjectives.Apply(runtime, IsWorldFactTrue, changed);
            foreach (QuestObjectiveData objective in changed)
                SendObjectiveEvent(runtime, objective);
            return changed.Count > 0;
        }

        private bool IsWorldFactTrue(QuestObjectiveData objective)
        {
            switch (objective.satisfiedByFact)
            {
                case QuestWorldFact.PartyGliderEquipped:
                    return Svc.Inventory?.EquippedGliderProfile != null;
                case QuestWorldFact.CharacterInRoster:
                    if (!Enum.TryParse(objective.factArgument, out CharacterActorType type)) return false;
                    IReadOnlyList<CharacterActorType> roster = PartyManager.Instance?.Roster;
                    if (roster == null) return false;
                    for (int i = 0; i < roster.Count; i++)
                        if (roster[i] == type) return true;
                    return false;
                case QuestWorldFact.GlobalFlagSet:
                    return !string.IsNullOrEmpty(objective.factArgument)
                        && Svc.Flags?.GetFlag(objective.factArgument) == true;
                default:
                    return false;
            }
        }
    }
}
