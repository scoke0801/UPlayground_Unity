using System;
using UnityEngine;
using UPlayGround.Data.Quest;
using UPlayGround.Manager;

namespace UPlayGround.FlowGraph
{
    /// <summary>출전 인원과 무관하게 지정한 동료를 모두 보유했는지 확인한다.</summary>
    [Serializable]
    public sealed class PartyCharactersOwnedCondition : FlowCondition
    {
        public UPlayGround.Data.EnumType.CharacterActorType[] characters =
            Array.Empty<UPlayGround.Data.EnumType.CharacterActorType>();

        public override bool Evaluate(FlowContext context)
        {
            if (characters == null || characters.Length == 0 ||
                !Services.TryGet<IPartyService>(out var party)) return false;
            foreach (var character in characters)
                if (character == UPlayGround.Data.EnumType.CharacterActorType.None ||
                    !party.IsCharacterUnlocked(character)) return false;
            return true;
        }
    }

    /// <summary>현재 조작 인물과 무관하게 저장된 최초 주인공을 비교한다.</summary>
    [Serializable]
    public sealed class StoryProtagonistCondition : FlowCondition
    {
        public UPlayGround.Data.EnumType.CharacterActorType character;

        public override bool Evaluate(FlowContext context) =>
            Services.TryGet<IPartyService>(out var party)
            && character != UPlayGround.Data.EnumType.CharacterActorType.None
            && party.StoryProtagonistType == character;
    }

    /// <summary>
    /// Branch/Wait 노드가 소유하는 다형 조건. 노드와 마찬가지로 [SerializeReference]로 직렬화되므로
    /// 어셈블리 이동 시 [MovedFrom] 규약을 따른다.
    /// </summary>
    [Serializable]
    public abstract class FlowCondition
    {
        public abstract bool Evaluate(FlowContext context);
    }

    /// <summary>전역 플래그 값 비교.</summary>
    [Serializable]
    public sealed class FlagCondition : FlowCondition
    {
        public string flagKey;
        public bool expectedValue = true;

        public override bool Evaluate(FlowContext context)
        {
            IGlobalFlagService flags = Svc.Flags;
            return flags != null && flags.GetFlag(flagKey) == expectedValue;
        }
    }

    /// <summary>
    /// 지정한 전역 플래그 중 켜진 것이 minCount개 이상인지 확인한다. 지역별 공적 같은 "여러 곳 중 몇 곳" 조건에 쓴다.
    /// 플래그는 한 번 켜지면 되돌리지 않는 것을 전제로 하며, 저장 복원 뒤에도 현재 값을 읽는다.
    /// </summary>
    [Serializable]
    public sealed class FlagCountCondition : FlowCondition
    {
        public string[] flagKeys = Array.Empty<string>();

        [Min(1)] public int minCount = 1;

        public override bool Evaluate(FlowContext context)
        {
            IGlobalFlagService flags = Svc.Flags;
            if (flags == null || flagKeys == null || flagKeys.Length == 0)
                return false;

            int enabled = 0;
            for (int i = 0; i < flagKeys.Length; i++)
            {
                // 같은 키를 두 번 적어도 한 번만 센다.
                if (string.IsNullOrEmpty(flagKeys[i]) || IsRepeated(flagKeys, i))
                    continue;
                if (flags.GetFlag(flagKeys[i]))
                    enabled++;
            }

            return enabled >= Mathf.Max(1, minCount);
        }

        private static bool IsRepeated(string[] keys, int index)
        {
            for (int i = 0; i < index; i++)
            {
                if (string.Equals(keys[i], keys[index], StringComparison.Ordinal))
                    return true;
            }

            return false;
        }
    }

    /// <summary>퀘스트 상태 비교.</summary>
    [Serializable]
    public sealed class QuestStatusCondition : FlowCondition
    {
        public string questId;
        public QuestStatus expectedStatus = QuestStatus.Completed;

        public override bool Evaluate(FlowContext context)
        {
            IQuestFlowService quest = Svc.QuestFlow;
            return quest != null && quest.GetQuestStatus(questId) == expectedStatus;
        }
    }

    /// <summary>
    /// FlowGraph 진행 기록 비교. 세이브에 남는 기록이므로 이어하기 후에도 같은 결과를 준다.
    /// graphId를 비우면 현재 실행 중인 그래프를 기준으로 한다.
    /// </summary>
    [Serializable]
    public sealed class FlowProgressCondition : FlowCondition
    {
        public enum ProgressState
        {
            /// <summary>한 번이라도 발화된 적이 있다.</summary>
            Started = 0,
            /// <summary>한 번이라도 끝까지 완주한 적이 있다.</summary>
            Completed = 1,
            /// <summary>발화됐지만 완주 기록이 없다(진행 중 또는 중단됨).</summary>
            InProgress = 2,
        }

        [Tooltip("대상 그래프 ID. 비우면 현재 실행 중인 그래프.")]
        public string graphId;

        [Tooltip("대상 진입점 노드의 ID (FlowGraph 에디터의 노드 ID).")]
        public string entryNodeId;

        public ProgressState expectedState = ProgressState.Completed;
        public bool expectedValue = true;

        public override bool Evaluate(FlowContext context)
        {
            string resolvedGraphId = string.IsNullOrEmpty(graphId)
                ? context?.Graph != null ? context.Graph.ResolvedGraphId : null
                : graphId;

            if (string.IsNullOrEmpty(resolvedGraphId) || string.IsNullOrEmpty(entryNodeId))
                return false;

            bool actual = expectedState switch
            {
                ProgressState.Started => FlowProgressState.IsEntryStarted(resolvedGraphId, entryNodeId),
                ProgressState.Completed => FlowProgressState.IsEntryCompleted(resolvedGraphId, entryNodeId),
                _ => FlowProgressState.IsEntryInProgress(resolvedGraphId, entryNodeId),
            };
            return actual == expectedValue;
        }
    }

    /// <summary>스토리 진행도 하한 비교.</summary>
    [Serializable]
    public sealed class StoryProgressAtLeastCondition : FlowCondition
    {
        [Tooltip("현재 스토리 진행도가 이 값 이상이면 true.")]
        public int minProgress;

        public override bool Evaluate(FlowContext context)
        {
            IStoryFlowService story = Svc.StoryFlow;
            return story != null && story.CurrentProgress >= minProgress;
        }
    }
}
