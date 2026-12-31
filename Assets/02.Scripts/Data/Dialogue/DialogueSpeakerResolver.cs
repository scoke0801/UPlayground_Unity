using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;

namespace UPlayGround.Dialogue
{
    /// <summary>
    /// 화자 표시명·초상화 해석을 한곳에 모은 유틸.
    /// 뷰(UI_Scene_Dialogue)와 대화 이력 기록(DialogueManager)이 동일한 해석 결과를 쓰도록 공용화했습니다.
    /// 파티 서비스 계약이 모듈마다 다르므로(UISvc.Party / PartyManager) 필요한 데이터만 인자로 받습니다.
    /// </summary>
    public static class DialogueSpeakerResolver
    {
        public const string PlayerSpeakerId = "당신";
        public const string PlayerActorId = "Player";
        public const string ProtagonistSpeakerId = "Protagonist";

        private static bool s_warnedMissingProtagonist;

        public static bool IsPlayerSpeaker(DialogueNodeSO node)
        {
            return node != null && IsActivePlayerSpeaker(node.speakerId);
        }

        public static bool IsActivePlayerSpeaker(DialogueNodeSO node) =>
            node != null && IsActivePlayerSpeaker(node.speakerId);

        public static bool IsActivePlayerSpeaker(string speakerId) =>
            speakerId == PlayerSpeakerId || speakerId == PlayerActorId;

        public static bool IsProtagonistSpeaker(DialogueNodeSO node) =>
            node != null && IsProtagonistSpeaker(node.speakerId);

        public static bool IsProtagonistSpeaker(string speakerId) =>
            speakerId == ProtagonistSpeakerId;

        /// <summary>
        /// 플레이어 화자면 현재 활성 캐릭터 이름으로, 아니면 노드의 speakerId를 그대로 반환합니다.
        /// </summary>
        public static string ResolveSpeakerName(
            DialogueNodeSO node,
            PartyMemberDataSO memberData,
            CharacterActorType activeType,
            CharacterActorType protagonistType)
        {
            if (node == null)
                return string.Empty;

            CharacterActorType resolvedType;
            if (IsActivePlayerSpeaker(node))
                resolvedType = activeType;
            else if (IsProtagonistSpeaker(node))
                resolvedType = protagonistType;
            else
                return node.speakerId;

            WarnIfMissingProtagonist(node, protagonistType);
            string resolvedName = memberData != null ? memberData.GetName(resolvedType) : string.Empty;
            if (!string.IsNullOrEmpty(resolvedName))
                return resolvedName;

            // 예약 ID("Protagonist" 등)를 플레이어에게 그대로 보이지 않는다.
            // 서사 주인공이 없으면 활성 캐릭터 이름으로 대체한다.
            string activeName = memberData != null ? memberData.GetName(activeType) : string.Empty;
            return string.IsNullOrEmpty(activeName) ? string.Empty : activeName;
        }

        /// <summary>
        /// 화자 초상화를 해석합니다.
        /// 플레이어·주인공 화자는 파티 전신 스프라이트를, 그 외 화자는 노드 오버라이드 → 화자 테이블 순으로 찾습니다.
        /// </summary>
        public static Sprite ResolvePortrait(
            DialogueNodeSO node,
            PartyMemberDataSO memberData,
            CharacterActorType activeType,
            CharacterActorType protagonistType,
            SpeakerPortraitTableSO portraitTable = null)
        {
            if (node == null)
                return null;

            CharacterActorType resolvedType;
            if (IsActivePlayerSpeaker(node))
                resolvedType = activeType;
            else if (IsProtagonistSpeaker(node))
                resolvedType = protagonistType;
            else
                return ResolveSpeakerPortrait(node, portraitTable);

            WarnIfMissingProtagonist(node, protagonistType);
            Sprite resolvedPortrait = memberData != null ? memberData.GetFullBodySprite(resolvedType) : null;
            return resolvedPortrait != null ? resolvedPortrait : ResolveSpeakerPortrait(node, portraitTable);
        }

        /// <summary>
        /// 노드에 꽂힌 초상화를 우선하고, 없으면 화자 테이블의 기본 초상화를 씁니다.
        /// 노드 필드를 오버라이드로 두어야 "이 줄만 다른 표정"을 표현하면서도 기본값을 데이터 한곳에서 관리할 수 있습니다.
        /// </summary>
        private static Sprite ResolveSpeakerPortrait(DialogueNodeSO node, SpeakerPortraitTableSO portraitTable)
        {
            if (node.portrait != null)
                return node.portrait;

            return portraitTable != null ? portraitTable.GetPortrait(node.speakerId) : null;
        }

        private static void WarnIfMissingProtagonist(
            DialogueNodeSO node,
            CharacterActorType protagonistType)
        {
            if (!IsProtagonistSpeaker(node)
                || protagonistType != CharacterActorType.None
                || s_warnedMissingProtagonist)
                return;

            s_warnedMissingProtagonist = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.LogWarning("[DialogueSpeakerResolver] Protagonist 화자를 해석할 서사 주인공이 없습니다.");
#endif
        }
    }

    /// <summary>대화 본문과 선택지에서 예약된 플레이어 이름 토큰만 치환한다.</summary>
    public static class DialogueTextResolver
    {
        public const string PlayerNameToken = "{PlayerName}";
        public const string ProtagonistNameToken = "{ProtagonistName}";

        private static bool s_warnedMissingPlayerName;
        private static bool s_warnedMissingProtagonistName;

        public static string Resolve(
            string source,
            string activePlayerName,
            string protagonistName)
        {
            if (string.IsNullOrEmpty(source))
                return source;

            string resolved = ReplaceKnownToken(
                source,
                PlayerNameToken,
                activePlayerName,
                ref s_warnedMissingPlayerName);
            return ReplaceKnownToken(
                resolved,
                ProtagonistNameToken,
                protagonistName,
                ref s_warnedMissingProtagonistName);
        }

        private static string ReplaceKnownToken(
            string source,
            string token,
            string value,
            ref bool warned)
        {
            if (!source.Contains(token))
                return source;

            if (!string.IsNullOrEmpty(value))
            {
                // 이름 바로 뒤에 (이)를 쓴 경우에만 받침에 맞춘다. 일반 문장의 괄호는 보존한다.
                if (source.Contains("(이)"))
                {
                    char last = value[value.Length - 1];
                    bool hasFinal = last >= '가' && last <= '힣' && (last - '가') % 28 != 0;
                    source = source.Replace(token + "(이)", hasFinal ? value + "이" : value);
                }
                return source.Replace(token, value);
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!warned)
            {
                warned = true;
                Debug.LogWarning($"[DialogueTextResolver] {token} 토큰의 치환 값을 찾지 못했습니다.");
            }
#endif
            return source;
        }
    }
}
