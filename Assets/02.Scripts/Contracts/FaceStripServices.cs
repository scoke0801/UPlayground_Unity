using UnityEngine;

namespace UPlayGround.Manager
{
    /// <summary>궁극기 얼굴 패널의 실시간 표현값. 전투 시계에는 관여하지 않는다.</summary>
    public readonly struct FaceStripRequest
    {
        public readonly Sprite Face;
        public readonly int ChainCount;
        public readonly bool Finale;
        public readonly float CaptionEntry, PortraitDuration;
        public readonly Color Accent;
        public readonly string Line;
        public readonly float InDuration, HoldDuration, OutDuration;
        public readonly float FaceDelay, BreathScale, FlashDuration;


        public FaceStripRequest(Sprite face, Color accent, float inDuration, float holdDuration,
            float outDuration, float faceDelay, float breathScale, float flashDuration,
            Data.Party.PlayerCharacterDefinitionSO caster = null)
        {
            this = default;
            var presentation = caster?.abilitySet?.GetPlayerAbility(Data.Combat.PlayerSkillSlot.Ultimate)?.presentation;
            Line = presentation?.battleLine;
            Face = face;
            Accent = accent;
            InDuration = Mathf.Max(0f, inDuration);
            HoldDuration = Mathf.Max(0f, holdDuration);
            OutDuration = Mathf.Max(0f, outDuration);
            FaceDelay = Mathf.Clamp(faceDelay, 0f, InDuration);
            BreathScale = Mathf.Clamp(breathScale, 0f, 0.02f);
            FlashDuration = Mathf.Clamp(flashDuration, 0f, HoldDuration);
        }

        public FaceStripRequest(Data.Party.PlayerCharacterDefinitionSO caster, int count,
            Data.Party.PartyConfigSO.CompanionSettings rules, bool finale = false)
            : this(caster?.ultimateFaceSprite, caster?.ultimateTint ?? Color.white,
                finale ? rules.bannerEntry : rules.bandEntry, 0, 0, 0, 0, 0, caster)
        {
            ChainCount = count;
            Finale = finale;
            PortraitDuration = rules.cutInDuration;
            float duration = finale ? rules.bannerDuration : count > 1 ? rules.linkDuration : rules.cutInDuration;
            InDuration = Mathf.Clamp(InDuration, 0, Mathf.Max(0, duration));
            HoldDuration = Mathf.Max(0, duration - InDuration);
            FlashDuration = rules.bannerFlash;
            FaceDelay = rules.captionDelay;
            CaptionEntry = rules.captionEntry;
        }
    }

    /// <summary>표시 전용 패널을 교체하고 발급한 소유 토큰으로만 정리한다.</summary>
    public interface IFaceStripPresenter : IGameService
    {
        long Show(FaceStripRequest request);
        void Hide(long token);
    }
}
